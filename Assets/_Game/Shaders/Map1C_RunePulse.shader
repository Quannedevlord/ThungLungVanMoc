Shader "ThungLungVanMoc/2D/Map1C_RunePulse"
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
        _BakedShadowMaxV("Baked Oval Max V", Range(0.05, 0.75)) = 0.35
        _BakedShadowMinAlpha("Baked Oval Min Alpha", Range(0.05, 0.95)) = 0.36
        _BakedShadowMaxAlpha("Baked Oval Max Alpha", Range(0.05, 0.98)) = 0.85

        [Header(Slow Arcane Rune Breathing)]
        _PulseSpeed("Pulse Speed", Range(0.1, 3.0)) = 1.05
        _PulseStrength("Pulse Strength", Range(0.0, 1.2)) = 0.28
        _OccupiedBoost("Occupied Hover Boost", Range(0.0, 1.5)) = 0.0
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
                float2 posWS : TEXCOORD6;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Lit2DCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float4 _SpriteUVRect;
                float _StripBakedShadow;
                float _BakedShadowMaxV;
                float _BakedShadowMinAlpha;
                float _BakedShadowMaxAlpha;
                float _PulseSpeed;
                float _PulseStrength;
                float _OccupiedBoost;
            CBUFFER_END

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
                o.posWS = TransformObjectToWorld(input.positionOS.xyz).xy;
                return o;
            }

            half4 LitFragment(Varyings input) : SV_Target
            {
                const half4 texCol = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                if (texCol.a <= 0.001 || IsBakedFootShadow(input.uv, texCol.a))
                    discard;

                const half4 main = input.color * texCol;
                const half4 mask = SAMPLE_TEXTURE2D(_MaskTex, sampler_MaskTex, input.uv);
                const half3 normalTS = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, input.uv));

                // Detect vivid magenta-violet runes/crystals and purified cyan runes
                half violetKey = saturate((main.b - main.g) * 2.4h) * saturate((main.r - main.g * 0.65h) * 2.2h);
                half cyanKey   = saturate((main.g - main.r) * 2.4h) * saturate((main.b - main.r) * 2.0h);
                half emissiveMask = saturate(max(violetKey, cyanKey) * 1.35h);

                float phase = input.posWS.x * 0.35 + input.posWS.y * 0.25;
                float breath = 0.5 + 0.5 * sin(_Time.y * _PulseSpeed + phase);
                half glowBoost = emissiveMask * (half)(breath * _PulseStrength + _OccupiedBoost * 0.65);

                SurfaceData2D surfaceData;
                InputData2D inputData;

                InitializeSurfaceData(main.rgb, main.a, mask, normalTS, surfaceData);
                InitializeInputData(input.uv, input.lightingUV, inputData);

                half4 lit = CombinedShapeLightShared(surfaceData, inputData);
                // Gently lift rune/crystal emission so magenta-violet reads vividly without blowing out stone
                lit.rgb = lerp(lit.rgb, max(lit.rgb, main.rgb * (1.05h + glowBoost)), emissiveMask);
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
                float4 color : COLOR;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Normals2DCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float4 _SpriteUVRect;
                float _StripBakedShadow;
                float _BakedShadowMaxV;
                float _BakedShadowMinAlpha;
                float _BakedShadowMaxAlpha;
                float _PulseSpeed;
                float _PulseStrength;
                float _OccupiedBoost;
            CBUFFER_END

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
                if (texCol.a <= 0.001) discard;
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
                float _PulseSpeed;
                float _PulseStrength;
                float _OccupiedBoost;
            CBUFFER_END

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
                const half4 texCol = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                if (texCol.a <= 0.001) discard;
                return input.color * texCol;
            }
            ENDHLSL
        }
    }
}
