Shader "W11/Foundry Barrier"
{
    Properties
    {
        [HDR] _FilmColor("Smoked glass tint", Color) = (0.09, 0.15, 0.36, 1)
        [HDR] _EdgeColor("Heated copper edge", Color) = (1.42, 0.65, 0.19, 1)
        _FilmOpacity("Film opacity", Range(0, 1)) = 0.43
        _RimPower("Rim power", Float) = 4.35
        _SweepSpeed("Sweep speed", Float) = 0.31
        _Refraction("Refraction", Range(0, .05)) = 0.018
        [HideInInspector] _ImpactPosition("Impact position", Vector) = (0, 0, 0, 0)
        [HideInInspector] _ImpactTime("Impact time", Float) = -10
        [HideInInspector] _ImpactColor("Impact color", Color) = (0, 0, 0, 1)
        [HideInInspector] _ImpactMode("Impact mode", Float) = 0
        [HideInInspector] _WaveProfile("Speed, width, lifetime, lift", Vector) = (3.48, 0.057, 0.56, 0.09)
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+13" "RenderType" = "Transparent" }
        Pass
        {
            Name "CeramicMembrane"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _FilmColor, _EdgeColor, _ImpactPosition, _ImpactColor, _WaveProfile;
                float _FilmOpacity, _RimPower, _SweepSpeed, _Refraction, _ImpactTime, _ImpactMode;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                float2 facet : TEXCOORD1;
                float2 center : TEXCOORD2;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 positionOS : TEXCOORD2;
                float2 uv : TEXCOORD3;
                float2 facet : TEXCOORD4;
                float charge : TEXCOORD5;
            };

            float Bell(float delta, float width)
            {
                float x = delta / max(width, 0.005);
                return exp2(-2.3 * x * x);
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float2 xy = input.center;
                float3 pivot = float3(xy, .36 - .30 * xy.x * xy.x - .14 * xy.y * xy.y);
                float meters = length(TransformObjectToWorld(pivot) - _ImpactPosition.xyz);
                float localAge = _Time.y - _ImpactTime - meters / max(.08, _WaveProfile.x * .88);
                float t = max(0.0, localAge);
                float rise = max(0.0, sin(t * 11.8)) * exp2(-t * 3.7);
                float settle = max(0.0, sin((t - .265) * 15.0)) * step(.265, t) * .26;
                float pulse = step(0.0, localAge) * (rise + settle) * (1.0 - smoothstep(.38, .62, t));
                float directionSign = xy.x >= 0 ? 1.0 : -1.0;
                float s, c;
                sincos(pulse * directionSign * (.29 + _ImpactMode * .11), s, c);
                float3 local = input.positionOS.xyz - pivot;
                float3 turned = float3(local.x * c + local.z * s, local.y, -local.x * s + local.z * c);
                float3 outward = normalize(float3(xy.x * .60, xy.y * .28, 1.0));
                output.positionWS = TransformObjectToWorld(pivot + turned + outward * (_WaveProfile.w * pulse));
                output.positionCS = TransformWorldToHClip(output.positionWS);
                float3 normal = input.normalOS;
                output.normalWS = TransformObjectToWorldNormal(float3(normal.x * c + normal.z * s, normal.y, -normal.x * s + normal.z * c));
                output.positionOS = input.positionOS.xyz;
                output.uv = input.uv;
                output.facet = input.facet;
                output.charge = pulse;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 normal = normalize(input.normalWS);
                float3 eye = GetWorldSpaceNormalizeViewDir(input.positionWS);
                float rim = pow(1.0 - saturate(abs(dot(normal, eye))), _RimPower);
                float2 panel = abs(input.uv);
                float edgeDistance = max(max(panel.x, panel.y), (panel.x + panel.y) / 1.71);
                float smoothing = max(.003, fwidth(edgeDistance));
                float edge = smoothstep(.91 - smoothing, .979 + smoothing, edgeDistance);
                float narrowRail = Bell(panel.y - .79, .027) * (1.0 - smoothstep(.71, .88, panel.x));
                float clock = _Time.y;
                float scan = Bell(input.positionOS.x + .57 * input.positionOS.y - (frac(clock * _SweepSpeed) * 3.25 - 1.62), .123);
                float grain = sin(input.uv.y * 116.0 + input.facet.y * 5.6) * .5 + .5;
                float face = 1.0 - input.facet.x;

                float age = clock - _ImpactTime;
                float life = step(0.0, age) * (1.0 - smoothstep(_WaveProfile.z * .38, _WaveProfile.z, age));
                float3 fromHit = TransformObjectToWorld(input.positionOS) - _ImpactPosition.xyz;
                float meters = length(fromHit);
                float radial = max(0.0, age) * _WaveProfile.x;
                float primary = Bell(meters - radial, _WaveProfile.y);
                float ember = Bell(meters - radial, _WaveProfile.y * 2.55) * .21;
                float3 hitLight = _ImpactColor.rgb * (primary + ember);
                if (_ImpactMode < .5)
                {
                    float2 hitOS = TransformWorldToObject(_ImpactPosition.xyz).xy;
                    float2 offset = input.positionOS.xy - hitOS;
                    float cut = .56 + .44 * pow(saturate(.5 + .5 * cos(atan2(offset.y, offset.x + .0001) * 9.0)), 7.0);
                    hitLight *= cut;
                    hitLight += float3(.43, 1.55, 3.45) * exp2(-meters * 17.0) * saturate(1.0 - age * 4.5);
                }
                else if (_ImpactMode < 1.5)
                {
                    float offsetFront = Bell(meters - max(0.0, radial - .21), _WaveProfile.y * .56) * step(.105, age);
                    hitLight += float3(3.75, 1.47, .27) * offsetFront * .51;
                }
                else
                {
                    float late = Bell(meters - max(0.0, radial * .71 - .16), _WaveProfile.y * .43) * step(.14, age);
                    hitLight += float3(.46, 1.1, 4.38) * late * .62;
                    hitLight += _ImpactColor.rgb * Bell(meters - radial * .58, _WaveProfile.y * 3.13) * .16;
                }

                float2 screen = GetNormalizedScreenSpaceUV(input.positionCS);
                float2 distortion = TransformWorldToViewDir(normal).xy * _Refraction * (.44 + .48 * scan + life * ember);
                float3 glass = SampleSceneColor(saturate(screen + distortion));
                float alpha = saturate(face * _FilmOpacity + edge * .19 + rim * .24 + life * ember * .15);
                float3 litFilm = lerp(glass * float3(.79, .84, .98), _FilmColor.rgb * (.30 + .33 * scan + .052 * grain), .63);
                float3 brass = _EdgeColor.rgb * (.54 * edge + .28 * rim + .22 * narrowRail + .17 * scan * edge);
                float3 wake = _ImpactColor.rgb * input.charge * (.17 * edge + .035 * face);
                return half4(litFilm * alpha + brass + hitLight * life + wake, alpha);
            }
            ENDHLSL
        }
    }
}
