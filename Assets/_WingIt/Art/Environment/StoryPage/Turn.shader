Shader "WingIt/Storybook/Turn"
{
    Properties
    {
        [PerRendererData] _MainTex ("Finished page", 2D) = "white" {}
        _Turn ("Turn", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Overlay" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Varyings { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; };
            sampler2D _MainTex;
            float _Turn;
            Varyings vert(appdata_base v)
            {
                Varyings o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                return o;
            }
            half3 page(float2 uv)
            {
                #if UNITY_UV_STARTS_AT_TOP
                uv.y = 1. - uv.y;
                #endif
                return tex2D(_MainTex,uv).rgb;
            }
            half4 frag(Varyings i):SV_Target
            {
                float aspect = _ScreenParams.x/_ScreenParams.y;
                float2 p = i.uv*float2(aspect,1.);
                float sweep = smoothstep(0.,1.,_Turn);
                float2 n = normalize(float2(1,-.36+.29*sweep));
                float r = .001+.093*sin(UNITY_PI*_Turn);
                float edge = lerp(aspect*n.x+.003,-.14,sweep);
                float gap = edge-dot(p,n);
                // The receding edge is a cylinder. Beyond its tangent the next page shows through.
                if(gap<0.)
                    return half4(.11,.052,.02,.53*exp(gap*12.)*saturate(10.-10.*_Turn));
                float curve = acos(saturate(1.-gap/r));
                float travel = gap<r ? r*curve : gap+r*.570796;
                float2 uv = (p+n*(gap-r+travel))/float2(aspect,1.);
                float turnOver = min(1.-uv.x,uv.y);
                float shade = smoothstep(0.,r,gap);
                if(turnOver>=0.)
                {
                    half3 reverse = page(uv);
                    float speck = frac(52.982*frac(dot(floor(uv*_ScreenParams.xy),float2(.06711,.005837))));
                    half3 paper = lerp(half3(1.,.885,.688),reverse,.105)+.042*(speck-.5);
                    paper *= .7+.29*shade+.14*sin(shade*UNITY_PI);
                    paper *= .96+.04*smoothstep(0,.009,turnOver);
                    return half4(paper,1.);
                }
                float2 front = (p+n*(gap-r-travel))/float2(aspect,1.);
                if(gap>r) front=i.uv;
                half3 scene = page(front);
                float shadow = exp(min(0.,turnOver)*27.)*saturate(30.*_Turn);
                return half4(scene*(.73+.27*shade)*(1.-.36*shadow),1);
            }
            ENDHLSL
        }
    }
}
