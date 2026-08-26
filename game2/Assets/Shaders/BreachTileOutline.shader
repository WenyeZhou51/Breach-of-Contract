Shader "Breach/TileOutline"
{
    Properties
    {
        _BaseColor ("Color", Color) = (1, 0.85, 0.25, 0.9)
        _OutlineWidth ("Outline Width", Range(0.01, 0.3)) = 0.08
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
            Name "TileOutline"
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
                half _OutlineWidth;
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
                // Square border frame: solid near the quad edge, clipped inside.
                half2 p = abs(input.uv - 0.5h);
                half m = max(p.x, p.y);
                const half feather = 0.008h;
                half inner = 0.5h - _OutlineWidth;
                half frame = smoothstep(inner - feather, inner, m) *
                             (1.0h - smoothstep(0.5h - feather, 0.5h, m));

                half4 color = _BaseColor;
                color.a *= frame;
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
