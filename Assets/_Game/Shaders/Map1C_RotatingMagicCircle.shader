Shader "ThungLungVanMoc/2D/Map1C_RotatingMagicCircle"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _TintColor ("Arcane Glow Color", Color) = (0.84, 0.42, 1.0, 1.0)
        _GlowIntensity ("HDR Glow Intensity", Range(0.2, 3.0)) = 1.28
        _RotSpeed ("Rotation Speed", Range(-2.0, 2.0)) = 0.24
        _PulsePeriod ("Breath Period Seconds", Range(2.0, 8.0)) = 4.0
        _PulseAmp ("Breath Amplitude", Range(0.0, 0.5)) = 0.14
        _OccupiedBoost ("Occupied Boost", Range(0.0, 1.5)) = 0.0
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

        // Pure additive HDR glow — bright runes catch URP Bloom softly without lighting flagstones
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
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _TintColor;
                float _GlowIntensity;
                float _RotSpeed;
                float _PulsePeriod;
                float _PulseAmp;
                float _OccupiedBoost;
            CBUFFER_END

            Varyings Vert(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.uv = input.uv;
                o.color = input.color;
                return o;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // Rotate cleanly around sprite center (0.5, 0.5)
                float2 d = input.uv - float2(0.5, 0.5);
                float spd = _RotSpeed * (1.0 + _OccupiedBoost * 1.45);
                float ang = _Time.y * spd;
                float s = sin(ang);
                float c = cos(ang);
                float2 ruv = float2(d.x * c - d.y * s, d.x * s + d.y * c) + float2(0.5, 0.5);
                if (ruv.x < 0.0 || ruv.x > 1.0 || ruv.y < 0.0 || ruv.y > 1.0)
                    return half4(0.0, 0.0, 0.0, 1.0);

                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, ruv);
                float breath = sin(_Time.y * (6.2831853 / max(_PulsePeriod, 1.0))) * _PulseAmp;
                float intensity = max(0.0, _GlowIntensity + breath + _OccupiedBoost * 0.36);
                half3 rgb = tex.rgb * tex.a * _TintColor.rgb * input.color.rgb * (half)intensity;
                return half4(rgb, 1.0);
            }
            ENDHLSL
        }
    }
}
