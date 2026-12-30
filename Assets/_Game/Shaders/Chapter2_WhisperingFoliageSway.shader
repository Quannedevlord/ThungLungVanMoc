Shader "ThungLungVanMoc/2D/Chapter2_WhisperingFoliageSway"
{
    Properties
    {
        [HideInInspector][PerRendererData] _MainTex("Diffuse", 2D) = "white" {}
        [HideInInspector] _MaskTex("Mask", 2D) = "white" {}
        [HideInInspector] _NormalMap("Normal Map", 2D) = "bump" {}
        [MaterialToggle] _ZWrite("ZWrite", Float) = 0

        [HideInInspector] _Color("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _AlphaTex("External Alpha", 2D) = "white" {}
        [HideInInspector] _EnableExternalAlpha("Enable External Alpha", Float) = 0

        [Header(Baked Oval Shadow Stripping)]
        _SpriteUVRect("Sprite UV Rect (minU, minV, maxU, maxV)", Vector) = (0, 0, 1, 1)
        [MaterialToggle] _StripBakedShadow("Strip Baked Base Oval", Float) = 0
        _BakedShadowMaxV("Baked Oval Max Normalized V", Range(0.05, 0.75)) = 0.36
        _BakedShadowMinAlpha("Baked Oval Min Alpha", Range(0.05, 0.95)) = 0.36
        _BakedShadowMaxAlpha("Baked Oval Max Alpha", Range(0.05, 0.98)) = 0.85

        [Header(Chapter 2 Whispering Forest Breeze)]
        _WindSpeed("Primary Wind Speed", Range(0.2, 4.0)) = 1.25
        _WindStrengthPixels("Max Canopy Sway (Pixels)", Range(0.0, 5.0)) = 2.4
        _SwayStartV("Sway Start V (Rooted Trunk)", Range(0.0, 0.75)) = 0.24
        _SwayEndV("Sway End V (Crown Top)", Range(0.25, 1.0)) = 0.96
        _GustAmount("Secondary Whisper Gust Blend", Range(0.0, 0.6)) = 0.32
        _TwilightRimColor("Moonlit Canopy Rim Tint", Color) = (0.42, 0.88, 0.76, 1.0)
        _TwilightRimStrength("Canopy Rim Glow", Range(0.0, 0.45)) = 0.10
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
            "RenderPipeline" = "UniversalPipeline"
            "DisableBatching" = "True"
        }

        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            Tags { "LightMode" = "Universal2D" }

            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            #pragma vertex LitVertex
            #pragma fragment LitFragment

            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/ShapeLightShared.hlsl"

            #pragma multi_compile_instancing
            #pragma multi_compile _ DEBUG_DISPLAY SKINNED_SPRITE

            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color : COLOR;
                UNITY_SKINNED_VERTEX_INPUTS
            };

            struct Varyings
            {
                COMMON_2D_LIT_OUTPUTS
                half4 color : COLOR;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Lit2DCommon.hlsl"

            float4 _MainTex_TexelSize;

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float4 _SpriteUVRect;
                float _StripBakedShadow;
                float _BakedShadowMaxV;
                float _BakedShadowMinAlpha;
                float _BakedShadowMaxAlpha;
                float _WindSpeed;
                float _WindStrengthPixels;
                float _SwayStartV;
                float _SwayEndV;
                float _GustAmount;
                half4 _TwilightRimColor;
                float _TwilightRimStrength;
            CBUFFER_END

            // Pixel-snapped whole-crown sway (zero diagonal tearing or zebra striping!)
            bool TryGetSwayedUV(float2 uv, out float2 outUV, out float normVOut)
            {
                float heightUV = max(_SpriteUVRect.w - _SpriteUVRect.y, 0.00001);
                float normV = saturate((uv.y - _SpriteUVRect.y) / heightUV);
                normVOut = normV;

                float mask = smoothstep(_SwayStartV, _SwayEndV, normV);
                float worldPhase = unity_ObjectToWorld._m03 * 0.78 + unity_ObjectToWorld._m13 * 0.43;
                float primaryWave = sin(_Time.y * _WindSpeed + worldPhase);
                float gustWave = sin(_Time.y * (_WindSpeed * 0.53) + worldPhase * 1.73);
                float combined = (primaryWave + gustWave * _GustAmount) / (1.0 + _GustAmount);

                float maxPx = clamp(_WindStrengthPixels, 0.0, 5.0);
                float shiftPx = round(combined * maxPx * mask);

                float su = uv.x - shiftPx * _MainTex_TexelSize.x;
                outUV = float2(su, uv.y);
                return (su >= _SpriteUVRect.x && su <= _SpriteUVRect.z);
            }

            bool IsBakedFootShadow(float2 uv, half rawAlpha)
            {
                if (_StripBakedShadow < 0.5) return false;
                float heightUV = max(_SpriteUVRect.w - _SpriteUVRect.y, 0.00001);
                float normV = (uv.y - _SpriteUVRect.y) / heightUV;
                return normV <= _BakedShadowMaxV &&
                       rawAlpha >= _BakedShadowMinAlpha &&
                       rawAlpha <= _BakedShadowMaxAlpha;
            }

            Varyings LitVertex(Attributes input)
            {
                UNITY_SKINNED_VERTEX_COMPUTE(input);
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);

                Varyings o = CommonLitVertex(input);
                o.color = input.color * _Color * unity_SpriteColor;
                return o;
            }

            half4 LitFragment(Varyings input) : SV_Target
            {
                float2 swayedUV;
                float normV;
                if (!TryGetSwayedUV(input.uv, swayedUV, normV))
                    discard;

                const half4 texCol = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, swayedUV);
                if (texCol.a <= 0.001 || IsBakedFootShadow(swayedUV, texCol.a))
                    discard;

                half4 main = input.color * texCol;
                // Subtle moonlit emerald sheen on upper tree crowns (adds 2.5D vertical canopy depth!)
                half crownFactor = saturate((normV - 0.52) / 0.48) * _TwilightRimStrength;
                main.rgb = lerp(main.rgb, main.rgb + _TwilightRimColor.rgb * 0.35h, crownFactor);

                const half4 mask = SAMPLE_TEXTURE2D(_MaskTex, sampler_MaskTex, swayedUV);
                const half3 normalTS = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, swayedUV));

                SurfaceData2D surfaceData;
                InputData2D inputData;
                InitializeSurfaceData(main.rgb, main.a, mask, normalTS, surfaceData);
                InitializeInputData(swayedUV, input.lightingUV, inputData);

            #if defined(DEBUG_DISPLAY)
                SETUP_DEBUG_TEXTURE_DATA_2D_NO_TS(inputData, input.positionWS, input.positionCS, _MainTex);
                surfaceData.normalWS = input.normalWS;
            #endif

                return CombinedShapeLightShared(surfaceData, inputData);
            }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" "Queue" = "Transparent" "RenderType" = "Transparent" }

            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            #pragma vertex UnlitVertex
            #pragma fragment UnlitFragment
            #pragma multi_compile_instancing
            #pragma multi_compile _ SKINNED_SPRITE

            struct Attributes
            {
                float3 positionOS : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_SKINNED_VERTEX_INPUTS
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            float4 _MainTex_TexelSize;

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float4 _SpriteUVRect;
                float _StripBakedShadow;
                float _BakedShadowMaxV;
                float _BakedShadowMinAlpha;
                float _BakedShadowMaxAlpha;
                float _WindSpeed;
                float _WindStrengthPixels;
                float _SwayStartV;
                float _SwayEndV;
                float _GustAmount;
                half4 _TwilightRimColor;
                float _TwilightRimStrength;
            CBUFFER_END

            Varyings UnlitVertex(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                UNITY_SKINNED_VERTEX_COMPUTE(v);
                SetUpSpriteInstanceProperties();
                v.positionOS = UnityFlipSprite(v.positionOS, unity_SpriteProps.xy);
                o.positionCS = TransformObjectToHClip(v.positionOS);
                o.uv = v.uv;
                o.color = v.color * _Color * unity_SpriteColor;
                return o;
            }

            half4 UnlitFragment(Varyings i) : SV_Target
            {
                float heightUV = max(_SpriteUVRect.w - _SpriteUVRect.y, 0.00001);
                float normV = saturate((i.uv.y - _SpriteUVRect.y) / heightUV);
                float mask = smoothstep(_SwayStartV, _SwayEndV, normV);
                float worldPhase = unity_ObjectToWorld._m03 * 0.78 + unity_ObjectToWorld._m13 * 0.43;
                float combined = (sin(_Time.y * _WindSpeed + worldPhase) + sin(_Time.y * (_WindSpeed * 0.53) + worldPhase * 1.73) * _GustAmount) / (1.0 + _GustAmount);
                float su = i.uv.x - round(combined * clamp(_WindStrengthPixels, 0.0, 5.0) * mask) * _MainTex_TexelSize.x;
                if (su < _SpriteUVRect.x || su > _SpriteUVRect.z) discard;

                half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, float2(su, i.uv.y)) * i.color;
                if (c.a <= 0.001) discard;
                return c;
            }
            ENDHLSL
        }
    }
    Fallback "Universal Render Pipeline/2D/Sprite-Lit-Default"
}
