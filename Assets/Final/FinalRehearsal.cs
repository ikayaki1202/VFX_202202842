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
    Keyboard keys;
    Mouse mouse;
    bool offSeen,onSeen;
    public const string Controls="DragonTreasure.Final.Check";
    static bool Checking=>SessionState.GetBool(Controls,false);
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
        new(43.4f,.38f,16.13f,-1.57f,.61f,18.76f),
        new(45.65f,-2.75f,17.86f,-9.78f,1.69f,18.62f),
        new(49.52f,-5.92f,18.64f,-11,1.94f,18.85f),
        new(51.9f,-6.16f,18.75f,-11,2.14f,18.41f),
        new(54.74f,-6.18f,19.06f,-11,1.78f,19.13f),
        new(57.41f,-6.4f,18.88f,-11,2.49f,18.27f),
        new(58.45f,-6.43f,18.91f,-11,2.63f,18.21f),
        new(60.95f,-6.67f,18.69f,-11,1.38f,19.41f),
        new(63.54f,-6.85f,18.65f,-13.62f,2.12f,18.8f),
        new(66.6f,-9.39f,18.82f,-18.7f,1.91f,18.8f),
        new(69.9f,-12.84f,18.74f,-18.7f,2.04f,18.8f),
        new(73.5f,-15.75f,18.97f,-18.7f,1.79f,18.8f),
        new(75.95f,-15.85f,18.96f,-18.7f,1.79f,18.8f),
        new(87.0f,-15.85f,18.96f,-18.7f,1.79f,18.8f)
    };
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Attach()
    {
        if(!SessionState.GetBool(Active,false)&&!Checking)return;
        var g=FindFirstObjectByType<FinalMission>();if(g)g.gameObject.AddComponent<FinalRehearsal>();
    }
    void Awake(){
        game=GetComponent<FinalMission>();
        if(Checking){
            var config=Instantiate(InputSystem.settings);
            config.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            config.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings=config;
            keys=InputSystem.AddDevice<Keyboard>("CheckKeys");
            mouse=InputSystem.AddDevice<Mouse>("CheckMouse");
            Time.captureFramerate=30;
            return;
        }
        pad=InputSystem.AddDevice<Gamepad>("FinalRehearsalPad");
        game.ReplayPad=pad;Application.runInBackground=true;
    }
    void OnDestroy(){
        if(pad!=null&&pad.added)InputSystem.RemoveDevice(pad);
        if(keys!=null&&keys.added)InputSystem.RemoveDevice(keys);
        if(mouse!=null&&mouse.added)InputSystem.RemoveDevice(mouse);
    }
    void CheckInputs(Vector3 local,Vector2 delta,bool shooting,float dt)
    {
        keys.MakeCurrent();mouse.MakeCurrent();
        KeyboardState k=new KeyboardState();
        float min=dt*2.27f;
        if(local.z>min)k.Set(Key.W,true);if(local.z< -min)k.Set(Key.S,true);
        if(local.x>min)k.Set(Key.D,true);if(local.x< -min)k.Set(Key.A,true);
        if(Shot(1)||Shot(2))k.Set(Key.L,true);
        if(Shot(76.5f))k.Set(Key.E,true);
        if(t>=55.65f)k.Set(Key.Digit2,true);
        if(t>=12&&t<13)k.Set(Key.Digit2,true);
        if(t>=13&&t<14)k.Set(Key.Digit1,true);
        InputSystem.QueueStateEvent(keys,k);
        var m=new MouseState{delta=delta/.085f}.WithButton(MouseButton.Left,shooting||Shot(12.63f));
        InputSystem.QueueStateEvent(mouse,m);
        InputSystem.Update();
        if(t<4&&t>=check-.01f) Debug.Log($"[Keys] Current {Keyboard.current==keys}/{Mouse.current==mouse} enabled={keys.enabled}/{mouse.enabled} W={keys.wKey.ReadValue()}, delta={mouse.delta.ReadValue()}");
        if((Shot(1)||Shot(76.5f))&&t%1<.095f)Debug.Log($"[Keys] L={keys.lKey.ReadValue()}, edge={keys.lKey.wasPressedThisFrame} E={keys.eKey.wasPressedThisFrame}");
        if(t>1.55f&&t<2.8f){
            var field=typeof(FinalLabel).GetField("show",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static);
            bool show=(bool)field.GetValue(null);
            if(t<2&&!show)offSeen=true;
            if(t>2.5f&&show)onSeen=true;
        }
        if(t>85){
            bool pass=game.Alarm&&game.Hits==3&&game.Deflected==2&&game.Cuts==4&&game.Retrieved&&offSeen&&onSeen&&!game.Assisted;
            Debug.Log($"[Keys] Manual path complete {pass} L off {offSeen} on {onSeen} locked {Cursor.lockState} hits {game.Hits} cuts {game.Cuts} taken {game.Retrieved}");
            SessionState.SetBool(Controls,false);
            EditorApplication.Exit(pass?0:5);
        }
    }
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
        }.WithButton(GamepadButton.West,t>=55.65f).WithButton(GamepadButton.South,Shot(76.5f));
        if(keys!=null)CheckInputs(local,axis,shooting,dt);else InputState.Change(pad,state);
        if(t>=check){
            Debug.Log($"[Route] {t:F2} {game.Pos:F2} hits {game.Hits}, returns {game.Deflected}, beam {game.Cuts}, recovery {game.FinishAge:F2}");
            check+=5;
        }
        t+=dt;
    }
}
#endif
