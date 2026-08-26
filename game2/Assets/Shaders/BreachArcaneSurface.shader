Shader "Breach/ArcaneSurface"
{
    // Stylised lit surface for world geometry (floor blocks, obstacles, unit
    // models). Light is quantised into three painted bands with a noise-broken
    // terminator, shadows are tinted cool instead of crushed to black, and a
    // fresnel rim separates silhouettes from the background. The ink linework
    // and print screens are applied globally by Breach/ArcanePost.
    Properties
    {
        [MainTexture] _BaseMap ("Texture", 2D) = "white" {}
        [MainColor] _BaseColor ("Color", Color) = (1, 1, 1, 1)

        // Photographic source textures (Mixamo characters) sit in a narrow dark
        // band. Lift and posterise them before shading or the cel bands, the grade
        // and the print screens compound into flat mud.
        _AlbedoLift ("Albedo Lift", Range(0, 0.3)) = 0.03
        _AlbedoGamma ("Albedo Gamma", Range(0.5, 3)) = 1.45
        _ColorSteps ("Colour Steps", Range(0, 16)) = 8

        _ShadowTint ("Shadow Tint", Color) = (0.44, 0.48, 0.78, 1)
        _LightTint ("Light Tint", Color) = (1.04, 1.01, 0.95, 1)
        _ShadowStrength ("Shadow Strength", Range(0, 1)) = 0.5
        _MidStrength ("Mid Strength", Range(0, 1)) = 0.22

        // Additive fill so the shadow band keeps a readable floor instead of
        // multiplying an already dark albedo toward black.
        _AmbientColor ("Ambient Color", Color) = (0.42, 0.5, 0.72, 1)
        _AmbientStrength ("Ambient Strength", Range(0, 1)) = 0.18

        _BandSoftness ("Band Softness", Range(0.001, 0.4)) = 0.045
        _BandSplit ("Band Split", Range(0, 1)) = 0.5
        _TerminatorBreakup ("Terminator Breakup", Range(0, 1)) = 0.22
        _TerminatorScale ("Terminator Scale", Float) = 1.4

        _RimColor ("Rim Color", Color) = (0.46, 0.86, 0.96, 1)
        _RimPower ("Rim Power", Range(0.5, 12)) = 3.0
        _RimStrength ("Rim Strength", Range(0, 2)) = 0.75

        _LightColorInfluence ("Light Color Influence", Range(0, 1)) = 0.25

        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src Blend", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst Blend", Float) = 0
        [Enum(Off,0,On,1)] _ZWrite ("Z Write", Float) = 1
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "UniversalMaterialType" = "Lit"
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
            "IgnoreProjector" = "True"
        }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half _AlbedoLift;
            half _AlbedoGamma;
            float _ColorSteps;
            half4 _ShadowTint;
            half4 _LightTint;
            half _ShadowStrength;
            half _MidStrength;
            half4 _AmbientColor;
            half _AmbientStrength;
            half _BandSoftness;
            half _BandSplit;
            half _TerminatorBreakup;
            float _TerminatorScale;
            half4 _RimColor;
            half _RimPower;
            half _RimStrength;
            half _LightColorInfluence;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ArcaneForward"
            Tags { "LightMode" = "UniversalForward" }

            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            Cull [_Cull]
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "BreachArcaneCommon.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionWS = positionWS;
                output.positionCS = TransformWorldToHClip(positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv) * _BaseColor;
                if (albedo.a < 0.02h)
                {
                    discard;
                }

                // Gamma rather than gain: opens up the dark end of photographic
                // character textures while leaving the already bright floor tops
                // where they are instead of clipping them to white.
                float invGamma = 1.0 / max((float)_AlbedoGamma, 0.01);
                albedo.rgb = (half3)pow(saturate((float3)albedo.rgb + _AlbedoLift), invGamma);
                albedo.rgb = BreachPosterise(albedo.rgb, _ColorSteps);

                float3 normalWS = normalize(input.normalWS);
                float3 viewWS = normalize(GetWorldSpaceViewDir(input.positionWS));

                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light mainLight = GetMainLight(shadowCoord);

                // Painterly terminator: nudge the lambert term with world space
                // noise so the band edge wobbles like a brush stroke.
                float ndl = dot(normalWS, mainLight.direction);
                float breakup = BreachPainterlyNoise(input.positionWS * _TerminatorScale) - 0.5;
                ndl += breakup * 0.45 * _TerminatorBreakup;

                float attenuation = mainLight.shadowAttenuation * mainLight.distanceAttenuation;
                float lit = saturate(ndl) * attenuation;

                // Three quantised tones: shadow, mid, light.
                float softness = max(_BandSoftness, 0.001);
                float toMid = smoothstep(0.0, softness, lit);
                float toLight = smoothstep(_BandSplit, _BandSplit + softness, lit);

                half3 shadowMul = lerp(half3(1, 1, 1), _ShadowTint.rgb, _ShadowStrength);
                half3 midMul = lerp(half3(1, 1, 1), _ShadowTint.rgb, _MidStrength);
                half3 lightMul = _LightTint.rgb;

                half3 toneMul = lerp(shadowMul, midMul, toMid);
                toneMul = lerp(toneMul, lightMul, toLight);
                toneMul += _AmbientColor.rgb * _AmbientStrength;

                half3 color = albedo.rgb * toneMul;
                color *= lerp(half3(1, 1, 1), saturate(mainLight.color), _LightColorInfluence);

                // Rim reads strongest on the shadow side, which is what sells the
                // Arcane style backlight without washing out the lit faces.
                float fresnel = pow(saturate(1.0 - saturate(dot(normalWS, viewWS))), _RimPower);
                float backlight = saturate(0.5 - ndl * 0.5);
                color += _RimColor.rgb * fresnel * _RimStrength * lerp(0.45, 1.0, backlight);

                return half4(color, albedo.a);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma target 2.0
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings ShadowVert(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);

                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                    float3 lightDirectionWS = normalize(_LightPosition - positionWS);
                #else
                    float3 lightDirectionWS = _LightDirection;
                #endif

                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));
                #if UNITY_REVERSED_Z
                    positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif

                output.positionCS = positionCS;
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }

            half4 ShadowFrag(Varyings input) : SV_Target
            {
                half alpha = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).a * _BaseColor.a;
                if (alpha < 0.02h)
                {
                    discard;
                }

                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask R
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma target 2.0

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings DepthVert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }

            half4 DepthFrag(Varyings input) : SV_Target
            {
                half alpha = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).a * _BaseColor.a;
                if (alpha < 0.02h)
                {
                    discard;
                }

                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            ZWrite On
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex DepthNormalsVert
            #pragma fragment DepthNormalsFrag
            #pragma target 2.0

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
            };

            Varyings DepthNormalsVert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }

            half4 DepthNormalsFrag(Varyings input) : SV_Target
            {
                half alpha = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).a * _BaseColor.a;
                if (alpha < 0.02h)
                {
                    discard;
                }

                return half4(NormalizeNormalPerPixel(input.normalWS), 0.0);
            }
            ENDHLSL
        }
    }

    Fallback Off
}
