Shader "Breach/IntentionArrow"
{
    Properties
    {
        _BaseColor ("Color", Color) = (0.93, 0.2, 0.16, 0.5)
        _EdgeSoftness ("Edge Softness", Range(0.01, 0.5)) = 0.22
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
            Name "IntentionArrow"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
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
                half _EdgeSoftness;
            CBUFFER_END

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

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // uv.y runs 0..1 across the ribbon width; fade both edges so the
                // arrow reads soft against the tiles underneath.
                half edge = smoothstep(0.0h, _EdgeSoftness, input.uv.y) *
                            smoothstep(0.0h, _EdgeSoftness, 1.0h - input.uv.y);
                half4 color = _BaseColor;
                color.a *= edge;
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
