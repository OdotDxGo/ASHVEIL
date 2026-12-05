Shader "ForgottenKhan/MatrixTimeWave"
{
 Properties { _Opacity ("Opacity", Range(0,1)) = .8 }
 SubShader
 {
  Tags { "Queue"="Transparent+20" "RenderType"="Transparent" }
  Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
  Pass
  {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   float _Opacity;
   struct appdata { float4 vertex:POSITION; float3 normal:NORMAL; };
   struct v2f { float4 pos:SV_POSITION; float3 n:TEXCOORD0; float3 world:TEXCOORD1; };
   v2f vert(appdata v)
   {
     v2f o; o.pos=UnityObjectToClipPos(v.vertex);
     o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
     o.n=UnityObjectToWorldNormal(v.normal); return o;
   }
   fixed4 frag(v2f i):SV_Target
   {
     float3 viewDir=normalize(_WorldSpaceCameraPos-i.world);
     float rim=pow(1-abs(dot(normalize(i.n),viewDir)),2.4);
     return float4(1,1,1,saturate((.06+.84*rim)*_Opacity));
   }
   ENDCG
  }
 }
}
