Shader "Breach/ArcanePost"
{
    // Global comic pass. Runs on the opaque world before transparents so the
    // gameplay overlays (movement range, intention arrows, tracers) stay clean
    // and legible on top of the stylised image.
    //
    // Order: grade -> halftone -> cross hatch -> ink linework -> grain/vignette.
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }

        ZWrite Off
        ZTest Always
        Cull Off

        Pass
        {
            Name "ArcaneStyle"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareNormalsTexture.hlsl"
            #include "BreachArcaneCommon.hlsl"

            half4 _InkColor;
            half _InkOpacity;
            half _InkTintByScene;
            half _OutlineThickness;
            half _DepthEdgeThreshold;
            half _DepthEdgeSoftness;
            half _DepthEdgeStrength;
            half _NormalEdgeThreshold;
            half _NormalEdgeSoftness;
            half _NormalEdgeStrength;
            half _ColorEdgeThreshold;
            half _ColorEdgeSoftness;
            half _ColorEdgeStrength;
            half _InkHardness;

            half4 _HalftoneInk;
            half _HalftoneScale;
            half _HalftoneAngle;
            half _HalftoneStrength;
            half _HalftoneLow;
            half _HalftoneHigh;
            half _HalftoneCutoff;

            half4 _HatchInk;
            half _HatchSpacing;
            half _HatchAngle;
            half _HatchWidth;
            half _HatchStrength;
            half _HatchLow;
            half _HatchHigh;
            half _HatchCutoff;
            half _HatchCross;

            half4 _GradeShadowColor;
            half4 _GradeHighlightColor;
            half _SplitToneStrength;
            half _Contrast;
            half _Saturation;
            half _Lift;

            half _GrainStrength;
            half _VignetteStrength;
            half _VignetteStart;

            // Ortho and perspective both resolve to a world space distance so the
            // depth edge threshold can be reasoned about in world units.
            float BreachSceneDepthWorld(float2 uv)
            {
                float raw = SampleSceneDepth(uv);
                float perspective = LinearEyeDepth(raw, _ZBufferParams);

                #if UNITY_REVERSED_Z
                    float ortho01 = 1.0 - raw;
                #else
                    float ortho01 = raw;
                #endif
                float orthographic = lerp(_ProjectionParams.y, _ProjectionParams.z, ortho01);

                return lerp(perspective, orthographic, unity_OrthoParams.w);
            }

            half3 BreachSampleScene(float2 uv)
            {
                return SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv).rgb;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float2 uv = input.texcoord;
                float2 texel = rcp(max(_ScreenParams.xy, float2(1.0, 1.0)));
                float2 pixelPos = uv * _ScreenParams.xy;

                half3 scene = BreachSampleScene(uv);

                // --- Edge detection (Roberts cross over a 4 tap X pattern) -----
                float thickness = max(_OutlineThickness, 0.5);
                float2 tap = texel * thickness;

                float2 uvTL = uv + float2(-tap.x, tap.y);
                float2 uvTR = uv + float2(tap.x, tap.y);
                float2 uvBL = uv + float2(-tap.x, -tap.y);
                float2 uvBR = uv + float2(tap.x, -tap.y);

                float depthC = BreachSceneDepthWorld(uv);
                float depthTL = BreachSceneDepthWorld(uvTL);
                float depthTR = BreachSceneDepthWorld(uvTR);
                float depthBL = BreachSceneDepthWorld(uvBL);
                float depthBR = BreachSceneDepthWorld(uvBR);

                float3 normalC = SampleSceneNormals(uv);
                float3 normalTL = SampleSceneNormals(uvTL);
                float3 normalTR = SampleSceneNormals(uvTR);
                float3 normalBL = SampleSceneNormals(uvBL);
                float3 normalBR = SampleSceneNormals(uvBR);

                // World units covered by one pixel, so the threshold is stable as
                // the player zooms the orthographic camera in and out.
                float4x4 projectionMatrix = UNITY_MATRIX_P;
                float orthoWorldPerPixel = 2.0 * unity_OrthoParams.y / max(_ScreenParams.y, 1.0);
                float perspWorldPerPixel = depthC * 2.0 / max(_ScreenParams.y * abs(projectionMatrix._m11), 1e-4);
                float worldPerPixel = max(lerp(perspWorldPerPixel, orthoWorldPerPixel, unity_OrthoParams.w), 1e-6);
                float depthUnit = worldPerPixel * thickness * 2.0;

                // A surface seen edge on has a steep depth gradient of its own.
                // Scale the threshold by 1/NdotV so grazing floors do not outline.
                float4x4 viewMatrix = UNITY_MATRIX_V;
                float3 viewForwardWS = -normalize(float3(viewMatrix._m20, viewMatrix._m21, viewMatrix._m22));
                float ndv = saturate(abs(dot(normalC, viewForwardWS)));
                float slopeScale = 1.0 / max(ndv, 0.12);

                float depthDelta = length(float2(depthTL - depthBR, depthTR - depthBL)) / depthUnit;
                float depthLow = _DepthEdgeThreshold * slopeScale;
                float depthEdge = smoothstep(depthLow, depthLow + _DepthEdgeSoftness * slopeScale, depthDelta);

                float normalDelta = length(normalTL - normalBR) + length(normalTR - normalBL);
                float normalEdge = smoothstep(_NormalEdgeThreshold, _NormalEdgeThreshold + _NormalEdgeSoftness, normalDelta);

                float lumTL = Luminance(BreachSampleScene(uvTL));
                float lumTR = Luminance(BreachSampleScene(uvTR));
                float lumBL = Luminance(BreachSampleScene(uvBL));
                float lumBR = Luminance(BreachSampleScene(uvBR));
                float colorDelta = length(float2(lumTL - lumBR, lumTR - lumBL));
                float colorEdge = smoothstep(_ColorEdgeThreshold, _ColorEdgeThreshold + _ColorEdgeSoftness, colorDelta);

                // Snap each mask toward 0/1 before weighting. A smooth ramp spread
                // over the outline width paints partial ink across every textured
                // surface, which is what reads as a soft grey wash instead of line
                // art. Strength still controls how dark the resulting line is.
                depthEdge = BreachHarden(depthEdge, _InkHardness);
                normalEdge = BreachHarden(normalEdge, _InkHardness);
                colorEdge = BreachHarden(colorEdge, _InkHardness);

                float edge = max(depthEdge * _DepthEdgeStrength, normalEdge * _NormalEdgeStrength);
                edge = max(edge, colorEdge * _ColorEdgeStrength);
                edge = saturate(edge) * _InkOpacity;

                // Skip the empty background so the clear colour stays flat.
                float isScene = 1.0 - step(_ProjectionParams.z * 0.995, depthC);

                // --- Grade ----------------------------------------------------
                half3 color = scene;
                color = saturate((color - 0.5) * _Contrast + 0.5 + _Lift);

                float lum = Luminance(color);
                color = lerp(lum.xxx, color, _Saturation);

                half3 splitTint = lerp(_GradeShadowColor.rgb, _GradeHighlightColor.rgb, smoothstep(0.12, 0.78, lum));
                color = lerp(color, saturate(color * splitTint), _SplitToneStrength);

                lum = Luminance(color);

                // --- Halftone -------------------------------------------------
                // Real Ben-Day dots grow until the plate goes solid, then stop.
                // Without the cutoff every dark surface keeps getting dotted, which
                // covers characters in mush rather than shading them.
                float dotShade = BreachFalloff(_HalftoneHigh, _HalftoneLow, lum);
                dotShade *= smoothstep(_HalftoneCutoff, _HalftoneCutoff + 0.08, lum);
                float dotCoverage = BreachHalftone(pixelPos, _HalftoneScale, _HalftoneAngle, dotShade);
                float dotAmount = dotCoverage * dotShade * _HalftoneStrength * isScene;
                color = lerp(color, saturate(color * _HalftoneInk.rgb), dotAmount);

                // --- Cross hatch (deepest tones only) -------------------------
                float hatchShade = BreachFalloff(_HatchHigh, _HatchLow, lum);
                hatchShade *= smoothstep(_HatchCutoff, _HatchCutoff + 0.06, lum);
                float hatchCoverage = BreachHatch(pixelPos, _HatchSpacing, _HatchAngle, _HatchWidth);
                float crossCoverage = BreachHatch(pixelPos, _HatchSpacing * 1.4, _HatchAngle + 78.0, _HatchWidth);
                hatchCoverage = max(hatchCoverage, crossCoverage * _HatchCross);
                float hatchAmount = hatchCoverage * hatchShade * _HatchStrength * isScene;
                color = lerp(color, saturate(color * _HatchInk.rgb), hatchAmount);

                // --- Ink linework ---------------------------------------------
                half3 ink = lerp(_InkColor.rgb, saturate(scene * _InkColor.rgb * 1.6), _InkTintByScene);
                color = lerp(color, ink, edge);

                // --- Paper grain and vignette ---------------------------------
                float grain = BreachHash12(floor(pixelPos)) - 0.5;
                color += grain * _GrainStrength;

                float2 centred = uv - 0.5;
                float vignette = 1.0 - smoothstep(_VignetteStart, 1.0, length(centred) * 1.42);
                color *= lerp(1.0, vignette, _VignetteStrength);

                return half4(saturate(color), 1.0);
            }
            ENDHLSL
        }
    }

    Fallback Off
}
