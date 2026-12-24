Shader "Gecme/MoonSky"
{
    Properties { _Bay ("Moonlit bay", 2D) = "black" {} }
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
            sampler2D _Bay;
            float _Dawn;
            float _EclipseGlow;
            float4 _ThemeFX;
            float4 _ThemeTint;
            // Keep the horizon behind the lock and reserve the water below for the controls.
            float3 moonBay(float2 uv, float2 p) {
                float2 tex=uv+.5;
                float aspect=_ScreenParams.x/_ScreenParams.y;
                // On desktops fade the portrait artwork into the night sky at either side.
                tex.x=uv.x*(aspect<.44?aspect/.44:max(1,aspect/.61))+.5;
                float3 col=tex2D(_Bay,tex).rgb;
                float side=smoothstep(.61,.81,aspect)*smoothstep(.41,.5,abs(tex.x-.5));
                col=lerp(col,float3(.002,.004,.023),side);
                float under=1-smoothstep(.195,.262,uv.y+.5);
                col=lerp(col,float3(.002,.005,.027),.81*under);
                float2 grid=p*11.5;
                float2 cell=floor(grid);
                float2 d=frac(grid)-.2-.6*float2(hash(cell),hash(cell+29.3));
                float seed=hash(cell+7.8);
                float twinkle=.57+.42*sin(1.6*_Time.y+seed*132);
                float light=1-smoothstep(.004,.029,length(d));
                if(seed>.94) {
                    float2 a=abs(d);
                    light+=exp(-92*min(a.x,a.y)-21*max(a.x,a.y));
                }
                float quiet=smoothstep(.22,.32,abs(uv.x))+.86*(1-smoothstep(.23,.29,uv.y));
                col+=float3(.86,.67,.40)*light*pow(seed,3)*twinkle*smoothstep(.45,.63,tex.y)*saturate(quiet+.06);
                if(_Dawn>1.5 && _Dawn<2.5) {
                    // Level 2 (Tutulma): live golden corona shimmer + diamond-ring bloom on unlock.
                    float2 ec=float2(.3352,.7105);
                    float2 de=(tex-ec)*float2(.4723,1);
                    float er=length(de);
                    float pulse=.5+.5*sin(_Time.y*1.45);
                    float ring=exp(-pow((er-.040)/.020,2))*(.09+.05*pulse+_EclipseGlow*.52);
                    float halo=exp(-er*10.5)*(.05+.025*pulse+_EclipseGlow*.48);
                    float2 dr=(tex-(ec+float2(.055,.011)))*float2(.4723,1);
                    float diamond=exp(-length(dr)*58)*(.12+.08*pulse+_EclipseGlow*1.35);
                    float rays=(exp(-135*abs(dr.y)-18*abs(dr.x))+exp(-135*abs(dr.x)-18*abs(dr.y)))*(.06+_EclipseGlow*.85);
                    float water=smoothstep(.40,.25,tex.y)*smoothstep(.15,.25,tex.y)*exp(-pow((tex.x-.35)/.14,2));
                    float ripple=.5+.5*sin(tex.y*165-_Time.y*2.4+sin(tex.x*32)*1.5);
                    col+=float3(1,.74,.30)*(ring+halo+rays)*(1-side);
                    col+=float3(1,.92,.70)*diamond*(1-side);
                    col+=float3(1,.72,.28)*water*ripple*(.035+_EclipseGlow*.20)*(1-side);
                } else if(_Dawn>2.5) {
                    // Levels 3-15: bespoke per-level ambient atmosphere & celestial unlock bloom!
                    float fx=_ThemeFX.x;
                    float2 focal=_ThemeFX.yz;
                    float3 tint=_ThemeTint.rgb;
                    float pulse=.5+.5*sin(_Time.y*1.35);
                    float2 df=(tex-focal)*float2(.4723,1);
                    float fr=length(df);
                    // Gentle focal celestial bloom (intensifies dramatically on unlock)
                    float halo=exp(-fr*9.0)*(.045+.025*pulse+_EclipseGlow*.52);
                    float crossRays=(exp(-120*abs(df.y)-14*abs(df.x))+exp(-120*abs(df.x)-14*abs(df.y)))*_EclipseGlow*.75;
                    col+=tint*(halo+crossRays)*(1-side);
                    if(fx<.5) {
                        // Family 0 (Celestial Halo & Star Shimmer): shadow, maze, twins, orbit, lift
                        float water=smoothstep(.39,.24,tex.y)*smoothstep(.14,.24,tex.y)*exp(-pow((tex.x-.5)/.34,2));
                        float sh=.5+.5*sin(tex.y*150-_Time.y*2.0+sin(tex.x*24)*1.4);
                        col+=tint*water*sh*(.03+_EclipseGlow*.18)*(1-side);
                    } else if(fx<1.5) {
                        // Family 1 (Tide / Acoustic Ripples / Whirlpool): tide, echo, auger
                        float2 wc=(tex-float2(.50,.28))*float2(.4723,1);
                        float wr=length(wc);
                        float ringWave=.5+.5*sin(wr*82-_Time.y*2.8);
                        float mask=smoothstep(.42,.25,tex.y)*smoothstep(.14,.23,tex.y)*exp(-wr*7.5);
                        col+=tint*mask*ringWave*(.09+_EclipseGlow*.34)*(1-side);
                    } else if(fx<2.5) {
                        // Family 2 (Drifting Lanterns / Fireflies in margins): lantern, return, mosaic, cocoon
                        float2 mGrid=float2(tex.x*7.5,tex.y*13.0-_Time.y*.22);
                        float2 mCell=floor(mGrid);
                        float2 mPos=frac(mGrid)-.5-.24*float2(sin(_Time.y*.9+hash(mCell)*19),cos(_Time.y*.7+hash(mCell+5)*17));
                        float mSeed=hash(mCell+13.1);
                        float md=dot(mPos,mPos);
                        float mote=(exp(-md*150)*.65+exp(-md*620)*1.35)*step(.76,mSeed)*(.55+.45*sin(_Time.y*2.2+mSeed*40));
                        float edgeMask=smoothstep(.20,.36,abs(tex.x-.5))*smoothstep(.20,.34,tex.y)*smoothstep(.76,.62,tex.y);
                        col+=tint*mote*edgeMask*(.42+_EclipseGlow*.75)*(1-side);
                        float pool=smoothstep(.38,.23,tex.y)*smoothstep(.14,.23,tex.y)*exp(-pow((tex.x-.5)/.30,2));
                        col+=tint*pool*(.025+_EclipseGlow*.16)*(1-side);
                    } else {
                        // Family 3 (Grand Finale Twin Aurora & Comets): duet
                        float wave=sin(tex.x*9.5+_Time.y*.75+sin(tex.y*5.0-_Time.y*.45)*1.4);
                        float curtain=exp(-pow((tex.y-.68-.05*wave)/.11,2))*smoothstep(.08,.30,abs(tex.x-.5)+.06);
                        float shimmer=.5+.5*sin(tex.x*26-_Time.y*1.8);
                        float3 aurCol=lerp(float3(.16,.95,.72),float3(.72,.45,1.0),.5+.5*sin(tex.x*5.2+_Time.y*.4));
                        col+=aurCol*curtain*(.08+.06*shimmer+_EclipseGlow*.36)*(1-side);
                        float refl=smoothstep(.40,.24,tex.y)*smoothstep(.14,.24,tex.y)*exp(-pow((tex.x-.5)/.36,2));
                        col+=aurCol*refl*(.04+.03*shimmer+_EclipseGlow*.22)*(1-side);
                    }
                }
                return col;
            }
            float _Gallery;
            float4 _Dial;
            float4 frag(V i) : SV_Target {
                float2 p=i.uv*_ScreenParams.xy/min(_ScreenParams.x,_ScreenParams.y);
                if(_Dawn>.5 && _Gallery<.5)return float4(moonBay(i.uv,p),1);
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
