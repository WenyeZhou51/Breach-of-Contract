Shader "Breach/HudHalftone"
{
    // Screen-space Ben-Day plate for HUD banners. UI overlay only.
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1, 1, 1, 1)
        [MainColor] _BaseColor ("Fill", Color) = (0.18, 0.42, 0.92, 1)
        _InkColor ("Ink", Color) = (0.04, 0.05, 0.08, 1)
        _PaperColor ("Paper", Color) = (0.94, 0.95, 0.97, 1)
        _DotScale ("Dot Scale", Range(2, 20)) = 7.5
        _DotAngle ("Dot Angle", Range(0, 3.1416)) = 0.42
        _CornerRadius ("Corner Radius Px", Range(2, 40)) = 18
        _OutlineWidth ("Outline Px", Range(1, 12)) = 5

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            Name "HudHalftone"
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 2.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            fixed4 _BaseColor;
            fixed4 _InkColor;
            fixed4 _PaperColor;
            float _DotScale;
            float _DotAngle;
            float _CornerRadius;
            float _OutlineWidth;
            float4 _ClipRect;

            struct Attributes
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.worldPosition = input.vertex;
                output.vertex = UnityObjectToClipPos(input.vertex);
                output.uv = TRANSFORM_TEX(input.uv, _MainTex);
                output.color = input.color * _Color;
                return output;
            }

            float RoundedBox(float2 position, float2 halfSize, float radius)
            {
                float2 q = abs(position) - halfSize + radius;
                return length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - radius;
            }

            fixed4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                float2 sizePx = float2(
                    1.0 / max(abs(ddx(uv.x)), 1e-6),
                    1.0 / max(abs(ddy(uv.y)), 1e-6));
                float2 centered = (uv - 0.5) * sizePx;
                float radius = max(_CornerRadius, 1.0);
                float2 halfSize = max(sizePx * 0.5 - 0.5, radius + 1.0);
                float sdf = RoundedBox(centered, halfSize, radius);

                float fw = max(fwidth(sdf), 0.75);
                float fill = saturate(0.5 - sdf / fw);
                float outline = saturate((sdf + _OutlineWidth) / fw) - fill;

                float2 screen = input.vertex.xy;
                float ca = cos(_DotAngle);
                float sa = sin(_DotAngle);
                float2 rotated = float2(screen.x * ca - screen.y * sa, screen.x * sa + screen.y * ca);
                float2 cell = frac(rotated / max(_DotScale, 1.5)) - 0.5;
                float luma = lerp(0.22, 0.78, saturate(uv.y));
                float dotRadius = lerp(0.48, 0.14, luma);
                float dots = smoothstep(dotRadius, dotRadius - 0.05, length(cell));

                half3 paper = lerp(_PaperColor.rgb, _BaseColor.rgb, 0.48);
                half3 ink = lerp(_InkColor.rgb, _BaseColor.rgb * 0.22, 0.55);
                half3 tone = lerp(ink, paper, dots);
                tone = lerp(tone, _BaseColor.rgb, 0.18 * uv.y);

                half4 color = half4(tone, 1.0) * input.color;
                color.rgb = lerp(_InkColor.rgb, color.rgb, fill);
                color.a *= saturate(fill + outline);

                #ifdef UNITY_UI_CLIP_RECT
                color.a *= UnityGet2DClipping(input.worldPosition.xy, _ClipRect);
                #endif

                #ifdef UNITY_UI_ALPHACLIP
                clip(color.a - 0.001);
                #endif

                return color;
            }
            ENDCG
        }
    }

    Fallback Off
}
