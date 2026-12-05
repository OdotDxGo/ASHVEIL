Shader "ForgottenKhan/HearthFlame"
{
    Properties
    {
        _Outer ("Outer flame", Color) = (1,.23,.035,1)
        _Core ("Flame core", Color) = (1,.86,.44,1)
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Cull Off ZWrite Off Blend SrcAlpha One
        Pass
        {
            Tags { "LightMode" = "SRPDefaultUnlit" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Outer, _Core;
            CBUFFER_END
            struct Vertex { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varying { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float phase : TEXCOORD1; };
            Varying Vert(Vertex input)
            {
                Varying output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.phase = dot(TransformObjectToWorld(float3(0,0,0)), float3(.51,.2,.71));
                return output;
            }
            half4 Frag(Varying input) : SV_Target
            {
                float y = input.uv.y;
                float x = input.uv.x - .5;
                float beat = _Time.y * 8 + input.phase;
                float crest = .72 + .12 * sin(beat * 1.7) + .08 * sin(beat * 2.9);
                float center = (.055 * sin(beat + y * 10) + .038 * sin(beat * 1.37 - y * 15)) * y;
                float taper = pow(saturate(1 - y / crest), .9);
                float shape = saturate(1 - abs(x - center) / max(.008, .29 * taper));
                float heat = shape * smoothstep(0, .10, y) * taper;
                half3 color = lerp(_Outer.rgb, _Core.rgb, saturate(heat * 1.7));
                return half4(color, heat);
            }
            ENDHLSL
        }
    }
}
