// Smoke, sparks, trails, marks on walls: anything that is just a picture. No lighting.
// Set the blend on the material: Src Alpha + One glows, Src Alpha + One Minus Src Alpha covers.
Shader "Game/Effect Particle"
{
    Properties
    {
        _BaseMap ("Picture", 2D) = "white" {}
        [HDR] _BaseColor ("Color (above 1 glows)", Color) = (1, 1, 1, 1)
        _SoftDistance ("Fade out near surfaces, metres", Range(0, 2)) = 0.3
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Source blend", Float) = 5
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Destination blend", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" }
        Pass
        {
            Blend [_SrcBlend] [_DstBlend], Zero One
            ZWrite Off Cull Off Offset -1, -1
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                float _SoftDistance;
            CBUFFER_END

            struct Attributes { float4 position : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 position : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; float depth : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.position = TransformObjectToHClip(input.position.xyz);
                output.depth = output.position.w;
                output.color = input.color;
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                half4 color = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv) * input.color * _BaseColor;
                if (_SoftDistance > 0)
                {
                    float2 uv = input.position.xy / _ScaledScreenParams.xy;
                    float behind = LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams);
                    color.a *= saturate((behind - input.depth) / _SoftDistance);
                }
                color.a = saturate(color.a);
                return color;
            }
            ENDHLSL
        }
    }
}
