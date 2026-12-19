Shader "ThungLungVanMoc/2D/Map1D_RimCloudShadow"
{
    Properties
    {
        _VeilColor ("Void Cloud Tint", Color) = (0.30, 0.22, 0.42, 1.0)
        _VeilOpacity ("Veil Opacity", Range(0.0, 0.8)) = 0.42
        _NoiseScale ("Cloud Scale", Range(0.03, 0.24)) = 0.092
        _DriftSpeed ("Drift Velocity (XY)", Vector) = (0.20, 0.06, 0.0, 0.0)
        _ArenaCenter ("Arena Clear Center (XY)", Vector) = (0.5, 0.5, 0.0, 0.0)
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend DstColor Zero, Zero One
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
                half4 _VeilColor;
                float _VeilOpacity;
                float _NoiseScale;
                float4 _DriftSpeed;
                float4 _ArenaCenter;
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
                for (int i = 0; i < 3; i++) { s += a * ValueNoise(p); p = p * 2.04 + float2(5.1, 2.7); a *= 0.5; }
                return s;
            }

            Varyings Vert(Attributes input)
            {
                Varyings o; float3 ws = TransformObjectToWorld(input.positionOS.xyz); o.positionCS = TransformWorldToHClip(ws); o.posWS = ws.xy; return o;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 wp = input.posWS;
                // Keep combat center bright & readable; cast subtle moving shadows strictly across outer rim
                float dist = length((wp - _ArenaCenter.xy) * float2(0.72, 1.0));
                float rimMask = smoothstep(3.8, 8.8, dist);
                float n = Fbm((wp - _DriftSpeed.xy * _Time.y) * _NoiseScale);
                float cloud = smoothstep(0.42, 0.72, n);
                float w = saturate(cloud * rimMask * _VeilOpacity);
                return half4(lerp(half3(1, 1, 1), _VeilColor.rgb, (half)w), 1.0);
            }
            ENDHLSL
        }
    }
}
