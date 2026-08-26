Shader "Breach/TracerTrail"
{
    Properties
    {
        _BaseColor ("Color", Color) = (1, 0.85, 0.35, 1)
        _Intensity ("Intensity", Float) = 1.8
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "UniversalMaterialType" = "Unlit"
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "TracerTrail"
            Tags { "LightMode" = "UniversalForward" }

            // Additive so overlapping rounds glow instead of darkening.
            Blend SrcAlpha One
            ZWrite Off
            Cull Off
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 2.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _Intensity;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // TrailRenderer feeds a start->end vertex colour gradient; use it
                // for the tail fade. Soften across the width for a round core.
                half across = 1.0h - abs(input.uv.y * 2.0h - 1.0h);
                half4 color = _BaseColor * input.color;
                color.rgb *= _Intensity;
                color.a *= across * across;
                if (color.a < 0.01h)
                {
                    discard;
                }

                return color;
            }
            ENDHLSL
        }
    }

    Fallback Off
}
