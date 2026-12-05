Shader "ForgottenKhan/VioletSkeleton"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Back
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Input { float4 vertex : POSITION; float3 normal : NORMAL; };
            struct Varyings { float4 clip : SV_POSITION; float3 normal : TEXCOORD0; float3 position : TEXCOORD1; };
            Varyings vert(Input input)
            {
                Varyings output;
                output.clip=UnityObjectToClipPos(input.vertex);
                output.normal=UnityObjectToWorldNormal(input.normal);
                output.position=mul(unity_ObjectToWorld,input.vertex).xyz;
                return output;
            }
            half4 frag(Varyings input) : SV_Target
            {
                float3 normal=normalize(input.normal);
                float3 view=normalize(_WorldSpaceCameraPos-input.position);
                float edge=pow(1-saturate(dot(view,normal)),2.3);
                float bands=.5+.5*sin(input.position.y*11-_Time.y*2);
                float3 color=lerp(float3(.29,.085,.65),float3(.80,.54,1),edge);
                return half4(color*(.8+bands*.2),.32+edge*.38);
            }
            ENDCG
        }
    }
}
