// Creeps in from the edges of your screen: ink while blinded, frost while frozen, and so on.
// GameHud sets the Image's color, and _Cover: 0 is clear, 1 covers everything.
Shader "Game/Screen Effect"
{
    Properties
    {
        [HideInInspector] _MainTex ("", 2D) = "white" {}
        [NoScaleOffset] _NoiseMap ("Noise", 2D) = "gray" {}
        _Cover ("Covered", Range(0, 1)) = 0
        _Streaks ("Smooth (0) or veined (1)", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off ZTest Always Cull Off
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "UnityCG.cginc"

            sampler2D _NoiseMap;
            float _Cover, _Streaks;

            struct Varyings { float4 position : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };

            Varyings Vertex(appdata_full input)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.color = input.color;
                output.uv = input.texcoord.xy;
                return output;
            }

            fixed4 Fragment(Varyings input) : SV_Target
            {
                float2 fromMiddle = input.uv * 2 - 1;
                float2 aspect = float2(_ScreenParams.x / _ScreenParams.y, 1);
                float distance = length(fromMiddle) / 1.414;
                float2 drift = _Time.y * float2(0.03, 0.05);
                float slow = tex2D(_NoiseMap, input.uv * aspect * 0.7 + drift).r;
                float fine = tex2D(_NoiseMap, input.uv * aspect * 1.6 - drift * 1.7).r;
                float vein = 1 - tex2D(_NoiseMap, input.uv * aspect * 0.9 + (slow - 0.5) * 0.15).g;

                float shape = distance + (slow - 0.5) * 0.45 + (fine - 0.5) * 0.25;
                shape += _Streaks * (pow(vein, 6) * 0.5 - 0.1);
                float threshold = lerp(1.5, -0.65, _Cover);
                float amount = smoothstep(threshold, threshold + 0.45, shape);
                fixed4 color = input.color;
                color.rgb *= 0.7 + fine * 0.6;
                color.a *= amount;
                return color;
            }
            ENDHLSL
        }
    }
}
