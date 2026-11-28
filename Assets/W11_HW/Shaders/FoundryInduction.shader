Shader "W11/Foundry Induction"
{
    Properties
    {
        [HDR] _PulseColor("Induction pulse", Color) = (2.05, 0.88, 0.22, 1)
        _PulseRate("Pulse rate", Float) = 2.43
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+10" "RenderType" = "Transparent" }
        Pass
        {
            Name "PulsedInduction"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _PulseColor;
                float _PulseRate;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float u = input.uv.x;
                float v = input.uv.y * 2.0 - 1.0;
                float advance = u * 6.8 - _Time.y * _PulseRate;
                float impulse = pow(saturate(.5 + .5 * cos(advance * 6.283185)), 9.0);
                float wake = pow(saturate(.5 + .5 * cos(advance * 6.283185 + 1.65)), 6.0);
                float waist = abs(v) - .33;
                float spine = exp2(-55.0 * v * v);
                float rails = exp2(-54.0 * waist * waist);
                float haze = exp2(-5.0 * v * v) * .085;
                float source = smoothstep(0.0, .023, u);
                float density = spine * (.20 + .71 * impulse) + rails * wake * .58 + haze;
                return half4(_PulseColor.rgb * density * source, 0.0);
            }
            ENDHLSL
        }
    }
}
