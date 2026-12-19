Shader "ThungLungVanMoc/2D/Map1C_GroundMiasmaRibbons"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _RibbonColor ("Miasma Ribbon Color", Color) = (0.34, 0.22, 0.48, 1.0)
        _EdgeAccent ("Indigo Accent Color", Color) = (0.20, 0.30, 0.48, 1.0)
        _MaxAlpha ("Ribbon Opacity", Range(0.0, 0.6)) = 0.28
        _NoiseScale ("Ribbon Scale", Range(0.04, 0.30)) = 0.13
        _DriftSpeed ("Drift Velocity (XY)", Vector) = (0.30, -0.04, 0.0, 0.0)
        _MapHalfSize ("Map Half Size (XY)", Vector) = (18.0, 13.0, 0.0, 0.0)
        _PlazaCenter ("Courtyard Clear Center (XY)", Vector) = (0.5, -0.5, 0.0, 0.0)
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

        // Smooth alpha-blended low-lying plum-indigo miasma ribbons around outer forest & cliff foot
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            #pragma vertex Vert
            #pragma fragment Frag

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 posWS : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _RibbonColor;
                half4 _EdgeAccent;
                float _MaxAlpha;
                float _NoiseScale;
                float4 _DriftSpeed;
                float4 _MapHalfSize;
                float4 _PlazaCenter;
            CBUFFER_END

            float Hash21(float2 p)
            {
                p = frac(p * float2(127.1, 311.7));
                p += dot(p, p + 34.53);
                return frac(p.x * p.y);
            }

            float ValueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(
                    lerp(Hash21(i), Hash21(i + float2(1, 0)), f.x),
                    lerp(Hash21(i + float2(0, 1)), Hash21(i + float2(1, 1)), f.x),
                    f.y);
            }

            float Fbm(float2 p)
            {
                float s = 0.0, a = 0.5;
                for (int i = 0; i < 3; i++)
                {
                    s += a * ValueNoise(p);
                    p = p * 2.04 + float2(4.1, 7.3);
                    a *= 0.5;
                }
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
                float2 edgeDist = _MapHalfSize.xy - abs(wp);
                float boundsMask = saturate(min(edgeDist.x, edgeDist.y) / 1.15);

                // Keep central courtyard & Aren combat space clear and readable
                float plazaDist = length((wp - _PlazaCenter.xy) * float2(0.76, 1.0));
                float outerMask = smoothstep(4.2, 8.6, plazaDist);

                // Emphasize curling fog band along the northern cliff base too
                float cliffBand = 1.0 - smoothstep(0.0, 2.2, abs(wp.y - 5.9));
                float bandMask = saturate(max(outerMask, cliffBand * 0.85)) * boundsMask;

                float2 p1 = (wp - _DriftSpeed.xy * _Time.y) * float2(_NoiseScale, _NoiseScale * 1.45);
                float2 p2 = (wp + _DriftSpeed.xy * (_Time.y * 0.55)) * float2(_NoiseScale * 1.25, _NoiseScale * 1.15);
                float n1 = Fbm(p1);
                float n2 = Fbm(p2 + float2(8.2, 3.1));
                float wispy = smoothstep(0.38, 0.78, n1 * 0.65 + n2 * 0.35);

                // Cool indigo tint near side pools, plum-violet everywhere else
                float poolBias = saturate((abs(wp.x) - 9.0) / 6.0) * (1.0 - smoothstep(0.0, 4.2, abs(wp.y + 1.8)));
                half3 col = lerp(_RibbonColor.rgb, _EdgeAccent.rgb, (half)poolBias);
                half alpha = (half)(wispy * bandMask * _MaxAlpha);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
