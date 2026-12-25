Shader "ThungLungVanMoc/2D/PixelProjectedShadow"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _ShadowColor ("Shadow Tint Color", Color) = (0.14, 0.26, 0.28, 1.0)
        _ShadowIntensity ("Shadow Intensity", Range(0.0, 1.0)) = 0.78
        _SkewX ("Horizontal Skew (per unit height)", Range(-2.5, 2.5)) = 0.61
        _ShadowScaleY ("Vertical Projection Scale", Range(-1.5, 1.5)) = -0.30
        _BaseSoftness ("Base Softness (world units)", Range(0.0, 0.20)) = 0.020
        _TipSoftness ("Tip Softness (world units)", Range(0.0, 0.30)) = 0.095
        _TipFade ("Tip Fade Amount", Range(0.0, 0.90)) = 0.22
        _AlphaCutoff ("Source Silhouette Cutoff", Range(0.05, 0.95)) = 0.68
        _PadWorld ("Quad Blur Margin (world units)", Range(0.02, 0.50)) = 0.24
        _DappledStrength ("Foliage Sunlight Dapple Strength", Range(0.0, 1.0)) = 0.86
        _DappledScale ("Foliage Dapple Noise Scale", Range(0.5, 8.0)) = 3.8
        _ShadowSwayStrength ("Foliage Shadow Sway", Range(0.0, 0.15)) = 0.045

        [HideInInspector] _SpriteUVRect ("Sprite UV Rect", Vector) = (0, 0, 1, 1)
        [HideInInspector] _SpriteLocalBounds ("Sprite Local Bounds", Vector) = (-0.5, 0, 0.5, 1)
        [HideInInspector] _GroundOffset ("Ground Offset Y", Float) = 0.0
        [HideInInspector] _GlobalFlipSign ("Global Scale X Sign", Float) = 1.0
        [HideInInspector] _FixedWallOffset ("Fixed Wall Offset (x,y,enabled,0)", Vector) = (0, 0, 0, 0)
        [HideInInspector] _IsFoliage ("Is Foliage Shadow (0/1)", Float) = 0.0
        [HideInInspector] _IsGroundHugger ("Is Low Bush/Rock Shadow (0/1)", Float) = 0.0
        [HideInInspector] _MaxShadowHeight01 ("Max Silhouette Height Ratio (0..1)", Range(0.05, 1.0)) = 1.0
        [HideInInspector] _ExcludeFirePixels ("Exclude Emissive Fire/Lantern Pixels (0/1)", Float) = 0.0
        [HideInInspector] _FireLightAtten ("Self-Lit Fire Softening & Night Fade (0..1)", Range(0.0, 1.0)) = 0.0
        [HideInInspector] _Color ("Tint", Color) = (1, 1, 1, 1)
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1, 1, 1, 1)
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "CanUseSpriteAtlas" = "True"
            "DisableBatching" = "True"
        }

        // True Multiply blend that leaves destination alpha untouched.
        Blend DstColor Zero, Zero One
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            #pragma vertex ShadowVertex
            #pragma fragment ShadowFragment
            #pragma multi_compile_instancing
            #pragma multi_compile _ SKINNED_SPRITE

            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color : COLOR;
                UNITY_SKINNED_VERTEX_INPUTS
            };

            struct Varyings
            {
                COMMON_2D_OUTPUTS_SHARED
                float height01 : TEXCOORD1;
                float2 posWS   : TEXCOORD2;
                half4 color    : COLOR;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _ShadowColor;
                float4 _SpriteUVRect;
                float4 _SpriteLocalBounds;
                half _ShadowIntensity;
                float _SkewX;
                float _ShadowScaleY;
                float _BaseSoftness;
                float _TipSoftness;
                half _TipFade;
                half _AlphaCutoff;
                float _PadWorld;
                float _DappledStrength;
                float _DappledScale;
                float _ShadowSwayStrength;
                float _GroundOffset;
                float _GlobalFlipSign;
                float4 _FixedWallOffset;
                float _IsFoliage;
                float _IsGroundHugger;
                float _MaxShadowHeight01;
                float _ExcludeFirePixels;
                float _FireLightAtten;
            CBUFFER_END

            // Global night factor driven by GameTimeOfDayManager (0 = Day, 1 = Night)
            float _GlobalNightAmount;

            float Hash21(float2 p)
            {
                p = frac(p * float2(127.1, 311.7));
                p += dot(p, p + 34.53);
                return frac(p.x * p.y);
            }

            float ValueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = Hash21(i);
                float b = Hash21(i + float2(1.0, 0.0));
                float c = Hash21(i + float2(0.0, 1.0));
                float d = Hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float FoliageDapple(float2 uvLocal, float2 posWS, float h01)
            {
                // Multi-scale organic sunlight holes filtering through 3D leaf clusters (swaying gently with wind)
                float2 wind = float2(sin(_Time.y * 1.15 + posWS.x * 0.5), cos(_Time.y * 0.90 + posWS.y * 0.4)) * 0.08;
                float2 p = posWS * _DappledScale + wind;
                float n1 = ValueNoise(p);
                float n2 = ValueNoise(p * 2.15 + float2(4.7, 9.2) - wind * 1.3);
                float combined = n1 * 0.62 + n2 * 0.38;
                // Keep inner core & trunk roots thick/dark; punch bright distinct dappled sunlight spots in mid & outer canopy!
                float canopyZone = smoothstep(0.18, 0.45, h01);
                float spots = smoothstep(0.49, 0.67, combined);
                return spots * canopyZone;
            }

            half IsEmissiveFireOrLantern(half3 linearRgb)
            {
                #if defined(UNITY_COLORSPACE_GAMMA)
                    float3 srgb = (float3)linearRgb;
                #else
                    float3 srgb = pow(max((float3)linearRgb, 1e-5), 1.0 / 2.2);
                #endif

                // Bright burning flames (yellow/orange/white-hot cores — strictly rejects wood, stone, brick, iron)
                bool isFlame = (srgb.r > 0.80) && (srgb.g > 0.40) && ((srgb.r - srgb.b) > 0.30);
                // Glowing warm lantern glass panes (matches exact lantern glass palette in village atlas)
                const float3 winCore = float3(255.0, 246.0, 196.0) / 255.0;
                const float3 winGlow = float3(248.0, 202.0,  98.0) / 255.0;
                bool isLanternGlass = min(distance(srgb, winCore), distance(srgb, winGlow)) < 0.065;
                return (isFlame || isLanternGlass) ? 1.0h : 0.0h;
            }

            half SampleSilhouette(float2 sampleUV, float uvGroundMinV, float uvMaxClipV)
            {
                half inside = step(_SpriteUVRect.x, sampleUV.x) * step(sampleUV.x, _SpriteUVRect.z)
                            * step(uvGroundMinV, sampleUV.y) * step(sampleUV.y, uvMaxClipV);
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, clamp(sampleUV, _SpriteUVRect.xy, _SpriteUVRect.zw));
                // Smooth cutoff ignores baked translucent grey ovals (~0.45-0.57 alpha) inside art assets.
                half silhouette = smoothstep(_AlphaCutoff - 0.08h, _AlphaCutoff + 0.08h, tex.a);
                if (_ExcludeFirePixels > 0.5 && silhouette > 0.01h)
                {
                    silhouette *= (1.0h - IsEmissiveFireOrLantern(tex.rgb));
                }
                return silhouette * inside;
            }

            Varyings ShadowVertex(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SKINNED_VERTEX_COMPUTE(input);
                SetUpSpriteInstanceProperties();
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                float2 uvCenter = 0.5 * (_SpriteUVRect.xy + _SpriteUVRect.zw);
                float2 uvSpan = max(float2(1e-5, 1e-5), _SpriteUVRect.zw - _SpriteUVRect.xy);
                float2 spriteSize = max(float2(1e-4, 1e-4), _SpriteLocalBounds.zw - _SpriteLocalBounds.xy);

                // Expand quad outward in unflipped sprite space so blurred shadow edges are never clipped.
                float2 cornerDir = sign(input.uv - uvCenter);
                float2 uvPad = (_PadWorld / spriteSize) * uvSpan;
                o.uv = input.uv + cornerDir * uvPad;

                float3 pos = input.positionOS;
                pos.xy += cornerDir * _PadWorld;
                pos = UnityFlipSprite(pos, unity_SpriteProps.xy);

                float height = pos.y - _GroundOffset;
                float totalH = max(0.05, _SpriteLocalBounds.w - _GroundOffset);
                o.height01 = saturate(height / totalH);

                if (_FixedWallOffset.z > 0.5)
                {
                    // Vertical wall/fence runs shift parallel cleanly instead of shearing per segment
                    pos.xy += _FixedWallOffset.xy;
                    o.height01 = 0.35;
                }
                else if (_IsGroundHugger > 0.5)
                {
                    // Ground-hugging soft directional shadow for low rounded bushes, rocks & stone campfire rings.
                    float3 baseWS = TransformObjectToWorld(float3(0.0, _GroundOffset, 0.0));
                    float sway = sin(_Time.y * 1.35 + baseWS.x * 0.65 + baseWS.y * 0.35) * (_ShadowSwayStrength * 0.30) * o.height01 * _IsFoliage;
                    float dirX = _SkewX * _GlobalFlipSign;
                    float dirY = _ShadowScaleY;
                    // Compact tight cast for clipped stone rings (_MaxShadowHeight01 in 0.05..0.98) vs rounded bushes/rocks
                    float isClippedRing = step(0.01, _MaxShadowHeight01) * step(_MaxShadowHeight01, 0.98);
                    float hugScale = lerp(1.0, 0.55, isClippedRing);
                    // At night, self-lit campfires pull their shadow inward into a cozy radial stone rim under the ring
                    float nightPull = 1.0 - saturate(_GlobalNightAmount) * _FireLightAtten * 0.65;
                    float shiftScale = hugScale * nightPull;
                    pos.x += dirX * (totalH * 0.06 * shiftScale + height * 0.34 * shiftScale) + sway;
                    pos.y = _GroundOffset + height * lerp(0.56, 0.44, isClippedRing) + dirY * (totalH * 0.16 * shiftScale) - totalH * 0.04;
                }
                else
                {
                    // Project silhouette linearly from ground contact line (_GroundOffset).
                    float3 baseWS = TransformObjectToWorld(float3(0.0, _GroundOffset, 0.0));
                    float sway = sin(_Time.y * 1.35 + baseWS.x * 0.65 + baseWS.y * 0.35) * _ShadowSwayStrength * o.height01 * _IsFoliage;
                    // Subtle 3D volumetric dome bulge around mid-canopy matching rounded foliage crowns
                    float bulge = sin(o.height01 * 3.14159265) * 0.14 * _IsFoliage;
                    pos.x += height * (_SkewX * _GlobalFlipSign) + sway + bulge * sign(pos.x + 1e-4);
                    pos.y = _GroundOffset + height * _ShadowScaleY;
                }

                float3 ws = TransformObjectToWorld(pos);
                o.posWS = ws.xy;
                o.positionCS = TransformWorldToHClip(ws);
                o.color = input.color * _Color * unity_SpriteColor;
                return o;
            }

            half4 ShadowFragment(Varyings input) : SV_Target
            {
                float2 spriteSize = max(float2(1e-4, 1e-4), _SpriteLocalBounds.zw - _SpriteLocalBounds.xy);
                float2 uvSpan = max(float2(1e-5, 1e-5), _SpriteUVRect.zw - _SpriteUVRect.xy);
                float groundRatio = saturate((_GroundOffset - _SpriteLocalBounds.y) / spriteSize.y);
                float uvGroundMinV = lerp(_SpriteUVRect.y, _SpriteUVRect.w, groundRatio);
                float maxH = saturate(_MaxShadowHeight01 > 0.01 ? _MaxShadowHeight01 : 1.0);
                float uvMaxClipV = lerp(_SpriteUVRect.y, _SpriteUVRect.w, maxH);

                float worldRadius = _IsGroundHugger > 0.5
                    ? lerp(0.028, 0.072, input.height01)
                    : lerp(_BaseSoftness, _TipSoftness, input.height01);
                // Firelight acts as a warm nearby area light, feathering the prop's shadow edges softer
                worldRadius *= (1.0 + _FireLightAtten * 0.42);
                float2 uvRadius = (worldRadius / spriteSize) * uvSpan;

                // 13-tap Gaussian-weighted disc kernel to feather sharp pixel silhouettes into soft penumbra.
                half sum = SampleSilhouette(input.uv, uvGroundMinV, uvMaxClipV) * 0.16h;

                const float2 innerOffsets[4] =
                {
                    float2( 0.5,  0.0),
                    float2(-0.5,  0.0),
                    float2( 0.0,  0.5),
                    float2( 0.0, -0.5)
                };
                const float2 midOffsets[4] =
                {
                    float2( 0.55,  0.55),
                    float2(-0.55,  0.55),
                    float2( 0.55, -0.55),
                    float2(-0.55, -0.55)
                };
                const float2 outerOffsets[4] =
                {
                    float2( 1.0,  0.0),
                    float2(-1.0,  0.0),
                    float2( 0.0,  1.0),
                    float2( 0.0, -1.0)
                };

                [unroll]
                for (int i = 0; i < 4; i++)
                {
                    sum += SampleSilhouette(input.uv + innerOffsets[i] * uvRadius, uvGroundMinV, uvMaxClipV) * 0.10h;
                    sum += SampleSilhouette(input.uv + midOffsets[i] * uvRadius, uvGroundMinV, uvMaxClipV) * 0.07h;
                    sum += SampleSilhouette(input.uv + outerOffsets[i] * uvRadius, uvGroundMinV, uvMaxClipV) * 0.04h;
                }

                // Soft ramp preserves opacity on thin poles/lamps while keeping edges smooth.
                half softMask = smoothstep(0.04h, 0.72h, sum);
                // Punch warm organic dappled sunlight holes only inside tall tree canopy shadows (not low bushes/rocks).
                if (_IsFoliage > 0.5 && _IsGroundHugger < 0.5)
                {
                    float dapple = FoliageDapple(input.uv, input.posWS, input.height01);
                    softMask *= (half)(1.0 - dapple * _DappledStrength);
                }
                half tipAtten = _IsGroundHugger > 0.5
                    ? lerp(1.0h, 0.58h, (half)input.height01)
                    : lerp(1.0h, 1.0h - _TipFade, (half)input.height01);

                // Subtle live firelight flicker & nighttime dominance (warm fire washes out harsh directional shadow at night!)
                half fireMod = 1.0h;
                if (_FireLightAtten > 0.01)
                {
                    float flick = 0.06 * sin(_Time.y * 7.4 + input.posWS.x * 2.9)
                                + 0.04 * sin(_Time.y * 12.1 + input.posWS.y * 3.7);
                    float nightWash = 1.0 - saturate(_GlobalNightAmount) * _FireLightAtten * (0.40 + 0.35 * input.height01);
                    fireMod = (half)saturate((1.0 - _FireLightAtten * 0.14 + flick * _FireLightAtten) * nightWash);
                }

                half strength = saturate(softMask * _ShadowIntensity * tipAtten * fireMod * input.color.a);

                half3 multColor = lerp(half3(1.0h, 1.0h, 1.0h), _ShadowColor.rgb, strength);
                return half4(multColor, 1.0h);
            }
            ENDHLSL
        }
    }
}
