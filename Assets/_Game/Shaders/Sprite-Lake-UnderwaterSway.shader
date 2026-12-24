Shader "ThungLungVanMoc/2D/LakeUnderwaterSway"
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

        [Header(Underwater Current Sway)]
        _SwayAmp("Sway Amplitude (World Units)", Range(0.0, 0.15)) = 0.048
        _SwaySpeed("Sway Speed", Range(0.1, 4.0)) = 1.35
        _PixelScale("Logical Pixels Per Unit", Float) = 32.0
        _UnderwaterTint("Underwater Tint", Color) = (0.76, 0.94, 0.96, 0.92)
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
                float2 swayOriginWS : TEXCOORD5;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Lit2DCommon.hlsl"

            float4 _MainTex_TexelSize;

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float4 _SpriteUVRect;
                float _SwayAmp;
                float _SwaySpeed;
                float _PixelScale;
                half4 _UnderwaterTint;
            CBUFFER_END

            Varyings LitVertex(Attributes input)
            {
                UNITY_SKINNED_VERTEX_COMPUTE(input);
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);

                float3 originWS = TransformObjectToWorld(float3(0.0, 0.0, 0.0));
                Varyings o = CommonLitVertex(input);
                o.color = input.color * _Color * unity_SpriteColor;
                o.swayOriginWS = originWS.xy;
                return o;
            }

            half4 LitFragment(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                float uMin = _SpriteUVRect.x;
                float vMin = _SpriteUVRect.y;
                float uMax = max(_SpriteUVRect.z, uMin + 1e-5);
                float vMax = max(_SpriteUVRect.w, vMin + 1e-5);

                // Root pinned at bottom (relY = 0), fronds sway gently in underwater current
                float relY = saturate((uv.y - vMin) / (vMax - vMin));
                float bendMask = smoothstep(0.08, 0.95, relY);

                float phase = input.swayOriginWS.x * 1.7 + input.swayOriginWS.y * 1.1;
                float wave = sin(_Time.y * _SwaySpeed + phase + relY * 3.1) * 0.72
                           + sin(_Time.y * _SwaySpeed * 1.7 - phase * 0.6 + relY * 5.0) * 0.28;

                // Quantize shift to logical 32px pixel steps to stay razor-crisp pixel art
                float px = max(_PixelScale, 8.0);
                float shiftUnits = round(wave * bendMask * _SwayAmp * px) / px;
                float uvSpanX = uMax - uMin;
                // Sprite is 1 unit wide (64px @ 64PPU), so shift in UV = shiftUnits * uvSpanX
                float shiftedU = uv.x - shiftUnits * uvSpanX;

                // Clip cleanly at sprite rect bounds so neighboring atlas frames never bleed
                if (shiftedU < uMin || shiftedU > uMax)
                    return half4(0, 0, 0, 0);

                float2 sampleUV = float2(shiftedU, uv.y);
                half4 main = input.color * SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, sampleUV);
                main.rgb *= _UnderwaterTint.rgb;
                main.a *= _UnderwaterTint.a;

                const half4 mask = SAMPLE_TEXTURE2D(_MaskTex, sampler_MaskTex, sampleUV);
                const half3 normalTS = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, sampleUV));

                SurfaceData2D surfaceData;
                InputData2D inputData;
                InitializeSurfaceData(main.rgb, main.a, mask, normalTS, surfaceData);
                InitializeInputData(sampleUV, input.lightingUV, inputData);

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

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float4 _SpriteUVRect;
                float _SwayAmp;
                float _SwaySpeed;
                float _PixelScale;
                half4 _UnderwaterTint;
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
                col.rgb *= _UnderwaterTint.rgb;
                col.a *= _UnderwaterTint.a;
                return col;
            }
            ENDHLSL
        }
    }
}
