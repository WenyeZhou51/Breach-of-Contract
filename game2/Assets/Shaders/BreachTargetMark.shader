Shader "Breach/TargetMark"
{
    Properties
    {
        _BaseColor ("Color", Color) = (0.95, 0.15, 0.1, 0.6)
        _RingRadius ("Ring Radius", Range(0.1, 0.9)) = 0.56
        _RingWidth ("Ring Width", Range(0.02, 0.4)) = 0.13
        _TickThickness ("Tick Thickness", Range(0.01, 0.2)) = 0.09
        _TickOuter ("Tick Outer", Range(0.3, 1.2)) = 0.98
        _DotRadius ("Dot Radius", Range(0.0, 0.4)) = 0.12
        _PulseSpeed ("Pulse Speed", Float) = 3.2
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
            Name "TargetMark"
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
                half _RingRadius;
                half _RingWidth;
                half _TickThickness;
                half _TickOuter;
                half _DotRadius;
                half _PulseSpeed;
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
                // Procedural crosshair: thick ring + four ticks + centre dot.
                // p is centred, radius 1 at the quad edge.
                half2 p = (input.uv - 0.5h) * 2.0h;
                half r = length(p);
                const half feather = 0.045h;

                half ring = 1.0h - smoothstep(
                    _RingWidth * 0.5h - feather,
                    _RingWidth * 0.5h,
                    abs(r - _RingRadius));

                half tickInner = _RingRadius + _RingWidth * 0.5h + 0.03h;
                half2 a = abs(p);
                half alongX = step(a.y, _TickThickness) *
                    smoothstep(tickInner - feather, tickInner, a.x) *
                    (1.0h - smoothstep(_TickOuter - feather, _TickOuter, a.x));
                half alongY = step(a.x, _TickThickness) *
                    smoothstep(tickInner - feather, tickInner, a.y) *
                    (1.0h - smoothstep(_TickOuter - feather, _TickOuter, a.y));
                half ticks = max(alongX, alongY);

                half centreDot = 1.0h - smoothstep(_DotRadius - feather, _DotRadius, r);

                half shape = max(ring, max(ticks, centreDot));
                half pulse = 0.85h + 0.15h * sin(_Time.y * _PulseSpeed);

                half4 color = _BaseColor;
                color.a *= shape * pulse;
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
