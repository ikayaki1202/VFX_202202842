using System;
using UnityEngine;
using UnityEngine.InputSystem;
using DragonTreasure;

// The player's control path is shared with the input replay used by Recorder.
// No mission event is fired by a camera key or by a recording time.
[DefaultExecutionOrder(-50)]
public sealed class FinalMission : MonoBehaviour
{
    public DragonTreasureSequence mid;
    public Transform agent, vault, heart, lockPlate, rifle, beamTip;
    public Trigger_OnHitPoint lockTrigger;
    public Trigger_OnInteract objective;
    public FinalLabel[] labels;
    public FinalEffects fx;
    public Camera Eye => mid.sceneCamera;
    public Transform Room => mid.stageRoot;
    public Vector3 Pos => agent.localPosition;
    public Vector3 AimAngles => new Vector3(pitch,yaw,0);
    public Gamepad ReplayPad { get; set; }
    public bool Assisted => ReplayPad!=null;
    public int Hits {get; private set;}
    public int Cuts {get; private set;}
    public int Deflected {get; private set;}
    public bool Alarm => alarmAt>=0;
    public bool DoorOpen => Hits==3 && Now-lastHit>1.32f;
    public bool Open => Cuts==4 && Now-brokenAt>.8f;
    public bool Retrieved => endAt>=0 && Now-endAt>=7;
    public float BreathAge => dragonAt<0 ? -1 : Now-dragonAt;
    public float FinishAge => endAt<0 ? -1 : Now-endAt;
    public bool Beam {get;private set;}
    float Now=>Time.timeSinceLevelLoad;
    float alarmAt=-1, dragonAt=-1, endAt=-1, brokenAt=-1, lastHit=-100, fired=-100;
    float yaw,pitch=-3.2f,walk,step,changeAt=-10;
    bool cutting,acceptInput=true;
    int burnMarks;
    Vector3 cutPoint;
    Quaternion[] rest;
    Vector3[] trails;
    Vector3 grip;
    Quaternion gripRotation;
    Transform pistol;
    const float Speed=4.4f;
    const int Mask=1<<29;
    public static readonly Quaternion West = Quaternion.Euler(0,-90,0);
    public static Vector3 Seal => new Vector3(-11,1.94f,18.8f);
    public static Vector3 Relic => new Vector3(-18.7f,1.79f,18.8f);
    public static Vector3 Pressure => new Vector3(0,2.15f,12.72f);
    public static Vector3 Scorch(float progress) => new Vector3(Mathf.Lerp(-1.9f,1.75f,progress),.071f,18.32f+.86f*Mathf.Sin(progress*3.14f));
    public Vector3 World(Vector3 p)=>Room.TransformPoint(p);
    static float Ramp(float x)=>Mathf.SmoothStep(0,1,Mathf.Clamp01(x));

    void Start()
    {
        Application.runInBackground=true;
        Time.timeScale=1;
        mid.autoPlay=true;
        mid.animateCamera=false;
        mid.firstPersonFall=false;
        mid.showCaptions=false;
        mid.RestoreAuthoredRestPose();
        grip=mid.pistolRecoilPivot.localPosition;
        gripRotation=mid.pistolRecoilPivot.localRotation;
        pistol=mid.pistolRecoilPivot.parent;
        rest=new Quaternion[mid.swordPivots.Length]; trails=new Vector3[rest.Length];
        for(int i=0;i<rest.Length;i++){
            var pivot=mid.swordPivots[i];
            rest[i]=pivot.localRotation;
            // Detailed knight sword is 2.10 m long with its centre 1.30 m above the hilt.
            trails[i]=Vector3.up*2.345f;
            mid.swordTrails[i].transform.position=pivot.TransformPoint(trails[i]);
        }
        mid.SampleAt(0,true);
        foreach(var obj in mid.arrows)if(obj)obj.gameObject.SetActive(false);
        if(mid.playerHitLight)mid.playerHitLight.enabled=false;
        fx.Setup(this);
        rifle.gameObject.SetActive(false);
        if(!Assisted){ Cursor.lockState=CursorLockMode.Locked; Cursor.visible=false; }
        UpdateEye();
    }
    void OnDisable(){if(!Assisted){Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}}
    void OnApplicationFocus(bool focus)
    {
        if(focus && acceptInput&&!Assisted&&!Application.isBatchMode){Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;}
    }
    public void Enter(GameObject who)
    {
        if(Alarm || who!=agent.gameObject)return;
        alarmAt=Now;
        fx.Sound(FinalEffects.Cue.Alarm);
        Debug.Log("[Final] Entry via Trigger_OnTriggerTag");
    }
    public void EnterLair(GameObject who)
    {
        if(!DoorOpen||dragonAt>=0||who!=agent.gameObject)return;
        dragonAt=Now;
        fx.Sound(FinalEffects.Cue.Growl);
        Debug.Log("[Final] Lair entry");
    }
    public void PressureHit(Vector3 p,Vector3 normal)
    {
        if(!Alarm||Hits>=3||Beam)return;
        Hits++;lastHit=Now;
        fx.Splash(p,Hits);
        Debug.Log("[Final] Hydrolock hits="+Hits);
    }
    public void Deflect(Vector3 p,Vector3 normal)
    {
        if(!DoorOpen||Cuts==4)return;
        Deflected++;
        fx.Reject(p);
        Debug.Log("[Final] Shield held. Projectile contacts="+Deflected);
    }
    public void Slice(Vector3 p,Vector3 normal)
    {
        if(!DoorOpen||Cuts>=4||!Beam)return;
        Cuts++;cutPoint=p;fx.Fracture(p,Cuts);
        if(Cuts==4){brokenAt=Now;fx.Sound(FinalEffects.Cue.Shatter);}
        Debug.Log("[Final] Beam contacts="+Cuts);
    }
    public void Take(GameObject who)
    {
        if(!Open||endAt>=0||who!=agent.gameObject)return;
        endAt=Now;fx.Sound(FinalEffects.Cue.Chime);
        Debug.Log("[Final] Retrieval via Trigger_OnInteract");
    }

    void Update()
    {
        float dt=Time.deltaTime;
        var pad=ReplayPad;
        var k=Keyboard.current;var m=Mouse.current;
        Vector2 move=Vector2.zero, turn=Vector2.zero;
        bool fire=false,use=false,selectBeam=Beam;
        if(pad!=null)
        {
            move=pad.leftStick.ReadUnprocessedValue();
            turn=pad.rightStick.ReadUnprocessedValue()*dt*115;
            fire=pad.rightTrigger.isPressed; use=pad.buttonSouth.isPressed;
            selectBeam=pad.buttonWest.isPressed;
        }
        else if(k!=null && m!=null)
        {
            if(k.escapeKey.wasPressedThisFrame){acceptInput=false;Cursor.lockState=CursorLockMode.None; Cursor.visible=true;}
            if(m.leftButton.wasPressedThisFrame){acceptInput=true;Cursor.lockState=CursorLockMode.Locked; Cursor.visible=false;}
            if(k.rKey.wasPressedThisFrame){
                #if UNITY_EDITOR
                UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(gameObject.scene.path,new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
                #else
                UnityEngine.SceneManagement.SceneManager.LoadScene(gameObject.scene.buildIndex);
                #endif
                return;
            }
            if(acceptInput){
                move=new Vector2(k.dKey.ReadValue()-k.aKey.ReadValue(),k.wKey.ReadValue()-k.sKey.ReadValue());
                turn=m.delta.ReadValue()*.085f;
                if(k.digit1Key.isPressed)selectBeam=false;
                if(k.digit2Key.isPressed)selectBeam=true;
                fire=m.leftButton.isPressed;use=k.eKey.wasPressedThisFrame;
            }
        }
        if(endAt<0){
            yaw+=turn.x; pitch=Mathf.Clamp(pitch-turn.y,-66,68);
            var offset=Quaternion.Euler(0,yaw,0)*new Vector3(move.x,0,move.y);
            Move(Vector3.ClampMagnitude(offset,1)*Speed*dt);
            if(Beam!=selectBeam){Beam=selectBeam;changeAt=Now;fx.Sound(FinalEffects.Cue.Equip);}
        }
        AnimateRoom();
        UpdateEye();
        cutting=false;
        if(endAt<0) Act(fire,use);
        fx.Tick(Alarm?Now-alarmAt:-1,Hits,Now-lastHit,BreathAge,Cuts,brokenAt<0?-1:Now-brokenAt,cutting,cutPoint,FinishAge);
        ShowLabels();
    }
    void Move(Vector3 shift)
    {
        var p=Pos+shift;
        // Bridge, throat, nave and west transept are joined only at their open portals.
        if(Pos.x< -8.95f){
            p.z=Mathf.Clamp(p.z,17.48f,20.12f);
        }else{
            if(Pos.z<=10.68f&&p.z>10.68f&&Mathf.Abs(p.x)>1.72f)p.z=10.68f;
            if(Pos.z>=14.45f&&p.z<14.45f&&Mathf.Abs(p.x)>1.72f)p.z=14.45f;
            p.z=Mathf.Clamp(p.z,-7.5f,DoorOpen?21.42f:12.02f);
            if(p.z<14.45f){
                float w=p.z<=10.68f?2.28f:1.72f;
                p.x=Mathf.Clamp(p.x,-w,w);
            }else{
                if(Mathf.Abs(p.z-18.8f)>1.32f)p.x=Mathf.Max(p.x,-8.95f);
                p.x=Mathf.Min(7.5f,p.x);
            }
        }
        p.x=Mathf.Max(p.x,Open?-16.83f:-9.96f);
        float dist=Vector3.Distance(p,Pos);
        walk+=dist;agent.localPosition=p;
        if(walk>step+.98f){step=walk;fx.Sound(FinalEffects.Cue.Step);}
    }
    void UpdateEye()
    {
        var t=Eye.transform;
        float relax=Ramp((Now-endAt)/1.62f);
        Vector3 eye=Pos+Vector3.up*(1.75f+.019f*Mathf.Sin(walk*6.2f));
        if(endAt>=0)eye=Vector3.Lerp(eye,Relic+new Vector3(3.67f,.088f,.02f),relax);
        Quaternion view=Room.rotation*Quaternion.Euler(pitch,yaw,0);
        if(endAt>=0)view=Quaternion.Slerp(view,Quaternion.LookRotation(World(Relic+Vector3.up*.46f)-World(eye)),relax);
        float kick=1-Ramp((Now-fired)/.19f);
        float shock=(brokenAt<0?0:1-Ramp((Now-brokenAt)/.36f))+(FinishAge>=2?1-Ramp((FinishAge-2)/.39f):0);
        t.SetPositionAndRotation(World(eye),view*Quaternion.Euler(-kick*1.25f+shock*Mathf.Sin(73*Now)*.62f,0,shock*.75f));
        Eye.fieldOfView=59+shock*4;
        pistol.gameObject.SetActive(!Beam&&endAt<0);
        rifle.gameObject.SetActive(Beam&&endAt<0);
        mid.pistolRecoilPivot.localPosition=grip+Vector3.down*(.28f*(1-Ramp((Now-changeAt)/.35f)));
        mid.pistolRecoilPivot.localRotation=gripRotation*Quaternion.Euler(-7*kick,0,0);
        rifle.localPosition=new Vector3(.246f,-.203f-.33f*(1-Ramp((Now-changeAt)/.5f)),.46f);
    }
    void Act(bool fire,bool use)
    {
        var v=Eye.transform;
        bool contact=Physics.Raycast(v.position,v.forward,out RaycastHit hit,35,Mask,QueryTriggerInteraction.Ignore);
        if(contact && !DoorOpen && hit.collider.gameObject!=lockTrigger.gameObject) contact=false;
        if(contact && Open && hit.collider.gameObject==objective.gameObject && hit.distance<3.55f && (use||fire)){
            objective.OnInteractionStart(agent.gameObject);
            objective.OnInteractionEnd(agent.gameObject);
            return;
        }
        if(!fire||Now-changeAt<.45f||(!Beam&&Now-fired<.42f))return;
        Vector3 point=contact?hit.point:v.position+v.forward*17;
        if(Beam){
            cutting=true;cutPoint=point;
        }else{
            fired=Now;fx.Shot(point);
        }
        if(!contact)return;
        var target=hit.collider.gameObject;
        if(target==lockTrigger.gameObject && !Beam){
            lockTrigger.ReceiveHit(point,hit.normal,HitSource.Projectile);
        }else if(target==vault.gameObject){
            foreach(var tr in target.GetComponents<Trigger_OnHitPoint>()){
                if(Beam ? tr.AcceptBeam : tr.AcceptProjectile&&Array.IndexOf(tr.RequiredTags,"W11_Bullet_Impact")>=0)
                    tr.ReceiveHit(point,hit.normal,Beam?HitSource.Beam:HitSource.Projectile);
            }
        }else if(!Beam && target.name=="TraceFloor")fx.Scar(point);
    }
    void AnimateRoom()
    {
        // Remap the Mid animation clips, stopping short of the next event until its trigger arrives.
        float t=Alarm?Mathf.Min(5.81f,2+(Now-alarmAt)*.7f):0;
        if(Hits>0)t=Hits==3?Mathf.Min(15.3f,10.45f+Now-lastHit):Mathf.Min(Hits==1?8.01f:10.21f,6.05f+2.2f*(Hits-1)+Now-lastHit);
        float age=BreathAge;
        if(age>=0)t=Mathf.Min(23.85f,15.5f+age*.57f);
        mid.SampleAt(t,false);
        if(mid.playerHitLight)mid.playerHitLight.enabled=false;
        if(age>=0){
            float u=Mathf.Clamp01((age-2.98f)/3.5f);
            mid.mouth.rotation=Quaternion.LookRotation(World(Scorch(u))-mid.mouth.position);
            if(age>=2.98f && burnMarks==0)fx.Sound(FinalEffects.Cue.Flame);
            while(age>=2.98f && burnMarks<10 && u+.001f>=burnMarks/9f){
                fx.Scar(World(Scorch(burnMarks/9f)));burnMarks++;
            }
        }
        if(Alarm)for(int i=0;i<rest.Length;i++){
            float dt=Now-alarmAt-.35f-i*2.64f;
            var pivot=mid.swordPivots[i];
            pivot.localRotation=rest[i]*Quaternion.Euler(-65*(1-Ramp(dt/1.28f)),0,0);
            var trail=mid.swordTrails[i];
            trail.time=.55f;trail.emitting=dt>=0&&dt<1.3f;
            var arc=mid.swordArcRenderers[i];
            arc.enabled=dt>0&&dt<1.91f;
            if(arc.enabled){
                fx.AlarmArc(i,dt);
                arc.positionCount=26;
                for(int j=0;j<26;j++){
                    float d=Mathf.Lerp(Mathf.Max(0,dt-.68f),Mathf.Min(1.28f,dt),j/25f);
                    var local=pivot.localPosition+rest[i]*Quaternion.Euler(-65*(1-Ramp(d/1.28f)),0,0)*Vector3.Scale(trails[i],pivot.localScale);
                    arc.SetPosition(j,pivot.parent.TransformPoint(local));
                }
            }
        }
        if(Hits==3 && Now-lastHit>.14f)lockPlate.gameObject.SetActive(false);
        if(Hits==3 && Now-lastHit>1.28f)lockTrigger.gameObject.SetActive(false);
        if(Cuts==4){
            float r=Ramp((Now-brokenAt)/.8f);
            vault.localScale=new Vector3(1.84f*(1-.99f*r),1.7f*(1-r*.62f),1.1f);
            if(r>=1)vault.gameObject.SetActive(false);
        }
    }
    static bool captionBackground=true;
    bool AtVault => BreathAge>=0 && (Pos.x<=-3.55f || (Pos.x<-.65f && Mathf.Abs(Mathf.DeltaAngle(yaw,-90))<28));
    int Section => Pos.z<2.8f?0:Pos.z<13.1f?1:Pos.x<=-11.1f?4:AtVault?3:2;
    void ShowLabels()
    {
        // Each label follows its own world object. Keep only the current room's anchor visible.
        float a=Alarm?Now-alarmAt:0;
        float side=Ramp((a-1.88f)/1.2f);
        var sentry=new Vector3(Mathf.Lerp(-2.15f,2.34f,side),1.93f,2.28f);
        labels[0].transform.localPosition=Vector3.Lerp(sentry,new Vector3(0,-.54f,6.55f),Ramp((a-4.65f)/1.49f));
        labels[2].transform.localPosition=new Vector3(-.21f,.17f,19.15f)+Vector3.up*(.89f*(1-Ramp((BreathAge-1.88f)/2.12f)));
        float approach=Ramp((-Pos.x-7.3f)/2.99f);
        labels[3].transform.localPosition=Seal-Vector3.up*(1.19f*approach)-Vector3.forward*(2.17f*(1-approach));
        labels[4].transform.localPosition=Relic-Vector3.up*.21f-Vector3.forward*(FinishAge<0?0:1.27f*Ramp(FinishAge/1.53f));
        int id=Section;
        for(int i=0;i<labels.Length;i++)labels[i].gameObject.SetActive(i==id);
        // This contrast plate is behind the unmodified FinalLabel, which supplies the yellow text.
        if(Keyboard.current!=null&&Keyboard.current.lKey.wasPressedThisFrame)captionBackground=!captionBackground;
        float height=id switch {0=>1.47f,1=>1.36f,2=>.76f,3=>1.34f,_=>1.32f};
        float width=id switch {1=>264,3=>203,4=>238,_=>231};
        fx.Contrast(labels[id].transform.position+Vector3.up*height,width,captionBackground);
    }
    GUIStyle text,small;
    Font ko;
    void OnGUI()
    {
        if(Event.current.type!=EventType.Repaint)return;
        if(text==null){
            ko=Font.CreateDynamicFontFromOSFont("Malgun Gothic",30);
            text=new GUIStyle(GUI.skin.label){font=ko,fontSize=24,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleLeft};
            small=new GUIStyle(text){fontSize=20,fontStyle=FontStyle.Normal, alignment=TextAnchor.MiddleRight};
        }
        GUI.depth=10;

        var old=GUI.matrix; GUI.matrix=Matrix4x4.Scale(new Vector3(Screen.width/1920f,Screen.height/1080f,1));
        int id=Section;
        string[] titles={"파수꾼의 다리","봉인의 수문","용의 대성당","룬의 회랑","황금 제단"};
        string hint=id switch{
            0=>Alarm?"파수꾼의 경보    /    수문으로 이동":"푸른 성당의 봉인    /    용의 심장을 회수하라",
            1=>DoorOpen?"수막 해제    /    성당으로 진입":Hits==3?"제어장치 파괴    /    수압 저하":"권총으로 수막 중앙 제어장치 파괴     "+Hits+" / 3",
            2=>BreathAge<0?"성당 진입":BreathAge<2.98f?"고열 감지    /    우측으로 회피":BreathAge<6.6f?"화염 분사    /    접근 주의":"화염 소멸    /    왼쪽 룬의 회랑으로 이동",
            3=>Open?"통로 개방    /    황금 제단으로 이동":Cuts==4?"실드 붕괴":Beam?"위상 빔    /    절단 진행률   "+Cuts*25+"%":Deflected>0?"탄환 반사    /    위상 빔으로 전환":"회랑 봉쇄    /    실드 확인",
            _=>FinishAge<0?"용의 심장 조준    /    회수 장치 작동":FinishAge<2?"공명 에너지 동기화":FinishAge<5?"유물 회수 중":"용의 심장 회수 성공    /    작전 완료"
        };
        GUI.color=new Color(.009f,.013f,.024f,.94f); GUI.DrawTexture(new Rect(0,0,1920,62),Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(0,1016,1920,64),Texture2D.whiteTexture);
        GUI.color=new Color(.88f,.94f,1);GUI.Label(new Rect(48,0,900,60),"0"+(id+1)+"    "+titles[id],text);
        GUI.color=new Color(.7f,.77f,.83f);GUI.Label(new Rect(950,0,920,60),"용의 보물      /      202202842   황승경",small);
        GUI.color=Retrieved?new Color(1,.85f,.51f):Color.white;
        GUI.Label(new Rect(48,1016,1130,62),hint,text);
        GUI.color=new Color(.76f,.82f,.89f); GUI.Label(new Rect(1165,1016,705,62),Assisted?(endAt>=0?"유물 회수":Beam?"02    위상 빔":"01    권총"):"WASD 이동    1 권총    2 빔    좌클릭 사용    E 회수    L 이름표    R 재시작",small);
        if(endAt<0){
            GUI.color=new Color(0,0,0,.66f);GUI.DrawTexture(new Rect(956,536,8,8),Texture2D.whiteTexture);
            GUI.color=Beam?new Color(.5f,.97f,1):Color.white;GUI.DrawTexture(new Rect(958,538,4,4),Texture2D.whiteTexture);
        }
        GUI.matrix=old;GUI.color=Color.white;
    }
}
