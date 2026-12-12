using UnityEngine;
using static UnityEngine.Mathf;

// Real lights at the level of each brazier. View-facing flame tongues share one animated shader.
public sealed class SanctumLight:MonoBehaviour
{
    public FinalMission f;
    public Vector3[] pits, votives, wicks;
    Transform[] tongues, candleFlames;
    Light[] torches;
    Material flame;
    ParticleSystem drift;
    Light Warm(Vector3 p,float range,float intensity)
    {
        var go=new GameObject("Votive glow");go.transform.SetParent(transform,false);go.transform.localPosition=p;
        var l=go.AddComponent<Light>();l.range=range;l.color=new Color(1,.435f,.094f);
        l.type=LightType.Point;l.intensity=intensity;return l;
    }
    void Start()
    {
        torches=new Light[pits.Length];tongues=new Transform[pits.Length*3];
        flame=new Material(f.fx.phase);flame.SetFloat("_Mode",9);
        flame.SetColor("_Tint",new Color(2.82f,1.16f,.16f,1));
        for(int i=0;i<pits.Length;i++){
            var p=pits[i];float size=p.z<11?.6f:1;
            torches[i]=Warm(p+Vector3.up*.39f,5.8f*size+1.6f,10*size);
            for(int j=0;j<3;j++){
                int k=i*3+j;var go=GameObject.CreatePrimitive(PrimitiveType.Quad);
                var c=go.GetComponent<Collider>();c.enabled=false;Destroy(c);
                go.name="Hearth";go.GetComponent<Renderer>().sharedMaterial=flame;
                var t=tongues[k]=go.transform;t.SetParent(transform,false);
                float h=size*(j==0?1.56f:1.03f);
                t.localScale=new Vector3(size*(j==0?1.24f:.81f),h,1);
                t.localPosition=p+Vector3.up*(h*.5f-.047f)+Quaternion.Euler(0,i*79+j*139,0)*Vector3.forward*(j==0?0:.25f*size);
            }
        }
        candleFlames=new Transform[wicks.Length];
        for(int i=0;i<wicks.Length;i++){
            var go=GameObject.CreatePrimitive(PrimitiveType.Quad);go.name="Candle";
            var c=go.GetComponent<Collider>();c.enabled=false;Destroy(c);
            go.GetComponent<Renderer>().sharedMaterial=flame;
            var t=candleFlames[i]=go.transform;t.SetParent(transform,false);
            t.localPosition=wicks[i]+Vector3.up*.077f;t.localScale=new Vector3(.117f,.184f,1);
        }
        foreach(var p in votives)Warm(p+Vector3.up*.35f,2.79f,.61f);
        var motes=new GameObject("Candle flyash");motes.transform.SetParent(transform,false);
        drift=motes.AddComponent<ParticleSystem>();drift.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=drift.main;main.maxParticles=1250;main.simulationSpace=ParticleSystemSimulationSpace.Local;
        var em=drift.emission;em.enabled=false;var sh=drift.shape;sh.enabled=false;
        var grad=new Gradient();grad.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(.06f,0),new GradientAlphaKey(1,.2f),new GradientAlphaKey(0,1)});
        var col=drift.colorOverLifetime;col.enabled=true;col.color=grad;
        var mr=drift.GetComponent<ParticleSystemRenderer>();mr.sharedMaterial=new Material(f.fx.phase);
        mr.sharedMaterial.SetFloat("_Mode",0);mr.sharedMaterial.SetColor("_Tint",new Color(2.9f,1.64f,.57f));
        drift.Play();
    }
    void LateUpdate()
    {
        float t=Time.timeSinceLevelLoad;
        foreach(var wick in candleFlames)wick.rotation=f.Eye.transform.rotation;
        for(int i=0;i<pits.Length;i++){
            float n=PerlinNoise(5.73f*t,i+1.37f);
            torches[i].intensity=(.66f+.69f*n)*(pits[i].z<11?6:13);
            for(int j=0;j<3;j++)tongues[3*i+j].rotation=f.Eye.transform.rotation*Quaternion.Euler(0,0,Sin(6*t+i*5+j*2)*(j==0?4:13));
            if(Random.value<Time.deltaTime*9){
                drift.Emit(new ParticleSystem.EmitParams{
                    position=pits[i]+Random.insideUnitSphere*.19f,velocity=Vector3.up*Random.Range(.64f,1.58f)+Random.insideUnitSphere*.32f,
                    startLifetime=Random.Range(.56f,1.98f),startSize=Random.Range(.036f,.085f),startColor=new Color(1,.53f,.085f)},1);
            }
        }
    }
    void OnDestroy(){if(flame)Destroy(flame);}
}
