Shader "DragonTreasure/WaterCurtain"
{
    Properties
    {
        [HDR] _BaseColor ("Water color", Color) = (0.035, 0.62, 1.5, 0.8)
        _Dissolve ("Collapse / dissolve", Range(0, 1)) = 0
        _Impact ("Impact ripple intensity", Float) = 0
        _ImpactCenter ("Impact center (UV)", Vector) = (0.5, 0.5, 0, 0)
        _FlowSpeed ("Flow speed", Float) = 1
        _TimeOverride ("Preview time (-1 = live)", Float) = -1
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
        }
        Pass
        {
            Name "WaterCurtain"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _ImpactCenter;
                float _Dissolve;
                float _Impact;
                float _FlowSpeed;
                float _TimeOverride;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }
            float Noise21(float2 p)
            {
                float2 cell = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash21(cell), Hash21(cell + float2(1, 0)), f.x),
                            lerp(Hash21(cell + float2(0, 1)), Hash21(cell + 1.0), f.x), f.y);
            }
            float Fbm(float2 p)
            {
                return Noise21(p) * 0.57 + Noise21(p * 2.07 + 13.7) * 0.29
                     + Noise21(p * 4.13 + 35.2) * 0.14;
            }
            float EffectTime()
            {
                return _TimeOverride >= 0.0 ? _TimeOverride : _Time.y;
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                float t = EffectTime() * _FlowSpeed;
                float3 position = input.positionOS.xyz;
                // Subtle movement keeps an unsubdivided quad usable; UV flow supplies detail.
                position.z += sin(input.uv.y * 13.0 + t * 2.4) * 0.026
                            + sin(input.uv.x * 19.0 - t * 1.6) * 0.018;
                output.positionCS = TransformObjectToHClip(position);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                float t = EffectTime() * _FlowSpeed;
                float collapse = saturate(_Dissolve);
                float2 flowingUV = float2(uv.x, uv.y + t * 0.31);
                float broad = Fbm(flowingUV * float2(8.0, 4.5));
                float streakNoise = Fbm(flowingUV * float2(54.0, 3.2)
                                       + float2(broad * 1.1, 0));
                float streaks = smoothstep(0.51, 0.84, streakNoise);
                float fine = pow(saturate(0.5 + 0.5 * sin(uv.x * 148.0
                                 + broad * 7.0 + t * 0.8)), 12.0);
                float folds = 0.5 + 0.5 * sin(uv.x * 38.0 + broad * 5.0 + t);

                float sideDistance = min(uv.x, 1.0 - uv.x);
                float verticalDistance = min(uv.y, 1.0 - uv.y);
                float silhouette = smoothstep(0, 0.018, sideDistance)
                                 * smoothstep(0, 0.018, verticalDistance);
                float border = exp(-sideDistance * 100.0)
                             + exp(-verticalDistance * 105.0) * 0.7;

                // Noise multiplied by the curtain silhouette follows the class mask principle.
                // The rising cutoff erodes the sheet from its lower edge as it collapses.
                float dissolveField = saturate(Fbm(uv * float2(7, 9)
                                      + float2(t * 0.10, t * 0.06)) * 0.62 + uv.y * 0.38);
                float threshold = lerp(-0.12, 1.15, collapse);
                float remaining = smoothstep(threshold, threshold + 0.055, dissolveField);
                float dissolveRim = (1.0 - smoothstep(0, 0.065, abs(dissolveField - threshold)))
                                  * smoothstep(0.005, 0.08, collapse)
                                  * (1.0 - smoothstep(0.92, 1.0, collapse));

                float2 toImpact = (uv - _ImpactCenter.xy) * float2(1.0, 1.45);
                float radius = length(toImpact);
                float rippleWave = 0.5 + 0.5 * cos(radius * 90.0 - t * 12.0);
                float ripples = pow(saturate(rippleWave), 10.0) * exp(-radius * 6.0)
                              * max(0.0, _Impact);
                float impactCore = exp(-radius * radius * 230.0) * max(0.0, _Impact);

                float brightness = 0.38 + broad * 0.56 + folds * 0.16
                                 + streaks * 1.25 + fine * 0.27;
                float3 color = _BaseColor.rgb * brightness;
                color += float3(0.13, 0.82, 1.5) * (border * 1.5 + dissolveRim * 2.6);
                color += float3(0.7, 1.15, 1.6) * (ripples * 1.6 + impactCore * 0.8);
                float opacity = (0.28 + broad * 0.29 + streaks * 0.26 + border * 0.23
                               + ripples * 0.16) * _BaseColor.a;
                opacity *= silhouette * remaining;
                // Exact endpoints: intact at zero, fully absent at one.
                opacity *= 1.0 - step(0.9999, collapse);
                return half4(color, saturate(opacity));
            }
            ENDHLSL
        }
    }
    Fallback Off
}
