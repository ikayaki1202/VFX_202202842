using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

// Time envelopes are local to the corresponding hit or interaction.
public sealed class FinalEffects:MonoBehaviour
{
    public Shader phase;
    public Material induction;
    public Transform[] cells;
    public Renderer gem;
    FinalMission f;
    Camera cam;
    Transform parent;
    readonly Color blue=new Color(.065f,1.92f,3.7f), red=new Color(4,.035f,.029f),
        violet=new Color(.52f,.21f,3.6f),gold=new Color(3.65f,1.35f,.115f);
    ParticleSystem stars,smoke,hot,flakes;
    Renderer[] scan=new Renderer[5],slashes=new Renderer[3];
    Renderer veil,sigil,sun,contrast,corona,lockRing,sealRing,glow,sealFlare,lance,flare,flash,heartRay,crown,disk,floor,glitter;
    LineRenderer shot,beam,core;
    readonly List<LineRenderer> cracks=new();
    readonly List<Renderer> scars=new();
    readonly List<float> times=new();
    Vector3[] seeds;
    ParticleSystem.Particle[] dust;
    Light amber,thermal,ice;
    float shotAt=-20,flareAt=-20;
    bool peak;
    float Now=>Time.timeSinceLevelLoad;
    AudioSource source,ambience,hiss;
    AudioClip[] cues;
    Vector3 seal,prize;
    public enum Cue {Alarm,Growl,Flame,Equip,Shatter,Chime,Step,Burst,Water,Door,Air,Beam}
    public void AlarmArc(int i,float t)
    {
        var arc=f.mid.swordArcRenderers[i];
        arc.widthMultiplier=.43f*(1-SmoothStep(0,1,Clamp01((t-1.27f)/.64f)));
        if(Random.value<.92f && t<1.31f)Spray(f.mid.swordTrails[i].transform.position,new Color(1,.044f,.022f),3,1.1f,.077f);
    }
    public void Setup(FinalMission mission)
    {
        f=mission;cam=f.Eye;parent=f.Room;
        seal=f.World(FinalMission.Seal);prize=f.World(FinalMission.Relic);
        veil=Quad("W04 • Falling tide",10,blue);
        sigil=Quad("W11 • Rune disc",11,violet);
        sun=Quad("W14 • Sanctuary light",12,gold);
        contrast=Quad("Caption shadow",8,Color.black);
        contrast.sharedMaterial.renderQueue=3900;
        corona=Quad("Golden shock front",2,gold);
        stars=Make("Sparks • impacts",0,1.6f,1.45f);
        flakes=Make("Cinders • residual",0,1.8f,-.018f);
        smoke=Make("Smoke • residual",5,1,0);
        hot=Make("W14 • gold vortex",0,2,0);
        var sm=smoke.sizeOverLifetime; sm.enabled=true;
        sm.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.EaseInOut(0,.15f,1,1.4f));
        var swirl=smoke.noise;swirl.enabled=true;swirl.strength=.22f;swirl.frequency=.54f;
        foreach(var arc in f.mid.swordArcRenderers){
            arc.sharedMaterial=Mat(1,new Color(7,.037f,.022f));
            arc.widthCurve=AnimationCurve.EaseInOut(0,.07f,1,1);
            arc.startColor=arc.endColor=Color.white;
            arc.useWorldSpace=true;
        }
        for(int i=0;i<scan.Length;i++)scan[i]=Quad("W06 • floor sweep",6,red);
        for(int i=0;i<3;i++){
            slashes[i]=Quad("Induction cut",6,violet);
        }
        lockRing=Quad("Three-hit seal",2,blue);sealRing=Quad("W11 • aperture",2,violet);
        glow=Quad("Heart aura",7,gold);sealFlare=Quad("Burn point",6,blue);
        lance=Quad("Recovery shaft",4,gold);
        flare=Quad("Core glint",6,gold);flash=Quad("Solar burst",7,gold);
        heartRay=Quad("Inner shaft",4,Color.white);crown=Quad("Crown",2,gold);
        disk=Quad("Wave",2,gold);floor=Quad("Floor seal",2,gold);glitter=Quad("Vault seal",2,gold);
        shot=Stroke("W06 • shot",new Color(3,1.3f,.28f),.06f);
        beam=Stroke("W11 • pulsed cutter",Color.white,.24f);
        beam.sharedMaterial=new Material(induction);
        beam.sharedMaterial.SetColor("_PulseColor",new Color(.4f,1.6f,5.4f));
        beam.sharedMaterial.SetFloat("_PulseRate",4.5f);
        core=Stroke("White core",new Color(2.1f,3.7f,7),.05f);
        amber=LightAt(prize+Vector3.up*.25f,Color.Lerp(Color.yellow,new Color(1,.36f,.03f),.67f),8);
        thermal=LightAt(f.World(FinalMission.Scorch(0)),new Color(1,.18f,.022f),5);
        ice=LightAt(f.World(FinalMission.Pressure-Vector3.forward*.64f),new Color(.04f,.65f,1),5);
        seeds=new Vector3[220]; dust=new ParticleSystem.Particle[seeds.Length];
        var rnd=new System.Random(583);
        for(int i=0;i<seeds.Length;i++)seeds[i]=new Vector3((float)rnd.NextDouble(),(float)rnd.NextDouble(),(float)rnd.NextDouble());
        AudioSetup();
    }
    public void Contrast(Vector3 anchor,float width,bool show)
    {
        var q=cam.WorldToScreenPoint(anchor);
        if(!show||q.z<=0){contrast.enabled=false;return;}
        q.z=cam.nearClipPlane+.018f;
        float scale=2*q.z*Tan(cam.fieldOfView*Deg2Rad*.5f)/Screen.height;
        Draw(contrast,cam.ScreenToWorldPoint(q),cam.transform.rotation,width*scale,33*scale,new Color(.003f,.006f,.014f),.989f);
    }
    Material Mat(int mode, Color c)
    {
        var m=new Material(phase);m.SetFloat("_Mode",mode);m.SetColor("_Tint",c);return m;
    }
    Renderer Quad(string name,int mode,Color c)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Quad);go.name=name;
        var col=go.GetComponent<Collider>();col.enabled=false;Destroy(col);
        go.transform.SetParent(parent,false);
        var r=go.GetComponent<Renderer>(); r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
        r.sharedMaterial=Mat(mode,c);r.enabled=false;return r;
    }
    void Draw(Renderer r,Vector3 p,Quaternion rot,float w,float h,Color c,float a)
    {
        r.enabled=a>.0001f;
        if(!r.enabled)return;
        r.transform.SetPositionAndRotation(p,rot);
        r.transform.localScale=new Vector3(w,h,1);
        c.a=a;r.sharedMaterial.SetColor("_Tint",c);
    }
    LineRenderer Stroke(string title,Color c,float width)
    {
        var r=new GameObject(title).AddComponent<LineRenderer>();r.transform.SetParent(parent,false);
        r.useWorldSpace=true;r.positionCount=2;r.sharedMaterial=Mat(1,c);
        r.numCapVertices=3;r.widthMultiplier=width;r.enabled=false;
        r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
        return r;
    }
    Light LightAt(Vector3 p,Color c,float range)
    {
        var l=new GameObject("Contact light").AddComponent<Light>();l.transform.SetParent(parent);l.transform.position=p;
        l.type=LightType.Point;l.color=c;l.range=range;l.intensity=0;return l;
    }
    ParticleSystem Make(string name,int mode,float light,float gravity)
    {
        var ps=new GameObject(name).AddComponent<ParticleSystem>();ps.transform.SetParent(parent,false);
        ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=ps.main; main.playOnAwake=false;main.loop=true;main.maxParticles=1600;
        main.simulationSpace=ParticleSystemSimulationSpace.World; main.gravityModifier=gravity;main.cullingMode=ParticleSystemCullingMode.AlwaysSimulate;
        var emission=ps.emission;emission.enabled=false;var shape=ps.shape;shape.enabled=false;
        var col=ps.colorOverLifetime;col.enabled=true;
        var grad=new Gradient();
        grad.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
            new[]{new GradientAlphaKey(mode==5?0:1,0),new GradientAlphaKey(1,.16f),new GradientAlphaKey(.78f,.52f),new GradientAlphaKey(0,1)});
        col.color=grad;
        var r=ps.GetComponent<ParticleSystemRenderer>();r.sharedMaterial=Mat(mode,new Color(light,light,light));
        if(gravity>1){r.renderMode=ParticleSystemRenderMode.Stretch;r.velocityScale=.047f;r.lengthScale=1.2f;}
        r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
        ps.Play();return ps;
    }
    void Emit(ParticleSystem ps,Vector3 p,Vector3 v,float size,Color c,float life)
    {
        var e=new ParticleSystem.EmitParams{position=p,velocity=v,startSize=size,startColor=c,startLifetime=life,rotation=Random.Range(0,360f)};
        ps.Emit(e,1);
    }
    void Spray(Vector3 p,Color c,int n,float power,float size)
    {
        for(int i=0;i<n;i++){
            var v=Random.insideUnitSphere;v.y+=.36f;
            Emit(stars,p,v*power,Random.Range(.3f,1f)*size,c,Random.Range(.26f,.75f));
        }
    }
    public void Shot(Vector3 point)
    {
        shotAt=Now;
        shot.enabled=true;shot.SetPosition(0,f.mid.pistolMuzzlePoint.position);shot.SetPosition(1,point);
        f.mid.pistolAudio.PlayOneShot(f.mid.pistolShot,.72f);
        f.mid.pistolMuzzleFlash.Emit(14);f.mid.pistolSmoke.Emit(4);f.mid.pistolShells.Emit(1);
    }
    public void Splash(Vector3 p,int count)
    {
        Sound(count==3?Cue.Door:Cue.Water);
        Spray(p,new Color(.24f,.81f,1),count*43,2.3f+1.42f*count,.11f);
        if(count==3)for(int i=0;i<180;i++){
            Vector3 offset=new Vector3(Random.Range(-2f,2f),Random.Range(-1.96f,2.24f),0);
            Emit(stars,p+offset,Random.insideUnitSphere*2.8f+offset*1.5f,.1f,new Color(.43f,.92f,1),Random.Range(.3f,1.25f));
        }
    }
    public void Scar(Vector3 p)
    {
        if(scars.Count>=32)return;
        var mark=Quad("W06 • carbon imprint",3,Color.white);
        p.y=parent.position.y+.059f+scars.Count*.0013f;
        Draw(mark,p,Quaternion.Euler(90,Random.Range(0,360),0),Random.Range(1.54f,2.25f),2.35f,Color.white,.92f);
        scars.Add(mark);times.Add(Now);Spray(p,new Color(1,.27f,.035f),32,3.3f,.075f);
        for(int i=0;i<13;i++)Emit(smoke,p+Random.insideUnitSphere*.29f,Vector3.up*Random.Range(.22f,1.3f)+Random.insideUnitSphere*.32f,Random.Range(.72f,1.45f),new Color(.056f,.038f,.036f,.71f),Random.Range(1.5f,3.5f));
    }
    public void Reject(Vector3 p){Spray(p,new Color(.19f,.73f,1),48,4,.083f);flareAt=Now;}
    public void Fracture(Vector3 p,int count)
    {
        Spray(p,new Color(.53f,.77f,1),45,3.8f,.088f);
        for(int i=0;i<3;i++){
            float a=count*1.62f+i*.45f;
            Vector3 to=seal+new Vector3(.46f,Sin(a)*1.72f,-Cos(a)*1.81f);
            var l=Stroke("Fracture",new Color(.55f,1.35f,4.7f),.026f);
            l.positionCount=14;l.enabled=true;
            for(int j=0;j<14;j++){
                Vector3 point=Vector3.Lerp(p,to,j/13f);
                point.x=seal.x+.445f;point.y+=Random.Range(-.1f,.1f);
                l.SetPosition(j,point);
            }
            cracks.Add(l);
        }
        if(count==4){
            Spray(seal,new Color(.44f,.83f,1),320,6.6f,.19f);
            for(int i=0;i<160;i++)Emit(flakes,seal+Random.insideUnitSphere*1.6f,Random.insideUnitSphere*2.2f,.082f,new Color(.4f,.66f,1),Random.Range(.55f,2.5f));
        }
    }
    public void Tick(float alarm,int hits,float hitAge,float dragon,int cuts,float broken,bool cutting,Vector3 contact,float end)
    {
        var face=parent.rotation;
        var flat=Quaternion.Euler(90,0,0);
        var eye=cam.transform.rotation;
        shot.enabled=Now-shotAt<.067f;
        for(int i=0;i<scan.Length;i++){
            float t=(alarm-1.19f*i)/3.52f;
            float a=Sin(PI*Clamp01(t));
            Draw(scan[i],f.World(new Vector3(0,.069f,Lerp(-1.92f,10.7f,t))),flat,25,1.23f,red,a*2.21f);
            if(a>0 && Random.value<.7f)Emit(flakes,scan[i].transform.position+Vector3.right*Random.Range(-3,3f),Vector3.up*.72f,.078f,new Color(1,.06f,.02f),.55f);
        }
        float pulse=Exp(-2.8f*hitAge);
        float film=hits<3?.94f-.19f*hits:1-SmoothStep(0,1,Clamp01(hitAge/1.12f));
        Draw(veil,f.World(new Vector3(0,2.4f,12.854f)),face,4.32f,4.79f,blue,film);
        ice.intensity=(hits==3?0:1.3f)+pulse*(3+5*hits);
        Draw(lockRing,f.World(FinalMission.Pressure-Vector3.forward*.18f),face,1.2f+pulse,1.2f+pulse,blue,hits<3?.75f+.16f*Sin(3*Now):pulse*1.3f);
        for(int j=0;j<cells.Length;j++)cells[j].gameObject.SetActive(j>=hits);
        if(dragon>=2.98f&&dragon<6.49f){
            float x=(dragon-2.98f)/3.5f;
            var p=f.World(FinalMission.Scorch(x));
            thermal.transform.position=p+Vector3.up*.44f;
            thermal.intensity=15+4*Sin(Now*29);
            for(int i=0;i<RoundToInt(570*Time.deltaTime);i++){
                float u=Random.value;
                var point=Vector3.Lerp(f.mid.mouth.position,p,u);
                if(i%2==0)Emit(flakes,point+Random.insideUnitSphere*(.13f+u*.24f),(p-point)*.79f+Random.insideUnitSphere,.64f,new Color(1,.095f,.007f),.255f);
                Emit(flakes,point+Random.insideUnitSphere*.18f,(p-point)*.95f+Random.insideUnitSphere,.42f,new Color(1,.44f,.037f),.21f);
            }
        }else thermal.intensity=dragon<6.49f?0:Max(0,3.5f-(dragon-6.49f)*.42f);
        for(int i=0;i<scars.Count;i++){
            float age=Now-times[i];var mark=scars[i];
            mark.sharedMaterial.SetFloat("_Phase",.11f+.88f*Exp(-age*.2f));
            if(age<16 && Random.value<Time.deltaTime*14.5f)
                Emit(flakes,mark.transform.position+Random.insideUnitSphere*.44f,Vector3.up*Random.Range(.39f,1.53f)+Random.insideUnitSphere*.34f,Random.Range(.06f,.161f),new Color(1,.29f,.026f),Random.Range(.8f,2.24f));
            if(age<11 && Random.value<Time.deltaTime*4.3f)
                Emit(smoke,mark.transform.position+Random.insideUnitSphere*.47f,Vector3.up*.65f+Random.insideUnitSphere*.25f,1.22f,new Color(.045f,.038f,.04f,.62f),3.45f);
        }
        face=parent.rotation*FinalMission.West;
        var front=seal-face*Vector3.forward*.46f;
        Draw(sigil,seal-face*Vector3.forward*.33f,face,3.98f,3.98f,new Color(.41f,.07f,.97f),broken<0?.86f-.10f*cuts:Clamp01((.5f-broken)*2));
        Draw(sealRing,front,face,broken<0?3.53f:3.53f+broken*4,broken<0?3.53f:3.53f+broken*4,violet,broken<0?.38f+Exp(-5*(Now-flareAt))+.08f*cuts:1.75f*Max(0,1-broken*1.65f));
        float arc=broken<0?1:Max(0,1-broken*1.62f);
        for(int i=0;i<3;i++){
            float b=i==0?0:(i==1?29:-33);
            Draw(slashes[i],front,face*Quaternion.Euler(0,0,-49+b),Min(cuts*1.8f,7),.14f,blue,cuts>i?arc:0);
        }
        foreach(var l in cracks){l.enabled=arc>0;l.widthMultiplier=(.031f+.011f*Sin(Now*23))*arc;}
        beam.enabled=core.enabled=cutting;
        if(cutting){
            beam.SetPosition(0,f.beamTip.position);core.SetPosition(0,f.beamTip.position);
            beam.SetPosition(1,contact);core.SetPosition(1,contact);
            core.widthMultiplier=.051f+.021f*Sin(Now*34);
            if(cuts<4)Spray(contact,new Color(.5f,.74f,1),4,4.3f,.061f);
        }
        hiss.volume=cutting?.23f:0;
        Draw(sealFlare,contact,eye,2.25f,.52f,blue,cutting?1.2f:0);
        bool waiting=end<0;
        float h=waiting?.5f:Clamp01(end/2);
        float tail=waiting?0:Clamp01((7-end)/4.6f);
        float burst=end>=2&&end<2.4f?1-Pow((end-2)/.4f,2):0;
        float after=end<2?0:Exp(-(end-2)*1.85f);
        Vector3 center=prize+Vector3.up*(.058f*Sin(2*Now)+(waiting?0:.62f*SmoothStep(0,1,h)));
        f.heart.position=center;f.heart.localRotation=Quaternion.Euler(0,Now*53,0);
        f.heart.localScale=Vector3.one*(end<2?1+.04f*Sin(4*Now):Max(0,1-(end-2)*6));
        float aura=waiting?.49f:end<2?.55f+1.27f*h:after;
        amber.transform.position=center+Vector3.up*.45f;
        amber.intensity=waiting?3.2f:end<2?5+8*h:39*burst+5*tail;
        Draw(glow,center,eye,1.55f,1.55f,gold,aura);
        Draw(glitter,center,face,1.12f,1.12f,gold,aura*.59f);
        Draw(floor,f.World(FinalMission.Relic+Vector3.down*1.714f),flat,3.76f,3.76f,gold,waiting?.48f:tail);
        Draw(sun,prize+Vector3.up*2.91f,face,4.21f,7.84f,gold,waiting?.37f:end<2?.38f+.73f*h:.37f*tail);
        if(waiting)return;
        if(end<2){
            for(int i=0;i<seeds.Length;i++){
                Vector3 seed=seeds[i];
                float u=Clamp01((end-seed.x*.94f)/(1.98f-seed.x*.94f));
                float a=seed.y*6.283f+u*4.8f;
                float r=(1-u)*(1.25f+seed.z*1.15f);
                dust[i].position=center+new Vector3(Cos(a)*r,(seed.x-.46f)*r*1.5f,Sin(a)*r*.8f);
                dust[i].startColor=Color.Lerp(new Color(1,.23f,.021f),new Color(1,.92f,.36f),u);
                dust[i].startLifetime=1;dust[i].remainingLifetime=.65f;dust[i].startSize=.132f*Sin(PI*u);
            }
            hot.SetParticles(dust,dust.Length);
        }else if(!peak){
            peak=true;hot.Clear();Sound(Cue.Burst);
            Spray(center,new Color(1,.73f,.2f),240,5.9f,.095f);
            Debug.Log("[Final] Recovery peak at "+end);
        }
        if(end>=2 && end<6.4f){
            for(int i=0;i<CeilToInt(179*Time.deltaTime*tail);i++){
                Vector3 off=Random.insideUnitSphere*1.67f;
                Emit(flakes,center+off,Vector3.up*Random.Range(.38f,1.36f)+off*.32f,(.057f+.078f*tail),new Color(1,.64f,.09f),Min(7-end,Random.Range(1.28f,2.75f)));
            }
        }
        float radius=2.9f-2.42f*h;
        Draw(crown,center,face,radius,radius,gold,end<2?1:0);
        Draw(lance,center+Vector3.up*2.05f,face,2.35f,6.78f,gold,burst*1.46f+after*.73f);
        Draw(heartRay,center+Vector3.up*2.05f,face,.68f,6.74f,new Color(3.9f,2.8f,1.35f),burst+after*.5f);
        Draw(flare,center,eye,9.2f,1.33f,gold,burst+.76f*after);
        Draw(flash,center,eye,4.3f,4.3f,gold,burst*.46f+after*.22f);
        float size=.9f+Min(7,Max(0,end-2)*7.9f);
        Draw(disk,center-Vector3.up*.42f,flat,size,size,gold,1.15f*after);
        float outer=.64f+Min(6,Max(0,end-2)*6.7f);
        Draw(corona,center,face,outer,outer,gold,1.06f*after);
    }
    public void Sound(Cue cue)
    {
        if(source)source.PlayOneShot(cues[(int)cue],cue==Cue.Step?.27f:.66f);
    }
    void AudioSetup()
    {
        source=gameObject.AddComponent<AudioSource>();
        cues=new AudioClip[12];
        float[] lengths={5.95f,2.97f,4.4f,.39f,1.78f,2.5f,.24f,5.16f,.78f,1.85f,5,1};
        const int rate=44100;
        var rnd=new System.Random(2842);
        for(int k=0;k<12;k++){
            int n=RoundToInt(lengths[k]*rate);
            var clip=AudioClip.Create(((Cue)k).ToString(),n,1,rate,false);
            float[] data=new float[n];
            float low=0,body=0;
            for(int j=0;j<n;j++){
                float t=(float)j/rate,u=(float)j/n,z=t*PI*2,noise=(float)rnd.NextDouble()*2-1;
                low+=.033f*(noise-low);body+=.165f*(noise-body);
                float Bell(float delay,float hz,float decay){
                    float a=t-delay;if(a<0)return 0;
                    float w=2*PI*a*hz;
                    return (.27f*Sin(w)+.14f*Sin(w*2.004f)+.127f*Sin(w*2.712f)+.058f*Sin(w*4.09f)*Exp(-a*3))*Min(1,a*170)*Exp(-decay*a);
                }
                float sample=(Cue)k switch{
                    Cue.Alarm=>Bell(.05f,146.83f,1.26f)+Bell(.41f,293.66f,1.62f)+Bell(2.66f,110,1.11f)+Bell(3.03f,220,1.59f),
                    Cue.Growl=>(.38f*Sin(z*52+5*Sin(14*t))+.92f*low+.09f*Sin(z*105))*(.17f+.83f*u),
                    Cue.Flame=>(2.3f*low+.31f*body+.1f*Sin(61*z))*(.65f+.26f*Sin(8*t))*Clamp01(4*(1-u)),
                    Cue.Equip=>.15f*Sin(z*(176+600*t))*Sin(PI*u)+body*Exp(-13*t),
                    Cue.Shatter=>1.76f*low*Exp(-2*t)+body*Exp(-5*t)+Sin(z*76)*.42f*Exp(-4*t)+Sin(z*1459)*.14f*Exp(-3*t),
                    Cue.Chime=>.52f*(Bell(0,293.66f,2)+Bell(.49f,440,1.74f)+Bell(.91f,587.33f,1.76f)+Bell(1.26f,740,1.7f)+Bell(1.55f,880,1.82f)+Bell(1.78f,1174,1.82f))+.44f*low*u,
                    Cue.Step=>(.96f*low+.52f*body+.18f*Sin(z*107))*Exp(-13*t),
                    Cue.Burst=>.59f*Sin(73*z)*Exp(-3*t)+1.55f*low*Exp(-2*t)+(.18f*Sin(293.66f*z)+.15f*Sin(440*z)+.1f*Sin(587.33f*z)+.08f*Sin(740*z))*Exp(-t*.83f)+.29f*Bell(.16f,1174,1.11f),
                    Cue.Water=>.9f*body*Exp(-6*t)+.19f*Sin(z*(720-264*t))*Exp(-4*t),
                    Cue.Door=>(2.2f*low+.52f*body+.18f*Sin(z*(98-22*t)))*Exp(-1.7f*t),
                    Cue.Air=>.23f*low+.057f*Sin(73.4f*z)+.023f*Sin(110*z)+.023f*Sin(146.8f*z+Sin(1.26f*t)),
                    _=>.39f*Sin(134*z+Sin(23*z))+.43f*body+.13f*Sin(395*z)
                };
                data[j]=Clamp(sample,-.85f,.85f)*Min(1,t*170)*Min(1,(lengths[k]-t)*12);
            }
            clip.SetData(data,0);cues[k]=clip;
        }
        ambience=gameObject.AddComponent<AudioSource>();ambience.loop=true;ambience.volume=.35f;ambience.clip=cues[(int)Cue.Air];ambience.Play();
        hiss=gameObject.AddComponent<AudioSource>();hiss.loop=true;hiss.volume=0;hiss.clip=cues[(int)Cue.Beam];hiss.Play();
    }
    void OnDestroy(){if(cues!=null)foreach(var c in cues)if(c)Destroy(c);}
}
