Shader "WingIt/Storybook/PaintedStroke"
{
    Properties
    {
        [PerRendererData] _MainTex ("Illustration", 2D) = "white" {}
        _Progress ("Ink", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="False" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Varyings { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; };
            sampler2D _MainTex;
            float _Progress;
            Varyings vert(appdata_base v)
            {
                Varyings o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                return o;
            }
            half4 frag(Varyings i):SV_Target
            {
                half4 col = tex2D(_MainTex,i.uv);
                float2 p = float2(i.uv.x,1-i.uv.y);
                // Four alternating brush strokes. Each row waits for the pen to pass.
                float along = acos(clamp((.5-p.x)/.456,-1.,1.)) / UNITY_PI;
                float ink = -1.;
                [unroll] for(int j=0;j<4;j++)
                {
                    float at = (j + (j%2==0 ? along : 1.-along))*.25;
                    float height = .079+.842*at-.028*sin(at*8.*UNITY_PI);
                    ink = max(ink,min((_Progress-at)*1.36+.028,.232-abs(p.y-height)));
                }
                float grain = frac(52.982*frac(dot(floor(p*420.),float2(.06711,.005837))));
                ink += .018*(grain-.5)+.007*sin(p.x*105.+p.y*66.);
                ink = lerp(ink,.2,smoothstep(.93,1.,_Progress));
                float fade = smoothstep(-.025,.024,ink);
                // Retain a thin pencil edge ahead of the wet colour.
                half detail = saturate(6.*(length(fwidth(col.rgb)) + fwidth(col.a)));
                float contour = smoothstep(-.105,-.028,ink)*detail*(1.-fade);
                half3 sepia = lerp(half3(.39,.17,.068),half3(1,.82,.49),dot(col.rgb,half3(.299,.587,.114)));
                col.rgb = lerp(lerp(sepia,half3(.38,.18,.055),contour),col.rgb,smoothstep(.012,.09,ink));
                col.a *= fade + contour*.65;
                return col;
            }
            ENDHLSL
        }
    }
}
