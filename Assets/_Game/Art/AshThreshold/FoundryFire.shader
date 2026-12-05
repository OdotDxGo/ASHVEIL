Shader "ForgottenKhan/FoundryFire"
{
    Properties { _Phase ("Phase", Float)=0 _Power ("Power", Float)=1 _Blue ("Blue flame", Float)=0 }
    SubShader
    {
        Tags { "Queue"="Transparent+20" "RenderType"="Transparent" }
        Pass
        {
            Cull Off ZWrite Off Blend One One
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _Phase, _Power, _Blue;
            struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            V vert(appdata_base v){ V o; o.pos=UnityObjectToClipPos(v.vertex); o.uv=v.texcoord.xy; return o; }
            float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
            float noise(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);
                return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);}
            float4 frag(V i):SV_Target
            {
                float2 p=i.uv*2-1;
                float t=_Time.y*2.8+_Phase;
                float n=noise(float2(p.x*4,p.y*5-t))*.65+noise(float2(p.x*10+4,p.y*10-t*1.8))*.35;
                float drift=.18*sin(p.y*7-t*2)+.11*sin(p.y*13+t);
                float2 q=float2(p.x+drift*saturate(p.y+.25),p.y+.24);
                float taper=lerp(1.15,2.4,saturate((p.y+.3)*.8));
                float d=length(float2(q.x*taper,q.y*.88));
                float w=saturate(1-d+(n-.5)*.49);
                float edge=smoothstep(.02,.26,w);
                float tongues=smoothstep(.14,.6,w+(n-.5)*.33);
                float core=exp(-dot(float2(p.x,p.y+.30),float2(p.x,p.y+.30))*13);
                float halo=exp(-dot(p,p)*3.7)*.075;
                float3 col=float3(.018,.88,.20)*edge*.65 + float3(.05,1.55,.59)*tongues*.60
                           + float3(.62,1.6,1.05)*core*1.5+float3(.04,.55,.16)*halo;
                col=lerp(col,float3(col.r*.71+col.g*.10,col.g*.56+col.b*.24,col.g*1.10),_Blue);
                float mask=smoothstep(0,.27,1-abs(p.x))*smoothstep(0,.27,1-abs(p.y));
                return float4(col*_Power*mask,1);
            }
            ENDCG
        }
    }
}
