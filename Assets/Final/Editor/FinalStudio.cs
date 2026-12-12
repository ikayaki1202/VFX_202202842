using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using DragonTreasure;
using Object=UnityEngine.Object;

public static class FinalStudio
{
    public const string Scene="Assets/Final/Final.unity";
    static Transform stage;
    static Material frame,brass,cyan,purple;
    static Transform Group(string name,Transform parent,Vector3 local)
    {
        Transform t=new GameObject(name).transform;t.SetParent(parent,false);t.localPosition=local;return t;
    }
    static Material Mat(string title,Color c,float metal,float glow)
    {
        string path="Assets/Final/"+title+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(m)return m;
        m=new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetColor("_BaseColor",c);m.SetFloat("_Metallic",metal);m.SetFloat("_Smoothness",.61f);
        if(glow>0){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",c*glow);}
        AssetDatabase.CreateAsset(m,path);return m;
    }
    static Transform Block(string name,Transform root,Vector3 v,Vector3 s,Material m,float angle=0)
    {
        var g=GameObject.CreatePrimitive(PrimitiveType.Cube);Object.DestroyImmediate(g.GetComponent<Collider>());
        var t=g.transform;t.name=name;t.SetParent(root,false);t.localPosition=v;t.localScale=s;
        t.localRotation=Quaternion.Euler(0,0,angle);g.GetComponent<Renderer>().sharedMaterial=m;return t;
    }
    static BoxCollider Target(Transform t,Vector3 sz)
    {
        var col=t.gameObject.AddComponent<BoxCollider>();col.size=sz;t.gameObject.layer=29;return col;
    }
    static void Zone(string name,float z,UnityAction<GameObject> enter)
    {
        var t=Group(name,stage,new Vector3(0,1.6f,z));
        var c=t.gameObject.AddComponent<BoxCollider>();c.isTrigger=true;c.size=new Vector3(17,3.2f,.85f);
        var tr=t.gameObject.AddComponent<Trigger_OnTriggerTag>();
        tr.RequiredTag="Player"; tr.OnEnter=new GameObjectEvent();
        UnityEventTools.AddPersistentListener(tr.OnEnter,enter);
    }
    static FinalLabel Label(string value,Vector3 p,float y)
    {
        var go=Group("Label_"+value.Split(':')[0],stage,p);
        var label=go.gameObject.AddComponent<FinalLabel>();var so=new SerializedObject(label);
        so.FindProperty("label").stringValue=value;so.FindProperty("offset").vector3Value=Vector3.up*y;
        so.ApplyModifiedPropertiesWithoutUndo();return label;
    }
    static void Tag(string name)
    {
        var tags=new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var a=tags.FindProperty("tags");
        for(int i=0;i<a.arraySize;i++)if(a.GetArrayElementAtIndex(i).stringValue==name)return;
        int n=a.arraySize;a.InsertArrayElementAtIndex(n);a.GetArrayElementAtIndex(n).stringValue=name;tags.ApplyModifiedPropertiesWithoutUndo();
    }
    public static void Prepare()
    {
        if(File.Exists(Scene))throw new InvalidOperationException("Final already exists. Never overwrite an authored scene.");
        var midScene=EditorSceneManager.OpenScene("Assets/Mid/Mid.unity");
        if(!EditorSceneManager.SaveScene(midScene,Scene,true))throw new IOException(Scene);
        var scene=EditorSceneManager.OpenScene(Scene);
        var s=Object.FindFirstObjectByType<DragonTreasureSequence>();
        stage=s.stageRoot;
        s.enabled=false;s.animateCamera=false;s.showCaptions=false;s.firstPersonFall=false;s.playbackSpeed=1;
        stage.Find("10_CinematicCaptions")?.gameObject.SetActive(false);
        var captions=GameObject.Find("10_CinematicCaptions");if(captions)captions.SetActive(false);
        s.sceneCamera.tag="MainCamera";s.sceneCamera.farClipPlane=90;
        var root=Group("Final • Vault Recovery",stage,Vector3.zero);
        var f=root.gameObject.AddComponent<FinalMission>();f.mid=s;
        f.fx=root.gameObject.AddComponent<FinalEffects>();
        f.fx.phase=Shader.Find("DragonTreasure/Phase");
        if(!f.fx.phase)throw new Exception("Phase shader unavailable");
        f.fx.induction=AssetDatabase.LoadAssetAtPath<Material>("Assets/W11_HW/Materials/M_W11_Induction.mat");
        frame=Mat("Gunmetal",new Color(.08f,.12f,.18f),.81f,0);
        brass=Mat("RelicGold",new Color(.98f,.49f,.062f),.84f,.65f);
        cyan=Mat("Ice",new Color(.043f,.73f,1),.3f,3.3f);
        purple=Mat("Iris",new Color(.39f,.16f,1),.25f,2.8f);
        Tag("W11_Bullet_Impact");Tag("W11_Bolt_Impact");
        f.agent=Group("Player • FPS",root,new Vector3(0,0,-7));
        f.agent.tag="Player";var cc=f.agent.gameObject.AddComponent<CapsuleCollider>();
        cc.radius=.27f;cc.height=1.74f;cc.center=Vector3.up*.92f;cc.isTrigger=true;
        var rb=f.agent.gameObject.AddComponent<Rigidbody>();rb.useGravity=false;rb.isKinematic=true;
        Zone("01 • Security checkpoint",-2.7f,f.Enter);
        Zone("03 • D-07 thermal chamber",15.17f,f.EnterLair);
        var plane=Group("TraceFloor",root,new Vector3(0,-.047f,18.25f));Target(plane,new Vector3(16,.2f,8.5f));
        var pressure=Group("02 • Hydrolock",root,FinalMission.Pressure);
        Target(pressure,new Vector3(1.27f,1.27f,.34f));
        f.lockTrigger=pressure.gameObject.AddComponent<Trigger_OnHitPoint>();
        f.lockTrigger.AcceptProjectile=true;f.lockTrigger.AcceptBeam=f.lockTrigger.AcceptMelee=f.lockTrigger.AcceptArea=false;
        f.lockTrigger.NotifyInterval=.21f;f.lockTrigger.OnHitPositionAndNormal=new UnityEvent<Vector3,Vector3>();
        UnityEventTools.AddPersistentListener(f.lockTrigger.OnHitPositionAndNormal,f.PressureHit);
        f.lockPlate=Group("Pressure regulator",pressure,Vector3.zero);
        Block("Diamond",f.lockPlate,Vector3.zero,new Vector3(.61f,.61f,.15f),frame,45);
        Block("Outer ring",f.lockPlate,Vector3.back*.083f,new Vector3(.53f,.53f,.011f),cyan,45);
        Block("Black glass",f.lockPlate,Vector3.back*.097f,new Vector3(.49f,.49f,.023f),frame,45);
        f.fx.cells=new Transform[3];
        for(int i=0;i<3;i++)f.fx.cells[i]=Block("Pressure "+(i+1),f.lockPlate,new Vector3((i-1)*.108f,0,-.12f),new Vector3(.054f,.23f,.02f),cyan);
        for(int j=0;j<2;j++){
            float sign=j==0?-1:1;
            Block("Signal conduit",f.lockPlate,new Vector3(1.29f*sign,0,.012f),new Vector3(1.8f,.014f,.02f),cyan);
        }
        var shield=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/W11_HW/Prefabs/W11_Shield.prefab"));
        f.vault=shield.transform;f.vault.SetParent(root,false);f.vault.localPosition=FinalMission.Seal;
        f.vault.localRotation=Quaternion.Euler(0,180,0);f.vault.localScale=new Vector3(1.84f,1.7f,1.1f);
        shield.layer=29;
        var triggers=shield.GetComponents<Trigger_OnHitPoint>();
        UnityEventTools.AddPersistentListener(triggers.First(h=>h.AcceptProjectile&&h.RequiredTags.Contains("W11_Bullet_Impact")).OnHitPositionAndNormal,f.Deflect);
        var cutter=triggers.First(h=>h.AcceptBeam);cutter.NotifyInterval=.73f;
        UnityEventTools.AddPersistentListener(cutter.OnHitPositionAndNormal,f.Slice);
        foreach(var tr in triggers)PrefabUtility.RecordPrefabInstancePropertyModifications(tr);
        PrefabUtility.RecordPrefabInstancePropertyModifications(shield);PrefabUtility.RecordPrefabInstancePropertyModifications(f.vault);
        var bulk=Group("04 • Vault lock",root,FinalMission.Seal);
        for(int i=0;i<8;i++){
            var q=Quaternion.Euler(0,0,i*45);
            Block("Octagonal brace",bulk,q*new Vector3(0,2.036f,0),new Vector3(1.77f,.257f,.34f),frame,45*i);
            Block("Induction track",bulk,q*new Vector3(0,1.96f,-.18f),new Vector3(1.51f,.042f,.039f),purple,45*i);
            for(int j=-1;j<=1;j+=2)Block("Clamp",bulk,q*new Vector3(.67f*j,2.085f,-.19f),new Vector3(.15f,.11f,.074f),brass,45*i);
        }
        for(int i=-1;i<=1;i+=2){
            Block("Column",bulk,new Vector3(i*2.31f,.18f,.09f),new Vector3(.4f,4.2f,.62f),frame);
            for(int j=0;j<5;j++)Block("Channel",bulk,new Vector3(i*2.31f,.37f*j,-.238f),new Vector3(.13f,.15f,.04f),purple);
        }
        var relic=Group("05 • Recovery target",root,FinalMission.Relic);
        Target(relic,new Vector3(2,2.6f,1.52f));
        f.objective=relic.gameObject.AddComponent<Trigger_OnInteract>();
        f.objective.InteractionStarted=new GameObjectEvent();
        UnityEventTools.AddPersistentListener(f.objective.InteractionStarted,f.Take);
        f.heart=Group("Dragon heart",relic,Vector3.zero);
        var mesh=new Mesh{name="Crown-cut heart"};var vs=new System.Collections.Generic.List<Vector3>();
        for(int i=0;i<7;i++){
            var p=Quaternion.Euler(0,i*360f/7,0)*Vector3.forward*.223f;
            var q=Quaternion.Euler(0,(i+1)*360f/7,0)*Vector3.forward*.223f;
            vs.AddRange(new[]{p,q,Vector3.up*.369f,q,p,Vector3.down*.393f});
        }
        mesh.SetVertices(vs);mesh.SetTriangles(Enumerable.Range(0,vs.Count).ToArray(),0);mesh.RecalculateNormals();
        AssetDatabase.CreateAsset(mesh,"Assets/Final/Heart.asset");
        f.heart.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        f.fx.gem=f.heart.gameObject.AddComponent<MeshRenderer>();f.fx.gem.sharedMaterial=brass;
        Equip(f);
        SetupLabels(f);
        EditorUtility.SetDirty(f);EditorUtility.SetDirty(s);EditorUtility.SetDirty(f.fx);
        if(!EditorSceneManager.SaveScene(scene))throw new IOException(Scene);
        AssetDatabase.SaveAssets();
        Debug.Log("[Final] Saved, labels="+f.labels.Length);
    }
    static void Equip(FinalMission f)
    {
        var s=f.mid;
        var rifle=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/20_TuneOnly/Items/Prefabs/Usable_Rifle_Beam.prefab"));
        PrefabUtility.UnpackPrefabInstance(rifle,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
        f.rifle=rifle.transform;f.rifle.SetParent(s.sceneCamera.transform,false);f.rifle.localPosition=new Vector3(.246f,-.203f,.46f);
        f.rifle.localRotation=Quaternion.identity;
        foreach(var b in rifle.GetComponentsInChildren<MonoBehaviour>(true))if(b)b.enabled=false;
        foreach(var c in rifle.GetComponentsInChildren<Collider>(true))c.enabled=false;
        foreach(var b in rifle.GetComponentsInChildren<Rigidbody>(true)){b.isKinematic=true;b.useGravity=false;}
        foreach(var r in rifle.GetComponentsInChildren<LineRenderer>(true))r.enabled=false;
        var skin=AssetDatabase.LoadAssetAtPath<Material>("Assets/90_ThirdParty_ReadOnly/Sci Fi Gun Heavy/Materials/SciFiGunHeavy/SciFiGunHeavy_Black.mat");
        if(!skin || !rifle.GetComponentInChildren<MeshRenderer>(true)) throw new Exception("W11 model or material unavailable");
        foreach(var r in rifle.GetComponentsInChildren<MeshRenderer>(true))r.sharedMaterials=r.sharedMaterials.Select(m=>skin).ToArray();
        foreach(Transform h in s.pistolRecoilPivot){
            Debug.Log("[Final] Pivot child "+h.name);
            if(!h.name.Contains("Hand_"))continue;
            var hand=Object.Instantiate(h,f.rifle,false);
            hand.name=h.name;
            hand.localPosition+=h.name.Contains("Hand_L") ? new Vector3(-.029f,-.042f,.321f):new Vector3(.012f,-.02f,.077f);
        }
        f.beamTip=rifle.GetComponentsInChildren<Transform>(true).First(t=>t.name=="MuzzlePoint");
        for(int i=-1;i<=1;i+=2)Block("Beam rails",f.rifle,new Vector3(i*.036f,.056f,.24f),new Vector3(.009f,.017f,.325f),cyan);
        rifle.SetActive(false);
    }
    static void SetupLabels(FinalMission f)
    {
        f.labels=new[]{
            Label("경보: 감시자의 붉은 궤적",new Vector3(-2.45f,1.85f,2),1.47f),
            Label("장비 파괴: 수압 봉쇄장치 붕괴",FinalMission.Pressure,1.36f),
            Label("교전의 흔적: 용화의 잔흔",new Vector3(.15f,.1f,19.15f),.76f),
            Label("돌파: 위상 실드 절단",FinalMission.Seal,1.34f),
            Label("작전 완료: 용의 심장 회수",FinalMission.Relic,1.32f)
        };
    }
    public static void RepairPreview()
    {
        var scene=EditorSceneManager.OpenScene(Scene);
        var f=Object.FindFirstObjectByType<FinalMission>();
        if(!f.rifle.GetComponentsInChildren<Transform>(true).Any(t=>t.name.Contains("Missing Prefab"))) throw new Exception("Only run on incomplete preview");
        var incomplete=f.rifle;
        cyan=AssetDatabase.LoadAssetAtPath<Material>("Assets/Final/Ice.mat");
        Equip(f);
        Object.DestroyImmediate(incomplete.gameObject);
        EditorUtility.SetDirty(f);
        if(!EditorSceneManager.SaveScene(scene))throw new IOException(Scene);
    }
}