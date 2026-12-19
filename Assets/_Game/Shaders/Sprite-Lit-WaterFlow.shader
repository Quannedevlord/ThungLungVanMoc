Shader "ThungLungVanMoc/2D/Sprite-Lit-WaterFlow"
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

        [Header(Flowing Pixel Water)]
        _FlowMode("Flow Mode (0=H, 1=V, 2=Waterfall, 3=Lake)", Float) = 0
        _FlowSpeed("Flow Speed", Range(0.0, 5.0)) = 1.0
        _PixelScale("Logical Pixels Per Unit", Float) = 32.0
        _ShimmerStrength("Shimmer Strength", Range(0.0, 1.0)) = 0.55
        _LakeCenter("Lake Ripple Center (XY)", Vector) = (12.5, -10.5, 0, 0)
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
                float2 flowWS : TEXCOORD5;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Lit2DCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _FlowMode;
                float _FlowSpeed;
                float _PixelScale;
                float _ShimmerStrength;
                float4 _LakeCenter;
            CBUFFER_END

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            half3 ApplyPixelWaterFlow(half3 rgb, float2 posWS)
            {
                // Strict water hue mask: grass banks (G>B), cliffs (R>=B), pink lotus (R>B), rocks stay 100% frozen!
                bool isWater = (rgb.b > rgb.r + 0.06) && (rgb.b >= rgb.g * 0.90) && (rgb.b > 0.34);
                bool isFoam = (rgb.r > 0.80) && (rgb.g > 0.88) && (rgb.b > 0.91) && (rgb.b >= rgb.r);
                if (!isWater && !isFoam)
                    return rgb;

                // Snap to logical 32px/unit art grid so animated highlights feel authentic pixel art
                float px = max(_PixelScale, 8.0);
                float2 wp = floor(posWS * px) / px;
                float t = _Time.y * _FlowSpeed;

                half3 outRgb = rgb;

                if (_FlowMode < 0.5)
                {
                    // Horizontal river flowing West -> East (+X)
                    float u = wp.x - t * 1.45;
                    float v = wp.y;
                    float wave1 = sin(u * 6.5 + v * 9.0);
                    float wave2 = sin((wp.x - t * 2.15) * 11.0 - v * 7.0);
                    float band = (wave1 * 0.6 + wave2 * 0.4);
                    // Crisp horizontal traveling specular flecks
                    float2 cell = floor(float2((wp.x - t * 1.75) * 8.0, wp.y * 16.0));
                    float glint = step(0.968, Hash21(cell));
                    outRgb += half3(-0.02, 0.05, 0.08) * (band * _ShimmerStrength);
                    outRgb = lerp(outRgb, half3(0.92, 0.98, 1.0), glint * 0.72 * _ShimmerStrength);
                }
                else if (_FlowMode < 1.5)
                {
                    // Vertical stream flowing North -> South (-Y)
                    float u = wp.y + t * 1.55;
                    float v = wp.x;
                    float wave1 = sin(u * 6.5 + v * 9.0);
                    float wave2 = sin((wp.y + t * 2.25) * 11.0 - v * 7.0);
                    float band = (wave1 * 0.6 + wave2 * 0.4);
                    float2 cell = floor(float2(wp.x * 16.0, (wp.y + t * 1.85) * 8.0));
                    float glint = step(0.968, Hash21(cell));
                    outRgb += half3(-0.02, 0.05, 0.08) * (band * _ShimmerStrength);
                    outRgb = lerp(outRgb, half3(0.92, 0.98, 1.0), glint * 0.72 * _ShimmerStrength);
                }
                else if (_FlowMode < 2.5)
                {
                    // Fast cascading waterfall plunging downward (-Y)
                    float yScroll = wp.y + t * 2.6;
                    float xStreak = sin(wp.x * 26.0) * 0.5 + 0.5;
                    float tumble = sin(yScroll * 16.0 + xStreak * 4.5);
                    float streakMask = smoothstep(0.30, 0.85, tumble * xStreak);
                    float foamPulse = 0.5 + 0.5 * sin(yScroll * 20.0 + wp.x * 14.0);
                    if (isFoam)
                    {
                        outRgb = lerp(half3(0.76, 0.92, 0.96), half3(0.98, 1.0, 1.0), foamPulse);
                    }
                    else
                    {
                        outRgb = lerp(outRgb, half3(0.93, 0.98, 1.0), streakMask * 0.65 * _ShimmerStrength);
                        outRgb += half3(0.0, 0.04, 0.06) * (tumble * 0.45 * _ShimmerStrength);
                    }
                }
                else
                {
                    // Calm lilypad pond: expanding concentric ripples + soft sunlit sparkles
                    float d = length(wp - _LakeCenter.xy);
                    float ring = sin(d * 10.0 - t * 2.8);
                    float crest = smoothstep(0.65, 0.98, ring) * (1.0 - saturate(d / 1.45));
                    float2 cell = floor(wp * 10.0 + float2(floor(t * 2.0) * 0.0, 0.0));
                    float twinkle = step(0.978, Hash21(cell + floor(t * 1.4)));
                    outRgb += half3(0.06, 0.12, 0.13) * (crest * _ShimmerStrength);
                    outRgb = lerp(outRgb, half3(0.94, 0.99, 1.0), twinkle * 0.62 * _ShimmerStrength);
                }

                return saturate(outRgb);
            }

            Varyings LitVertex(Attributes input)
            {
                UNITY_SKINNED_VERTEX_COMPUTE(input);
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);

                Varyings o = CommonLitVertex(input);
                o.color = input.color * _Color * unity_SpriteColor;
                o.flowWS = TransformObjectToWorld(input.positionOS).xy;
                return o;
            }

            half4 LitFragment(Varyings input) : SV_Target
            {
                half4 main = input.color * SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                main.rgb = ApplyPixelWaterFlow(main.rgb, input.flowWS);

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
                half4 color : COLOR;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Normals2DCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _FlowMode;
                float _FlowSpeed;
                float _PixelScale;
                float _ShimmerStrength;
                float4 _LakeCenter;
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
                const half4 mainTex = input.color * SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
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
                float2 flowWS : TEXCOORD5;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/2DCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _FlowMode;
                float _FlowSpeed;
                float _PixelScale;
                float _ShimmerStrength;
                float4 _LakeCenter;
            CBUFFER_END

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            Varyings UnlitVertex(Attributes input)
            {
                UNITY_SKINNED_VERTEX_COMPUTE(input);
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);

                Varyings o = CommonUnlitVertex(input);
                o.color = input.color * _Color * unity_SpriteColor;
                o.flowWS = TransformObjectToWorld(input.positionOS).xy;
                return o;
            }

            half4 UnlitFragment(Varyings input) : SV_Target
            {
                half4 col = CommonUnlitFragment(input, input.color);
                bool isWater = (col.b > col.r + 0.06) && (col.b >= col.g * 0.90) && (col.b > 0.34);
                bool isFoam = (col.r > 0.80) && (col.g > 0.88) && (col.b > 0.91) && (col.b >= col.r);
                if (isWater || isFoam)
                {
                    float px = max(_PixelScale, 8.0);
                    float2 wp = floor(input.flowWS * px) / px;
                    float t = _Time.y * _FlowSpeed;
                    float u = (_FlowMode < 0.5) ? (wp.x - t * 1.45) : (wp.y + t * 1.55);
                    float wave = sin(u * 6.5 + (_FlowMode < 0.5 ? wp.y : wp.x) * 9.0);
                    col.rgb = saturate(col.rgb + half3(-0.02, 0.05, 0.08) * (wave * _ShimmerStrength));
                }
                return col;
            }
            ENDHLSL
        }
    }
}
