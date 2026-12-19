Shader "ThungLungVanMoc/2D/Map1B_CalmSunWash"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _SunColor("Warm Sun Glow Color", Color) = (1.0, 0.94, 0.78, 1.0)
        _CornerGlowStrength("Top Left Sun Wash", Range(0.0, 0.15)) = 0.045
        _MapHalfSize("Map Half Size (XY)", Vector) = (18.0, 13.0, 0.0, 0.0)
        _EdgeClipFeather("Map Bounds Fade Width", Range(0.2, 2.5)) = 1.2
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
        }

        // Static gentle warm wash matching top left sun direction (zero flashing rays, zero void spill)
        Blend One One, Zero One
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            #pragma vertex Vert
            #pragma fragment Frag

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 posWS : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _SunColor;
                float _CornerGlowStrength;
                float4 _MapHalfSize;
                float _EdgeClipFeather;
            CBUFFER_END

            Varyings Vert(Attributes input)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(input.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(ws);
                o.posWS = ws.xy;
                return o;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 edgeDist = _MapHalfSize.xy - abs(input.posWS);
                float boundsMask = saturate(min(edgeDist.x, edgeDist.y) / max(_EdgeClipFeather, 0.05));
                boundsMask = boundsMask * boundsMask * (3.0 - 2.0 * boundsMask);

                float2 npos = input.posWS / max(_MapHalfSize.xy, float2(1.0, 1.0));
                float sunCorner = saturate((-npos.x * 0.55 + npos.y * 0.55 + 0.65) * 0.72);

                half3 rgb = _SunColor.rgb * (half)(sunCorner * _CornerGlowStrength * boundsMask);
                return half4(rgb, 0.0);
            }
            ENDHLSL
        }
    }
}
