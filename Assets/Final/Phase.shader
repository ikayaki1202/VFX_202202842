Shader "DragonTreasure/Phase"
{
 Properties
 {
    [HDR]_Tint("Energy",Color)=(1,1,1,1)
    _Mode("0 spark 1 ribbon 2 seal 3 cinder 4 beam 5 smoke 6 flare 7 radial",Float)=0
    _Phase("Phase",Float)=0
 }
 SubShader
 {
 Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+35" "RenderType"="Transparent" }
 Pass
 {
   Cull Off ZWrite Off Blend One OneMinusSrcAlpha
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   CBUFFER_START(UnityPerMaterial)
   float4 _Tint;
   float _Mode,_Phase;
   CBUFFER_END
   struct A {float4 p:POSITION; float4 c:COLOR; float2 uv:TEXCOORD0;};
   struct V {float4 p:SV_POSITION; float4 c:COLOR; float2 uv:TEXCOORD0;float seed:TEXCOORD1;};
   V vert(A i) {V o; o.p=TransformObjectToHClip(i.p.xyz);o.c=i.c*_Tint;o.uv=i.uv;o.seed=dot(TransformObjectToWorld(float3(0,0,0)),float3(5.37,.36,3.71));return o;}
   float hash(float2 p) { float3 p3=frac(p.xyx*float3(.1091,.1031,.0973)); p3+=dot(p3,p3.yzx+33.33);return frac((p3.x+p3.y)*p3.z);}
   float noise(float2 p) {
     float2 i=floor(p), f=frac(p);f=f*f*(3-2*f);
     return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);
   }
   float fb(float2 p) {return .5*noise(p)+.28*noise(p*2.4)+.15*noise(p*5.35)+.07*noise(p*12);}
   float bell(float x, float b) {return exp2(-b*x*x);}
   half4 frag(V i):SV_Target {
     float2 p=i.uv*2-1; float r=length(p); float a=atan2(p.y,p.x+.00001);
     float T=_Time.y;float3 C=i.c.rgb*i.c.a;
     float s=0;
     if(_Mode<.5){
        s=bell(r,6)*.45+bell(r,55)*1.8;
     }else if(_Mode<1.5){
        s=bell(p.y,7)*.3+bell(p.y,105)*.92;
     }else if(_Mode<2.5){
        float arcs=step(.18,frac(a*1.27324+T*.18));
        float ticks=step(.70,frac(a*9.5493-T*.29));
        float facets=cos(a*8+T*2)*.038;
        s=bell(r-.91,7000)*arcs+bell(r-.91,390)*.28+bell(r-.75,16500)*.68+
          ticks*bell(r-.815,1500)*.76+bell(r-.6-facets,5700)*.64*step(.14,frac(a*1.90986-T*.4));
     }else if(_Mode<3.5){
        float n=fb(p*6); float d=r+(n-.45)*.53;
        float charred=1-smoothstep(.43,.92,d);
        float fissure=abs(fb(p*float2(6,3)+n*4)-.51);
        float embers=(bell(fissure,3400)*.55+bell(d-.64,840)*noise(p*27))*(.7+.3*sin(n*42+T*3));
        return half4((float3(.013,.006,.005)+float3(4.5,.44,.025)*embers*_Phase)*charred*i.c.a,charred*i.c.a*.94);
     }else if(_Mode<4.5){
        float f=fb(float2(p.x*9,i.uv.y*2-T*2.8));
        float v=abs(p.x)+.15*(f-.5);
        s=(bell(v,10)*.42+bell(v,360)*1.45+pow(saturate(f),5)*3*bell(p.x,5))*(1-smoothstep(.52,1,i.uv.y));
     }else if(_Mode<5.5){
        float n=fb(p*3.2+float2(T*.24,-T*.51));
        float b=(1-smoothstep(.16,.93,r))*saturate(2*n-.43)*i.c.a;
        return half4(i.c.rgb*b,b);
     }else if(_Mode<6.5){
        s=(bell(p.y,230)*.7+bell(p.y,16)*.19)*pow(saturate(1-abs(p.x)),2)+bell(r,30)*.9;
     }else if(_Mode<7.5){
        float rays=pow(saturate(noise(float2(a*48,T*.8))),4);
        s=(.23+1.6*rays)*bell(r,4)+bell(r,68)*.8;
     }else if(_Mode<8.5) return half4(C,i.c.a);
     else if(_Mode<9.5){
        float y=i.uv.y;
        float2 q=float2(p.x*2.1+i.seed,y*3.23-T*2.81);
        float n=fb(q);float n2=fb(q*1.8+float2(10,-T*.52));
        float x=abs(p.x+(n-.5)*y*1.25);
        float body=saturate(.83-y+(.5-y)*.34+n2*.58-.35-x*(1.14+.49*y));
        float flame=smoothstep(.04,.16,body)+smoothstep(.16,.58,body)*2.4;
        return half4(lerp(float3(2.2,.16,.012),float3(2.45,1.31,.25),smoothstep(.09,.66,body))*flame+float3(.3,.051,.007)*bell(r,3.69),0);
     }
     else if(_Mode<10.5){
        float2 q=float2(p.x*8,i.uv.y*1.84+T*1.5);
        float w=fb(q*.95);
        float m=fb(float2(p.x*33+w*.6,q.y*.87+T*.4));
        float edge=pow(abs(p.x),9)+pow(abs(p.y),8);
        float streak=pow(saturate(m*1.34),6)*.91+pow(saturate(w*1.16),5)*.47;
        float h=saturate(.53+edge*.46+streak*.45)*i.c.a;
        float dust=bell(r-frac(T*.6)*1.32,480)*.13;
        return half4((float3(.004,.041,.099)+float3(.021,.79,1.46)*(streak+edge*.26+dust))*h,h);
     }else if(_Mode<11.5){
        float n=fb(p*4.2+float2(.02,T*.31));
        float L=pow(saturate(1-abs(cos(a*4))*r),12);
        float ring=bell(r-.882,3300)+.52*bell(r-.736,13000);
        float radial=abs(frac(a*3.81972+T*.049)-.5);
        float diamond=bell(radial*.3+abs(r-.817)-.071,29300);
        float bevel=abs(p.x)+abs(p.y);
        float design=(bell(bevel-.28,8000)+bell(bevel-.18,4300)*.7+L*bell(r,13)+diamond*.74+ring)*.39;
        float h=saturate(2.2-2.35*r)*i.c.a;
        float field=(.15+.54*n*n+bell(r-.69,32)*n)*.48;
        return half4(i.c.rgb*(field+design)*h,h*.83);
     }else{
        float v=i.uv.y;
        float shaft=abs(p.x)*(1.2+v*2.2);
        float fl=fb(float2(p.x*9+sin(T+v)*.44,T*.21));
        s=(.19+.72*fl*fl)*bell(shaft,2)*smoothstep(.01,.73,v);
     }
     return half4(C*s,0);
   }
   ENDHLSL
 }
 }
}