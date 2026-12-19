Shader "ThungLungVanMoc/2D/Sprite-Lit-EmissiveFire"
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

        [Header(Emissive Mode)]
        _EmissiveMode("Emissive Mode", Float) = 0
        _EmissionBoost("Emission Brightness Boost", Range(0.0, 2.5)) = 0.95
        _FlickerSpeed("Flicker Speed", Range(0.5, 16.0)) = 9.5
        _SpriteUVRect("Sprite UV Rect", Vector) = (0, 0, 1, 1)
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
                float2 baseWS : TEXCOORD5;
                float2 posWS : TEXCOORD6;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Lit2DCommon.hlsl"

            float4 _MainTex_TexelSize;

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _EmissiveMode;
                float _EmissionBoost;
                float _FlickerSpeed;
                float4 _SpriteUVRect;
            CBUFFER_END

            half IsFlamePixel(half3 c)
            {
                // Matches FLM_CORE/MID/OUT strictly (stones are neutral grey, logs are darker brown).
                bool isHot = (c.r > 0.72h) && (c.g > 0.30h) && (c.r > c.b + 0.30h);
                return isHot ? 1.0h : 0.0h;
            }

            half IsWindowGlassPixel(half3 c)
            {
                // Convert Linear sample to sRGB so swatch matching is exact under Linear color space (m_ActiveColorSpace=1).
                #if defined(UNITY_COLORSPACE_GAMMA)
                    float3 srgb = c;
                #else
                    float3 srgb = pow(max((float3)c, 1e-5), 1.0 / 2.2);
                #endif
                // Exact lit window/lantern swatches from chapter1_moc_khe_village_64px.png:
                //   WIN_CORE (255,246,196), WIN_GLOW (248,202,98), WIN_AMB (208,136,58)
                // Tight threshold (0.042) strictly rejects straw thatch (244,214,134; dist>=0.15) & plaster (246,234,206; dist>=0.07).
                const float3 winCore = float3(255.0, 246.0, 196.0) / 255.0;
                const float3 winGlow = float3(248.0, 202.0,  98.0) / 255.0;
                const float3 winAmb  = float3(208.0, 136.0,  58.0) / 255.0;
                float d = min(distance(srgb, winCore), min(distance(srgb, winGlow), distance(srgb, winAmb)));
                return (d < 0.042) ? 1.0h : 0.0h;
            }

            Varyings LitVertex(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SKINNED_VERTEX_COMPUTE(input);
                SetUpSpriteInstanceProperties();
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformObjectToHClip(input.positionOS);
                o.uv = input.uv;
                o.color = input.color * _Color * unity_SpriteColor;
                o.baseWS = TransformObjectToWorld(float3(0, 0, 0)).xy;
                o.posWS = TransformObjectToWorld(input.positionOS).xy;
                #if defined(DEBUG_DISPLAY)
                o.positionWS = TransformObjectToWorld(input.positionOS);
                #endif
                o.lightingUV = half2(ComputeScreenPos(o.positionCS / o.positionCS.w).xy);
                return o;
            }

            half4 LitFragment(Varyings input) : SV_Target
            {
                float2 uvMin = _SpriteUVRect.xy;
                float2 uvMax = _SpriteUVRect.zw;
                float2 uv = input.uv;

                half4 main = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
                half4 mask = SAMPLE_TEXTURE2D(_MaskTex, sampler_MainTex, uv);
                float emissiveMask = 0.0;
                half3 emissiveTint = half3(0, 0, 0);

                if (_EmissiveMode < 0.5)
                {
                    // Animated pixel-snapped burning flame (stones & firewood stay 100% static!)
                    float relY = saturate((uv.y - uvMin.y) / max(1e-5, uvMax.y - uvMin.y));
                    float flameZone = smoothstep(0.26, 0.36, relY);

                    // Sample shifted flame pixel snapped to logical 2-texel art grid (64px sheet = 2px/logical px)
                    float t = _Time.y * _FlickerSpeed;
                    float swayPx = round((sin(t + relY * 9.0) * 0.72 + sin(t * 1.73 - relY * 14.0) * 0.55) * flameZone) * 2.0;
                    float liftPx = round((sin(t * 1.25 + (uv.x - uvMin.x) * 900.0) * 0.5 + 0.5) * flameZone * 1.35) * 2.0;

                    float2 shiftedUV = clamp(uv - float2(swayPx, liftPx) * _MainTex_TexelSize.xy, uvMin, uvMax);
                    half4 shifted = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, shiftedUV);

                    // Only replace pixels inside the flame zone with valid flame pixels (preserve stones below!)
                    if (flameZone > 0.01 && (IsFlamePixel(shifted.rgb) > 0.5 || IsFlamePixel(main.rgb) > 0.5))
                    {
                        bool useShifted = (shifted.a > 0.5h && IsFlamePixel(shifted.rgb) > 0.5);
                        if (useShifted)
                        {
                            main = shifted;
                        }
                        else if (IsFlamePixel(main.rgb) > 0.5)
                        {
                            // Keep rising tip breathing cleanly without punching holes in core
                            float flickerCut = 0.5 + 0.5 * sin(t * 1.85 + relY * 12.0);
                            if (relY > 0.70 && flickerCut > 0.72) main.a = 0.0h;
                        }

                        if (main.a > 0.5h && IsFlamePixel(main.rgb) > 0.5)
                        {
                            float pulse = 0.78 + 0.22 * sin(t * 1.3) + 0.14 * sin(t * 2.41 + 1.2);
                            emissiveMask = saturate(pulse);
                            emissiveTint = main.rgb * half3(1.18h, 1.04h, 0.78h) * (half)(_EmissionBoost * pulse);
                        }
                    }
                }
                else
                {
                    // Warm breathing emissive glow strictly on lit amber windows & lantern panes
                    if (main.a > 0.5h && IsWindowGlassPixel(main.rgb) > 0.5)
                    {
                        float seed = input.baseWS.x * 1.37 + input.baseWS.y * 0.91;
                        float breath = 0.88 + 0.12 * sin(_Time.y * 2.4 + seed) + 0.05 * sin(_Time.y * 5.7 + seed * 2.1);
                        emissiveMask = 1.0;
                        emissiveTint = main.rgb * half3(1.22h, 1.06h, 0.72h) * (half)(_EmissionBoost * breath);
                    }
                }

                main *= input.color;

                SurfaceData2D surfaceData;
                InputData2D inputData;
                InitializeSurfaceData(main.rgb, main.a, mask, surfaceData);
                InitializeInputData(uv, input.lightingUV, inputData);
                half4 lit = CombinedShapeLightShared(surfaceData, inputData);

                // Blend emissive flame/window directly over lit result so fires & lamp panes stay bright even under clouds!
                if (emissiveMask > 0.01)
                {
                    lit.rgb = max(lit.rgb, main.rgb) + emissiveTint * 0.55h * (half)emissiveMask;
                }
                return lit;
            }
            ENDHLSL
        }
    }
}
