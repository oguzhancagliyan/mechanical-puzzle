Shader "Gecme/MoonLacquer"
{
    Properties {
        _Color ("Enamel", Color) = (1,1,1,1)
        _Lock ("Lock", Float) = 1
        _Kind ("Piece", Float) = 0
        _Light ("Selection", Float) = 0
        _Flash ("Contact", Float) = 0
    }
    SubShader {
        Tags { "RenderType"="Opaque" }
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            struct Varying {
                float4 pos : SV_POSITION;
                float3 normal : TEXCOORD0;
                float3 local : TEXCOORD1;
                float3 world : TEXCOORD2;
            };
            half4 _Color;
            float _Crest;
            float _Lock, _Kind, _Light, _Flash;
            float4 _LockVolumes[12];
            float4 _LockExtents[12];
            int _LockCount;
            Varying vert(appdata_base v) {
                Varying o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.normal=UnityObjectToWorldNormal(v.normal);
                o.local=v.vertex.xyz;
                o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
                return o;
            }
            float etchedLine(float d, float r) { return 1-smoothstep(r-.008,r+.008,abs(d)); }
            half4 frag(Varying i) : SV_Target {
                float3 n=normalize(i.normal);
                float3 p=i.local;
                float3 view=UNITY_MATRIX_V[2].xyz;
                float3 key=normalize(float3(-.48,.89,-.46));
                float3 rim=normalize(float3(.8,.65,.5));
                float3 base=_Color.rgb;
                float occlusion=0;
                // Short range analytic contact shading, evaluated on the moving solids.
                for(int j=0;j<_LockCount;++j) {
                    float3 delta=_LockVolumes[j].xyz-i.world;
                    float3 v=delta-clamp(delta,-_LockExtents[j].xyz,_LockExtents[j].xyz);
                    float distance=length(v);
                    occlusion+=saturate(dot(v,n)/max(distance,.001))*
                            exp2(-3.7*distance)*step(.25,abs(_LockVolumes[j].w-_Kind));
                }
                float3 lit = float3(.48,.42,.62) + n.y*float3(.20,.21,.19)
                    + saturate(dot(n,key))*float3(.89,.81,.71) + saturate(dot(n,rim))*.26;
                float edge=pow(1-saturate(dot(n,view)),3);
                float3 reflection=reflect(-view,n);
                float spec=pow(saturate(dot(n,normalize(view+key))),36);
                float band=smoothstep(.72,.98,reflection.y)*(.3+.7*saturate(-reflection.x+.55));
                float3 color=base*lit;
                color+=float3(1,.9,.72)*(.32*spec+.15*band);
                if(_Kind<.5) {
                    color+=float3(1,.59,.12)*(.65*band+.3*spec+.17*edge);
                    // Inlaid four-point stars on the gold bow.
                    float2 q=abs(p.xy-float2(abs(_Lock-10)<.5?-5:-3,sign(p.y)));
                    float star=1-smoothstep(.51,.55,sqrt(q.x)+sqrt(q.y));
                    color=lerp(color,float3(1,.93,.52),star*step(.92,abs(n.z)));
                }
                if(_Lock<2.5 && _Kind>1.5 && n.z<-.96) {
                    float2 grip = _Kind>3.5 ? p.yx-float2(-2,0) : p.xy-float2(_Kind<2.5?1:-1,1);
                    float d=abs(grip.y-round(grip.y/.15)*.15);
                    float mask=step(abs(grip.y),.2)*etchedLine(max(abs(grip.x)-.2,0),.03);
                    color*=1-.44*mask*etchedLine(d,.026);
                    color+=mask*etchedLine(d-.04,.012)*.12;
                }
                if(_Lock<2.5 && abs(_Kind-1)<.5 && n.z<-.96 && abs(p.x)>.65 && abs(p.x)<1.38) {
                    float2 q=p.xy-float2(sign(p.x),p.y>0?1:-3);
                    float r=length(q);
                    float coin=1-smoothstep(.112,.128,r);
                    color=lerp(color,float3(.19,.11,.33),1-smoothstep(.145,.16,r));
                    color=lerp(color,float3(.98,.64,.23)*(.86+q.y*2.2),coin);
                    color*=1-.6*etchedLine(dot(q,float2(.71,.71)),.014)*step(r,.075);
                }
                float3 brass=float3(1,.64,.17);
                if(abs(_Lock-3)<.5) {
                    if(abs(_Kind-1)<.5 && n.z<-.94 && p.z<-1.45) {
                        float2 q=p.xy+float2(0,.5);
                        float r=length(q);
                        color*=1-.33*(1-smoothstep(1.78,1.84,r));
                        float moon=(1-smoothstep(1.05,1.08,length(q+float2(.23,0))))
                            *smoothstep(.96,.99,length(q-float2(.22,.33)));
                        float2 twinkle=abs(q-float2(.63,.38));
                        float sparkle=1-smoothstep(.66,.70,sqrt(twinkle.x)+sqrt(twinkle.y));
                        float trim=etchedLine(r-1.86,.029)+.55*etchedLine(r-2.02,.015);
                        float rivet=1-smoothstep(.10,.13,length(abs(q)-float2(1.95,2.44)));
                        color=lerp(color,brass+float3(.18,.16,.19)*q.y,saturate(moon+sparkle+trim+rivet));
                    }
                    if(_Kind>1.5 && n.z>.96) {
                        float2 g=_Kind<2.5?p.xy+float2(1,1):_Kind<3.5?p.yx+float2(2,-.5):p.xy-float2(1,0);
                        color*=1-.55*step(abs(g.x),.24)*step(abs(g.y),.22)*etchedLine(g.y-round(g.y/.16)*.16,.026);
                    }
                }
                if(abs(_Lock-4)<.5 && n.z<-.96 && p.z<-1.45) {
                    if(_Kind>1.5) {
                        float2 q=abs(p.xy-float2(1,0));
                        float diamond=abs(q.x+abs(q.y-2)-.3);
                        color=lerp(color,brass,etchedLine(diamond,.047));
                        color*=1-.45*step(abs(q.y-2),.25)*step(abs(q.x-1),.23)*etchedLine(q.x-1,.035);
                    } else if(_Kind<.5) {
                        color=lerp(color,float3(1,.94,.66),1-smoothstep(.23,.26,length(p.xy-float2(4,0))));
                    }
                }
                if(abs(_Lock-5)<.5) {
                    if(abs(_Kind-1)<.5 && n.z<-.94 && p.z>0)color*=.17;
                    if(_Kind<.5 && n.z<-.95 && p.z<-2.42) {
                        float2 q=abs(p.xy-float2(4,0));
                        color=lerp(color,float3(1,.98,.83),1-smoothstep(.60,.64,sqrt(q.x)+sqrt(q.y)));
                    }
                    if(_Kind>1.5 && n.z<-.94) {
                        float2 q=abs(p.xy-float2(1.5,.5));
                        color*=1-.5*step(q.y,.46)*step(q.x,.3)*etchedLine(q.x-round(q.x/.21)*.21,.04);
                    }
                }
                if(_Lock>5.5 && _Lock<10.5 && n.z<-.94) {
                    if(_Kind<.5 && p.z<-1.4) {
                        float2 q=abs(p.xy-float2(_Lock>9.5?1:(_Lock>8.5?3:(_Lock<6.5?4:2)),0));
                        color=lerp(color,float3(1,.98,.82),1-smoothstep(.59,.64,sqrt(q.x)+sqrt(q.y)));
                    }
                    if(_Kind>1.5 && _Lock<6.5) {
                        float2 q=abs(p.xy-float2(2*_Kind-5,_Kind==3?-1:1));
                        float mark=etchedLine(q.y-.63,.048)*step(q.x,.37);
                        color=lerp(color,brass,mark);
                        color*=1-.42*step(q.x,.25)*step(abs(q.y-1.6),.21)*etchedLine(q.y-1.6-round((q.y-1.6)*6)/6,.024);
                    }
                    if(abs(_Lock-7)<.5 && _Kind==3) {
                        float r=length(p.xy-float2(2,-1));
                        color=lerp(color,brass,etchedLine(r-.3,.04));
                        color*=1-.5*(1-smoothstep(.14,.17,r));
                    }
                    if(abs(_Lock-8)<.5 && _Kind==2) {
                        float2 q=abs(p.xy-float2(1,4));
                        float diamond=abs(abs(q.x-1)+q.y-.24);
                        color=lerp(color,float3(.24,.49,.79),etchedLine(diamond,.05));
                    }
                    if(abs(_Lock-9)<.5 && _Kind>1.5) {
                        bool up=(_Kind==2 || _Kind==4 || _Kind==5 || _Kind==6 || _Kind==9);
                        float2 q=abs(frac((up?p.xy:p.yx)+float2(.5,0))-.5);
                        float grip=step(q.x,.23)*step(q.y,.24)*etchedLine(q.y-round(q.y/.17)*.17,.026);
                        color*=1-.43*grip;
                    }
                    if(_Lock>9.5 && _Kind>1.5) {
                        float2 q=p.xy-float2(1,0);
                        float r=length(q)-_Kind;
                        float a=atan2(q.y,q.x);
                        float ticks=etchedLine(sin(a*12),.07)*step(abs(r-.18),.096);
                        float gem=1-smoothstep(.17,.21,abs(r)+abs(q.y))*step(0,q.x);
                        color=lerp(color,brass,saturate(ticks+gem*step(0,q.x)));
                        color*=1-.24*etchedLine(r+.27,.022);
                    }
                }
                if(_Lock>10.5 && n.z<-.94) {
                    if(_Kind<.5 && p.z<-1.4) {
                        float2 q=abs(p.xy-float2(_Lock<11.5?5:abs(_Lock-13)<.5?2:4,_Lock>14.5?sign(p.y)*3:0));
                        color=lerp(color,float3(1,.99,.83),1-smoothstep(.58,.62,sqrt(q.x)+sqrt(q.y)));
                    }
                    if(abs(_Lock-11)<.5 && _Kind>1.5) {
                        float2 q=p.xy-float2(_Kind-3,(_Kind==2||_Kind==5||_Kind==6)?2:1);
                        float pin=1-smoothstep(.12,.15,length(q-float2(-.06,-.16)));
                        pin=max(pin,step(abs(q.x-.05),.033)*step(abs(q.y-.12),.29));
                        pin=max(pin,step(abs(q.y+.46*q.x-.44),.054)*step(abs(q.x-.15),.14));
                        color=lerp(color,float3(1,.96,.82),pin);
                        color*=1-.45*step(abs(q.x),.25)*etchedLine(abs(q.y)-1.18,.025);
                    }
                    if(abs(_Lock-12)<.5 && _Kind>1.5) {
                        float2 q=p.xy-(_Kind<2.5?float2(3,0):float2(1,2));
                        color=lerp(color,brass,1-smoothstep(.10,.13,length(abs(q)-float2(0,1))));
                        color*=1-.4*step(abs(q.x),.25)*step(abs(q.y),.2)*etchedLine(q.y-round(q.y/.15)*.15,.026);
                    }
                    if(abs(_Lock-13)<.5 && _Kind==2) {
                        float2 q=abs(p.xy-float2(.5,0));
                        float gem=etchedLine(q.x+q.y-.74,.045)+1-smoothstep(.25,.28,q.x+q.y);
                        color=lerp(color,brass,saturate(gem));
                    }
                    if(_Lock>14.5) {
                        if(_Kind==1 && p.z>0)color*=.14;
                        if(_Kind>1.5) {
                            float2 q=abs(p.xy-float2(1,_Kind==2?1.5:-1.5));
                            color*=1-.52*step(q.x,.22)*step(q.y,.19)*etchedLine(q.y-round(q.y/.15)*.15,.024);
                        }
                        if(_Kind==1 && p.z<-1.45 && abs(p.y)<.45)
                            color=lerp(color,brass,etchedLine(abs(p.y)-.12,.025));
                    }
                }
                if(abs(_Lock-14)<.5 && abs(n.x)>.96 && _Kind>1.5) {
                    float2 q=_Kind==2?float2(p.z,p.y):_Kind==3?float2(p.z,-p.y):float2(p.y,-p.z);
                    color=lerp(color,brass,step(abs(q.y-2),.34)*etchedLine(abs(q.x)-.7,.065));
                }
                if(_Crest>.5 && abs(_Kind-1)<.5 && n.z<-.94 && p.z<-1.45) {
                    float2 q=p.xy+float2(0,.5);
                    float r=length(q);
                    float a=atan2(q.y,q.x);
                    float2 corner=abs(q)-float2(1.95,2.44);
                    float trim=etchedLine(r-1.98,.069)+etchedLine(r-1.79,.016);
                    trim+=etchedLine(r-1.48,.018)+step(abs(r-1.65),.064)*etchedLine(sin(a*24),.18);
                    trim+=etchedLine(length(corner)-.17,.023)+1-smoothstep(.08,.1,length(corner));
                    float2 edgeDist=float2(2.24,2.74)-abs(q);
                    trim+=step(0,min(edgeDist.x,edgeDist.y))*etchedLine(min(edgeDist.x,edgeDist.y),.026);
                    float moon=(1-smoothstep(1.14,1.16,length(q+float2(.14,0))))
                        *smoothstep(.98,1.01,length(q-float2(.31,.39)));
                    float2 glint=abs(q-float2(.58,.36));
                    float gem=1-smoothstep(.68,.71,sqrt(glint.x)+sqrt(glint.y));
                    float shine=pow(saturate(cos(a*2+1.7+_Time.y*.8)),6);
                    float3 metal=lerp(float3(.92,.34,.035),float3(1.55,1.23,.46),saturate(.52+.27*q.y+.46*shine));
                    color=lerp(float3(.069,.035,.27),float3(.24,.113,.76),saturate(.49+.13*q.y-.09*q.x));
                    color*=1-.48*step(r,1.9);
                    color=lerp(color,metal,saturate(trim+moon+gem));
                }
                color*=1-.47*saturate(occlusion);
                color+=edge*float3(.19,.18,.31);
                color*=1+min(_Light,0)*.46;
                color+=max(0,_Light)*(.12*base+(.035+.38*edge)*float3(1,.9,.68));
                color=lerp(color,float3(1,.42,.22),.6*_Flash);
                return float4(color,1);
            }
            ENDCG
        }
    }
}
