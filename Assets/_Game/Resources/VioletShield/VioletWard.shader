Shader "ForgottenKhan/VioletWard" {
 Properties {
  _MainTex ("Frame", 2D) = "white" {}
  _Opacity ("Opacity", Float) = 1
  _UseTexture ("Use authored texture", Float) = 0
  _Grayscale ("Grayscale", Float) = 0
 }
 SubShader {
  Tags {"Queue"="Transparent+130" "RenderType"="Transparent"}
  Cull Off ZWrite Off ZTest Always Blend SrcAlpha OneMinusSrcAlpha
  Pass {
   CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   float _Opacity,_UseTexture,_Grayscale;
   float rim(float r,float center,float w){return 1-smoothstep(w,w+.007,abs(r-center));}
   float glyph(float r,float a,float ring,float speed,float count){
    float id=floor((a+_Time.y*speed)*count/6.2831853);
    float x=frac((a+_Time.y*speed)*count/6.2831853)-.5;
    float y=(r-ring)*31;
    float strokes=0;
    strokes=max(strokes,1-smoothstep(.06,.14,abs(x)) );
    strokes=max(strokes,(1-smoothstep(.055,.13,abs(y-x*(frac(id*.618)>.5?1:-1))))*step(abs(x),.34));
    strokes=max(strokes,(1-smoothstep(.05,.12,abs(y+.34)))*step(abs(x+.1),.26)*step(.48,frac(id*.381)));
    return strokes*(1-smoothstep(.44,.58,abs(y)))*step(abs(x),.43);
   }
   fixed4 frag(v2f_img i):SV_Target{
    if(_UseTexture>.5){
     float4 layer=tex2D(_MainTex,i.uv);
      layer.rgb=lerp(layer.rgb,dot(layer.rgb,float3(.2126,.7152,.0722)).xxx,_Grayscale);
     return float4(layer.rgb,layer.a*_Opacity);
    }
    float2 p=(i.uv-.5)*2;
    float r=length(p), a=atan2(p.y,p.x);
    float rings=rim(r,.91,.005)+rim(r,.86,.004)+rim(r,.74,.004)+rim(r,.69,.004)+rim(r,.56,.004)+rim(r,.48,.004);
    float writing=glyph(r,a,.805,.43,38)+glyph(r,a,.625,-.61,28)+glyph(r,a,.395,.87,18);
    float angle=a+_Time.y*.42;
    float polygon=.305*cos(3.14159/6)/cos(fmod(angle+31.4159,1.0471976)-.5235988);
    float crest=rim(r,polygon,.006)+rim(r,.15+.038*cos((a-_Time.y*.7)*8),.007);
    float ink=saturate(rings+writing+crest);
    float glow=(exp(-abs(r-.88)*33)+.5*exp(-abs(r-.68)*24))*.23;
    float veil=(1-smoothstep(.82,.96,r))*.085;
    return float4(lerp(float3(.54,.18,.94),float3(.88,.68,1),ink),saturate((ink*.78+glow+veil)*_Opacity));
   }
   ENDCG
  }
 }
}
