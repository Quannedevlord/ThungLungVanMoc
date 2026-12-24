Shader "ThungLungVanMoc/2D/CrystalLakeSurface"
{
    Properties
    {
        [HideInInspector][PerRendererData] _MainTex("Lake Data Mask (R=Depth, G=Foam, B=Stream, A=Interior)", 2D) = "white" {}
        [HideInInspector] _MaskTex("Mask", 2D) = "white" {}
        [HideInInspector] _NormalMap("Normal Map", 2D) = "bump" {}
        [MaterialToggle] _ZWrite("ZWrite", Float) = 0

        [HideInInspector] _Color("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _AlphaTex("External Alpha", 2D) = "white" {}
        [HideInInspector] _EnableExternalAlpha("Enable External Alpha", Float) = 0

        [Header(Daytime Crystal Water)]
        _ShallowColor("Shallow Water Tint", Color) = (0.36, 0.78, 0.84, 1.0)
        _DeepColor("Deep Water Tint", Color) = (0.11, 0.42, 0.60, 1.0)
        _ShallowAlpha("Shallow Transparency (Clear Rim)", Range(0.05, 0.85)) = 0.22
        _DeepAlpha("Deep Transparency (Basin Center)", Range(0.10, 0.90)) = 0.44
        _FlowSpeed("Ripple & Caustic Speed", Range(0.0, 3.0)) = 0.62
        _FlowDir("Directional Flow XY", Vector) = (0, 0, 0, 0)
        _PixelScale("Logical Pixels Per Unit", Float) = 32.0
        _CausticStrength("Sun Caustics Strength", Range(0.0, 1.0)) = 0.34
        _FoamStrength("Shoreline Foam Strength", Range(0.0, 1.0)) = 0.72
        _ShimmerStrength("Surface Sparkle Strength", Range(0.0, 1.0)) = 0.48

        [Header(Night Moonlight Reflection)]
        [PerRendererData] _NightAmount("Night Amount (0=Day, 1=Night)", Range(0.0, 1.0)) = 0.0
        _EnableMoonDisc("Draw Crescent Moon Disc", Float) = 1.0
        _NightShallowColor("Night Shallow Color", Color) = (0.10, 0.22, 0.42, 1.0)
        _NightDeepColor("Night Deep Color", Color) = (0.04, 0.09, 0.22, 1.0)
        _NightAlphaBoost("Night Alpha Boost", Range(0.0, 0.45)) = 0.18
        _MoonCenter("Reflected Moon World Pos (XY)", Vector) = (-24.6, 5.7, 0, 0)
        _MoonRadius("Reflected Moon Radius", Range(0.25, 2.0)) = 0.86
        _MoonColor("Moonlight Color", Color) = (0.94, 0.97, 1.0, 1.0)
        _MoonGlowColor("Moonlight Trail Tint", Color) = (0.64, 0.82, 1.0, 1.0)
        _MoonlightStrength("Moonlight Reflection Strength", Range(0.0, 2.0)) = 1.15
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

            float _GlobalNightAmount;
            float _GlobalSunsetAmount;
            float _GlobalMorningAmount;

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _ShallowColor;
                half4 _DeepColor;
                float _ShallowAlpha;
                float _DeepAlpha;
                float _FlowSpeed;
                float4 _FlowDir;
                float _PixelScale;
                float _CausticStrength;
                float _FoamStrength;
                float _ShimmerStrength;
                float _NightAmount;
                float _EnableMoonDisc;
                half4 _NightShallowColor;
                half4 _NightDeepColor;
                float _NightAlphaBoost;
                float4 _MoonCenter;
                float _MoonRadius;
                half4 _MoonColor;
                half4 _MoonGlowColor;
                float _MoonlightStrength;
            CBUFFER_END

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float FastLinearToSRGBChannel(float c)
            {
                return pow(saturate(c), 1.0 / 2.2);
            }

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
                half4 data = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                if (data.a <= 0.05)
                    return half4(0, 0, 0, 0);

                // Decode encoded data channels accurately in Linear color space
                float depth = FastLinearToSRGBChannel(data.r);
                float shoreProx = FastLinearToSRGBChannel(data.g);
                float streamMask = FastLinearToSRGBChannel(data.b);

                float px = max(_PixelScale, 8.0);
                float2 wp = floor(input.worldPos * px) / px;
                float t = _Time.y * _FlowSpeed;
                float night = saturate(max(_NightAmount, _GlobalNightAmount));
                float sunset = saturate(_GlobalSunsetAmount) * (1.0 - night * 0.7);
                float morning = saturate(_GlobalMorningAmount) * (1.0 - night);

                float flowLen = length(_FlowDir.xy);
                bool isDirectionalRiver = flowLen > 0.01;
                float2 flowDirN = isDirectionalRiver ? (_FlowDir.xy / flowLen) : float2(0.0, -1.0);
                float2 flowShift = _FlowDir.xy * t;

                // 1. Shallow-to-deep translucent water body (identical across lakes AND crystal rivers -> 0 seam!)
                half3 dayRgb = lerp(_ShallowColor.rgb, _DeepColor.rgb, smoothstep(0.04, 0.88, depth));
                dayRgb = lerp(dayRgb, half3(0.36, 0.82, 0.88), morning * 0.22);
                half3 sunsetRgb = lerp(half3(0.46, 0.62, 0.72), half3(0.24, 0.34, 0.56), smoothstep(0.05, 0.90, depth));
                dayRgb = lerp(dayRgb, sunsetRgb, sunset * 0.62);
                half3 nightRgb = lerp(_NightShallowColor.rgb, _NightDeepColor.rgb, smoothstep(0.04, 0.88, depth));
                half3 waterRgb = lerp(dayRgb, nightRgb, night);

                float baseAlpha = lerp(_ShallowAlpha, _DeepAlpha, smoothstep(0.02, 0.85, depth));
                baseAlpha = saturate(baseAlpha + night * _NightAlphaBoost * lerp(0.55, 1.0, depth));

                // 2. Crisp pixel-snapped underwater sun caustics (drifts gently downstream on rivers!)
                float2 cwp = wp - flowShift * 0.72;
                float c1 = sin(cwp.x * 5.2 + cwp.y * 3.8 + t * 2.1) * sin(cwp.x * 3.6 - cwp.y * 5.4 - t * 1.6);
                float c2 = sin(cwp.x * 7.5 - cwp.y * 4.2 + t * 1.4) * cos(cwp.x * 4.1 + cwp.y * 6.8 - t * 1.9);
                float caustic = smoothstep(0.42, 0.88, abs(c1 + c2 * 0.65));
                float causticMask = (1.0 - depth * 0.45) * (1.0 - night * 0.82);
                half3 causticTint = lerp(half3(0.32, 0.56, 0.54), half3(0.95, 0.58, 0.24), sunset * 0.72);
                waterRgb += causticTint * (caustic * _CausticStrength * causticMask);
                baseAlpha = saturate(baseAlpha + caustic * 0.08 * _CausticStrength * causticMask);

                // Soft golden sunset shimmer glints across the water during Chieu (keeps bed & fish crystal clear!)
                if (sunset > 0.01)
                {
                    float sWave = smoothstep(0.55, 0.96, sin(cwp.y * 14.0 + t * 2.8 + sin(cwp.x * 3.2) * 1.4));
                    float sBreak = smoothstep(0.25, 0.85, sin(cwp.x * 4.5 - t * 1.1) * 0.5 + 0.5);
                    waterRgb = lerp(waterRgb, half3(1.0, 0.78, 0.44), sWave * sBreak * sunset * 0.24 * smoothstep(0.06, 0.55, depth));
                }

                // 3. Delicate animated shoreline white pixel foam lapping the banks (matches seamlessly across lakes & rivers!)
                float lap = sin(t * 2.6 + wp.x * 3.2 - wp.y * 2.8) * 0.10;
                float foamSuppress = isDirectionalRiver ? 0.76 : (1.0 - streamMask * 0.35);
                float foamBand = smoothstep(0.68, 0.92, shoreProx + lap) * foamSuppress;
                float foamDither = step(0.38, Hash21(floor(wp * 24.0)));
                float foam = foamBand * lerp(0.55, 1.0, foamDither) * _FoamStrength;
                half3 foamColor = lerp(half3(0.92, 0.99, 1.0), half3(0.62, 0.78, 0.98), night);
                foamColor = lerp(foamColor, half3(1.0, 0.88, 0.72), sunset * 0.35);
                waterRgb = lerp(waterRgb, foamColor, foam * 0.64);
                baseAlpha = saturate(baseAlpha + foam * 0.26);

                // 4. Seamless translucent elongated current filaments (same crystal alpha on rivers & lake mouths -> ZERO seam, ZERO dots!)
                float flowWeight = isDirectionalRiver ? 1.0 : streamMask;
                float riverStreakEnergy = 0.0;
                if (flowWeight > 0.02)
                {
                    float along = dot(wp, flowDirN) - t * max(flowLen, 1.15) * 1.15;
                    float across = dot(wp, float2(-flowDirN.y, flowDirN.x));
                    float f1 = sin(across * 17.0 + sin(along * 2.2) * 1.6);
                    float f2 = sin(along * 3.1 - across * 4.0 + t * 0.6);
                    float streak = smoothstep(0.68, 0.96, f1 * 0.65 + f2 * 0.35);
                    float centerMask = smoothstep(0.03, 0.16, depth);
                    riverStreakEnergy = streak * flowWeight * centerMask;
                    half3 streakTint = lerp(half3(0.86, 0.98, 1.0), half3(1.0, 0.82, 0.48), sunset * 0.72);
                    streakTint = lerp(streakTint, half3(0.70, 0.84, 1.0), night);
                    waterRgb = lerp(waterRgb, streakTint, riverStreakEnergy * 0.24);
                    baseAlpha = saturate(baseAlpha + riverStreakEnergy * 0.07);
                }

                // 5. Delicate 1-2px twinkling sunlit sparkles (diamond kernel -> zero chunky squares!)
                float glintFreq = 3.2;
                float2 glintWP = isDirectionalRiver ? (wp - flowShift * 0.35) : wp;
                float2 glintCell = floor(glintWP * glintFreq);
                float2 glintLocal = frac(glintWP * glintFreq) - 0.5;
                float gSeed = Hash21(glintCell);
                float gPulse = 0.5 + 0.5 * sin(t * 3.4 + gSeed * 43.2);
                float gDot = smoothstep(0.14, 0.03, abs(glintLocal.x) + abs(glintLocal.y));
                float dayGlint = step(0.84, gSeed) * smoothstep(0.55, 0.98, gPulse) * gDot * (1.0 - night * 0.85) * _ShimmerStrength;
                waterRgb = lerp(waterRgb, half3(0.96, 1.0, 1.0), dayGlint * 0.90);
                baseAlpha = saturate(baseAlpha + dayGlint * 0.42);

                // Run URP 2D lighting on the base water body first
                const half4 mask = SAMPLE_TEXTURE2D(_MaskTex, sampler_MaskTex, input.uv);
                const half3 normalTS = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, input.uv));
                SurfaceData2D surfaceData;
                InputData2D inputData;
                InitializeSurfaceData(saturate(waterRgb), saturate(baseAlpha), mask, normalTS, surfaceData);
                InitializeInputData(input.uv, input.lightingUV, inputData);

            #if defined(DEBUG_DISPLAY)
                SETUP_DEBUG_TEXTURE_DATA_2D_NO_TS(inputData, input.positionWS, input.positionCS, _MainTex);
                surfaceData.normalWS = input.normalWS;
            #endif

                half4 lit = CombinedShapeLightShared(surfaceData, inputData);

                // 6. Night Moonlight & Starlight Reflection (emissive over lit water so it glows vividly at midnight!)
                if (night > 0.005)
                {
                    float moonEnergy = 0.0;
                    half3 lunarCol = _MoonGlowColor.rgb;

                    if (_EnableMoonDisc > 0.5)
                    {
                        float moonWave = sin(wp.y * 16.0 + t * 3.6 + wp.x * 1.1) * 0.095
                                       + sin(wp.y * 27.0 - t * 4.8) * 0.045;
                        float2 mDelta = wp - _MoonCenter.xy;
                        // Apply horizontal pixel ripple to reflected moon disc
                        float2 ripDelta = float2(mDelta.x + moonWave, mDelta.y);
                        float r = max(_MoonRadius, 0.2);

                        // Crisp crescent moon silhouette (outer disc minus offset upper-right shadow disc)
                        float outerDisc = 1.0 - smoothstep(r * 0.86, r * 1.02, length(ripDelta));
                        float cutDisc = 1.0 - smoothstep(r * 0.72, r * 0.88, length(ripDelta - float2(r * 0.34, r * 0.16)));
                        float crescent = saturate(outerDisc - cutDisc * 0.92);

                        // Soft lunar halo around the moon reflection
                        float halo = exp(-dot(mDelta, mDelta) / (r * r * 3.8)) * 0.38;

                        // Shimmering broken silver-gold moonlight ripple path stretching below the moon
                        float belowMoon = smoothstep(0.25, -0.35, mDelta.y) * smoothstep(-3.6, -0.2, mDelta.y);
                        float trailWidth = lerp(r * 0.95, r * 1.75, saturate(-mDelta.y / 3.2));
                        float horizFalloff = exp(-(mDelta.x * mDelta.x) / max(0.08, trailWidth * trailWidth * 0.45));
                        float rippleBars = smoothstep(0.32, 0.82, sin(wp.y * 18.0 + t * 4.0 + sin(wp.x * 5.0) * 1.4));
                        float moonTrail = belowMoon * horizFalloff * rippleBars * 0.88;

                        moonEnergy = saturate(crescent * 1.15 + moonTrail * 0.82 + halo) * night * _MoonlightStrength;
                        lunarCol = lerp(_MoonGlowColor.rgb, _MoonColor.rgb, saturate(crescent + moonTrail * 0.55));
                    }

                    // Delicate 1-2px twinkling reflected stars scattered across dark night water (diamond/cross kernel!)
                    float starFreq = 2.4;
                    float2 starCell = floor(wp * starFreq);
                    float2 starLocal = frac(wp * starFreq) - 0.5;
                    float starSeed = Hash21(starCell + 17.3);
                    float2 starJitter = (float2(Hash21(starCell + 3.1), Hash21(starCell + 9.7)) - 0.5) * 0.48;
                    float2 sd = abs(starLocal - starJitter);
                    float starPin = smoothstep(0.095, 0.025, sd.x + sd.y);
                    float starCross = (smoothstep(0.14, 0.03, sd.x) * smoothstep(0.032, 0.01, sd.y))
                                    + (smoothstep(0.14, 0.03, sd.y) * smoothstep(0.032, 0.01, sd.x));
                    float starShape = saturate(starPin + starCross * 0.45);
                    float starPulse = 0.5 + 0.5 * sin(_Time.y * 2.8 + starSeed * 31.4);
                    float starDepthGate = isDirectionalRiver ? smoothstep(0.06, 0.22, depth) : smoothstep(0.12, 0.48, depth);
                    float star = step(0.76, starSeed) * smoothstep(0.25, 0.95, starPulse) * starShape * starDepthGate;

                    // Soft silvery lunar reflection along elongated flowing river ripples
                    float flowLunar = riverStreakEnergy * 0.11 * night;

                    // Deep midnight indigo reflection tone synchronized across lakes & crystal rivers!
                    half3 nightMoodWater = lerp(lit.rgb, waterRgb * half3(0.36, 0.48, 0.74), night * 0.80);
                    lit.rgb = saturate(nightMoodWater + lunarCol * moonEnergy + _MoonGlowColor.rgb * flowLunar + _MoonColor.rgb * (star * 0.95 * night));
                    lit.a = saturate(max(lit.a, saturate(moonEnergy * 0.92 + flowLunar * 0.55 + star * 0.72 * night)));
                }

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
                half4 _ShallowColor;
                half4 _DeepColor;
                float _ShallowAlpha;
                float _DeepAlpha;
                float _FlowSpeed;
                float4 _FlowDir;
                float _PixelScale;
                float _CausticStrength;
                float _FoamStrength;
                float _ShimmerStrength;
                float _NightAmount;
                float _EnableMoonDisc;
                half4 _NightShallowColor;
                half4 _NightDeepColor;
                float _NightAlphaBoost;
                float4 _MoonCenter;
                float _MoonRadius;
                half4 _MoonColor;
                half4 _MoonGlowColor;
                float _MoonlightStrength;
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
                half4 data = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                if (data.a <= 0.05) return half4(0, 0, 0, 0);
                float depth = pow(saturate(data.r), 1.0 / 2.2);
                half3 rgb = lerp(_ShallowColor.rgb, _DeepColor.rgb, depth);
                float a = lerp(_ShallowAlpha, _DeepAlpha, depth);
                return half4(rgb, a);
            }
            ENDHLSL
        }
    }
}
