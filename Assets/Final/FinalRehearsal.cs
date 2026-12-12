#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEditor;

// Rehearsal only drives an isolated virtual gamepad. It cannot open gates,
// advance the scene, call any trigger or write a character transform.
[DefaultExecutionOrder(-500)]
public sealed class FinalRehearsal:MonoBehaviour
{
    public const string Active="DragonTreasure.Final.Take";
    Gamepad pad;
    FinalMission game;
    float t;
    int check;
    struct Cue
    {
        public float t;
        public Vector3 pos, aim;
        public Cue(float time,float x,float z,float ax,float ay,float az)
        {t=time;pos=new Vector3(x,0,z);aim=new Vector3(ax,ay,az);}
    }
    static readonly Cue[] route={
        new(0,0,-7,0,2.38f,10),
        new(1.8f,0,-6.38f,0,2.45f,10),
        new(4.45f,-.32f,-2.39f,-2.53f,2.41f,2.5f),
        new(5.54f,-.32f,-2.39f,-2.78f,2.49f,2.4f),
        new(7.14f,.13f,-2.27f,2.95f,2.55f,2.42f),
        new(8.32f,.24f,-1.82f,3.03f,2.42f,2.05f),
        new(10.28f,.25f,.18f,0,.36f,7.35f),
        new(13.85f,0,6.5f,0,2.15f,12.72f),
        new(16.5f,.12f,6.86f,0,2.15f,12.72f),
        new(19.25f,-.18f,7.05f,0,2.15f,12.72f),
        new(22.94f,0,7.23f,0,2.15f,12.72f),
        new(25.1f,0,7.54f,0,2.65f,16),
        new(28.18f,.82f,12.85f,0,3.12f,23),
        new(30.55f,1.58f,15.5f,0,3.54f,23),
        new(32.39f,1.94f,15.59f,0,3.64f,23),
        new(34.33f,3.4f,15.88f,-.55f,2.55f,21.96f),
        new(36.3f,3.63f,16.02f,.62f,1.84f,21),
        new(38.84f,3.4f,16.29f,.31f,.55f,19),
        new(41,2.79f,16.23f,-.59f,.32f,18.7f),
        new(43.5f,.55f,16.03f,-1.58f,.47f,18.78f),
        new(46.54f,-3.41f,16.9f,-3.64f,1.95f,23.5f),
        new(49.44f,-3.92f,18.51f,-3.87f,1.84f,23.5f),
        new(51.9f,-3.92f,18.66f,-4.16f,2.06f,23.5f),
        new(54.74f,-3.51f,18.78f,-3.42f,1.8f,23.5f),
        new(57.41f,-3.68f,18.96f,-4.32f,2.54f,23.5f),
        new(58.45f,-3.71f,19,-4.42f,2.61f,23.5f),
        new(60.95f,-3.94f,19.09f,-3.2f,1.34f,23.5f),
        new(63.54f,-3.94f,19.3f,-3.8f,1.86f,25.9f),
        new(66.6f,-3.8f,21.39f,-3.8f,1.53f,27.2f),
        new(69.56f,-3.88f,24.12f,-3.8f,1.63f,27.2f),
        new(72.5f,-3.61f,24.47f,-3.8f,1.65f,27.2f),
        new(84.0f,-3.61f,24.47f,-3.8f,1.65f,27.2f)
    };
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Attach()
    {
        if(!SessionState.GetBool(Active,false))return;
        var g=FindFirstObjectByType<FinalMission>();if(g)g.gameObject.AddComponent<FinalRehearsal>();
    }
    void Awake(){
        game=GetComponent<FinalMission>();
        pad=InputSystem.AddDevice<Gamepad>("FinalRehearsalPad");
        game.ReplayPad=pad;Application.runInBackground=true;
    }
    void OnDestroy(){if(pad!=null&&pad.added)InputSystem.RemoveDevice(pad);}
    bool Shot(float when)=>t>=when && t<when+.16f;
    void Update(){
        float dt=Time.deltaTime;if(dt<=0)return;
        int k=1;while(k<route.Length-1&&route[k].t<t)k++;
        Cue a=route[k-1],b=route[k];
        float u=Mathf.SmoothStep(0,1,Mathf.InverseLerp(a.t,b.t,t));
        var target=Vector3.Lerp(a.pos,b.pos,u);
        var focus=Vector3.Lerp(a.aim,b.aim,u);
        var local=Quaternion.Euler(0,-game.AimAngles.y,0)*(target-game.Pos);
        var want=Quaternion.LookRotation(focus-(game.Pos+Vector3.up*1.75f)).eulerAngles;
        var axis=new Vector2(Mathf.DeltaAngle(game.AimAngles.y,want.y),-Mathf.DeltaAngle(game.AimAngles.x,want.x));
        bool shooting=Shot(15.65f)||Shot(18.62f)||Shot(21.86f)||Shot(51.25f)||Shot(53.81f)||(t>=58.4f&&t<62.35f&&game.Cuts<4);
        var state=new GamepadState{
            leftStick=Vector2.ClampMagnitude(new Vector2(local.x,local.z)/(4.4f*dt),1),
            rightStick=Vector2.ClampMagnitude(axis/(115*dt),1),
            rightTrigger=shooting?1:0
        }.WithButton(GamepadButton.West,t>=55.65f).WithButton(GamepadButton.South,Shot(73.5f));
        InputState.Change(pad,state);
        if(t>=check){
            Debug.Log($"[Route] {t:F2} {game.Pos:F2} hits {game.Hits}, returns {game.Deflected}, beam {game.Cuts}, recovery {game.FinishAge:F2}");
            check+=5;
        }
        t+=dt;
    }
}
#endif
