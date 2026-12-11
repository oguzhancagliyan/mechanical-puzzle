Shader "Gecme/MoonSky"
{
    SubShader {
        Tags { "Queue"="Background" }
        Pass {
            Cull Off ZWrite Off ZTest Always
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct V {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
            V vert(appdata_base v) {
                V o;
                o.pos=float4(v.vertex.xy*2,0,1);
                o.uv=v.vertex.xy;
                #if UNITY_UV_STARTS_AT_TOP
                    if (_ProjectionParams.x<0) o.uv.y*=-1;
                #endif
                return o;
            }
            float hash(float2 p) {
                float3 a=frac(float3(p.xyx)*float3(.1031,.103,.0973));
                a+=dot(a,a.yzx+33.33);
                return frac((a.x+a.y)*a.z);
            }
            float _Gallery;
            float4 _Dial;
            float4 frag(V i) : SV_Target {
                float2 p=i.uv*_ScreenParams.xy/min(_ScreenParams.x,_ScreenParams.y);
                float2 q=p-float2(0,.025);
                float halo=exp(-dot(q,q)*3.85);
                float3 col=float3(.011,.008,.033)+halo*float3(.084,.051,.175);
                col+=float3(.013,.008,.028)*saturate(p.y+.6);
                float2 a=mul(float2x2(.966,.259,-.259,.966),q);
                float ring=length(a*float2(1,1.83));
                float aa=1.4/min(_ScreenParams.x,_ScreenParams.y);
                col+=float3(.088,.071,.17)*(1-smoothstep(.0005,.0005+aa,abs(ring-.47)))*.4;
                col+=float3(.095,.07,.19)*(1-smoothstep(.0003,.0003+aa,abs(ring-.5)))*.18;
                float2 grid=p*12;
                float2 cell=floor(grid);
                float2 st=frac(grid)-.15-.7*float2(hash(cell),hash(cell+13.7));
                float sparkle=hash(cell+8.3);
                float star=1-smoothstep(.005,.022,length(st));
                if (sparkle>.967) {
                    star+=1-smoothstep(.008,.07,sqrt(abs(st.x*st.y)*15)+length(st)*.67);
                }
                col+=float3(.77,.65,.92)*star*pow(sparkle,5)*(.66+.27*sin(1.5*_Time.y+cell.x+cell.y*4));
                col*=1-.36*exp(-dot(float2(p.x*4,(p.y+.385)*28),float2(p.x*4,(p.y+.385)*28)));
                if(_Gallery>.5) {
                    float2 d=(i.uv+.5-_Dial.xy)*float2(_ScreenParams.x/_ScreenParams.y,1)/max(_Dial.z,.1);
                    float r=length(d);
                    float g=exp(-dot(p,p)*3.3);
                    col=float3(.009,.006,.03)+float3(.048,.027,.117)*g;
                    col+=float3(.014,.015,.055)*saturate(p.y+.45);
                    if(_Gallery<1.5) {
                        col+=float3(.119,.055,.235)*exp(-3.7*r*r);
                        col+=float3(.064,.063,.235)*exp(-16*dot(d-float2(.24,.16),d-float2(.24,.16)));
                        float a=atan2(d.y,d.x);
                        float px=max(.001,_Dial.w/_Dial.z);
                        float ticks=pow(saturate(cos(60*a)),12)*step(abs(r-.462),.009);
                        float marks=pow(saturate(cos(12*a)),32)*step(abs(r-.46),.017);
                        float rim=1-smoothstep(.0003,px*1.7,abs(r-.485));
                        rim+=.52*(1-smoothstep(.0002,px*1.6,abs(r-.436)));
                        col+=float3(.74,.47,.27)*(.24*rim+.26*ticks+.56*marks)*(.65+.35*cos(3*a+_Time.y*.54));
                        float2 e=mul(float2x2(.927,.375,-.375,.927),d);
                        float path=length(e*float2(1,2.9));
                        col+=float3(.83,.61,.47)*.18*(1-smoothstep(.0005,.005,abs(path-.584)));
                        col*=1-.43*exp(-dot(d*float2(5,29)+float2(0,10),d*float2(5,29)+float2(0,10)));
                    }
                    col+=float3(.88,.72,1)*star*pow(sparkle,4)*(.65+.32*sin(1.5*_Time.y+cell.x+cell.y*4));
                }
                col+=(hash(floor(i.pos.xy))-.5)*.002;
                return float4(col,1);
            }
            ENDCG
        }
    }
}
