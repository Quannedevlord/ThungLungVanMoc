Shader "ThungLungVanMoc/2D/SoftMultiplyContactShadow"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _ShadowColor ("Contact Shadow Tint", Color) = (0.20, 0.30, 0.36, 1.0)
        _ShadowIntensity ("Contact Intensity", Range(0.0, 1.0)) = 0.50
        _UseTextureAlpha ("Use Texture Alpha (0=Strip, 1=RadialSprite)", Float) = 0.0
        _TexAlphaMax ("Expected Texture Max Alpha", Range(0.1, 1.0)) = 0.31
        _EdgeFadeX ("Horizontal End Fade", Range(0.01, 0.5)) = 0.08
        _EdgeFadeTop ("Top Contact Fade", Range(0.01, 0.5)) = 0.12
        _EdgeFadeBot ("Bottom Ground Fade", Range(0.01, 0.95)) = 0.82

        [HideInInspector] _SpriteUVRect ("Sprite UV Rect", Vector) = (0, 0, 1, 1)
        [HideInInspector] _Color ("Tint", Color) = (1, 1, 1, 1)
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1, 1, 1, 1)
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
            "DisableBatching" = "True"
        }

        Blend DstColor Zero, Zero One
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            #pragma vertex ContactVertex
            #pragma fragment ContactFragment
            #pragma multi_compile_instancing
            #pragma multi_compile _ SKINNED_SPRITE

            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color : COLOR;
                UNITY_SKINNED_VERTEX_INPUTS
            };

            struct Varyings
            {
                COMMON_2D_OUTPUTS_SHARED
                half4 color : COLOR;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _ShadowColor;
                float4 _SpriteUVRect;
                half _ShadowIntensity;
                float _UseTextureAlpha;
                half _TexAlphaMax;
                float _EdgeFadeX;
                float _EdgeFadeTop;
                float _EdgeFadeBot;
            CBUFFER_END

            Varyings ContactVertex(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SKINNED_VERTEX_COMPUTE(input);
                SetUpSpriteInstanceProperties();
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                float3 pos = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
                o.positionCS = TransformObjectToHClip(pos);
                o.uv = input.uv;
                o.color = input.color * _Color * unity_SpriteColor;
                return o;
            }

            half4 ContactFragment(Varyings input) : SV_Target
            {
                half mask;
                if (_UseTextureAlpha > 0.5)
                {
                    half a = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv).a;
                    mask = smoothstep(0.02h, 1.0h, saturate(a / max(0.05h, _TexAlphaMax)));
                }
                else
                {
                    float2 uvSpan = max(float2(1e-5, 1e-5), _SpriteUVRect.zw - _SpriteUVRect.xy);
                    float2 normUV = saturate((input.uv - _SpriteUVRect.xy) / uvSpan);
                    half fx = smoothstep(0.0, _EdgeFadeX, normUV.x) * smoothstep(0.0, _EdgeFadeX, 1.0 - normUV.x);
                    half fy = smoothstep(0.0, _EdgeFadeBot, normUV.y) * smoothstep(0.0, _EdgeFadeTop, 1.0 - normUV.y);
                    mask = fx * fy;
                }

                half strength = saturate(mask * _ShadowIntensity * input.color.a);
                half3 multColor = lerp(half3(1.0h, 1.0h, 1.0h), _ShadowColor.rgb, strength);
                return half4(multColor, 1.0h);
            }
            ENDHLSL
        }
    }
}
