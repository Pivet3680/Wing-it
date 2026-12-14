Shader "WingIt/2D/Paper Highlight"
{
    Properties
    {
        [PerRendererData] _MainTex ("Artwork", 2D) = "white" {}
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
        [HDR] _Light ("Reflected light", Color) = (3,1.2,0.12,1)
        _Cutoff ("Light paper only", Range(0,0.94)) = 0.64
        _Region ("UV center, inverse radii (0 = entire sprite)", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/ShapeLightShared.hlsl"

            struct Attributes { COMMON_2D_INPUTS half4 color : COLOR; };
            struct Varyings { COMMON_2D_LIT_OUTPUTS half4 color : COLOR; };
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Lit2DCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color, _Light;
                float4 _Region;
                half _Cutoff;
            CBUFFER_END

            Varyings Vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
                Varyings o = CommonLitVertex(input);
                o.color = input.color * unity_SpriteColor * _Color;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half4 paper = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv) * i.color;
                SurfaceData2D surface;
                InputData2D data;
                InitializeSurfaceData(paper.rgb, paper.a, half4(1,1,1,1), surface);
                InitializeInputData(i.uv, i.lightingUV, data);
                half4 lit = CombinedShapeLightShared(surface, data);
                // Derive the mask before lighting so the tiny highlights still read in shade.
                half2 local = (i.uv - _Region.xy) * _Region.zw;
                half area = 1 - smoothstep(.40h, 1.h, dot(local, local));
                half ink = smoothstep(_Cutoff, .98h, min(paper.r, paper.g));
                lit.rgb += _Light.rgb * (ink * area);
                return lit;
            }
            ENDHLSL
        }
    }
}
