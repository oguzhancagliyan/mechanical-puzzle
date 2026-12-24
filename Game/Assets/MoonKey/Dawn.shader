Shader "Gecme/MoonDawn"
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
            float _Kind, _Light, _Flash;
            float4 _LockVolumes[12], _LockExtents[12];
            int _LockCount;

            struct V {
                float4 pos : SV_POSITION;
                float3 n : TEXCOORD0;
                float3 p : TEXCOORD1;
                float3 world : TEXCOORD2;
            };
            V vert(appdata_base v) {
                V o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.p=v.vertex.xyz;
                o.n=UnityObjectToWorldNormal(v.normal);
                o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
                return o;
            }

            // Rounded rectangular borders and inlays in the machined face's own units.
            float frame(float2 p,float2 size,float radius) {
                float2 d=abs(p)-size+radius;
                return length(max(d,0))+min(max(d.x,d.y),0)-radius;
            }
            float fill(float d) {
                float width=max(.004,.55*fwidth(d));
                return 1-smoothstep(-width,width,d);
            }
            float engrave(float d,float r) { return fill(abs(d)-r); }
            float star(float2 p,float size) {
                float2 q=sqrt(abs(p));
                return fill((q.x+q.y)*(q.x+q.y)-size);
            }
            float grainHash(float2 p) {
                float3 a=frac(float3(p.xyx)*float3(.1031,.103,.0973));
                a+=dot(a,a.yzx+33.33);
                return frac((a.x+a.y)*a.z);
            }

            // Project the moving boxes onto the key light ray. Penumbra grows with distance.
            float2 shadows(float3 pos,float3 n,float3 sun) {
                float ambient=0,shade=0;
                float3 origin=pos+.045*n;
                for(int j=0;j<_LockCount;j++) {
                    float3 v=_LockVolumes[j].xyz-origin;
                    float3 b=_LockExtents[j].xyz-.024;
                    float3 contact=v-clamp(v,-b,b);
                    float front=saturate((dot(v,n)+dot(b,abs(n)))*5);
                    // The rounded corner is inside its own rectangular proxy.
                    front*=smoothstep(-.045,.01,dot(contact,n));
                    ambient+=front*exp2(-4.6*length(contact));
                    float3 t=v/sun, dt=b/abs(sun);
                    float3 lo=t-dt,hi=t+dt;
                    float nearT=max(0,max(lo.x,max(lo.y,lo.z)));
                    float farT=min(hi.x,min(hi.y,hi.z));
                    float blur=.085+.27*nearT;
                    shade=max(shade,front*smoothstep(-blur,blur,farT-nearT));
                }
                return float2(exp2(-1.32*ambient),1-shade*.86);
            }

            float3 setting(float3 col,float2 q,float3 gold) {
                float r=length(q);
                float3 seat=gold*(.63+.4*sin(28*r)+q.y);
                seat=lerp(seat,float3(.012,.006,.014),fill(r-.119));
                float3 gem=float3(.004,.056,.15)+float3(.01,.57,1.25)*saturate(.51-5*q.y);
                gem+=float3(1,1,.96)*fill(length(q-float2(-.035,.04))-.025);
                seat=lerp(seat,gem,fill(r-.092));
                return lerp(col,seat,fill(r-.18));
            }

            float3 keyFace(float3 col,float3 gold,float2 p) {
                float2 q=p+float2(3,0);
                float outer=frame(q,float2(1.31,1.31),.17);
                float inner=frame(q,float2(.67,.67),.15);
                float groove=min(abs(outer),abs(inner));
                float shaft=engrave(frame(p-float2(.36,0),float2(1.88,.254),.118),.022);
                col*=1-.74*max(engrave(groove,.024),shaft);
                col+=gold*.53*engrave(groove-.042,.013);
                float2 a=float2(q.x,abs(q.y)-1);
                float cut=abs(a.x)+abs(a.y);
                col=lerp(col,float3(.004,.022,.079),fill(cut-.25));
                col=lerp(col,gold*1.65,star(a,.236));
                float2 jewel=q+float2(1,0);
                col=lerp(col,gold*1.65,engrave(length(jewel)-.294,.019));
                col*=1-.67*engrave(length(jewel)-.254,.018);
                col=setting(col,jewel,gold);
                return col;
            }

            float3 caseBack(float3 col,float3 gold,float2 p) {
                float2 c=p+float2(0,1);
                float radius=length(c);
                float theta=atan2(c.y,c.x);
                float dial=engrave(frame(c,float2(1.32,2.32),.16),.026);
                dial+=engrave(radius-1.1,.032)+engrave(radius-.79,.019);
                dial+=engrave(sin(theta*16),.13)*fill(abs(radius-.94)-.064);
                dial+=star(float2(c.x,abs(c.y)-1.77),.36);
                col=lerp(col,float3(.003,.018,.087),fill(radius-.78));
                float moon=fill(length(c+float2(.09,0))-.55)*
                    (1-fill(length(c-float2(.158,.14))-.51));
                dial+=moon+star(c-float2(.245,.155),.237);
                col=lerp(col,gold*1.32,saturate(dial));
                return setting(col,abs(c)-float2(1,2),gold);
            }

            float3 caseFace(float3 col,float3 gold,float2 p) {
                float upright=frame(p+float2(1,1),float2(.32,2.32),.128);
                float foot=frame(p+float2(0,3),float2(1.32,.32),.128);
                float stripe=abs(min(foot,upright));
                col=lerp(col,gold,saturate(engrave(stripe,.025)+.45*engrave(stripe-.078,.011)));
                float2 q=p+float2(1,1);
                float r=length(q);
                col=lerp(col,float3(.005,.012,.056),fill(r-.295));
                float crescent=fill(length(q+float2(.035,0))-.21)*
                    (1-fill(length(q-float2(.063,.054))-.188));
                float2 chain=float2(q.x,abs(q.y)-.96);
                float kite=abs(chain.x)*1.9+abs(chain.y);
                float trim=max(crescent,star(q-float2(.102,.049),.103));
                trim=max(trim,engrave(r-.291,.018));
                trim=max(trim,fill(kite-.17));
                trim=max(trim,engrave(q.x,.011)*step(.39,abs(q.y))*step(abs(q.y),1.67));
                trim=max(trim,star(p+float2(0,3),.224));
                col=lerp(col,gold*1.5,trim);
                col=setting(col,float2(q.x,abs(q.y)-2),gold);
                return setting(col,p-float2(1,-3),gold);
            }

            float3 latchFace(float3 col,float3 gold,float2 q) {
                float f=frame(q,float2(.33,1.81),.13);
                col*=1-.52*engrave(f,.044);
                col=lerp(col,gold,engrave(f,.019));
                float2 grip=q-float2(0,.15);
                grip.y-=clamp(round(grip.y/.168),-1,1)*.168;
                float d=frame(grip,float2(.217,.059),.046);
                col*=1-.81*fill(d-.016);
                col=lerp(col,gold*(.82+grip.y*10),fill(d+.009));
                float2 pin=q-float2(0,1.19);
                col=lerp(col,gold*1.5,star(pin*float2(1.22,.74),.27));
                float kite=abs(q.y+1.1)+1.65*abs(q.x);
                col=lerp(col,gold,engrave(kite-.206,.038));
                return col;
            }

            float4 frag(V i) : SV_Target {
                float3 p=i.p,n=normalize(i.n);
                float3 localN=mul(n,(float3x3)unity_ObjectToWorld);
                localN=normalize(localN);
                float3 eye=UNITY_MATRIX_V[2].xyz;
                float3 sun=normalize(float3(-.65,.92,-.46));
                float2 shadow=shadows(i.world,n,sun);
                float3 r=reflect(-eye,n);
                float grazing=pow(1-saturate(dot(n,eye)),3);
                float diffuse=saturate(dot(n,sun))*shadow.y;
                float skylight=saturate(n.y*.5+.5);
                float edge=saturate(dot(n,normalize(float3(.86,.4,.42))));
                float3 light=float3(.20,.24,.46)+skylight*float3(.39,.43,.68)
                    +diffuse*float3(1.19,.98,.78)+edge*float3(.09,.26,.6);

                // Wide studio softboxes and narrow glints slide over the bevels as the lock turns.
                float sweep=.065*sin(_Time.y*.86);
                float u=r.x+.52*r.y+.156*i.world.x+.112*i.world.y+sweep;
                float strip=exp2(-52*(u+.58)*(u+.58))+.67*exp2(-140*(u-.24)*(u-.24));
                strip+=.58*exp2(-144*(u+1.25)*(u+1.25));
                float highlight=pow(saturate(dot(r,normalize(float3(-.4,.85,-.46)))),22);
                float cool=pow(saturate(dot(r,normalize(float3(.81,.53,.31)))),18);
                float3 spec=(highlight*1.45+strip*.064)*float3(1,.9,.76)*shadow.y
                    +(cool*1.4+.5*grazing)*float3(.42,.79,1.2);
                float2 uv=abs(localN.z)>.7?p.xy:abs(localN.x)>.7?p.zy:p.xz;
                float brush=grainHash(floor(uv*float2(8,145)))-.5;
                float grain=grainHash(floor(uv*103))-.5;
                float luster=.49+.23*n.y+.22*diffuse+.15*edge+.20*sin(u*8.3)+.068*brush+.048*grain;
                float3 gold=float3(1,.46,.072)*luster+float3(1,.73,.29)*(strip*.78+highlight*1.4)
                    +float3(.42,.36,.24)*(cool+grazing);
                float3 col;
                if(_Kind<.5) {
                    col=gold;
                    if(abs(localN.z)>.965)col=keyFace(col,gold,p.xy);
                } else if(_Kind<1.5) {
                    col=float3(.014,.046,.258)*light*(1+.13*grain+.22*sin(2*p.y+1.5*p.x))+spec;
                    if(abs(localN.z)>.965 && p.z>1.43)col=caseBack(col,gold,p.xy);
                    if(abs(localN.z)>.965 && p.z< -1.43)col=caseFace(col,gold,p.xy);
                    if(abs(localN.x)>.965 && abs(p.x)>1.43) {
                        float panel=frame(float2(p.z,abs(p.y+1)-2),float2(1.29,.292),.124);
                        float jewel=abs(p.z)*.64+abs(abs(p.y+1)-2);
                        col=lerp(col,gold,saturate(engrave(panel,.024)+fill(jewel-.143)));
                    }
                    if(localN.y>.965 && p.y>1.44) {
                        float trim=engrave(frame(p.xz-float2(0,.5),float2(1.31,.81),.13),.024);
                        col=lerp(col,gold,saturate(trim+star(p.xz-float2(0,.55),.32)));
                    }
                } else {
                    col=float3(.83,.012,.043)*light*(1.04+.06*grain+.24*cos(p.y*2.1))+spec*float3(1,.5,.58);
                    if(abs(localN.z)>.965 && p.z<-.45)col=latchFace(col,gold,p.xy-float2(1,.5));
                    if(abs(localN.x)>.965) {
                        float bands=engrave(abs(p.y-.5)-1.8,.034);
                        col=lerp(col,gold,bands);
                    }
                }
                col*=shadow.x*(.63+.37*shadow.y);
                col*=1+min(0,_Light)*.24;
                col+=max(0,_Light)*(.11*col+(.016+.42*grazing)*float3(1,.69,.32));
                col=lerp(col,float3(1,.42,.22),.6*_Flash);
                return float4(col,1);
            }
            ENDCG
        }
    }
}
