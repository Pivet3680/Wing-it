Shader "WingIt/2D/Hill Daylight"
{
    Properties
    {
        [NoScaleOffset] _Hills ("Sun / Roots / Foliage", 2D) = "white" {}
        _Region ("Center and size", Vector) = (92, 2, 288, 32)
        _Wind ("Leaf travel", Range(0,0.4)) = 0.15
        [HideInInspector] _SrcBlend ("Source", Float) = 1
        [HideInInspector] _DstBlend ("Destination", Float) = 1
        [HideInInspector] _VolSrcBlend ("Volume Source", Float) = 1
        [HideInInspector] _VolDstBlend ("Volume Destination", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Name "Light2D"
            ZWrite Off ZTest Always Cull Off
            Blend [_SrcBlend] [_DstBlend]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/LightingUtility.hlsl"
            UNITY_LIGHT2D_DATA
            half _InverseHDREmulationScale;
            TEXTURE2D(_Hills);
            SAMPLER(sampler_Hills);
            CBUFFER_START(UnityPerMaterial)
                float4 _Region;
                float _Wind;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 world : TEXCOORD0;
                half3 tint : TEXCOORD1;
            };

            Varyings Vert(float3 positionOS : POSITION, float4 color : COLOR)
            {
                Varyings o;
                float3 positionWS = TransformObjectToWorld(positionOS);
                o.positionCS = TransformWorldToHClip(positionWS);
                o.world = positionWS.xy;
                #if USE_STRUCTURED_BUFFER_FOR_LIGHT2D_DATA
                    PerLight2D light = GetPerLight2D(color);
                #endif
                o.tint = _L2D_COLOR.rgb * _InverseHDREmulationScale;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 uv = (i.world - _Region.xy) / _Region.zw + .5;
                half2 base = SAMPLE_TEXTURE2D(_Hills, sampler_Hills, uv).rg;
                float gust = sin(i.world.x * .83 - _Time.y * 1.91 + i.world.y * .34);
                float2 flutter = float2(gust, .27 * sin(2.3 * gust + _Time.y)) * _Wind / _Region.zw;
                half leaf = SAMPLE_TEXTURE2D(_Hills, sampler_Hills, uv + flutter).b;
                half sun = saturate(base.x - leaf + .022h * gust);
                half3 lit = lerp(half3(.49h,.63h,.80h), half3(1.25h,1.12h,.97h), sun);
                return half4(i.tint * lit * (1 - base.y * half3(.98h,.91h,.76h)), 1);
            }
            ENDHLSL
        }
    }
}
