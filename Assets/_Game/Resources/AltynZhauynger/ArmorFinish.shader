Shader "ForgottenKhan/ArmorFinish"
{
    Properties
    {
        _Tint ("Finish", Color) = (0.5, 0.28, 0.09, 1)
        _Gloss ("Gloss", Range(0, 1)) = 0.35
        _Glow ("Glow", Range(0, 3)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" }
        Pass
        {
            Name "Armor lighting"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
            half4 _Tint;
            half _Gloss;
            half _Glow;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half3 normalWS : TEXCOORD1; };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                half3 normal = normalize(input.normalWS);
                half3 view = normalize(GetWorldSpaceViewDir(input.positionWS));
                half3 key = normalize(half3(-0.42h, 0.75h, -0.48h));
                half3 rimDirection = normalize(half3(0.72h, 0.33h, 0.62h));
                half light = saturate(dot(normal, key));
                half specular = pow(saturate(dot(normal, normalize(view + key))), 22.0h) * _Gloss;
                half rim = pow(1.0h - saturate(dot(normal, view)), 3.0h) * saturate(dot(normal, rimDirection));
                half3 color = _Tint.rgb * (0.35h + light * 0.68h + _Glow);
                color += specular * half3(0.61h, 0.42h, 0.23h) + rim * half3(0.025h, 0.10h, 0.13h);
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
}
