Shader "ThungLungVanMoc/2D/Map1C_FoliageSway"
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
        _SpriteUVRect("Sprite UV Rect", Vector) = (0, 0, 1, 1)
        [MaterialToggle] _StripBakedShadow("Strip Baked Base Oval", Float) = 0
        _BakedShadowMaxV("Baked Oval Max V", Range(0.05, 0.75)) = 0.38
        _BakedShadowMinAlpha("Baked Oval Min Alpha", Range(0.05, 0.95)) = 0.36
        _BakedShadowMaxAlpha("Baked Oval Max Alpha", Range(0.05, 0.98)) = 0.85

        [Header(Pixel Safe Dusk Breeze Sway)]
        _WindSpeed("Wind Speed", Range(0.2, 4.0)) = 0.95
        _WindStrengthPixels("Max Sway Pixels", Range(0.0, 4.0)) = 1.5
        _SwayStartV("Sway Start V", Range(0.0, 0.8)) = 0.32
        _SwayEndV("Sway End V", Range(0.2, 1.0)) = 0.95
        _GustAmount("Secondary Gust Blend", Range(0.0, 0.5)) = 0.18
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
            CBUFFER_END

            bool TryGetSwayedUV(float2 uv, out float2 outUV)
            {
                float heightUV = max(_SpriteUVRect.w - _SpriteUVRect.y, 0.00001);
                float normV = saturate((uv.y - _SpriteUVRect.y) / heightUV);
                float mask = smoothstep(_SwayStartV, max(_SwayStartV + 0.05, _SwayEndV), normV);
                float phase = unity_ObjectToWorld._m03 * 0.71 + unity_ObjectToWorld._m13 * 0.43;
                float wave = sin(_Time.y * _WindSpeed + phase)
                           + sin(_Time.y * (_WindSpeed * 0.49) + phase * 1.31) * _GustAmount;
                float maxPx = clamp(_WindStrengthPixels, 0.0, 4.0);
                float shiftPx = round(wave * maxPx * mask);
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
                if (!TryGetSwayedUV(input.uv, swayedUV)) discard;
                const half4 texCol = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, swayedUV);
                if (texCol.a <= 0.001 || IsBakedFootShadow(swayedUV, texCol.a)) discard;

                const half4 main = input.color * texCol;
                const half4 mask = SAMPLE_TEXTURE2D(_MaskTex, sampler_MaskTex, swayedUV);
                const half3 normalTS = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, swayedUV));
                SurfaceData2D surfaceData;
                InputData2D inputData;
                InitializeSurfaceData(main.rgb, main.a, mask, normalTS, surfaceData);
                InitializeInputData(swayedUV, input.lightingUV, inputData);
                return CombinedShapeLightShared(surfaceData, inputData);
            }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "NormalsRendering" }

            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            #pragma vertex NormalsRenderingVertex
            #pragma fragment NormalsRenderingFragment
            #pragma multi_compile_instancing
            #pragma multi_compile _ SKINNED_SPRITE

            struct Attributes
            {
                COMMON_2D_NORMALS_INPUTS
                float4 color : COLOR;
                UNITY_SKINNED_VERTEX_INPUTS
            };

            struct Varyings
            {
                COMMON_2D_NORMALS_OUTPUTS
                float4 color : COLOR;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Normals2DCommon.hlsl"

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
            CBUFFER_END

            bool TryGetSwayedUV(float2 uv, out float2 outUV)
            {
                float heightUV = max(_SpriteUVRect.w - _SpriteUVRect.y, 0.00001);
                float normV = saturate((uv.y - _SpriteUVRect.y) / heightUV);
                float mask = smoothstep(_SwayStartV, max(_SwayStartV + 0.05, _SwayEndV), normV);
                float phase = unity_ObjectToWorld._m03 * 0.71 + unity_ObjectToWorld._m13 * 0.43;
                float wave = sin(_Time.y * _WindSpeed + phase)
                           + sin(_Time.y * (_WindSpeed * 0.49) + phase * 1.31) * _GustAmount;
                float shiftPx = round(wave * clamp(_WindStrengthPixels, 0.0, 4.0) * mask);
                float su = uv.x - shiftPx * _MainTex_TexelSize.x;
                outUV = float2(su, uv.y);
                return (su >= _SpriteUVRect.x && su <= _SpriteUVRect.z);
            }

            Varyings NormalsRenderingVertex(Attributes input)
            {
                UNITY_SKINNED_VERTEX_COMPUTE(input);
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
                Varyings o = CommonNormalsVertex(input);
                o.color = input.color * _Color * unity_SpriteColor;
                return o;
            }

            half4 NormalsRenderingFragment(Varyings input) : SV_Target
            {
                float2 swayedUV;
                if (!TryGetSwayedUV(input.uv, swayedUV)) discard;
                const half4 texCol = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, swayedUV);
                if (texCol.a <= 0.001) discard;
                const half4 mainTex = input.color * texCol;
                const half3 normalTS = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, swayedUV));
                return NormalsRenderingShared(mainTex, normalTS, input.tangentWS.xyz, input.bitangentWS.xyz, input.normalWS.xyz);
            }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" "Queue"="Transparent" "RenderType"="Transparent" }

            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            #pragma vertex UnlitVertex
            #pragma fragment UnlitFragment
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
                COMMON_2D_OUTPUTS
                half4 color : COLOR;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/2DCommon.hlsl"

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
            CBUFFER_END

            bool TryGetSwayedUV(float2 uv, out float2 outUV)
            {
                float heightUV = max(_SpriteUVRect.w - _SpriteUVRect.y, 0.00001);
                float normV = saturate((uv.y - _SpriteUVRect.y) / heightUV);
                float mask = smoothstep(_SwayStartV, max(_SwayStartV + 0.05, _SwayEndV), normV);
                float phase = unity_ObjectToWorld._m03 * 0.71 + unity_ObjectToWorld._m13 * 0.43;
                float wave = sin(_Time.y * _WindSpeed + phase)
                           + sin(_Time.y * (_WindSpeed * 0.49) + phase * 1.31) * _GustAmount;
                float shiftPx = round(wave * clamp(_WindStrengthPixels, 0.0, 4.0) * mask);
                float su = uv.x - shiftPx * _MainTex_TexelSize.x;
                outUV = float2(su, uv.y);
                return (su >= _SpriteUVRect.x && su <= _SpriteUVRect.z);
            }

            Varyings UnlitVertex(Attributes input)
            {
                UNITY_SKINNED_VERTEX_COMPUTE(input);
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
                Varyings o = CommonUnlitVertex(input);
                o.color = input.color * _Color * unity_SpriteColor;
                return o;
            }

            half4 UnlitFragment(Varyings input) : SV_Target
            {
                float2 swayedUV;
                if (!TryGetSwayedUV(input.uv, swayedUV)) discard;
                const half4 texCol = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, swayedUV);
                if (texCol.a <= 0.001) discard;
                return input.color * texCol;
            }
            ENDHLSL
        }
    }
}
