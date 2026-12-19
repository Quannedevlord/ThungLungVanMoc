Shader "ThungLungVanMoc/2D/CloudShadows"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _ShadowColor("Cloud Shadow Tint", Color) = (0.48, 0.60, 0.78, 1.0)
        _ShadowOpacity("Cloud Shadow Strength", Range(0.0, 1.0)) = 0.56
        _CloudScale("Cloud Noise Scale", Range(0.02, 0.4)) = 0.095
        _CloudSpeed("Cloud Drift Velocity (XY)", Vector) = (0.75, -0.22, 0.0, 0.0)
        _CloudCoverage("Cloud Threshold", Range(0.1, 0.9)) = 0.43
        _CloudSoftness("Cloud Edge Softness", Range(0.05, 0.45)) = 0.16
        _EdgeShade("Outer Border Depth Shade", Range(0.0, 0.45)) = 0.14
        _MapHalfSize("Map Half Size (XY)", Vector) = (19.0, 15.0, 0.0, 0.0)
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

        // Exact same URP 2D multiply blend as PixelProjectedShadow (leaves alpha intact!)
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
                half4 _ShadowColor;
                float _ShadowOpacity;
                float _CloudScale;
                float4 _CloudSpeed;
                float _CloudCoverage;
                float _CloudSoftness;
                float _EdgeShade;
                float4 _MapHalfSize;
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
                    p = mul(rot, p) * 2.03 + float2(7.1, 3.3);
                    amp *= 0.5;
                }
                return sum;
            }

            float CloudMask(float2 wp)
            {
                float2 p = (wp - _CloudSpeed.xy * _Time.y) * _CloudScale;
                float2 warp = float2(
                    Fbm(p * 0.78 + float2(1.7, 9.2)),
                    Fbm(p * 0.78 + float2(8.3, 2.8))
                );
                float n = Fbm(p + (warp - 0.5) * 1.15);
                return smoothstep(_CloudCoverage, _CloudCoverage + _CloudSoftness, n);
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
                float cloud = CloudMask(input.posWS);

                // Subtle soft outer vignette focusing eye comfortably onto sunlit village heart
                float2 normEdge = abs(input.posWS) / max(_MapHalfSize.xy, float2(1.0, 1.0));
                float border = smoothstep(0.60, 1.08, max(normEdge.x, normEdge.y));

                half3 cloudTint = lerp(half3(1.0, 1.0, 1.0), _ShadowColor.rgb, saturate(cloud * _ShadowOpacity));
                half3 edgeTint = lerp(half3(1.0, 1.0, 1.0), lerp(half3(1.0, 1.0, 1.0), _ShadowColor.rgb, 0.8), border * _EdgeShade);
                return half4(cloudTint * edgeTint, 1.0);
            }
            ENDHLSL
        }
    }
}
