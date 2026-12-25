// See-through shells: the Shield (hexagons) and the Ice Box (cracks). Bright at the outline, faint in
// the middle. _Grow builds it from the floor up. _Hit flashes the whole shell when it takes damage.
Shader "Game/Energy Shell"
{
    Properties
    {
        _NoiseMap ("Noise", 2D) = "gray" {}
        [HDR] _BaseColor ("Color (above 1 glows)", Color) = (0.3, 0.7, 2, 1)
        [HDR] _LineColor ("Pattern color", Color) = (0.6, 1.4, 4, 1)
        _Fill ("Solid in the middle", Range(0, 1)) = 0.08
        _Rim ("Outline sharpness", Range(0.5, 8)) = 2.5
        _Hexagons ("Hexagons (0) or cracks (1)", Range(0, 1)) = 0
        _Scale ("Pattern size, per metre", Range(0.5, 20)) = 6
        _Speed ("Movement", Range(0, 2)) = 0.4
        _Height ("Height, metres", Float) = 2.1
        _Grow ("Built", Range(0, 1)) = 1
        _Hit ("Just hit", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha, Zero One
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_NoiseMap); SAMPLER(sampler_NoiseMap);
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor, _LineColor;
                float _Fill, _Rim, _Hexagons, _Scale, _Speed, _Height, _Grow, _Hit;
            CBUFFER_END

            struct Attributes { float4 position : POSITION; float3 normal : NORMAL; };
            struct Varyings { float4 position : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; float3 offset : TEXCOORD2; };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.world = TransformObjectToWorld(input.position.xyz);
                output.position = TransformWorldToHClip(output.world);
                output.normal = TransformObjectToWorldNormal(input.normal);
                output.offset = mul((float3x3)UNITY_MATRIX_M, input.position.xyz);
                return output;
            }

            // 1 on the lines between hexagons, 0 inside them. Also gives each hexagon its own number.
            float HexagonLines(float2 p, out float id)
            {
                const float2 s = float2(1, 1.7320508);
                float4 centre = floor(float4(p, p - float2(0.5, 1)) / s.xyxy) + 0.5;
                float4 h = float4(p - centre.xy * s, p - (centre.zw + 0.5) * s);
                bool first = dot(h.xy, h.xy) < dot(h.zw, h.zw);
                float2 cell = first ? h.xy : h.zw;
                float2 name = first ? centre.xy : centre.zw + 0.5;
                id = frac(sin(dot(name, float2(12.9898, 78.233))) * 43758.5453);
                cell = abs(cell);
                return smoothstep(0.4, 0.49, max(dot(cell, s * 0.5), cell.x));
            }

            half4 Fragment(Varyings input, bool front : SV_IsFrontFace) : SV_Target
            {
                float3 view = GetWorldSpaceNormalizeViewDir(input.world);
                float3 normal = normalize(input.normal) * (front ? 1 : -1);
                float rim = pow(1 - saturate(dot(normal, view)), _Rim);

                float around = atan2(input.offset.x, input.offset.z);
                float2 flat = float2(around * 0.65, input.offset.y);
                float wave = SAMPLE_TEXTURE2D(_NoiseMap, sampler_NoiseMap, flat * 0.35 + _Time.y * _Speed * float2(0.05, -0.12)).r;

                float id;
                float hexagons = HexagonLines(flat * _Scale, id);
                hexagons = hexagons * (0.35 + wave) + step(0.8, frac(id + _Time.y * _Speed * 0.35)) * 0.3;
                float crack = SAMPLE_TEXTURE2D(_NoiseMap, sampler_NoiseMap, (input.world.xy + input.world.zz) * _Scale * 0.08).g;
                float cracks = smoothstep(0.09, 0.0, crack) + wave * 0.25;
                float lines = lerp(hexagons, cracks, _Hexagons);

                // Built from the bottom up, with a bright ragged edge.
                float height = saturate(input.offset.y / _Height + 0.5) + (wave - 0.5) * 0.18;
                float built = _Grow * 1.25 - height - 0.05;
                clip(built);
                float edge = smoothstep(0.12, 0, built) * step(_Grow, 0.98);

                half3 color = _BaseColor.rgb * (0.25 + rim) + _LineColor.rgb * (lines * (0.25 + rim) + edge * 2 + _Hit);
                float alpha = saturate(_Fill + rim * 0.75 + lines * 0.3 + edge + _Hit * 0.4);
                return half4(color, alpha * _BaseColor.a * (front ? 1 : 0.5));
            }
            ENDHLSL
        }
    }
}
