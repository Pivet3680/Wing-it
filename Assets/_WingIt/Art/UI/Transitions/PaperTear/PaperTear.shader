Shader "WingIt/Paper Tear"
{
    Properties
    {
        [PerRendererData] _MainTex ("TitleCapture", 2D) = "white" {}
        [HideInInspector] _TitleCaptureSrgbSampling ("Title Capture sRGB Sampling", Float) = 1
        [NoScaleOffset] _TearProfile ("TearMask profile", 2D) = "gray" {}
        _Frame ("Frame (0–35)", Float) = 0
        _StartButton ("Start button (center XY, radius XY)", Vector) = (0.5,0.549,0.092,0.066)
        _PaperEdge ("PaperEdge", Range(0,1)) = 1
        _PaperCurl ("PaperCurl", Range(0,1)) = 1
        _PaperShadow ("PaperShadow", Range(0,1)) = 1
        _OptionalTrail ("OptionalTrail", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Overlay" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"

            sampler2D _MainTex, _TearProfile;
            float _Frame, _PaperEdge, _PaperCurl, _PaperShadow, _OptionalTrail;
            float _TitleCaptureSrgbSampling;
            float4 _StartButton;

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(appdata_base vertex)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(vertex.vertex);
                output.uv = float2(vertex.texcoord.x, 1 - vertex.texcoord.y);
                return output;
            }

            float3 Title(float2 uv)
            {
                float3 value = tex2D(_MainTex, float2(saturate(uv.x), 1-saturate(uv.y))).rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                    // ScreenCapture can return display-encoded pixels in a UNorm texture.
                    if (_TitleCaptureSrgbSampling > .5) value = LinearToGammaSpace(value);
                #endif
                return value;
            }

            float Grain(float u, float v)
            {
                return sin(u*4141+v*1382)*sin(u*2194-v*2381)+.5*sin(u*1223+v*2349);
            }

            float4 Over(float4 bottom, float4 top)
            {
                float alpha = top.a + bottom.a*(1-top.a);
                float3 rgb = (top.rgb*top.a + bottom.rgb*bottom.a*(1-top.a))/max(alpha,.00001);
                return float4(rgb,alpha);
            }

            float4 Piece(float2 uv, float2 screenUv, float side, float frame)
            {
                float crack = smoothstep(4,12,frame);
                float reach = .023+.57*crack;
                float gather = smoothstep(11,16,frame);
                float travel = pow(saturate((frame-11)/24),2.15);
                float curl = smoothstep(10,21,frame)*_PaperCurl;
                float detailGate = smoothstep(4,7,frame);

                float drift = travel * (side > 0 ? .123 : -.088);
                float u = uv.x - drift - side*travel*.080*(screenUv.y-.55);
                float3 profile = tex2D(_TearProfile,float2(saturate(u),.5)).rgb;
                float seam = .43+.24*dot(profile.rg,float2(256,1))*(255.0/65535.0);
                seam += clamp(_StartButton.y-.549,-.10,.10);
                float openNearTip = 1-smoothstep(reach-.075,reach,abs(u-_StartButton.x));
                float rip = detailGate*(.0021+.0092*crack)*openNearTip;
                float lift = .84*travel*(1+side*.115+side*.21*(u-.5));
                float wave = sin(u*9.5+(side > 0 ? 1.35 : .06));
                float asymmetry = .51+.53*wave*wave+.17*sin(u*18+side*.55);
                float radius = max(.0001,gather*curl*(.038+.071*curl)*asymmetry);
                float angle = .05+(2.79+.19*sin(u*13+side))*curl;
                float arc = radius*angle;
                float silhouette = arc-radius*sin(min(angle,1.57079633));
                float d = side*(uv.y-seam)-lift-rip;
                float edgePixels = (d-silhouette)*1080;
                if (edgePixels <= -.5) return 0;

                float frontAngle = asin(saturate((arc-d)/radius));
                float foldedEdge = arc-radius*sin(angle);
                bool back = angle>1.57079633 && d<=foldedEdge+.00030 && d<=arc;
                float theta = back ? 3.14159265-frontAngle : frontAngle;
                float materialD = d>=arc ? d : arc-radius*theta;
                float v = seam+side*materialD;

                float inside = min(min(u,1-u)*1920,min(v,1-v)*1080);
                float coverage = min(saturate(inside+.5),saturate(edgePixels+.5));
                bool closed = (rip+lift+silhouette)*1080 < .5;
                if (closed) coverage = d>=0 && inside>=-.51 ? 1 : 0;
                if (coverage <= 0) return 0;

                float g = Grain(u,v);
                float frontShadow = d<arc ? .24*(1-saturate(cos(frontAngle))) : 0;
                if (angle>1.57079633 && d>=foldedEdge && d<arc+.043)
                    frontShadow += .31*exp(-max(0,d-foldedEdge)/.014);
                frontShadow = min(.46,frontShadow)*curl*_PaperShadow;
                float normal = max(0,sin(theta+.59));
                float3 paper = float3(252,229,191)*(.69+.31*normal)
                    + (5*g+3*sin(u*146+v*38))
                    + (1-normal)*float3(8,0,-5);
                float3 front = Title(float2(u,v))*(1-frontShadow*float3(.72,1.02,1.23));
                float3 color = back ? paper/255.0 : front;
                float thickness = (1.3+4.5*pow(profile.b,1.55)+.55*g)*detailGate;
                float materialEdge = thickness > 0 ? 1-smoothstep(thickness*.38,thickness+1.2,materialD*1080) : 0;
                float rim = 1-smoothstep(.15,1.35,edgePixels);
                float fiber = closed ? 0 : saturate(max(materialEdge*.95,rim*.43*curl)*openNearTip)*_PaperEdge;
                float3 edge = ((243+9*g+12*profile.b)/255.0)*float3(1,.928,.793);
                return float4(saturate(lerp(color,edge,fiber)),coverage);
            }

            float4 Trail(float2 uv, float frame)
            {
                if (_OptionalTrail == 0 || frame < 6 || frame > 20) return 0;
                float trailTip = .50+.48*smoothstep(5,19,frame);
                float along = saturate((uv.x-trailTip+.13)/.13);
                if (uv.x<=trailTip-.13 || uv.x>=trailTip) return 0;
                float height = .545+.014*sin(along*6+frame*.22);
                float alpha = (1-smoothstep(.0008,.0029,abs(uv.y-height)))
                    * along*(1-smoothstep(14,21,frame))*.62*_OptionalTrail;
                return float4(float3(102,56,143)/255,alpha);
            }

            float4 Frag(Varyings input) : SV_Target
            {
                if (_Frame >= 35) return 0;
                float2 p = input.uv;
                float press = _Frame<5 ? sin(3.14159265*_Frame/5) : 0;
                float2 delta = (p-_StartButton.xy)/_StartButton.zw;
                float weight = max(0,1-dot(delta,delta));
                float bump = weight*weight*press;
                p += bump*((p-_StartButton.xy)*float2(.105,.10)+float2(.0012,-.004));
                p.y += .0018*press*sin(3.14159265*p.y)*sin(6.28318531*p.x);
                float4 color = _Frame<4
                    ? float4(Title(p)*(1-.095*bump),1)
                    : Over(Piece(p,input.uv,-1,_Frame),Piece(p,input.uv,1,_Frame));
                color = Over(color,Trail(input.uv,_Frame));
                #ifndef UNITY_COLORSPACE_GAMMA
                    color.rgb = GammaToLinearSpace(color.rgb);
                #endif
                return color;
            }
            ENDCG
        }
    }
}

