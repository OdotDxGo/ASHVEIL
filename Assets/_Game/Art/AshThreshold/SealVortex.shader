Shader "ForgottenKhan/SealVortex" {
 SubShader { Tags { "Queue"="Geometry" "RenderType"="Opaque" } Pass {
 Cull Off
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
 V vert(appdata_base v){ V o; o.pos=UnityObjectToClipPos(v.vertex); o.uv=v.texcoord.xy*2-1; return o; }
 float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.55);}
 float noise(float2 p){float2 i=floor(p),f=frac(p); f=f*f*(3-2*f);return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);}
 float4 frag(V i):SV_Target{
 float r=length(i.uv);clip(1-r);
 float a=4*r+_Time.y*.21;
 float2 q=mul(float2x2(cos(a),-sin(a),sin(a),cos(a)),i.uv)*3.6;
 float n=noise(q)*.54+noise(q*2.1)*.29+noise(q*4.3)*.17;
 float w=pow(saturate(1-abs(n-.55)*4),4)*smoothstep(.03,.7,r);
 return float4(float3(.016,.085,.075)+w*float3(.09,.63,.36)+pow(r,22)*float3(.12,.51,.29),1);}
 ENDCG
 } } }
