Shader "WingIt/2D/Sun Rim"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        [HDR] _Rim ("Sunlit edge", Color) = (1.8,0.06,0.025,1)
        _Haze ("Warm air", Range(0,0.25)) = 0.075
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Blend One One
        ColorMask RGB
        Cull Off
        ZWrite Off
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Rim;
                half _Haze;
            CBUFFER_END
            struct Varyings { float4 positionCS : SV_POSITION; half2 uv : TEXCOORD0; };
            Varyings Vert(float3 positionOS : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(positionOS);
                o.uv = (uv - .5) * 5;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                // Warm just the sunward cut edge. Avoid tracing a full circle over the print.
                half d = length(i.uv);
                half arc = smoothstep(-.28h,.92h, dot(i.uv,half2(-.82h,.57h)));
                half edge = arc * (1 - smoothstep(.01h,.26h,abs(d - .805h)));
                half air = smoothstep(.65h, 1.12h, d) * (1 - smoothstep(1.08h, 2.48h, d));
                return half4(_Rim.rgb * edge + half3(1,.63h,.24h) * (_Haze * air), 0);
            }
            ENDHLSL
        }
    }
}
