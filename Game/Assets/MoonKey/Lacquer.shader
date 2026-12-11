Shader "Gecme/MoonLacquer"
{
    Properties {
        _Color ("Enamel", Color) = (1,1,1,1)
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
            float _Kind, _Light, _Flash;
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
                    float2 q=abs(p.xy-float2(-3,sign(p.y)));
                    float star=1-smoothstep(.51,.55,sqrt(q.x)+sqrt(q.y));
                    color=lerp(color,float3(1,.93,.52),star*step(.92,abs(n.z)));
                }
                if(_Kind>1.5 && n.z<-.96) {
                    float2 grip = _Kind>3.5 ? p.yx-float2(-2,0) : p.xy-float2(_Kind<2.5?1:-1,1);
                    float d=abs(grip.y-round(grip.y/.15)*.15);
                    float mask=step(abs(grip.y),.2)*etchedLine(max(abs(grip.x)-.2,0),.03);
                    color*=1-.44*mask*etchedLine(d,.026);
                    color+=mask*etchedLine(d-.04,.012)*.12;
                }
                if(abs(_Kind-1)<.5 && n.z<-.96 && abs(p.x)>.65 && abs(p.x)<1.38) {
                    float2 q=p.xy-float2(sign(p.x),p.y>0?1:-3);
                    float r=length(q);
                    float coin=1-smoothstep(.112,.128,r);
                    color=lerp(color,float3(.19,.11,.33),1-smoothstep(.145,.16,r));
                    color=lerp(color,float3(.98,.64,.23)*(.86+q.y*2.2),coin);
                    color*=1-.6*etchedLine(dot(q,float2(.71,.71)),.014)*step(r,.075);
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
