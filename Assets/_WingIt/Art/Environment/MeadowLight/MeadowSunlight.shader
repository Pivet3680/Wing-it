Shader "WingIt/2D/Meadow Sunlight"
{
    Properties
    {
        [NoScaleOffset] _Canopy ("Sun / Contact / Leaves", 2D) = "white" {}
        _LeafMotion ("Leaf Motion (world units)", Range(0, 0.25)) = 0.095
        _Shade ("Canopy Shade", Range(0, 1.5)) = 1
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
            ZWrite Off
            ZTest Always
            Cull Off
            Blend [_SrcBlend] [_DstBlend]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/LightingUtility.hlsl"

            UNITY_LIGHT2D_DATA
            half _InverseHDREmulationScale;
            TEXTURE2D(_Canopy);
            SAMPLER(sampler_Canopy);
            CBUFFER_START(UnityPerMaterial)
                float _LeafMotion;
                half _Shade;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half3 tint : TEXCOORD1;
            };

            Varyings Vert(float3 positionOS : POSITION, float4 color : COLOR)
            {
                Varyings o;
                float3 world = TransformObjectToWorld(positionOS);
                o.positionCS = TransformWorldToHClip(world);
                // Tools/MeadowLight/render.py의 월드 범위와 동일하다.
                o.uv = (world.xy - float2(5, 0)) / float2(96, 24) + 0.5;
                #if USE_STRUCTURED_BUFFER_FOR_LIGHT2D_DATA
                    PerLight2D light = GetPerLight2D(color);
                #endif
                o.tint = _L2D_COLOR.rgb * _InverseHDREmulationScale;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                // 지형의 접촉면을 고정하고 잎그늘만 바람에 움직인다.
                half2 ground = SAMPLE_TEXTURE2D(_Canopy, sampler_Canopy, i.uv).rg;
                float2 sway = sin(_Time.y * float2(1.08, 0.73) + i.uv.yx * float2(18, 51));
                float2 offset = sway * _LeafMotion / float2(96, 62);
                half leaves = SAMPLE_TEXTURE2D(_Canopy, sampler_Canopy, i.uv + offset).b;
                half sun = saturate(ground.x - leaves * _Shade);
                half3 lit = lerp(half3(.49h,.63h,.80h), half3(1.25h,1.12h,.97h), sun);
                lit *= 1 - ground.y * half3(.98h,.91h,.76h);
                return half4(lit * i.tint, 1);
            }
            ENDHLSL
        }
    }
}
