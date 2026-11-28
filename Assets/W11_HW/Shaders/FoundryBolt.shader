Shader "W11/Foundry Bolt"
{
    Properties
    {
        [HDR] _CoreColor("Core", Color) = (3.15, .61, 5.42, 1)
        [HDR] _GlowColor("Glow", Color) = (1.05, .17, 3.35, 1)
        _FlowDirection("Flow", Vector) = (-2.75, .38, 0, 0)
        _Tail("Tail", Range(0, 1)) = .49
        _TailSharpness("Tail Sharpness", Float) = 6.7
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+11" "RenderType" = "Transparent" }
        Pass
        {
            Name "SpiralWake"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _CoreColor, _GlowColor, _FlowDirection;
                float _Tail, _TailSharpness;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; float3 normalWS : TEXCOORD2; };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float u = input.uv.x;
                float v = input.uv.y;
                float clock = _Time.y;
                float3 axis = TransformObjectToWorldDir(float3(0, 0, 1));
                float3 eye = GetWorldSpaceNormalizeViewDir(input.positionWS);
                float viewFade = lerp(.56, 1.0, smoothstep(.08, .8, abs(dot(axis, eye))));
                float facing = saturate(dot(normalize(input.normalWS), eye));
                float spiral = frac(v * 3.0 + u * 2.35 - clock * _FlowDirection.y);
                float helix = pow(saturate(.5 + .5 * cos(spiral * 6.283185)), 11.0);
                float packet = .49 + .51 * pow(saturate(.5 + .5 * sin((u * 5.4 + clock * _FlowDirection.x) * 6.283185)), 4.0);
                float headDist = (u - .84) * 10.8;
                float core = exp2(-headDist * headDist) * pow(.36 + .64 * facing, 1.5);
                float tip = 1.0 - smoothstep(.95, 1.0, u);
                float tail = pow(smoothstep(0.0, _Tail, u), _TailSharpness * .29) * tip;
                float3 charge = _CoreColor.rgb * core * .77;
                float3 wake = _GlowColor.rgb * (helix * packet * .59 + .17 * facing) * tail;
                return half4((charge + wake) * viewFade, 0.0);
            }
            ENDHLSL
        }
    }
}
