using UnityEngine;

namespace DragonTreasure
{
    /// <summary>Two-bone posing keeps the recovered armor's hands on the moving sword hilts.</summary>
    public sealed class SentinelArmPose : MonoBehaviour
    {
        public Transform[] upperArms, foreArms, hands, targets;
        [SerializeField] Quaternion[] upperRest,foreRest;
        void LateUpdate()=>Sample();
        public void CaptureRest()
        {
            upperRest=new Quaternion[upperArms.Length];foreRest=new Quaternion[foreArms.Length];
            for(int i=0;i<upperArms.Length;i++){upperRest[i]=upperArms[i].localRotation;foreRest[i]=foreArms[i].localRotation;}
        }
        public void Sample()
        {
            if(upperArms==null||targets==null)return;
            if(upperRest==null||upperRest.Length!=upperArms.Length)CaptureRest();
            for(int i=0;i<upperArms.Length;i++)
            {
                if(!upperArms[i]||!foreArms[i]||!hands[i]||!targets[i])continue;
                upperArms[i].localRotation=upperRest[i];foreArms[i].localRotation=foreRest[i];
                for(int n=0;n<10;n++)
                {
                    Turn(foreArms[i],hands[i],targets[i]);
                    Turn(upperArms[i],hands[i],targets[i]);
                }
            }
        }
        static void Turn(Transform joint,Transform hand,Transform target)
        {
            var a=hand.position-joint.position;var b=target.position-joint.position;
            if(a.sqrMagnitude>.000001f&&b.sqrMagnitude>.000001f)joint.rotation=Quaternion.FromToRotation(a,b)*joint.rotation;
        }
    }
}
