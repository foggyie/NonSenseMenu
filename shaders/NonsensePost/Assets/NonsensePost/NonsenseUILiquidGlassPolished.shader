// Polished liquid glass for Synapse's menu. Like LiquidGlass, but with the
// bevel, specular rim, corner bounce, iridescence and overhead gloss of a
// polished glass slab. Analytic rounded shape, blurred scene behind
// (_NonsenseGlassTex), vertex-colour fill and stencil support for UI canvases.
Shader "Nonsense/UI/LiquidGlassPolished"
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
            Name "LiquidGlassPolished"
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
                float2 q = abs(p) - size * 0.5 + radius;
                float d = length(max(q, 0)) + min(max(q.x, q.y), 0) - radius;
                float aa = max(fwidth(d), 0.65);
                float cover = 1.0 - smoothstep(-aa, aa, d);

                float scale = max(0.5, _Style.y);
                float2 corner = max(q, 0) * sign(p);
                float2 n = dot(corner, corner) > 0.001 ? normalize(corner) : (q.x > q.y ? float2(sign(p.x), 0) : float2(0, sign(p.y)));
                float depth = max(0, -d);
                float spec = pow(saturate(dot(n, float2(-0.42, 0.9075))), 2.4);
                float bounce = pow(saturate(dot(n, float2(0.78, -0.6258))), 3.5);
                float rim = 1.0 - smoothstep(0.4 * scale, 2.2 * scale, depth);
                float bevel = 1.0 - smoothstep(1.3 * scale, clamp(min(size.x, size.y) * 0.21, 5.0 * scale, 19.0 * scale), depth);
                float2 uv = saturate(p / size + 0.5);
                float soft = pow(saturate(0.55 * uv.y + 0.45 * (1.0 - uv.x)), 3.0);
                float chroma = saturate(0.5 + 0.5 * n.x);
                half3 iridescence = lerp(half3(0.39, 0.74, 1.0), half3(1.0, 0.74, 0.53), chroma);

                float lightTheme = saturate(_Style.w);
                float panel = step(1.5, _Style.x);

                half3 behind = Backdrop(i.positionCS, _GlassTint.rgb);
                float lum = dot(behind, half3(0.299, 0.587, 0.114));
                behind = lerp(behind, _GlassTint.rgb * (0.35 + lum), 0.22);
                half3 baseColor = lerp(behind, fill.rgb, saturate(_TintAmount));
                baseColor = lerp(baseColor, baseColor * 0.78 + half3(0.065, 0.085, 0.12), 0.35);

                float sheen = 1.0;
                if (_Sheen > 0.5)
                {
                    float sweep = frac(_Time.y * 0.14);
                    float band = exp(-pow((uv.x + uv.y * 0.35 - sweep * 1.6 + 0.3) * 3.2, 2.0));
                    sheen = 0.86 + band * 0.4;
                }

                // A soft overhead reflection runs across the face, independent of the outline.
                float gloss = pow(saturate(uv.y), 5.0) * lerp(0.38, 1.0, smoothstep(0.15, 0.9, 1.0 - uv.x));
                baseColor += half3(0.24, 0.31, 0.41) * soft * lerp(0.09, 0.23, lightTheme) * _Glow;
                baseColor += half3(0.55, 0.67, 0.85) * gloss * lerp(0.30, 0.13, lightTheme) * (1.0 - panel * 0.62) * _Glow * sheen;

                half3 edgeLight = half3(0.88, 0.96, 1.0) * rim * (0.12 + 0.40 * spec + 0.12 * bounce)
                    + iridescence * bevel * (0.11 + 0.23 * spec + 0.15 * bounce);
                edgeLight *= lerp(0.31, 1.0, lightTheme) * _Glow * sheen;

                half3 color = baseColor + edgeLight;
                color += (Hash(i.positionCS.xy) - 0.5) * _Grain;

                return half4(saturate(color), saturate(cover * fill.a));
            }
            ENDHLSL
        }
    }
}
