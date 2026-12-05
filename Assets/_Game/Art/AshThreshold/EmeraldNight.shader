Shader "ForgottenKhan/EmeraldNight"
{
    Properties
    {
        _MainTex ("Moon and clouds", 2D) = "grey" {}
        _Haze ("Lower haze", Color) = (.045,.090,.081,1)
        _Exposure ("Sky brightness", Range(.4, 1.8)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
            half4 _Haze;
            half _Exposure;
            CBUFFER_END
            struct Vertex { float4 positionOS : POSITION; };
            struct Varying { float4 positionCS : SV_POSITION; float3 direction : TEXCOORD0; };
            Varying Vert(Vertex input)
            {
                Varying output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.direction = input.positionOS.xyz;
                return output;
            }
            half4 Frag(Varying input) : SV_Target
            {
                float3 direction = normalize(input.direction);
                float azimuth = atan2(direction.x, direction.z);
                float elevation = asin(clamp(direction.y, -1.0, 1.0));
                float longitude = frac(.5 + (azimuth + .20) / TWO_PI) - .5;
                float u = .5 + longitude * (360.0 / 204.0);
                float v = .095 + elevation / 1.12;
                float2 sampleUV = saturate(float2(u,v));
                half3 painted = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, sampleUV).rgb * _Exposure;
                half rear = (1.0h - smoothstep(.35h,.49h,abs(u-.5))) * (1.0h - smoothstep(.91h,1.13h,v));
                half below = smoothstep(-.11h,.045h,elevation);
                half3 unlitSky = _Haze.rgb * lerp(.42h,.8h,saturate(1.0h - elevation));
                return half4(lerp(unlitSky, painted, rear * below),1);
            }
            ENDHLSL
        }
    }
}
