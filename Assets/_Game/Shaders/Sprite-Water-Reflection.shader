Shader "ThungLungVanMoc/2D/WaterReflection"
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

        [PerRendererData] _SpriteUVRect("Sprite UV Rect (minX, minY, maxX, maxY)", Vector) = (0, 0, 1, 1)
        [PerRendererData] _ReflectionAlpha("Per-Object Opacity", Float) = 1.0
        [PerRendererData] _NightAmount("Night Amount (0=Day, 1=Night)", Range(0.0, 1.0)) = 0.0

        [Header(Pixel Water Reflection)]
        _RippleAmp("Ripple Amplitude (UV Pixels)", Range(0.0, 4.0)) = 1.65
        _RippleFreq("Ripple Vertical Frequency", Range(2.0, 32.0)) = 15.0
        _RippleSpeed("Ripple Speed", Range(0.0, 8.0)) = 2.4
        _PixelScale("Logical Pixels Per Unit", Float) = 32.0
        _ReflectionOpacity("Base Reflection Opacity", Range(0.0, 1.0)) = 0.56
        _FadeStart("Vertical Fade Start (0=Base, 1=Top)", Range(0.0, 1.0)) = 0.12
        _FadeEnd("Vertical Fade End", Range(0.1, 1.2)) = 0.96
        _DayTint("Day Reflection Tint", Color) = (0.76, 0.91, 0.96, 1.0)
        _NightTint("Night Moonlight Tint", Color) = (0.58, 0.74, 0.98, 1.0)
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
                float2 worldPos : TEXCOORD5;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Lit2DCommon.hlsl"

            float4 _MainTex_TexelSize;
            float _GlobalNightAmount;

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float4 _SpriteUVRect;
                float _ReflectionAlpha;
                float _NightAmount;
                float _RippleAmp;
                float _RippleFreq;
                float _RippleSpeed;
                float _PixelScale;
                float _ReflectionOpacity;
                float _FadeStart;
                float _FadeEnd;
                half4 _DayTint;
                half4 _NightTint;
            CBUFFER_END

            Varyings LitVertex(Attributes input)
            {
                UNITY_SKINNED_VERTEX_COMPUTE(input);
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);

                Varyings o = CommonLitVertex(input);
                o.color = input.color * _Color * unity_SpriteColor;
                o.worldPos = TransformObjectToWorld(input.positionOS).xy;
                return o;
            }

            half4 LitFragment(Varyings input) : SV_Target
            {
                float uMin = _SpriteUVRect.x;
                float vMin = _SpriteUVRect.y;
                float uMax = max(_SpriteUVRect.z, uMin + 1e-5);
                float vMax = max(_SpriteUVRect.w, vMin + 1e-5);

                // Normalized height in original sprite (0 = ground/feet near waterline, 1 = canopy/head far down in water)
                float relY = saturate((input.uv.y - vMin) / (vMax - vMin));

                // Snap world Y to logical 32px pixel bands so water waves stay authentically pixel-art!
                float px = max(_PixelScale, 8.0);
                float wy = floor(input.worldPos.y * px) / px;
                float wx = floor(input.worldPos.x * (px * 0.5)) / (px * 0.5);

                float t = _Time.y * _RippleSpeed;
                float wave = sin(wy * _RippleFreq + t + wx * 1.2) * 0.65
                           + sin(wy * _RippleFreq * 1.85 - t * 1.35 + wx * 0.7) * 0.35;

                // Stronger ripple displacement slightly further from waterline
                float rippleWeight = lerp(0.38, 1.0, smoothstep(0.0, 0.55, relY));
                // Convert logical-pixel amplitude (2 texture pixels per logical pixel at 64 PPU)
                float shiftPx = round(wave * _RippleAmp * rippleWeight) * 2.0;
                float du = shiftPx * _MainTex_TexelSize.x;

                float sampleU = input.uv.x + du;
                // Strictly prevent sampling outside sprite's atlas rect
                if (sampleU < uMin || sampleU > uMax)
                    return half4(0, 0, 0, 0);

                float2 sampleUV = float2(sampleU, input.uv.y);
                half4 main = input.color * SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, sampleUV);
                if (main.a <= 0.04)
                    return half4(0, 0, 0, 0);

                float night = saturate(max(_NightAmount, _GlobalNightAmount));
                half3 tint = lerp(_DayTint.rgb, _NightTint.rgb, night);

                // Subtle cool reflection tint + bright horizontal ripple sheen
                half3 reflRgb = main.rgb * tint;
                float sheen = smoothstep(0.55, 0.95, wave) * 0.08 * (1.0 - night * 0.3);
                reflRgb += half3(0.75, 0.92, 1.0) * sheen;

                // Vertical fade away from waterline + soft ripple break near bottom tip
                float vFade = 1.0 - smoothstep(_FadeStart, _FadeEnd, relY);
                float alpha = main.a * _ReflectionOpacity * max(0.0, _ReflectionAlpha) * vFade;

                const half4 mask = SAMPLE_TEXTURE2D(_MaskTex, sampler_MaskTex, sampleUV);
                const half3 normalTS = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, sampleUV));

                SurfaceData2D surfaceData;
                InputData2D inputData;
                InitializeSurfaceData(saturate(reflRgb), saturate(alpha), mask, normalTS, surfaceData);
                InitializeInputData(sampleUV, input.lightingUV, inputData);

            #if defined(DEBUG_DISPLAY)
                SETUP_DEBUG_TEXTURE_DATA_2D_NO_TS(inputData, input.positionWS, input.positionCS, _MainTex);
                surfaceData.normalWS = input.normalWS;
            #endif

                half4 lit = CombinedShapeLightShared(surfaceData, inputData);
                // Keep reflections gently luminous under moonlight at night
                lit.rgb = lerp(lit.rgb, reflRgb * half3(0.55, 0.70, 0.95), night * 0.35);
                return lit;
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
                float _ReflectionAlpha;
                float _NightAmount;
                float _RippleAmp;
                float _RippleFreq;
                float _RippleSpeed;
                float _PixelScale;
                float _ReflectionOpacity;
                float _FadeStart;
                float _FadeEnd;
                half4 _DayTint;
                half4 _NightTint;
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
                half4 col = CommonUnlitFragment(input, input.color);
                col.rgb *= _DayTint.rgb;
                col.a *= _ReflectionOpacity * max(0.0, _ReflectionAlpha);
                return col;
            }
            ENDHLSL
        }
    }
}
