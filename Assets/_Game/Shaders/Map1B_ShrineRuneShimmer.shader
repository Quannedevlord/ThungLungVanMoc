Shader "ThungLungVanMoc/2D/Map1B_ShrineRuneShimmer"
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
        _BakedShadowMaxV("Baked Oval Max Normalized V", Range(0.05, 0.75)) = 0.40
        _BakedShadowMinAlpha("Baked Oval Min Alpha", Range(0.05, 0.95)) = 0.36
        _BakedShadowMaxAlpha("Baked Oval Max Alpha", Range(0.05, 0.98)) = 0.85

        [Header(Mystic Cyan Rune Shimmer)]
        _RuneBoostColor("Rune Emission Tint", Color) = (0.45, 0.96, 0.92, 1.0)
        _RuneBoostStrength("Rune Pulse Strength", Range(0.0, 1.2)) = 0.42
        _PulseSpeed("Rune Pulse Speed", Range(0.4, 5.0)) = 1.9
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
                float2 posWS : TEXCOORD6;
                half4 color : COLOR;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Lit2DCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float4 _SpriteUVRect;
                float _StripBakedShadow;
                float _BakedShadowMaxV;
                float _BakedShadowMinAlpha;
                float _BakedShadowMaxAlpha;
                half4 _RuneBoostColor;
                float _RuneBoostStrength;
                float _PulseSpeed;
            CBUFFER_END

            bool IsBakedFootShadow(float2 uv, half rawAlpha)
            {
                if (_StripBakedShadow < 0.5)
                    return false;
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
                o.posWS = TransformObjectToWorld(input.positionOS.xyz).xy;
                o.color = input.color * _Color * unity_SpriteColor;
                return o;
            }

            half4 LitFragment(Varyings input) : SV_Target
            {
                const half4 texCol = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                if (IsBakedFootShadow(input.uv, texCol.a))
                    discard;

                const half4 main = input.color * texCol;
                const half4 mask = SAMPLE_TEXTURE2D(_MaskTex, sampler_MaskTex, input.uv);
                const half3 normalTS = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, input.uv));

                SurfaceData2D surfaceData;
                InputData2D inputData;

                InitializeSurfaceData(main.rgb, main.a, mask, normalTS, surfaceData);
                InitializeInputData(input.uv, input.lightingUV, inputData);

            #if defined(DEBUG_DISPLAY)
                SETUP_DEBUG_TEXTURE_DATA_2D_NO_TS(inputData, input.positionWS, input.positionCS, _MainTex);
                surfaceData.normalWS = input.normalWS;
            #endif

                half4 lit = CombinedShapeLightShared(surfaceData, inputData);

                // Select ONLY etched cyan/azure rune pixels (strong G+B over R), keeping stone untouched!
                half cyanDominance = min(texCol.g, texCol.b) - texCol.r;
                half runeMask = smoothstep(0.14h, 0.34h, cyanDominance) * step(0.5h, texCol.a);
                float phase = input.posWS.x * 0.65 + input.posWS.y * 0.55;
                float pulse = 0.55 + 0.45 * sin(_Time.y * _PulseSpeed + phase);
                lit.rgb += _RuneBoostColor.rgb * (runeMask * (half)(_RuneBoostStrength * pulse));

                return lit;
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
                half4 color : COLOR;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Normals2DCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float4 _SpriteUVRect;
                float _StripBakedShadow;
                float _BakedShadowMaxV;
                float _BakedShadowMinAlpha;
                float _BakedShadowMaxAlpha;
                half4 _RuneBoostColor;
                float _RuneBoostStrength;
                float _PulseSpeed;
            CBUFFER_END

            bool IsBakedFootShadow(float2 uv, half rawAlpha)
            {
                if (_StripBakedShadow < 0.5)
                    return false;
                float heightUV = max(_SpriteUVRect.w - _SpriteUVRect.y, 0.00001);
                float normV = (uv.y - _SpriteUVRect.y) / heightUV;
                return normV <= _BakedShadowMaxV &&
                       rawAlpha >= _BakedShadowMinAlpha &&
                       rawAlpha <= _BakedShadowMaxAlpha;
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
                const half4 texCol = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                if (IsBakedFootShadow(input.uv, texCol.a))
                    discard;

                const half4 mainTex = input.color * texCol;
                const half3 normalTS = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, input.uv));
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
                float2 posWS : TEXCOORD6;
                half4 color : COLOR;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/2DCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float4 _SpriteUVRect;
                float _StripBakedShadow;
                float _BakedShadowMaxV;
                float _BakedShadowMinAlpha;
                float _BakedShadowMaxAlpha;
                half4 _RuneBoostColor;
                float _RuneBoostStrength;
                float _PulseSpeed;
            CBUFFER_END

            bool IsBakedFootShadow(float2 uv, half rawAlpha)
            {
                if (_StripBakedShadow < 0.5)
                    return false;
                float heightUV = max(_SpriteUVRect.w - _SpriteUVRect.y, 0.00001);
                float normV = (uv.y - _SpriteUVRect.y) / heightUV;
                return normV <= _BakedShadowMaxV &&
                       rawAlpha >= _BakedShadowMinAlpha &&
                       rawAlpha <= _BakedShadowMaxAlpha;
            }

            Varyings UnlitVertex(Attributes input)
            {
                UNITY_SKINNED_VERTEX_COMPUTE(input);
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);

                Varyings o = CommonUnlitVertex(input);
                o.posWS = TransformObjectToWorld(input.positionOS.xyz).xy;
                o.color = input.color * _Color * unity_SpriteColor;
                return o;
            }

            half4 UnlitFragment(Varyings input) : SV_Target
            {
                const half4 texCol = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                if (IsBakedFootShadow(input.uv, texCol.a))
                    discard;

                half4 col = input.color * texCol;
                half cyanDominance = min(texCol.g, texCol.b) - texCol.r;
                half runeMask = smoothstep(0.14h, 0.34h, cyanDominance) * step(0.5h, texCol.a);
                float phase = input.posWS.x * 0.65 + input.posWS.y * 0.55;
                float pulse = 0.55 + 0.45 * sin(_Time.y * _PulseSpeed + phase);
                col.rgb += _RuneBoostColor.rgb * (runeMask * (half)(_RuneBoostStrength * pulse));
                return col;
            }
            ENDHLSL
        }
    }
}
