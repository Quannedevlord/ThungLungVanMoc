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
        _FlowMode("Flow Mode (0=H, 1=V, 2=Waterfall, 3=Lake, 4=GrandFountain)", Float) = 0
        _FlowSpeed("Flow Speed", Range(0.0, 5.0)) = 1.0
        _PixelScale("Logical Pixels Per Unit", Float) = 32.0
        _ShimmerStrength("Shimmer Strength", Range(0.0, 1.0)) = 0.55
        _CrystalBedStrength("Crystal Riverbed Visibility", Range(0.0, 1.0)) = 0.78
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

            float _GlobalNightAmount;
            float _GlobalSunsetAmount;
            float _GlobalMorningAmount;

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _FlowMode;
                float _FlowSpeed;
                float _PixelScale;
                float _ShimmerStrength;
                float _CrystalBedStrength;
                float4 _LakeCenter;
            CBUFFER_END

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            half3 ApplyPixelWaterFlow(half3 rgb, float2 posWS, out half nightEmission)
            {
                nightEmission = 0.0h;
                // Convert Linear GPU sample to sRGB BEFORE hue check so 100% of water & crystal aqua pixels match accurately!
                float3 srgb = pow(max((float3)rgb, 1e-5), 1.0 / 2.2);
                // Strict water hue mask: grass banks (G>B), cliffs (R>=B), pink lotus (R>B), grey boulders stay 100% frozen!
                bool isWater = (srgb.b > srgb.r + 0.06) && (srgb.b >= srgb.g * 0.88) && (srgb.b > 0.30);
                bool isFoam = (srgb.r > 0.78) && (srgb.g > 0.86) && (srgb.b > 0.90) && (srgb.b >= srgb.r - 0.02);
                if (!isWater && !isFoam)
                    return rgb;

                // Snap to logical 32px/unit art grid so riverbed pebbles, caustics, and sparkles match SpiritLake_West_Crystal!
                float px = max(_PixelScale, 8.0);
                float2 wp = floor(posWS * px) / px;
                float t = _Time.y * _FlowSpeed;
                float night = saturate(_GlobalNightAmount);
                float sunset = saturate(_GlobalSunsetAmount) * (1.0 - night * 0.7);
                float morning = saturate(_GlobalMorningAmount) * (1.0 - night);

                half3 outRgb = rgb;
                bool isWaterfall = (_FlowMode >= 1.5 && _FlowMode < 2.5);
                bool isGrandFountain = (_FlowMode >= 3.5);

                if (isWater && isGrandFountain)
                {
                    // Clean crystal fountain water (preserves hand-crafted turquoise depth, zero muddy riverbed silt!)
                    float luma = dot(srgb, float3(0.299, 0.587, 0.114));
                    float shade = saturate((luma - 0.24) / 0.62);
                    half3 dayFnt = lerp(half3(0.08, 0.36, 0.58), half3(0.36, 0.85, 0.94), shade);
                    dayFnt = lerp(dayFnt, half3(0.40, 0.88, 0.92), morning * 0.20);
                    half3 sunsetFnt = lerp(half3(0.34, 0.32, 0.52), half3(0.96, 0.64, 0.38), shade);
                    dayFnt = lerp(dayFnt, sunsetFnt, sunset * 0.52);
                    half3 nightFnt = lerp(half3(0.10, 0.22, 0.44), half3(0.34, 0.58, 0.88), shade);
                    outRgb = lerp(dayFnt, nightFnt, night);

                    // Subtle animated crystal caustics across the sunlit lower pool
                    float c1 = sin(wp.x * 5.8 + wp.y * 4.4 + t * 2.2) * sin(wp.x * 4.1 - wp.y * 6.0 - t * 1.7);
                    float caustic = smoothstep(0.50, 0.92, abs(c1)) * (1.0 - night * 0.78);
                    half3 cTint = lerp(half3(0.24, 0.46, 0.50), half3(0.92, 0.56, 0.24), sunset * 0.72);
                    outRgb += cTint * (caustic * 0.24);
                }
                else if (isWater && isWaterfall)
                {
                    // Aerated crystal waterfall cascade synchronized to CrystalLakeSurface across Sang / Trua / Chieu / Toi!
                    float luma = dot(srgb, float3(0.299, 0.587, 0.114));
                    float shade = saturate((luma - 0.32) / 0.55);
                    half3 dayFall = lerp(half3(0.11, 0.44, 0.64), half3(0.36, 0.84, 0.92), shade);
                    dayFall = lerp(dayFall, half3(0.38, 0.86, 0.90), morning * 0.18);
                    half3 sunsetFall = lerp(half3(0.42, 0.36, 0.52), half3(0.94, 0.64, 0.38), shade);
                    dayFall = lerp(dayFall, sunsetFall, sunset * 0.52);
                    half3 nightFall = lerp(half3(0.14, 0.26, 0.50), half3(0.34, 0.54, 0.84), shade);
                    outRgb = lerp(dayFall, nightFall, night);
                }
                else if (isWater && _CrystalBedStrength > 0.01)
                {
                    float luma = dot(srgb, float3(0.299, 0.587, 0.114));
                    float depth = saturate(1.0 - smoothstep(0.24, 0.72, luma));

                    // Synthesize 32px pixel-art submerged riverbed (warm sand rim -> mossy gravel & smooth river pebbles!)
                    float2 bedCell = floor(wp * 16.0);
                    float bNoise = Hash21(bedCell);
                    float2 stoneCell = floor(wp * 5.5);
                    float2 stoneLoc = frac(wp * 5.5) - 0.5;
                    float stoneSeed = Hash21(stoneCell + 19.7);
                    float stoneShape = step(0.62, stoneSeed) * smoothstep(0.32, 0.12, length(stoneLoc * float2(1.0, 1.3)));

                    half3 sandCol = half3(0.46, 0.33, 0.17);
                    half3 siltCol = half3(0.15, 0.21, 0.17);
                    half3 deepBed = half3(0.06, 0.13, 0.16);
                    half3 bedRgb = lerp(sandCol, lerp(siltCol, deepBed, smoothstep(0.35, 0.95, depth)), smoothstep(0.05, 0.65, depth));
                    bedRgb *= (0.86 + 0.28 * bNoise);
                    half3 pebbleCol = lerp(half3(0.26, 0.28, 0.27), half3(0.42, 0.40, 0.34), step(0.80, stoneSeed));
                    bedRgb = lerp(bedRgb, pebbleCol, stoneShape * 0.68);
                    bedRgb = lerp(bedRgb, bedRgb * half3(0.34, 0.46, 0.72), night);

                    // Translucent crystal water overlay matching SpiritLake_West_Crystal!
                    half3 dayWater = lerp(half3(0.24, 0.78, 0.88), half3(0.10, 0.48, 0.72), depth);
                    dayWater = lerp(dayWater, half3(0.34, 0.80, 0.86), morning * 0.24);
                    dayWater = lerp(dayWater, lerp(half3(0.86, 0.52, 0.30), half3(0.38, 0.34, 0.52), depth), sunset * 0.58);
                    half3 nightWater = lerp(half3(0.10, 0.22, 0.42), half3(0.04, 0.09, 0.22), depth);
                    half3 waterTint = lerp(dayWater, nightWater, night);

                    float waterAlpha = lerp(0.34, 0.54, depth) + night * 0.14;
                    half3 crystalRgb = lerp(bedRgb, waterTint, saturate(waterAlpha));

                    float c1 = sin(wp.x * 5.2 + wp.y * 3.8 + t * 2.1) * sin(wp.x * 3.6 - wp.y * 5.4 - t * 1.6);
                    float caustic = smoothstep(0.46, 0.90, abs(c1)) * (1.0 - night * 0.82);
                    half3 cTint = lerp(half3(0.26, 0.46, 0.48), half3(0.92, 0.56, 0.24), sunset * 0.7);
                    crystalRgb += cTint * (caustic * 0.32);

                    outRgb = lerp(outRgb, crystalRgb, _CrystalBedStrength);
                }
                else if (isFoam)
                {
                    outRgb = lerp(outRgb, half3(1.0, 0.86, 0.72), sunset * 0.35);
                    outRgb = lerp(outRgb, half3(0.58, 0.74, 0.96), night * 0.65);
                }

                // Delicate 1-2px diamond sparkles (no chunky squares!)
                float glintFreq = 3.2;
                float2 gCell = floor(wp * glintFreq);
                float2 gLoc = frac(wp * glintFreq) - 0.5;
                float gSeed = Hash21(gCell + 7.1);
                float gDot = smoothstep(0.14, 0.03, abs(gLoc.x) + abs(gLoc.y));
                float gPulse = 0.5 + 0.5 * sin(t * 3.8 + gSeed * 39.0);
                float spark = step(0.82, gSeed) * smoothstep(0.52, 0.98, gPulse) * gDot;

                half3 highlightCol = lerp(half3(0.94, 0.99, 1.0), half3(1.0, 0.82, 0.52), sunset * 0.78);
                highlightCol = lerp(highlightCol, half3(0.84, 0.93, 1.0), night);

                if (_FlowMode < 0.5)
                {
                    float u = wp.x - t * 1.45;
                    float wave1 = sin(u * 6.5 + wp.y * 9.0);
                    float wave2 = sin((wp.x - t * 2.15) * 11.0 - wp.y * 7.0);
                    float band = (wave1 * 0.6 + wave2 * 0.4);
                    outRgb += half3(0.02, 0.06, 0.08) * (band * _ShimmerStrength * (1.0 - night * 0.5));
                    outRgb = lerp(outRgb, highlightCol, (smoothstep(0.58, 0.95, band) * 0.28 + spark * 0.82) * _ShimmerStrength);
                    nightEmission = (smoothstep(0.45, 0.95, band) * 0.14 + spark * 0.55) * night;
                }
                else if (_FlowMode < 1.5)
                {
                    float u = wp.y + t * 1.55;
                    float wave1 = sin(u * 6.5 + wp.x * 9.0);
                    float wave2 = sin((wp.y + t * 2.25) * 11.0 - wp.x * 7.0);
                    float band = (wave1 * 0.6 + wave2 * 0.4);
                    outRgb += half3(0.02, 0.06, 0.08) * (band * _ShimmerStrength * (1.0 - night * 0.5));
                    outRgb = lerp(outRgb, highlightCol, (smoothstep(0.58, 0.95, band) * 0.28 + spark * 0.82) * _ShimmerStrength);
                    nightEmission = (smoothstep(0.45, 0.95, band) * 0.14 + spark * 0.55) * night;
                }
                else if (_FlowMode < 2.5)
                {
                    float yScroll = wp.y + t * 2.6;
                    float xStreak = sin(wp.x * 26.0) * 0.5 + 0.5;
                    float tumble = sin(yScroll * 16.0 + xStreak * 4.5);
                    float streakMask = smoothstep(0.30, 0.85, tumble * xStreak);
                    float foamPulse = 0.5 + 0.5 * sin(yScroll * 20.0 + wp.x * 14.0);
                    if (isFoam)
                    {
                        half3 fLo = lerp(half3(0.76, 0.92, 0.96), half3(0.46, 0.62, 0.86), night);
                        half3 fHi = lerp(half3(0.98, 1.0, 1.0), half3(0.84, 0.92, 1.0), night);
                        outRgb = lerp(fLo, fHi, foamPulse);
                        nightEmission = 0.22 * foamPulse * night;
                    }
                    else
                    {
                        outRgb = lerp(outRgb, highlightCol, streakMask * 0.58 * _ShimmerStrength);
                        outRgb += half3(0.0, 0.04, 0.06) * (tumble * 0.40 * _ShimmerStrength);
                        nightEmission = streakMask * 0.18 * night;
                    }
                }
                else if (_FlowMode < 3.5)
                {
                    float d = length(wp - _LakeCenter.xy);
                    float ring = sin(d * 10.0 - t * 2.8);
                    float crest = smoothstep(0.58, 0.98, ring) * (1.0 - saturate(d / 1.45));
                    outRgb += half3(0.06, 0.12, 0.14) * (crest * _ShimmerStrength);
                    outRgb = lerp(outRgb, highlightCol, (crest * 0.42 + spark * 0.78) * _ShimmerStrength);
                    nightEmission = (crest * 0.28 + spark * 0.65) * night;
                }
                else
                {
                    // Mode 4: Grand 3-Tier Plaza Fountain — elliptical basin ripples + downward pouring waterfall streaks!
                    float2 delta = wp - _LakeCenter.xy;
                    float ellipDist = length(float2(delta.x, delta.y * 1.85));
                    float fallBlend = smoothstep(0.18, 0.62, delta.y);

                    // Elliptical outward ripples across the wide lower octagonal basin
                    float ring = sin(ellipDist * 9.5 - t * 3.0);
                    float crest = smoothstep(0.54, 0.96, ring) * (1.0 - saturate(ellipDist / 1.95));

                    // Crisp downward cascading flow streaks on upper water arcs & overflow sheets
                    float yScroll = wp.y + t * 2.55;
                    float xStreak = sin(wp.x * 24.0) * 0.5 + 0.5;
                    float tumble = sin(yScroll * 15.0 + xStreak * 4.2);
                    float streakMask = smoothstep(0.28, 0.86, tumble * xStreak);
                    float foamPulse = 0.5 + 0.5 * sin(yScroll * 18.0 + wp.x * 12.0);

                    if (isFoam)
                    {
                        half3 fLo = lerp(half3(0.80, 0.94, 0.98), half3(0.50, 0.68, 0.90), night);
                        half3 fHi = lerp(half3(0.99, 1.0, 1.0), half3(0.88, 0.95, 1.0), night);
                        fHi = lerp(fHi, half3(1.0, 0.88, 0.72), sunset * 0.35);
                        outRgb = lerp(fLo, fHi, foamPulse);
                        nightEmission = (0.20 + 0.24 * foamPulse) * night;
                    }
                    else
                    {
                        float poolHl = (crest * 0.44 + spark * 0.78) * (1.0 - fallBlend * 0.55);
                        float fallHl = (streakMask * 0.56 + spark * 0.45) * fallBlend;
                        outRgb += half3(0.05, 0.11, 0.14) * ((crest * (1.0 - fallBlend) + tumble * 0.30 * fallBlend) * _ShimmerStrength);
                        outRgb = lerp(outRgb, highlightCol, saturate(poolHl + fallHl) * _ShimmerStrength);
                        nightEmission = (crest * 0.26 * (1.0 - fallBlend) + streakMask * 0.24 * fallBlend + spark * 0.58) * night;
                    }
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
                half nightEmit;
                main.rgb = ApplyPixelWaterFlow(main.rgb, input.flowWS, nightEmit);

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
                lit.rgb = saturate(lit.rgb + half3(0.62, 0.80, 1.0) * nightEmit);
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
                float _FlowMode;
                float _FlowSpeed;
                float _PixelScale;
                float _ShimmerStrength;
                float _CrystalBedStrength;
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
                float _CrystalBedStrength;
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
                float3 srgb = pow(max((float3)col.rgb, 1e-5), 1.0 / 2.2);
                bool isWater = (srgb.b > srgb.r + 0.06) && (srgb.b >= srgb.g * 0.88) && (srgb.b > 0.30);
                bool isFoam = (srgb.r > 0.78) && (srgb.g > 0.86) && (srgb.b > 0.90) && (srgb.b >= srgb.r - 0.02);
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
