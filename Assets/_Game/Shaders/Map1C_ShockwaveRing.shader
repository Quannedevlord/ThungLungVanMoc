Shader "ThungLungVanMoc/2D/Map1C_ShockwaveRing"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _TintColor ("Pulse Ring Color", Color) = (0.82, 0.36, 1.0, 1.0)
        _GlowIntensity ("HDR Glow Intensity", Range(0.2, 3.0)) = 1.15
        _Period ("Cycle Period Seconds", Range(2.0, 6.0)) = 3.2
        _MinScale ("Start Scale Fraction", Range(0.2, 0.8)) = 0.42
        _MaxScale ("End Scale Fraction", Range(0.7, 1.2)) = 1.0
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
                float _GlowIntensity;
                float _Period;
                float _MinScale;
                float _MaxScale;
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
                float phase = frac(_Time.y / max(_Period, 1.0));
                float scale = lerp(_MinScale, _MaxScale, smoothstep(0.0, 1.0, phase));
                float2 uv = (input.uv - 0.5) / max(scale, 0.05) + 0.5;
                if (uv.x < 0.0 || uv.x > 1.0 || uv.y < 0.0 || uv.y > 1.0)
                    return half4(0.0, 0.0, 0.0, 1.0);

                // Smooth fade in and gentle exponential fade out (zero snapping or flicker!)
                float env = smoothstep(0.0, 0.16, phase) * (1.0 - smoothstep(0.28, 1.0, phase));
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
                float intensity = (_GlowIntensity + _OccupiedBoost * 0.65) * env;
                half3 rgb = tex.rgb * tex.a * _TintColor.rgb * input.color.rgb * (half)intensity;
                return half4(rgb, 1.0);
            }
            ENDHLSL
        }
    }
}
