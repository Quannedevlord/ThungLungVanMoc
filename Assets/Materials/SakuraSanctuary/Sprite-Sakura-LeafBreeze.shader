Shader "ThungLungVanMoc/2D/SakuraLeafBreeze"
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

        [Header(Sprite Atlas UV Bounds)]
        _SpriteUVRect("Sprite UV Rect (minU, minV, maxU, maxV)", Vector) = (0, 0, 1, 1)

        [Header(Organic Spring Leaf Breeze)]
        _WindSpeed("Primary Breeze Speed", Range(0.2, 4.0)) = 1.45
        _CrownSwayPixels("Crown Sway (Texels)", Range(0.0, 10.0)) = 4.6
        _LeafFlutterPixels("Leaf Cluster Flutter (Texels)", Range(0.0, 4.0)) = 1.65
        _RootLockHeight("Trunk Rooted Height (0..1)", Range(0.05, 0.50)) = 0.24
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
                float _WindSpeed;
                float _CrownSwayPixels;
                float _LeafFlutterPixels;
                float _RootLockHeight;
            CBUFFER_END

            bool TryGetBreezeUV(float2 uv, out float2 outUV)
            {
                float widthUV = max(_SpriteUVRect.z - _SpriteUVRect.x, 0.00001);
                float heightUV = max(_SpriteUVRect.w - _SpriteUVRect.y, 0.00001);
                float normU = saturate((uv.x - _SpriteUVRect.x) / widthUV);
                float normV = saturate((uv.y - _SpriteUVRect.y) / heightUV);

                // Keep lower trunk 100% rooted; smooth quadratic bend across blossom crown & drooping branches
                float crownMask = smoothstep(_RootLockHeight, 0.92, normV);
                crownMask = crownMask * crownMask * 0.72 + crownMask * 0.28;

                // Natural travelling spring breeze gust across world X/Y so neighboring trees ripple in a wave!
                float wx = unity_ObjectToWorld._m03;
                float wy = unity_ObjectToWorld._m13;
                float phase = wx * 0.38 + wy * 0.22;
                float t = _Time.y * _WindSpeed;

                float gust = 0.72 + 0.28 * sin(t * 0.43 + phase * 0.5);
                float primaryWave = sin(t + phase) * _CrownSwayPixels * gust;

                // Gentle secondary branch-tip & leaf-cluster ripple (wider along outer edges & hanging fronds!)
                float outerBranches = smoothstep(0.18, 0.85, abs(normU - 0.5) * 2.0 + normV * 0.45);
                float leafFlutter = sin(t * 2.25 + phase * 1.7 + normU * 4.5 + normV * 3.2) * _LeafFlutterPixels * outerBranches;

                // Subtle vertical breathing bob (1px) so blossoms feel truly alive in the wind
                float shiftX = (primaryWave + leafFlutter) * crownMask;
                float shiftY = sin(t * 1.35 + phase + normU * 3.1) * 0.95 * crownMask * outerBranches;

                float su = uv.x - shiftX * _MainTex_TexelSize.x;
                float sv = uv.y - shiftY * _MainTex_TexelSize.y;
                outUV = float2(su, sv);
                return (su >= _SpriteUVRect.x && su <= _SpriteUVRect.z &&
                        sv >= _SpriteUVRect.y && sv <= _SpriteUVRect.w);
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
                if (!TryGetBreezeUV(input.uv, swayedUV))
                    discard;

                const half4 texCol = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, swayedUV);
                if (texCol.a <= 0.001)
                    discard;

                const half4 main = input.color * texCol;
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
                float _WindSpeed;
                float _CrownSwayPixels;
                float _LeafFlutterPixels;
                float _RootLockHeight;
            CBUFFER_END

            bool TryGetBreezeUV(float2 uv, out float2 outUV)
            {
                float widthUV = max(_SpriteUVRect.z - _SpriteUVRect.x, 0.00001);
                float heightUV = max(_SpriteUVRect.w - _SpriteUVRect.y, 0.00001);
                float normU = saturate((uv.x - _SpriteUVRect.x) / widthUV);
                float normV = saturate((uv.y - _SpriteUVRect.y) / heightUV);

                float crownMask = smoothstep(_RootLockHeight, 0.92, normV);
                crownMask = crownMask * crownMask * 0.72 + crownMask * 0.28;

                float wx = unity_ObjectToWorld._m03;
                float wy = unity_ObjectToWorld._m13;
                float phase = wx * 0.38 + wy * 0.22;
                float t = _Time.y * _WindSpeed;

                float gust = 0.72 + 0.28 * sin(t * 0.43 + phase * 0.5);
                float primaryWave = sin(t + phase) * _CrownSwayPixels * gust;
                float outerBranches = smoothstep(0.18, 0.85, abs(normU - 0.5) * 2.0 + normV * 0.45);
                float leafFlutter = sin(t * 2.25 + phase * 1.7 + normU * 4.5 + normV * 3.2) * _LeafFlutterPixels * outerBranches;

                float shiftX = (primaryWave + leafFlutter) * crownMask;
                float shiftY = sin(t * 1.35 + phase + normU * 3.1) * 0.95 * crownMask * outerBranches;

                float su = uv.x - shiftX * _MainTex_TexelSize.x;
                float sv = uv.y - shiftY * _MainTex_TexelSize.y;
                outUV = float2(su, sv);
                return (su >= _SpriteUVRect.x && su <= _SpriteUVRect.z &&
                        sv >= _SpriteUVRect.y && sv <= _SpriteUVRect.w);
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
                if (!TryGetBreezeUV(input.uv, swayedUV))
                    discard;

                const half4 texCol = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, swayedUV);
                if (texCol.a <= 0.001)
                    discard;

                return input.color * texCol;
            }
            ENDHLSL
        }
    }
}
