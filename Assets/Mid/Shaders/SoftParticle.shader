Shader "DragonTreasure/SoftParticle"
{
    Properties
    {
        [HDR] _BaseColor ("Fire tint / intensity", Color) = (2.8, 2.2, 1.5, 1)
        _MainTex ("Particle texture (optional)", 2D) = "white" {}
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
            "PreviewType" = "Plane"
        }
        Pass
        {
            Name "ProceduralFireParticle"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _MainTex_ST;
                float _TimeOverride;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 color : COLOR;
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

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float t = _TimeOverride >= 0.0 ? _TimeOverride : _Time.y;
                float2 uv = input.uv;
                float2 p = uv * 2.0 - 1.0;
                float noise = Noise21(uv * float2(5, 7) - float2(0, t * 1.6));
                float detail = Noise21(uv * float2(11, 13) - float2(t * 0.21, t * 2.5));
                p.x += (noise - 0.5) * 0.19 * saturate(p.y + 0.65);
                float radial = saturate(1.0 - dot(p, p));
                // A radial mask times animated noise gives a soft, irregular particle edge.
                float mask = pow(radial, 1.6) * smoothstep(0.02, 0.38, radial)
                           * lerp(0.52, 1.0, noise * 0.7 + detail * 0.3);
                float hotCore = pow(radial, 3.1);
                float3 flame = lerp(float3(1.0, 0.14, 0.015),
                                    float3(1.0, 0.93, 0.48), hotCore);
                float4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex,
                                             uv * _MainTex_ST.xy + _MainTex_ST.zw);
                float3 color = flame * _BaseColor.rgb * input.color.rgb * tex.rgb;
                float alpha = mask * _BaseColor.a * input.color.a * tex.a;
                return half4(color, saturate(alpha));
            }
            ENDHLSL
        }
    }
    Fallback Off
}
