// Derivative of the W06 water-ball homework source:
// Assets/CourseSource/W06_WaterBall/W06_HW/Shaders/W06WaterOrb.shader
// Preserves its SurfaceOffset, refraction, probe reflection and Fresnel approach.
// Adapted to an XY membrane / closed pillow mesh with UV0 in [0,1].
// The original homework shader, material and sphere mesh are left unchanged.
Shader "DragonTreasure/W06WaterMembrane"
{
    Properties
    {
        _BaseColor ("Water tint", Color) = (0.09,0.42,0.56,1)
        _RimColor ("Wet edge / foam color", Color) = (0.60,0.85,0.92,1)
        _Smoothness ("Smoothness", Range(0,1)) = 0.96
        _Opacity ("Water tint absorption", Range(0,1)) = 0.18
        _Refraction ("Refraction", Range(0,0.04)) = 0.009
        _Reflection ("Environment reflection", Range(0,2)) = 0.55
        _IdleWobble ("Idle surface movement", Range(0,0.12)) = 0.013
        _ImpactTime ("Last hit time", Float) = -100
        _ImpactPoint ("Hit UV (x,y,0,0)", Vector) = (0.5,0.5,0,0)
        _ImpactStrength ("Hit movement", Range(0,2)) = 1
        _ImpactPointUV ("Optional hit UV (-1 = use ImpactPoint)", Vector) = (-1,-1,0,0)
        _ImpactCenter ("Legacy hit UV", Vector) = (0.5,0.5,0,0)
        _Impact ("Legacy hit intensity", Range(0,2)) = 0
        _Dissolve ("Collapse", Range(0,1)) = 0
        _TimeOverride ("Preview time (-1 = live)", Float) = -1
        _SheetSize ("Sheet width / height (metres)", Vector) = (4.35,4.8,0,0)
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "W06WaterMembrane"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _RimColor;
                float4 _ImpactPoint;
                float4 _ImpactPointUV;
                float4 _ImpactCenter;
                float4 _SheetSize;
                float _Smoothness;
                float _Opacity;
                float _Refraction;
                float _Reflection;
                float _IdleWobble;
                float _ImpactTime;
                float _ImpactStrength;
                float _Impact;
                float _Dissolve;
                float _TimeOverride;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalOS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float fogFactor : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float EffectTime()
            {
                return _TimeOverride >= 0.0 ? _TimeOverride : _Time.y;
            }
            float2 HitUV()
            {
                if (_ImpactPointUV.x >= 0.0 && _ImpactPointUV.y >= 0.0)
                    return saturate(_ImpactPointUV.xy);
                // A cloned sphere material can still contain its old (0,0,-1) direction.
                if (_ImpactPoint.z < -0.5)
                    return saturate(_ImpactCenter.xy);
                return saturate(_ImpactPoint.xy);
            }
            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34,456.21));
                p += dot(p,p+45.32);
                return frac(p.x*p.y);
            }
            float Noise21(float2 p)
            {
                float2 cell=floor(p), f=frac(p);
                f=f*f*(3.0-2.0*f);
                return lerp(lerp(Hash21(cell),Hash21(cell+float2(1,0)),f.x),
                            lerp(Hash21(cell+float2(0,1)),Hash21(cell+1.0),f.x),f.y);
            }
            float HitEnvelope(float time)
            {
                float age=time-_ImpactTime;
                return step(0.0,age)*exp(-max(age,0.0)*1.65)*max(_ImpactStrength,0.0);
            }

            // Sparse running threads make the flow direction readable without
            // adding a uniformly bright color over the refracted background.
            // Lane centers stay inside their cells, so the height field remains
            // smooth across cell boundaries during finite-difference shading.
            float FallingRivulets(float2 uv,float time)
            {
                float laneCoordinate=uv.x*22.0;
                float lane=floor(laneCoordinate);
                float seed=Hash21(float2(lane,19.8));
                float center=0.5+0.15*sin(uv.y*6.0+seed*6.283185+time*0.37);
                float thread=exp(-pow((frac(laneCoordinate)-center)/0.065,2.0));
                float enabled=smoothstep(0.66,0.84,seed);
                // Increasing phase moves the glints toward smaller UV.y: downward.
                float dash=pow(saturate(0.5+0.5*sin(uv.y*24.0+time*7.0+seed*6.283185)),9.0);
                float topFeed=lerp(0.78,1.25,smoothstep(0.72,0.98,uv.y));
                float threads=thread*enabled*(0.12+0.88*dash)*topFeed;
                float sideDistance=min(uv.x,1.0-uv.x);
                float sideThread=exp(-pow((sideDistance-0.017)/0.0055,2.0));
                float sideDash=pow(saturate(0.5+0.5*sin(uv.y*31.0+time*9.0)),6.0);
                return saturate(threads+sideThread*sideDash*0.68);
            }

            // W06's two long waves plus a traveling hit wave, expressed on the
            // sheet's UV plane instead of normalize(positionOS)'s sphere direction.
            float SurfaceOffset(float2 uv, float time, float fineDetail)
            {
                float2 p=(uv-0.5)*max(_SheetSize.xy,float2(0.1,0.1));
                float waveA=sin(p.x*3.7+p.y*1.8+time*1.55);
                float waveB=sin(p.x*2.2-p.y*4.5-time*1.21);
                float offset=(waveA*0.56+waveB*0.44)*_IdleWobble;
                // Counter-moving small waves are shading detail rather than mesh noise.
                offset += fineDetail*(sin(p.x*22.0+p.y*10.5+time*2.1)*0.0038
                                    +sin(p.x*13.5-p.y*26.0-time*1.7)*0.0030);
                offset += fineDetail*FallingRivulets(uv,time)*0.0015;
                float age=max(time-_ImpactTime,0.0);
                float radius=length((uv-HitUV())*max(_SheetSize.xy,float2(0.1,0.1)));
                float traveling=sin(radius*17.0-age*18.0)
                               *exp(-pow((radius-age*2.05)/0.36,2.0));
                offset += HitEnvelope(time)*traveling*0.065;
                // Legacy intensity retains a small pressure response during old previews.
                offset += max(_Impact,0.0)*sin(radius*12.0-time*7.0)*exp(-radius*1.7)*0.008;
                return offset;
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input,output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                float time=EffectTime();
                float collapse=saturate(_Dissolve);
                float3 normal=normalize(input.normalOS+float3(0,0,0.000001));
                float3 position=input.positionOS.xyz;
                position += normal*SurfaceOffset(input.uv,time,0.0)*(1.0-collapse*0.65);
                // The hole opens through the sheet while loose edges sag unevenly.
                // Keep the upper perimeter from becoming a straight shrinking panel.
                float drain=smoothstep(0.12,1.0,collapse);
                position.y-=drain*(0.035+0.025*sin(input.uv.x*17.0+time*3.0))
                                  *smoothstep(0.0,0.30,input.uv.y);
                position.z += normal.z*sin(input.uv.y*9.0-time*2.2)*drain*0.035;
                VertexPositionInputs p=GetVertexPositionInputs(position);
                output.positionCS=p.positionCS;
                output.positionWS=p.positionWS;
                output.normalOS=normal;
                output.uv=input.uv;
                output.fogFactor=ComputeFogFactor(p.positionCS.z);
                return output;
            }

            float WetSpecular(float3 normalWS,float3 viewWS,Light lightData,float smoothness)
            {
                float halfDot=saturate(dot(normalWS,SafeNormalize(lightData.direction+viewWS)));
                return pow(halfDot,lerp(100.0,650.0,smoothness))
                      *lightData.distanceAttenuation*lightData.shadowAttenuation;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float time=EffectTime();
                float collapse=saturate(_Dissolve);
                // Exact endpoint matters when the collider is removed at 11.7 seconds.
                clip(0.99999-collapse);
                float2 uv=input.uv;
                float2 size=max(_SheetSize.xy,float2(0.1,0.1));
                float centerHeight=SurfaceOffset(uv,time,1.0);
                const float epsilon=0.0018;
                float dx=(SurfaceOffset(uv+float2(epsilon,0),time,1.0)-centerHeight)/epsilon;
                float dy=(SurfaceOffset(uv+float2(0,epsilon),time,1.0)-centerHeight)/epsilon;
                float3 objectN=normalize(input.normalOS-float3(dx,dy,0)*(1.0-collapse*0.65));
                float3 normalWS=TransformObjectToWorldNormal(objectN);
                float3 viewWS=GetWorldSpaceNormalizeViewDir(input.positionWS);
                normalWS=dot(normalWS,viewWS)<0.0 ? -normalWS : normalWS;
                float facing=saturate(dot(normalWS,viewWS));
                float fresnel=pow(1.0-facing,4.0);

                float2 screenUV=GetNormalizedScreenSpaceUV(input.positionCS);
                float surfaceEyeDepth=max(-TransformWorldToView(input.positionWS).z,0.0001);
                float sceneEyeDepth=LinearEyeDepth(SampleSceneDepth(screenUV),_ZBufferParams);
                float3 normalVS=mul((float3x3)UNITY_MATRIX_V,normalWS);
                float2 offset=-normalVS.xy*min(max(_Refraction,0.0),0.025)*2.2;
                // Keep long glancing angles from sampling a visibly unrelated scene area.
                offset*=min(1.0,0.018/max(length(offset),0.00001));
                offset*=smoothstep(0.015,0.20,max(sceneEyeDepth-surfaceEyeDepth,0.0));
                float2 refractedUV=clamp(screenUV+offset,0.001,0.999);
                float offsetEyeDepth=LinearEyeDepth(SampleSceneDepth(refractedUV),_ZBufferParams);
                // Opaque texture contains the FPS gun too: reject offsets onto foreground.
                float safeOffset=step(surfaceEyeDepth-0.025,offsetEyeDepth);
                refractedUV=lerp(screenUV,refractedUV,safeOffset);
                float3 through=SampleSceneColor(refractedUV);

                float tintDepth=saturate(max(sceneEyeDepth-surfaceEyeDepth,0.0)*0.12);
                float tint=saturate(_Opacity)*lerp(0.33,0.62,tintDepth);
                float3 transmitted=through*lerp(float3(1,1,1),saturate(_BaseColor.rgb),tint);
                float3 reflected=GlossyEnvironmentReflection(reflect(-viewWS,normalWS),
                    input.positionWS,1.0-saturate(_Smoothness),1.0,screenUV);
                float reflectionMix=saturate((0.024+fresnel*0.68)*max(_Reflection,0.0));
                float3 color=lerp(transmitted,reflected,reflectionMix);

                Light sun=GetMainLight();
                float3 specular=sun.color*WetSpecular(normalWS,viewWS,sun,saturate(_Smoothness));
                #if defined(_ADDITIONAL_LIGHTS)
                    // URP 17's clustered LIGHT_LOOP_BEGIN reads these exact
                    // InputData fields to find punctual lights for this pixel.
                    InputData inputData=(InputData)0;
                    inputData.positionWS=input.positionWS;
                    inputData.positionCS=input.positionCS;
                    inputData.normalWS=normalWS;
                    inputData.viewDirectionWS=viewWS;
                    inputData.normalizedScreenSpaceUV=screenUV;
                    uint count=GetAdditionalLightsCount();

                    // Clustered directionals occupy the prefix before the
                    // punctual indices returned by LIGHT_LOOP_BEGIN.
                    #if USE_CLUSTER_LIGHT_LOOP
                    [loop] for(uint lightIndex=0u;lightIndex<min(URP_FP_DIRECTIONAL_LIGHTS_COUNT,MAX_VISIBLE_LIGHTS);lightIndex++)
                    {
                        CLUSTER_LIGHT_LOOP_SUBTRACTIVE_LIGHT_CHECK
                        Light lamp=GetAdditionalLight(lightIndex,input.positionWS);
                        specular += lamp.color*WetSpecular(normalWS,viewWS,lamp,saturate(_Smoothness));
                    }
                    #endif

                    LIGHT_LOOP_BEGIN(count)
                        Light lamp=GetAdditionalLight(lightIndex,input.positionWS);
                        specular += lamp.color*WetSpecular(normalWS,viewWS,lamp,saturate(_Smoothness));
                    LIGHT_LOOP_END
                #endif
                color+=specular*1.5;

                float edge=min(min(uv.x,1.0-uv.x),min(uv.y,1.0-uv.y));
                float contact=1.0-smoothstep(0.002,0.017,edge);
                float contactNoise=Noise21(uv*float2(90,55)+float2(time*0.25,-time*1.1));
                float wetContact=contact*smoothstep(0.42,0.82,contactNoise);
                float2 fromHit=(uv-HitUV())*size;
                float radius=length(fromHit);
                float age=max(time-_ImpactTime,0.0);
                // Foam follows the traveling front itself. A separate sine carrier
                // could cross zero exactly at that front and hide a valid impact.
                float crest=exp(-pow((radius-age*2.05)/0.08,2.0))*HitEnvelope(time);
                crest*=lerp(0.70,1.0,Noise21(uv*float2(83,79)+float2(time*0.7,-time*1.2)));
                float rivulets=FallingRivulets(uv,time)*(1.0-collapse*0.75);

                float2 farCorner=max(HitUV(),1.0-HitUV());
                float maximumRadius=length(farCorner*size)+0.12;
                float holeRadius=pow(collapse,1.22)*maximumRadius-0.055;
                float erodedRadius=radius+(Noise21(uv*float2(25,29)+time*0.08)-0.5)*0.09;
                float holeMask=smoothstep(holeRadius-0.035,holeRadius+0.045,erodedRadius);
                float collapseEdge=(1.0-smoothstep(0.0,0.055,abs(erodedRadius-holeRadius)))
                                  *smoothstep(0.005,0.04,collapse)*(1.0-collapse);
                // Narrow wet white accents; the entire membrane is never emissive cyan.
                color+=lerp(float3(0.75,0.85,0.88),_RimColor.rgb,0.28)
                      *(wetContact*0.10+crest*0.45+collapseEdge*0.20+fresnel*fresnel*0.055);
                color+=float3(0.73,0.88,0.94)*rivulets*0.27;
                // Through-color is already fogged by URP; attenuate only the added surface.
                color=through+(color-through)*ComputeFogIntensity(input.fogFactor);

                float silhouette=smoothstep(0.0,0.0045,edge);
                // Coverage composites a refracted scene sample; _Opacity is tint absorption,
                // not the alpha of a flat colored rectangle.
                float coverage=lerp(0.86,0.97,fresnel)*silhouette*holeMask;
                coverage*=1.0-smoothstep(0.93,1.0,collapse);
                return half4(max(color,0.0),saturate(coverage));
            }
            ENDHLSL
        }
    }
    Fallback Off
}
