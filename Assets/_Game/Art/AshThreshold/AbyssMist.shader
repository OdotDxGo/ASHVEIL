Shader "ForgottenKhan/AbyssMist"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct V {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
            V vert(appdata_base v){V o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord.xy;return o;}
            float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
            float noise(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);}
            float4 frag(V i):SV_Target {
                float2 uv=i.uv*float2(13,6)+float2(_Time.y*.012,-_Time.y*.025);
                float n=noise(uv)*.55+noise(uv*2.2)*.30+noise(uv*4.4)*.15;
                return float4(lerp(float3(.012,.11,.072),float3(.07,.54,.30),n),.26+.37*n);
            }
            ENDCG
        }
    }
}
