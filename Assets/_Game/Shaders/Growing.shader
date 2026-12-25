// Vines, roots and ice that grow out of nothing. Every point of the mesh knows the spot on the stem
// that it grows from (uv1) and when it appears, 0 to 1 (uv2.x). AppearingEffect moves _Grow.
Shader "Game/Growing"
{
    Properties
    {
        _BaseMap ("Picture", 2D) = "white" {}
        _BaseColor ("Color", Color) = (1, 1, 1, 1)
        _TipColor ("Color at the tips", Color) = (1, 1, 1, 1)
        [HDR] _Glow ("Glow along the growing edge", Color) = (0, 0, 0, 1)
        _Smoothness ("Shine", Range(0, 1)) = 0.3
        _Sway ("Sway, metres", Range(0, 0.2)) = 0.02
        _Grow ("Grown", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest" "RenderType" = "TransparentCutout" }
        Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor, _TipColor, _Glow;
            half _Smoothness;
            float _Sway, _Grow;
        CBUFFER_END

        struct Attributes { float4 position : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; float3 stem : TEXCOORD1; float2 order : TEXCOORD2; };
        struct Varyings { float4 position : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; float2 uv : TEXCOORD2; float2 order : TEXCOORD3; };

        Varyings Vertex(Attributes input)
        {
            const float edge = 0.25; // How much of the stem is still thickening.
            float grown = saturate((_Grow * (1 + edge) - input.order.x) / edge);
            float3 local = lerp(input.stem, input.position.xyz, smoothstep(0, 1, grown));
            float beat = _Time.y * 1.7 + input.order.x * 6;
            local += float3(sin(beat), 0, cos(beat * 0.8)) * _Sway * input.order.x;

            Varyings output;
            output.world = TransformObjectToWorld(local);
            output.position = TransformWorldToHClip(output.world);
            output.normal = TransformObjectToWorldNormal(input.normal);
            output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
            output.order = float2(input.order.x, grown);
            return output;
        }
        ENDHLSL

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT

            half4 Fragment(Varyings input, bool front : SV_IsFrontFace) : SV_Target
            {
                clip(input.order.y - 0.001);
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb
                             * lerp(_BaseColor.rgb, _TipColor.rgb, input.order.x);
                InputData inputData = (InputData)0;
                inputData.positionWS = input.world;
                inputData.normalWS = normalize(input.normal) * (front ? 1 : -1);
                inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.world);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.position);
                inputData.bakedGI = SampleSH(inputData.normalWS);
                inputData.shadowMask = 1;
                SurfaceData surface = (SurfaceData)0;
                surface.albedo = albedo;
                surface.smoothness = _Smoothness;
                surface.occlusion = 1;
                surface.alpha = 1;
                half rim = pow(1 - saturate(dot(inputData.normalWS, inputData.viewDirectionWS)), 3);
                surface.emission = _Glow.rgb * ((1 - input.order.y) + rim * 0.35 + 0.03);
                return half4(UniversalFragmentPBR(inputData, surface).rgb, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            half Fragment(Varyings input) : SV_Target { clip(input.order.y - 0.001); return input.position.z; }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            half4 Fragment(Varyings input) : SV_Target { clip(input.order.y - 0.001); return half4(normalize(input.normal), 0); }
            ENDHLSL
        }
    }
}
