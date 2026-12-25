// Lights up the air. For every pixel it walks from the camera to the first surface in small steps.
// At each step it asks: how thick is the fog here, and which lights reach this spot? Shadows are
// checked too, which is what makes visible shafts of light through doorways and past pillars.
//
// VolumetricFogFeature runs it, on Assets/Settings/PC_Renderer. Tune it on the DungeonFog material.
Shader "Game/Volumetric Fog"
{
    Properties
    {
        _Density ("Density", Range(0, 0.2)) = 0.04
        _LightStrength ("Light in the fog", Range(0, 5)) = 1
        [HDR] _Ambient ("Colour of unlit fog", Color) = (0.01, 0.012, 0.02, 1)
        _NoiseAmount ("Noise amount", Range(0, 1)) = 0.6
        [NoScaleOffset] _NoiseMap ("Noise map (3D, repeats)", 3D) = "gray" {}
        _NoiseScale ("Noise repeats per metre", Range(0.01, 0.5)) = 0.07
        _Drift ("Drift (metres a second)", Vector) = (0.15, 0.05, 0.1, 0)
        _FloorFog ("Extra fog near the floor", Range(0, 4)) = 1
        _MaxDistance ("Distance", Range(5, 60)) = 35
        [IntRange] _Steps ("Steps (quality)", Range(8, 48)) = 20
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZTest Always ZWrite Off Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
        #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float _Density, _LightStrength, _NoiseAmount, _NoiseScale, _FloorFog, _MaxDistance, _Steps;
            float4 _Ambient, _Drift;
        CBUFFER_END

        TEXTURE3D(_NoiseMap);
        float4 _FogSize; // Width, height, and 1 / each, of the small fog image.
        ENDHLSL

        Pass
        {
            Name "March"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Fog
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP

            float DensityAt(float3 position)
            {
                float3 p = (position - _Drift.xyz * _Time.y) * _NoiseScale;
                float noise = SAMPLE_TEXTURE3D_LOD(_NoiseMap, sampler_LinearRepeat, p, 0).r;
                float cloud = lerp(1, saturate(noise * 2.4 - 0.7) * 2, _NoiseAmount);
                float nearFloor = 1 + _FloorFog * exp(-max(position.y, 0) * 1.6);
                return _Density * cloud * nearFloor;
            }

            float3 LightAt(float3 positionWS, float2 uv)
            {
                float3 total = _Ambient.rgb;
                #if defined(_ADDITIONAL_LIGHTS) || USE_CLUSTER_LIGHT_LOOP
                InputData inputData = (InputData)0; // URP's light loop reads these two.
                inputData.positionWS = positionWS;
                inputData.normalizedScreenSpaceUV = uv;
                uint count = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(count)
                    Light light = GetAdditionalPerObjectLight(lightIndex, positionWS);
                    float shadow = AdditionalLightRealtimeShadow(lightIndex, positionWS, light.direction);
                    // Right next to a flame the light is endless; cap it so it doesn't become a white ball.
                    total += light.color * min(light.distanceAttenuation, 0.6) * shadow * _LightStrength;
                LIGHT_LOOP_END
                #endif
                return total;
            }

            half4 Fog(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;
                float3 surface = ComputeWorldSpacePosition(uv, SampleSceneDepth(uv), UNITY_MATRIX_I_VP);
                float3 toSurface = surface - _WorldSpaceCameraPos;
                float surfaceDistance = length(toSurface);
                float3 direction = toSurface / surfaceDistance;
                float stepLength = min(surfaceDistance, _MaxDistance) / _Steps;

                // Start each pixel at a slightly different depth, so steps don't show up as bands.
                float offset = InterleavedGradientNoise(input.positionCS.xy, 0);

                float visible = 1; // How much of what's behind still gets through.
                float3 glow = 0;
                [loop] for (int i = 0; i < (int)_Steps; i++)
                {
                    float3 position = _WorldSpaceCameraPos + direction * (i + offset) * stepLength;
                    float blocked = DensityAt(position) * stepLength;
                    glow += visible * blocked * LightAt(position, uv);
                    visible *= exp(-blocked);
                }
                return half4(glow, visible);
            }
            ENDHLSL
        }

        // Lays the small fog image over the full picture: picture * visible + glow.
        // Averages the nearest 3x3 fog pixels, which also hides the grain. Ones at a very different
        // distance barely count, so fog from the background doesn't bleed over a player's outline.
        Pass
        {
            Name "Combine"
            Blend One SrcAlpha, Zero One
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Combine

            half4 Combine(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;
                float here = LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams);
                float2 cell = uv * _FogSize.xy;
                float2 centre = floor(cell) + 0.5;

                half4 sum = 0;
                float total = 0;
                for (int y = -1; y <= 1; y++)
                for (int x = -1; x <= 1; x++)
                {
                    float2 fogPixel = centre + float2(x, y);
                    float2 fogUv = clamp(fogPixel, 0.5, _FogSize.xy - 0.5) * _FogSize.zw;
                    float there = LinearEyeDepth(SampleSceneDepth(fogUv), _ZBufferParams);
                    float2 away = max(0, 1.5 - abs(fogPixel - cell));
                    float weight = away.x * away.y / (0.02 + abs(there - here) / here) + 1e-5;
                    sum += SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_PointClamp, fogUv, 0) * weight;
                    total += weight;
                }
                return sum / total;
            }
            ENDHLSL
        }
    }
}
