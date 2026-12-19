Shader "ThungLungVanMoc/2D/Map1C_EnergyPillar"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _TintColor ("Beam Tint Color", Color) = (0.76, 0.30, 1.0, 1.0)
        _Intensity ("Beam Intensity", Range(0.0, 2.0)) = 0.55
        _ScrollSpeed ("Vertical Scroll Speed", Range(-1.5, 1.5)) = 0.28
        _PulsePeriod ("Breath Period Seconds", Range(2.0, 8.0)) = 4.2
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
                float _Intensity;
                float _ScrollSpeed;
                float _PulsePeriod;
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
                half4 baseTex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                // Soft vertical shimmer wave flowing smoothly upward (no UV seam!)
                float wave = 0.72 + 0.28 * sin(input.uv.y * 10.0 - _Time.y * (_ScrollSpeed * 6.2831853) + input.uv.x * 4.0);
                float breath = 0.88 + 0.12 * sin(_Time.y * (6.2831853 / max(_PulsePeriod, 1.0)));
                float amp = (_Intensity + _OccupiedBoost * 0.22) * wave * breath;
                half3 rgb = baseTex.rgb * baseTex.a * _TintColor.rgb * input.color.rgb * (half)amp;
                return half4(rgb, 1.0);
            }
            ENDHLSL
        }
    }
}
