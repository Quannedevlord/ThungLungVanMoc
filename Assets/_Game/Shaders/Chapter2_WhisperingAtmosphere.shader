Shader "ThungLungVanMoc/2D/Chapter2_WhisperingAtmosphere"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _CanopyShadowTint ("Dappled Canopy Shadow Tint", Color) = (0.44, 0.58, 0.64, 1.0)
        _MistTint ("Drifting Void Mist Tint", Color) = (0.58, 0.46, 0.76, 1.0)
        _CanopyOpacity ("Canopy Shadow Strength", Range(0.0, 0.65)) = 0.28
        _MistOpacity ("Mist Veil Strength", Range(0.0, 0.65)) = 0.20
        _NoiseScale ("Canopy Noise Scale", Range(0.02, 0.25)) = 0.078
        _DriftSpeed ("Canopy & Mist Drift (XY)", Vector) = (0.20, 0.06, 0.0, 0.0)
        _EdgeShade ("Outer Forest Rim Depth Shade", Range(0.0, 0.60)) = 0.26
        _MapHalfSize ("Map Half Size (XY)", Vector) = (35.0, 27.0, 0.0, 0.0)
        _ClearAnchorA ("Clear Anchor A (Campfire XY)", Vector) = (-6.0, -18.0, 0.0, 0.0)
        _ClearAnchorB ("Clear Anchor B (Crossroads XY)", Vector) = (0.0, -2.0, 0.0, 0.0)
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

        // Smooth URP 2D Multiply atmospheric depth & dappled canopy shadows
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
                half4 _CanopyShadowTint;
                half4 _MistTint;
                float _CanopyOpacity;
                float _MistOpacity;
                float _NoiseScale;
                float4 _DriftSpeed;
                float _EdgeShade;
                float4 _MapHalfSize;
                float4 _ClearAnchorA;
                float4 _ClearAnchorB;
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
                float v = 0.0;
                float a = 0.55;
                for (int i = 0; i < 3; i++)
                {
                    v += a * ValueNoise(p);
                    p = p * 2.03 + float2(17.1, 31.7);
                    a *= 0.48;
                }
                return v;
            }

            Varyings Vert(Attributes input)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(input.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(ws);
                o.posWS = ws.xy;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 driftA = _DriftSpeed.xy * _Time.y;
                float2 driftB = float2(-_DriftSpeed.x * 0.65, _DriftSpeed.y * 1.15) * _Time.y;

                // Layer 1: Dappled forest canopy shadows drifting over ground
                float canopy = Fbm(i.posWS * _NoiseScale + driftA);
                float canopyMask = smoothstep(0.38, 0.68, canopy);

                // Layer 2: Slower drifting twilight Void Mist ribbons
                float mist = Fbm(i.posWS * (_NoiseScale * 0.62) + driftB + float2(4.2, 8.7));
                float mistMask = smoothstep(0.42, 0.76, mist);

                // Keep warm readability pockets at Campfire & Central Crossroads
                float clearA = smoothstep(3.0, 8.5, length(i.posWS - _ClearAnchorA.xy));
                float clearB = smoothstep(3.5, 9.5, length(i.posWS - _ClearAnchorB.xy));
                float pocketFactor = lerp(0.38, 1.0, min(clearA, clearB));

                // Deepen outer forest rim for natural 2.5D woodland enclosure
                float2 normEdge = abs(i.posWS) / max(_MapHalfSize.xy, float2(1.0, 1.0));
                float edgeFactor = smoothstep(0.70, 1.02, max(normEdge.x, normEdge.y));

                half3 mulCol = half3(1.0, 1.0, 1.0);
                mulCol = lerp(mulCol, _CanopyShadowTint.rgb, canopyMask * _CanopyOpacity * pocketFactor);
                mulCol = lerp(mulCol, _MistTint.rgb, mistMask * _MistOpacity * pocketFactor);
                mulCol = lerp(mulCol, _CanopyShadowTint.rgb * 0.72h, edgeFactor * _EdgeShade);

                return half4(mulCol, 1.0h);
            }
            ENDHLSL
        }
    }
}
