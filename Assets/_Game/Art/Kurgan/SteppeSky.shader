Shader "ForgottenKhan/SteppeSky"
{
    Properties
    {
        _MainTex ("Storm panorama", 2D) = "grey" {}
        _Haze ("Horizon haze", Color) = (.28,.28,.29,1)
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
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
                float longitude = atan2(direction.x, direction.z) / TWO_PI + .5;
                longitude = frac(longitude + .19);
                float u = 1.0 - abs(2.0 * longitude - 1.0);
                float altitude = asin(clamp(direction.y, -1.0, 1.0)) / HALF_PI;
                float2 uv = float2(lerp(.02, .98, u), lerp(.045, .96, saturate(altitude * 1.5)));
                half3 color = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).rgb;
                half horizon = 1.0h - smoothstep(0.0h, .095h, altitude);
                return half4(lerp(color, _Haze.rgb, horizon * .55h + saturate(-altitude * 9) * .45h), 1);
            }
            ENDHLSL
        }
    }
}
