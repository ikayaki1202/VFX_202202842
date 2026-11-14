using UnityEngine;

namespace DragonTreasure
{
    [DefaultExecutionOrder(200)]
    public sealed class WaterOrbMembraneEffects : MonoBehaviour
    {
        public DragonTreasureSequence sequence;
        public Renderer surface;
        public ParticleSystem[] flowingDrops;
        public ParticleSystem floorDrops;
        MaterialPropertyBlock block;
        readonly float[] hitTimes={6.05f,8.25f,10.45f};
        bool initialized;
        float previousTime=-100;
        void LateUpdate()
        {
            if(!sequence)return;
            float time=sequence.sequenceTime;
            float delta=Mathf.Abs(time-previousTime);
            SampleAt(time,delta>.4f||time<previousTime||(!sequence.autoPlay&&delta>.0001f));
        }
        public void SampleAt(float time,bool simulate=true)
        {
            if(block==null)block=new MaterialPropertyBlock();
            int hit=time>=hitTimes[2]?2:time>=hitTimes[1]?1:time>=hitTimes[0]?0:-1;
            if(surface)
            {
                surface.GetPropertyBlock(block);
                block.SetFloat("_TimeOverride",time);
                block.SetFloat("_ImpactTime",hit<0?-100:hitTimes[hit]);
                block.SetVector("_ImpactPoint",new Vector4(.5f+(hit-1)*.12f/4.35f,(2f+(hit-1)*.1f)/4.8f,0,0));
                block.SetFloat("_ImpactStrength",hit<0?0:hit==0?.45f:hit==1?.75f:1.15f);
                surface.SetPropertyBlock(block);
            }
            if(flowingDrops!=null)foreach(var ps in flowingDrops)UpdateDrops(ps,time,11.7f,simulate);
            UpdateDrops(floorDrops,time,11.7f,simulate);
            initialized=true;previousTime=time;
        }
        void UpdateDrops(ParticleSystem ps,float time,float end,bool simulate)
        {
            if(!ps)return;
            bool paused=!Application.isPlaying||!sequence.autoPlay||sequence.Finished;
            var emission=ps.emission;
            if(simulate||!initialized)
            {
                ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);emission.enabled=true;
                ps.Simulate(Mathf.Min(time,end),true,true,true);
                if(time>=end){emission.enabled=false;ps.Simulate(time-end,true,false,true);}
                if(paused)ps.Pause(true);else{emission.enabled=time<end;ps.Play(true);}
            }
            else
            {
                emission.enabled=time<end;
                if(paused)ps.Pause(true);
                else if(time<end&&!ps.isPlaying)ps.Play(true);
                else if(time>=end&&previousTime<end)ps.Stop(true,ParticleSystemStopBehavior.StopEmitting);
                else if(time>=end&&ps.isPaused)ps.Play(true);
            }
        }
    }
}
