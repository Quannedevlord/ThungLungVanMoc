Shader "ThungLungVanMoc/2D/Map1D_ChasmFogOverlay"
{
    Properties
    {
        _FogColor ("Abyssal Fog Color", Color) = (0.28, 0.16, 0.42, 1.0)
        _HorizonAccent ("Cool Indigo Horizon", Color) = (0.16, 0.30, 0.48, 1.0)
        _MaxAlpha ("Fog Opacity", Range(0.0, 0.85)) = 0.54
        _NoiseScale ("Fog Scale", Range(0.04, 0.32)) = 0.115
        _DriftSpeed ("Fog Drift Speed (XY)", Vector) = (0.22, 0.16, 0.0, 0.0)
        _ArenaHalfSize ("Inner Clear Half Size (XY)", Vector) = (10.3, 6.95, 0.0, 0.0)
        _ArenaCenter ("Arena Center (XY)", Vector) = (0.5, 0.5, 0.0, 0.0)
        _SouthBoost ("South Cliff Mist Boost", Range(0.0, 1.2)) = 0.96
        _SideBoost ("Side Ledge Mist Boost", Range(0.0, 1.0)) = 0.65
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "CanUseSpriteAtlas" = "True"
        }

        // Smooth alpha-blended abyssal chasm mist billowing gently up around all 4 floating cliff rims
        // Fades cleanly out BEFORE the playable combat floor so silhouettes & telegraphs stay crystal clear!
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            #pragma vertex Vert
            #pragma fragment Frag

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 posWS : TEXCOORD0; };

            CBUFFER_START(UnityPerMaterial)
                half4 _FogColor;
                half4 _HorizonAccent;
                float _MaxAlpha;
                float _NoiseScale;
                float4 _DriftSpeed;
                float4 _ArenaHalfSize;
                float4 _ArenaCenter;
                float _SouthBoost;
                float _SideBoost;
            CBUFFER_END

            float Hash21(float2 p) { p = frac(p * float2(127.1, 311.7)); p += dot(p, p + 34.53); return frac(p.x * p.y); }
            float ValueNoise(float2 p)
            {
                float2 i = floor(p); float2 f = frac(p); f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash21(i), Hash21(i + float2(1, 0)), f.x), lerp(Hash21(i + float2(0, 1)), Hash21(i + float2(1, 1)), f.x), f.y);
            }
            float Fbm(float2 p)
            {
                float s = 0.0, a = 0.5;
                for (int i = 0; i < 3; i++) { s += a * ValueNoise(p); p = p * 2.04 + float2(4.7, 6.9); a *= 0.5; }
                return s;
            }

            Varyings Vert(Attributes input)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(input.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(ws);
                o.posWS = ws.xy;
                return o;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 wp = input.posWS;
                float2 d = abs(wp - _ArenaCenter.xy) - _ArenaHalfSize.xy;
                float outside = max(d.x, d.y);

                // Strictly zero inside combat floor; softly rolls across jagged outer soil ledges & South cliff face
                float edgeMask = smoothstep(-0.15, 2.85, outside);
                float sideMask = smoothstep(-0.10, 2.25, d.x) * _SideBoost;
                float southLip = (1.0 - smoothstep(-9.85, -6.75, wp.y)) * _SouthBoost;
                float mask = saturate(max(max(edgeMask, sideMask), southLip));

                // Gentle billowing tendrils drifting slowly upward & diagonally (continuous linear time, ZERO flicker!)
                float2 p1 = (wp - _DriftSpeed.xy * _Time.y) * _NoiseScale;
                float2 p2 = (wp + float2(-_DriftSpeed.x * 0.55, -_DriftSpeed.y * 0.85) * _Time.y) * (_NoiseScale * 1.55);
                float fog = Fbm(p1) * 0.62 + Fbm(p2 + float2(9.1, 3.4)) * 0.38;
                float wisps = smoothstep(0.26, 0.76, fog);

                // Deeper indigo-plum near bottom drop-off transitioning into muted violet-indigo haze on sides
                float grad = saturate((wp.y + 9.5) / 16.0);
                half3 col = lerp(_FogColor.rgb, _HorizonAccent.rgb, (half)(grad * 0.60));
                return half4(col, (half)(wisps * mask * _MaxAlpha));
            }
            ENDHLSL
        }
    }
}
