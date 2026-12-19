Shader "ThungLungVanMoc/2D/Map1C_FissurePulse"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _TintColor ("Emissive Tint Color", Color) = (0.85, 0.36, 1.0, 1.0)
        _BaseIntensity ("Base HDR Intensity", Range(0.0, 2.5)) = 0.90
        _PulseAmp ("Pulse Amplitude", Range(0.0, 1.2)) = 0.34
        _PulsePeriod ("Breath Period Seconds", Range(2.5, 8.0)) = 4.2
        _PhaseOffset ("Phase Offset", Range(0.0, 6.28)) = 0.0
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

        // Pure additive HDR glow — catches selective Bloom on veins, gate seals, and pool ripples
        Blend One One, Zero One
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
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                float2 posWS : TEXCOORD1;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _TintColor;
                float _BaseIntensity;
                float _PulseAmp;
                float _PulsePeriod;
                float _PhaseOffset;
            CBUFFER_END

            Varyings Vert(Attributes input)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(input.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(ws);
                o.uv = input.uv;
                o.color = input.color;
                o.posWS = ws.xy;
                return o;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                float worldPhase = (input.posWS.x * 0.23 + input.posWS.y * 0.31) + _PhaseOffset;
                float breath = 0.5 + 0.5 * sin(_Time.y * (6.2831853 / max(_PulsePeriod, 1.0)) + worldPhase);
                float amp = _BaseIntensity + breath * _PulseAmp;
                half3 rgb = tex.rgb * tex.a * _TintColor.rgb * input.color.rgb * (half)amp;
                return half4(rgb, 1.0);
            }
            ENDHLSL
        }
    }
}
