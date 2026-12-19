Shader "ThungLungVanMoc/2D/Map1C_CorruptedMiasma"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _VeilColor("Obsidian Plum Veil Tint", Color) = (0.28, 0.20, 0.36, 1.0)
        _MiasmaTint("Violet Miasma Accent", Color) = (0.48, 0.28, 0.62, 1.0)
        _VeilOpacity("Veil Opacity", Range(0.0, 1.0)) = 0.68
        _NoiseScale("Miasma Scale", Range(0.02, 0.25)) = 0.088
        _DriftSpeed("Miasma Drift Speed (XY)", Vector) = (0.22, 0.05, 0.0, 0.0)
        _Threshold("Miasma Threshold", Range(0.1, 0.9)) = 0.41
        _Softness("Miasma Softness", Range(0.05, 0.45)) = 0.20
        _EdgeShade("Outer Abyss Edge Shade", Range(0.0, 0.70)) = 0.36
        _MapHalfSize("Map Half Size (XY)", Vector) = (18.0, 13.0, 0.0, 0.0)
        _EdgeClipFeather("Map Bounds Fade Width", Range(0.2, 2.5)) = 0.95
        _PlazaCenter("Courtyard Clear Center (XY)", Vector) = (0.5, -0.5, 0.0, 0.0)
        _BlossomCenter("Spirit Blossom Center (XY)", Vector) = (14.5, 3.2, 0.0, 0.0)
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

        // Smooth URP 2D multiply veil — zero strobing, zero popping, preserves destination alpha
        Blend DstColor Zero, Zero One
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
                half4 _VeilColor;
                half4 _MiasmaTint;
                float _VeilOpacity;
                float _NoiseScale;
                float4 _DriftSpeed;
                float _Threshold;
                float _Softness;
                float _EdgeShade;
                float4 _MapHalfSize;
                float _EdgeClipFeather;
                float4 _PlazaCenter;
                float4 _BlossomCenter;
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
                float a = Hash21(i);
                float b = Hash21(i + float2(1.0, 0.0));
                float c = Hash21(i + float2(0.0, 1.0));
                float d = Hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float Fbm(float2 p)
            {
                float sum = 0.0;
                float amp = 0.5;
                float2x2 rot = float2x2(0.80, -0.60, 0.60, 0.80);
                for (int i = 0; i < 4; i++)
                {
                    sum += amp * ValueNoise(p);
                    p = mul(rot, p) * 2.02 + float2(5.7, 2.9);
                    amp *= 0.5;
                }
                return sum;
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

                // Softly clip inside exact Map 1C bounds so veil never spills into empty editor void
                float2 edgeDist = _MapHalfSize.xy - abs(wp);
                float boundsMask = saturate(min(edgeDist.x, edgeDist.y) / max(_EdgeClipFeather, 0.05));
                boundsMask = boundsMask * boundsMask * (3.0 - 2.0 * boundsMask);

                // Two slow counter-drifting warped noise layers evoke swirling corrupted miasma
                float2 p1 = (wp - _DriftSpeed.xy * _Time.y) * _NoiseScale;
                float2 warp = float2(
                    Fbm(p1 * 0.72 + float2(2.3, 8.1)),
                    Fbm(p1 * 0.72 + float2(9.4, 1.6))
                );
                float n1 = Fbm(p1 + (warp - 0.5) * 1.25);
                float n2 = Fbm((wp + _DriftSpeed.xy * (_Time.y * 0.45)) * (_NoiseScale * 1.35) + float2(11.2, 4.7));
                float miasma = smoothstep(_Threshold, _Threshold + _Softness, n1 * 0.74 + n2 * 0.26);
                float violetEdge = smoothstep(_Threshold - 0.06, _Threshold + 0.05, n1) * (1.0 - smoothstep(_Threshold + 0.05, _Threshold + 0.20, n1));

                // Keep central warm-taupe plaza, teleport dais & pink spirit blossoms crisp and readable
                float plazaDist = length((wp - _PlazaCenter.xy) * float2(0.76, 1.0));
                float plazaPocket = lerp(0.18, 1.0, smoothstep(3.8, 7.6, plazaDist));

                float blossomDist = length(wp - _BlossomCenter.xy);
                float blossomPocket = lerp(0.32, 1.0, smoothstep(1.6, 4.0, blossomDist));

                float southRoadX = 1.0 - smoothstep(1.4, 3.8, abs(wp.x - 0.5));
                float southRoadY = smoothstep(-4.0, -5.2, wp.y) * (1.0 - smoothstep(-11.5, -13.0, wp.y));
                float roadPocket = 1.0 - 0.25 * southRoadX * southRoadY;

                float miasmaWeight = saturate(miasma * _VeilOpacity * plazaPocket * blossomPocket * roadPocket) * boundsMask;

                // Soft organic noise-warped corner vignette (ZERO hard straight dark border strips!)
                float2 uvEll = wp / max(_MapHalfSize.xy * float2(1.06, 1.06), float2(1.0, 1.0));
                float cornerWarp = (n1 - 0.5) * 0.28 + (n2 - 0.5) * 0.16;
                float border = smoothstep(0.84, 1.38, length(uvEll) + cornerWarp);
                float edgeWeight = saturate(border * _EdgeShade) * boundsMask;

                half3 veilTarget = lerp(_VeilColor.rgb, _MiasmaTint.rgb, (half)(violetEdge * 0.45));
                half3 miasmaTint = lerp(half3(1.0, 1.0, 1.0), veilTarget, (half)miasmaWeight);
                half3 edgeTint = lerp(half3(1.0, 1.0, 1.0), lerp(half3(1.0, 1.0, 1.0), _VeilColor.rgb, 0.90), (half)edgeWeight);
                return half4(miasmaTint * edgeTint, 1.0);
            }
            ENDHLSL
        }
    }
}
