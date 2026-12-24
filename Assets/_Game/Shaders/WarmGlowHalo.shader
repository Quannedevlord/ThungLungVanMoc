Shader "ThungLungVanMoc/2D/WarmGlowHalo"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _GlowColor ("Warm Glow Color", Color) = (1.0, 0.68, 0.25, 1.0)
        _Intensity ("Glow Intensity", Range(0.0, 1.5)) = 0.48
        _FlickerSpeed ("Flicker Speed", Range(0.0, 16.0)) = 2.6
        _FlickerAmount ("Flicker Amount", Range(0.0, 0.5)) = 0.14
        _FalloffPower ("Softness Falloff Power", Range(1.2, 4.5)) = 2.4
        _IgnoreTimeBoost ("Always Full Intensity (1=Fire)", Float) = 0.0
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

        // Pure additive glow preserving destination alpha (shines cleanly through cloud shadows!)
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
                float2 originWS : TEXCOORD1;
                half4 color : COLOR;
            };

            float _GlobalLanternHaloScale;

            CBUFFER_START(UnityPerMaterial)
                half4 _GlowColor;
                float _Intensity;
                float _FlickerSpeed;
                float _FlickerAmount;
                float _FalloffPower;
                float _IgnoreTimeBoost;
            CBUFFER_END

            Varyings Vert(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.uv = input.uv;
                o.originWS = TransformObjectToWorld(float3(0, 0, 0)).xy;
                o.color = input.color;
                return o;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 d = (input.uv - 0.5) * 2.0;
                float r = length(d);
                if (r >= 1.0) return half4(0, 0, 0, 0);

                // Smooth tight core + wide delicate ambient halo (zero hard circle edge)
                float core = pow(saturate(1.0 - r), _FalloffPower + 1.2);
                float halo = pow(saturate(1.0 - r), _FalloffPower) * 0.58;
                float falloff = core + halo;

                float phase = input.originWS.x * 1.9 + input.originWS.y * 1.3;
                float pulse = 1.0
                    + sin(_Time.y * _FlickerSpeed + phase) * _FlickerAmount
                    + sin(_Time.y * (_FlickerSpeed * 2.31) + phase * 1.7) * (_FlickerAmount * 0.45);

                float todScale = (_IgnoreTimeBoost > 0.5 || _GlobalLanternHaloScale <= 0.001) ? 1.0 : _GlobalLanternHaloScale;
                half3 rgb = _GlowColor.rgb * input.color.rgb * (half)(falloff * _Intensity * todScale * pulse * input.color.a);
                return half4(rgb, 0.0);
            }
            ENDHLSL
        }
    }
}
