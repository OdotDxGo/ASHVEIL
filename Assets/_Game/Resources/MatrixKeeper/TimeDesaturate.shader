Shader "ForgottenKhan/MatrixTimeDesaturate"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            ZWrite Off ZTest Always Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            float4 _MatrixTimeSphere;
            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv=input.texcoord;
                half4 source=SAMPLE_TEXTURE2D_X(_BlitTexture,sampler_LinearClamp,uv);
                float depth=SampleSceneDepth(uv);
                #if !UNITY_REVERSED_Z
                    depth=lerp(UNITY_NEAR_CLIP_VALUE,1.0,depth);
                #endif
                float3 world=ComputeWorldSpacePosition(uv,depth,UNITY_MATRIX_I_VP);
                float dist=distance(world,_MatrixTimeSphere.xyz);
                float inside=1-smoothstep(_MatrixTimeSphere.w-.6,_MatrixTimeSphere.w+.6,dist);
                if(_MatrixTimeSphere.w>=37.9)inside=1;
                half gray=dot(source.rgb,half3(.2126,.7152,.0722));
                float rim=1-smoothstep(0.0,.65,abs(dist-_MatrixTimeSphere.w));
                return half4(lerp(source.rgb,gray.xxx,saturate(inside))+rim*.17,source.a);
            }
            ENDHLSL
        }
    }
}
