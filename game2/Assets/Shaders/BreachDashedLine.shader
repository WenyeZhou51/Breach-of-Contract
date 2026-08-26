Shader "Breach/DashedLine"
{
    Properties
    {
        _BaseColor ("Color", Color) = (1, 0.85, 0.25, 0.8)
        _DashCount ("Dash Count", Float) = 6
        _DashFill ("Dash Fill", Range(0.1, 0.9)) = 0.55
        _ScrollSpeed ("Scroll Speed", Float) = 1.2
        _EdgeSoftness ("Edge Softness", Range(0.01, 0.5)) = 0.25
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
            Name "DashedLine"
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
                half _DashCount;
                half _DashFill;
                half _ScrollSpeed;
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
                // uv.x runs 0..1 along the line. Scroll the dash pattern toward
                // the target so the direction of the attack reads at a glance.
                half phase = frac(input.uv.x * _DashCount - _Time.y * _ScrollSpeed);
                half dashHalf = _DashFill * 0.5h;
                half distToDashCenter = abs(phase - 0.5h);
                half dash = 1.0h - smoothstep(dashHalf - 0.08h, dashHalf, distToDashCenter);

                half edge = smoothstep(0.0h, _EdgeSoftness, input.uv.y) *
                            smoothstep(0.0h, _EdgeSoftness, 1.0h - input.uv.y);

                half4 color = _BaseColor;
                color.a *= dash * edge;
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
