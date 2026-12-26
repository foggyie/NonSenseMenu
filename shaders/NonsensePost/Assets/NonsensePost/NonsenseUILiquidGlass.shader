// Liquid glass for Synapse's menu rows and panel. The rounded shape is
// analytic (no bitmap), the body shows the blurred scene behind the panel
// (_NonsenseGlassTex) tinted with the row / panel colour, and a soft inner
// rim and top sheen carry the glass edge. Works like UI/Default otherwise
// (sprite alpha, vertex colour, stencil masks), including VR single-pass.
// _Overlay = 1 for screen-overlay canvases (PC menus), drawn after the camera.
Shader "Nonsense/UI/LiquidGlass"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _GlassTint ("Glass tint", Color) = (0.15,0.18,0.25,1)
        _TintAmount ("Tint amount", Float) = 0.45
        _Brightness ("Brightness", Float) = 1
        _Grain ("Grain", Float) = 0.015
        _Glow ("Glow", Float) = 1
        _Sheen ("Sheen", Float) = 0
        _Overlay ("Screen overlay", Float) = 0
        _Size ("Width height radius padding", Vector) = (320,80,24,0)
        _Style ("Style scale clip light", Vector) = (1,1,1,0)
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent" "PreviewType" = "Plane" "CanUseSpriteAtlas" = "True" "RenderPipeline" = "UniversalPipeline" }
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            Name "LiquidGlass"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma multi_compile_local _ NONSENSE_XR
            #pragma vertex Vert
            #pragma fragment Frag
            #if defined(NONSENSE_XR)
                #define STEREO_INSTANCING_ON
            #endif
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D_X(_NonsenseGlassTex);
            SAMPLER(sampler_NonsenseGlassTex);
            float _NonsenseGlassReady;
            float4 _NonsenseGlassScreen;

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _GlassTint;
                float4 _Size;
                float4 _Style;
                float _TintAmount;
                float _Brightness;
                float _Grain;
                float _Glow;
                float _Sheen;
                float _Overlay;
                float4 _MainTex_ST;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.color = v.color * _Color;
                o.uv = v.uv;
                return o;
            }

            float Hash(float2 p)
            {
                return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453);
            }

            float RoundedDistance(float2 position, float2 halfSize, float radius)
            {
                float2 q = abs(position) - halfSize + radius;
                return length(max(q, 0)) + min(max(q.x, q.y), 0) - radius;
            }

            half3 Backdrop(float4 positionCS, half3 fallback)
            {
                if (_NonsenseGlassReady <= 0.5) return fallback * _Brightness;
                float2 uv;
                if (_Overlay > 0.5)
                {
                    uv = positionCS.xy * _NonsenseGlassScreen.zw;
                    uv.y = 1.0 - uv.y;
                }
                else
                {
                    uv = GetNormalizedScreenSpaceUV(positionCS);
                }
                uv = saturate(uv);
                return SAMPLE_TEXTURE2D_X(_NonsenseGlassTex, sampler_NonsenseGlassTex, UnityStereoTransformScreenSpaceTex(uv)).rgb * _Brightness;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half4 sprite = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                half4 fill = i.color * sprite;

                float2 size = max(_Size.xy, 1);
                float2 p = (i.uv - 0.5) * size;
                float radius = clamp(_Size.z, 0, min(size.x, size.y) * 0.5);
                float d = RoundedDistance(p, size * 0.5, radius);
                float aa = max(fwidth(d), 0.65);
                float coverage = 1.0 - smoothstep(-aa, aa, d);
                float scale = max(0.5, _Style.y);

                // The scene behind: blurred copy, colour-graded toward the chosen glass tint.
                half3 behind = Backdrop(i.positionCS, _GlassTint.rgb);
                float lum = dot(behind, half3(0.299, 0.587, 0.114));
                behind = lerp(behind, _GlassTint.rgb * (0.35 + lum), 0.22);
                half3 color = lerp(behind, fill.rgb, saturate(_TintAmount));

                float top = saturate(0.5 + p.y / max(size.y, 1));
                float inner = (1.0 - smoothstep(0.0, 1.5 * scale, -d)) * coverage;
                float edge = (1.0 - smoothstep(0.0, 1.1 * scale, abs(d + 0.6 * scale))) * coverage;

                float sheen = 1.0;
                if (_Sheen > 0.5)
                {
                    float sweep = frac(_Time.y * 0.16);
                    float band = exp(-pow((i.uv.x + (1.0 - i.uv.y) * 0.35 - sweep * 1.6 + 0.3) * 3.5, 2.0));
                    sheen = 0.82 + band * 0.45;
                }

                color += half3(0.76, 0.84, 1.0) * pow(top, 5.0) * 0.055 * _Glow * sheen;
                color = lerp(color, half3(0.88, 0.94, 1.0), saturate(inner * (0.10 + 0.28 * top) * _Glow * sheen));
                color += half3(0.88, 0.94, 1.0) * edge * (0.10 + 0.16 * top) * _Glow * sheen;
                color += (Hash(i.positionCS.xy) - 0.5) * _Grain;

                return half4(saturate(color), saturate(coverage * fill.a));
            }
            ENDHLSL
        }
    }
}
