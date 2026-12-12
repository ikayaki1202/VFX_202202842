using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Linq;
using static UnityEngine.Mathf;

public static partial class FinalDungeon {
    public static void Bake(){
        var scene=EditorSceneManager.OpenScene(FinalStudio.Scene);
        var f=Object.FindFirstObjectByType<FinalMission>();
        Transform st=f.Room;
        if(!AssetDatabase.IsValidFolder("Assets/Final/Chapel"))AssetDatabase.CreateFolder("Assets/Final","Chapel");
        var old=st.Find("Final • Azure Cathedral");
        if(old && old.GetComponent<SanctumLight>())Object.DestroyImmediate(old.gameObject);
        else if(old)throw new System.Exception("Reserved name already in use.");
        st.name="Final • Dragon's Heart";
        foreach(var go in scene.GetRootGameObjects())if(go.name.StartsWith("OriginalPracticeMap"))go.SetActive(false);
        foreach(string id in new[]{"Industrial_Staging","04_Worklights_SequentialPower","03_ArtifactSentinels_Realistic/Checkpoint_AlarmBeacon","07_Treasure_Unreachable/Artifact_TransportPlinth","05_WaterBarrier_W04_ThreeArrowHits/Water_Lintel"})
            st.Find(id)?.gameObject.SetActive(false);
        foreach(Transform t in st.Find("05_WaterBarrier_W04_ThreeArrowHits"))if(t.name=="Water_Channel")t.gameObject.SetActive(false);
        foreach(Transform t in f.lockPlate)if(t.name=="Signal conduit")t.gameObject.SetActive(false);
        foreach(var b in st.GetComponentsInChildren<Transform>(true).Where(b=>b.name=="Concrete_ArtifactStand"))b.gameObject.SetActive(false);
        var chest=st.Find("07_Treasure_Unreachable/Coffer_Detailed");
        chest.localPosition=FinalMission.Relic-Y*1.19f;chest.localRotation=FinalMission.West*Quaternion.Euler(-90,0,0);
        PrefabUtility.RecordPrefabInstancePropertyModifications(chest);
        f.transform.Find("04 • Vault lock").gameObject.SetActive(false);
        f.vault.localPosition=FinalMission.Seal;
        f.vault.localRotation=FinalMission.West*R(180);
        PrefabUtility.RecordPrefabInstancePropertyModifications(f.vault);
        f.objective.transform.localPosition=FinalMission.Relic;f.objective.transform.localRotation=FinalMission.West;
        f.labels[3].transform.localPosition=FinalMission.Seal;
        f.labels[4].transform.localPosition=FinalMission.Relic;
        f.labels[4].GetComponent<FinalLabel>().enabled=true;
        f.lockPlate.Find("Diamond").localScale=P(.61f,.61f,.15f);
        st.Find("01_Lighting_Atmosphere/Moonlight").GetComponent<Light>().intensity=.57f;
        RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogColor=new Color(.071f,.126f,.196f);
        RenderSettings.fogDensity=.032f;RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight=new Color(.21f,.26f,.38f);
        string volKey=path+"Sanctuary Volume.asset";
        if(!AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.VolumeProfile>(volKey))
            AssetDatabase.CopyAsset("Assets/Mid/Materials/DragonTreasureVolume.asset",volKey);
        var vp=AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.VolumeProfile>(volKey);
        if(vp.TryGet<UnityEngine.Rendering.Universal.Bloom>(out var bloom)){
            bloom.clamp.Override(11.5f);bloom.intensity.Override(.52f);EditorUtility.SetDirty(bloom);
        }
        foreach(var volume in st.GetComponentsInChildren<UnityEngine.Rendering.Volume>(true)){
            if(volume.sharedProfile&&volume.sharedProfile.name.Contains("DragonTreasure"))volume.sharedProfile=vp;
        }
        var probe=st.GetComponentInChildren<ReflectionProbe>();
        if(probe){probe.mode=UnityEngine.Rendering.ReflectionProbeMode.Realtime;probe.refreshMode=UnityEngine.Rendering.ReflectionProbeRefreshMode.OnAwake;probe.size=P(65,26,66);probe.center=P(5,0,0);}
        root=new GameObject("Final • Azure Cathedral").transform;
        root.SetParent(st,false);Palette();faceCount=0;bowls.Clear();candles.Clear();wicks.Clear();
        Causeway();Hydrolock();Nave();Seal();Apse();
        var lights=root.gameObject.AddComponent<SanctumLight>();lights.f=f;
        lights.wicks=wicks.ToArray();lights.pits=bowls.ToArray();lights.votives=candles.ToArray();
        EditorUtility.SetDirty(lights);
        if(!EditorSceneManager.SaveScene(scene))throw new System.Exception("Failed to save Final");
        AssetDatabase.SaveAssets();
        Debug.Log($"[Chapel] {faceCount} triangles, {bowls.Count} hearths and {candles.Count} candle groups");
    }
    static void Light(string name,Vector3 p,Color c,float power,float range){
        var l=new GameObject(name).AddComponent<Light>();l.transform.SetParent(root,false);
        l.transform.localPosition=Local(p);l.type=LightType.Point;l.shadows=LightShadows.None;
        l.range=range;l.color=c;l.intensity=power;
    }
    static void Pavement(Vector3 centre,float w,float d){
        Box(Flagstone,centre-Y*.285f,w,.662f,d);
        foreach(int s in new[]{-1,1}){
            Box(Brass,centre+X*(s*(w*.5f-.25f))+Y*.051f,.066f,.008f,d);
            Box(Brass,centre+X*(s*(w*.5f-.36f))+Y*.051f,.021f,.008f,d);
        }
    }
    static void Rib(float z,float radius,float h,float thickness){
        for(int i=-1;i<=1;i+=2)Column(P(i*(radius+thickness*.52f),.04f,z),h,thickness*.68f);
        Arch(P(0,h,z),radius,thickness,thickness*1.43f,Slate,12);
        Arch(P(0,h,z-thickness*.73f),radius+.035f,.061f,.061f,Brass,10);
    }
    static void Window(Vector3 p,float r,float h){
        Box(Dark,p+Y*h*.5f+Z*.13f,2*r+.35f,h+.25f,.21f);
        Box(Blue,p+Y*h*.5f,2*r,h,.056f);
        for(int j=-1;j<=1;j+=2){
            Box(Slate,p+X*(j*(r+.09f))+Y*h*.5f,.19f,h,.28f);
            Box(Brass,p+X*j*.5f*r+Y*h*.5f-Z*.08f,.077f,h,.085f);
        }
        Box(Slate,p+Y*h*.5f-Z*.095f,.105f,h,.13f);
        for(float y=.22f;y<h;y+=1.53f)Box(Brass,p+Y*y-Z*.076f,2*r,.051f,.086f);
        Arch(p+Y*h,r,.18f,.31f,Dark);
        Arch(p+Y*h-Z*.18f,r+.08f,.043f,.037f,Brass);
        Hoop(Brass,p+Y*(h+.48f*r)-Z*.14f,.51f*r,.092f);
        Crest(p+Y*(h+.5f*r)-Z*.14f,.55f*r,Blue);
    }
    static void Causeway(){
        StartBay("01 • Pilgrim bridge",Vector3.zero);
        Pavement(P(0,0,1.9f),5.52f,22.3f);
        Box(Void,P(0,-5,1),28,.44f,29);
        Box(Dark,P(0,15.7f,1),28,.7f,29);
        Box(Block,P(0,5,-9.65f),28,24,.8f);
        for(int s=-1;s<=1;s+=2){
            var basePt=P(s*3.35f,0,2);
            Box(Dark,basePt+Y*.12f,2.15f,.28f,2.24f);
            Box(Slate,basePt+Y*.275f,1.84f,.17f,1.96f);
            Box(Brass,basePt+Y*.38f,1.79f,.04f,1.91f);
            Box(Dark,P(s*3.35f,-2.56f,2),1.68f,5.2f,1.78f);
            for(int i=0;i<=10;i++){
                float z=-8+2*i;if(i==5)continue;
                var p=P(s*2.75f,0,z);
                Box(Slate,p+Y*.51f,.46f,1.1f,.47f);
                Box(Brass,p+Y*1.016f,.55f,.094f,.54f);
                Box(Dark,p+Y*1.132f,.58f,.15f,.58f);
                if(i==1||i==7||i==9)Brazier(p+Y*1.207f,.59f);
            }
            Light("Blue gulf",P(5*s,-2,2),new Color(.09f,.5f,1),74,17);
            Light("Guardian rim",P(3.7f*s,4.35f,3.6f),new Color(.31f,.7f,1),28,6);
            Light("Armour light",P(s*2.8f,3,-1.2f),new Color(1,.67f,.26f),7,5);
        }
        for(int i=-1;i<=1;i+=2){
            var p=P(2.75f*i,0,4);
            Brazier(p+Y*1.207f,.56f);
        }
        foreach(float z in new[]{-7,2,10.9f})Rib(z,4.86f,6.18f,.55f);
        Flush();
        for(int s=-1;s<=1;s+=2){
            StartBay(s==1?"01 • East arcade":"01 • West arcade",P(2.73f*s,0,1.95f),90*s);
            Box(Dark,P(0,.89f,0),21.81f,.155f,.22f);
            Box(Brass,P(0,.989f,0),21.81f,.044f,.165f);
            for(int i=0;i<40;i++){
                float x=-9.75f+i*.5f;
                Box(Slate,P(x,.355f,0),.104f,.685f,.17f);
                Arch(P(x+.25f,.492f,0),.194f,.066f,.179f,Dark,3);
            }
            Box(Block,P(0,5.5f,9),23,22,.68f);
            for(int i=-2;i<=2;i++){
                var b=P(i*4.49f,0,7.9f);
                Window(b+Y*.25f,1.07f,5.2f);
                Column(b-X*2.24f-Y*4.66f,11,.56f);
                Arch(b+Y*6.3f-Z*.67f,1.98f,.48f,.8f,Slate);
                if(i%2==0)Banner(b+P(-2.23f,5.93f,-.91f),3.25f,1.1f);
            }
            Flush();
        }
    }
    static void Hydrolock(){
        StartBay("02 • Tide gate",P(0,0,13));
        foreach(int s in new[]{-1,1}){
            Box(Block,P(7.34f*s,6,0),10.37f,23,1);
            Column(P(2.58f*s,0,-.53f),4.25f,.46f);
            Column(P(5.15f*s,-2.14f,-.55f),8.4f,.57f);
            Banner(P(s*3.87f,5.63f,-.64f),3.46f,1.32f);
            Brazier(P(s*3.65f,.1f,-1.78f),1.1f);
            Box(Slate,P(3.86f*s,-.52f,-1.55f),3.92f,1.12f,2.39f);
            Box(Brass,P(s*2.07f,2.17f,-.395f),.063f,4.37f,.07f);
        }
        Box(Block,P(0,10.33f,.11f),6,11.26f,.78f);
        Arch(P(0,4.19f,-.5f),2.08f,.57f,1.21f,Slate);
        Arch(P(0,4.19f,-1.13f),2.12f,.081f,.12f,Brass);
        Arch(P(0,4.19f,-1.13f),2.54f,.056f,.095f,Brass);
        Hoop(Brass,P(0,5.57f,-.36f),.73f,.056f);
        Crest(P(0,5.57f,-.53f),.74f,Blue);
        for(int i=-6;i<=6;i++){
            var p=P(i*.308f,4.68f,-.293f);float drop=.29f+.24f*Cos(i*.9f);
            Box(Dark,p-Y*drop*.5f,.083f,drop,.088f);
            Box(Brass,p-Y*drop,.162f,.162f,.091f,45);
        }
        Light("Seal frost",P(0,5.55f,-2.73f),new Color(.12f,.66f,1),48,8);
        Flush();
    }
    static void Nave(){
        StartBay("03 • Dragon nave",P(0,0,22.55f));
        Pavement(P(0,0,.3f),21.95f,19.86f);
        Box(Dark,P(0,17,0),23,.84f,23);
        Box(Block,P(0,8,10),24,18,1);
        Box(Block,P(11,8,0),.68f,18,21);
        Box(Block,P(-11,8,4.96f),.68f,18,11.74f);
        foreach(float w in new[]{2.39f,2.46f,3.79f,4.01f,6.1f})Hoop(Brass,P(0,.052f,-1.5f),w,.042f,true,80);
        for(int i=0;i<36;i++){
            float a=i*PI/18;var r=P(Sin(a),0,Cos(a));var b=Vector3.Cross(Y,r);
            var c=P(0,.052f,-1.5f)+r*3.91f;
            Q(Gilt,c-.08f*b,c+.25f*r,c+.08f*b,c-.25f*r);
        }
        for(int s=-1;s<=1;s+=2){
            for(int j=0;j<3;j++)Column(P(8.15f*s,.06f,.2f+j*4.25f),9,.65f);
            for(int j=0;j<2;j++){
                float x=(5.32f+j*2.56f)*s;
                Brazier(P(x,.055f,1.35f+4.42f*j),1.3f);
                Banner(P(x,9.38f,7.43f),5.21f,1.91f);
            }
            Light("Transept",P(6*s,6,1.74f),new Color(.14f,.44f,1),56,13);
        }
        for(int i=-3;i<=3;i++){
            var p=P(3.01f*i,1.2f,9.14f);Window(p,.86f,7.75f);
            Column(p-X*1.5f-Y*1.2f-Z*.4f,8.95f,.39f);
        }
        Arch(P(0,6,7.56f),5.46f,.59f,.93f,Slate,16);
        Arch(P(0,6,7.03f),5.6f,.1f,.13f,Brass,13);
        Box(Dark,P(0,.03f,2.9f),9.81f,.08f,5.4f);
        for(int j=0;j<11;j++){
            Vector3 at=P(-3.42f-.39f*j,.052f,-3.75f);
            for(int s=-1;s<=1;s+=2){
                Vector3 q=at+Z*(s*.22f);
                Q(Brass,q+X*.13f+Z*.08f,q+X*.13f-Z*.08f,q-X*.13f-Z*.08f,q-X*.13f+Z*.08f);
            }
        }
        Light("Arena wash",P(0,6,-4),new Color(.49f,.66f,1),26,9);
        Light("Upper lancets",P(0,9,6.8f),new Color(.08f,.52f,1),81,14);
        Flush();
    }
    static void Seal(){
        StartBay("04 • Rune transept",P(-11,0,18.8f),-90);
        foreach(int s in new[]{-1,1}){
            Box(Block,P(4.66f*s,6,0),5.55f,13,.72f);
            Column(P(s*2.27f,.05f,-.43f),3.48f,.361f);
            Column(P(s*4.17f,.05f,-.52f),5.8f,.44f);
            Banner(P(s*3.24f,4.41f,-.54f),2.33f,1.08f);
            Box(Dark,P(3.22f*s,.53f,-.91f),1.35f,1.01f,1.28f);
            Box(Brass,P(3.22f*s,1.07f,-.91f),1.48f,.09f,1.34f);
            Vigil(P(3.22f*s,1.13f,-.95f));Vigil(P(2.66f*s,.052f,-1.96f));
            Brazier(P(5.39f*s,.054f,-1.27f),1.21f);
            Light("Amethyst bounce",P(s*1.96f,2.47f,-1.31f),new Color(.59f,.136f,1),11,5);
        }
        Box(Block,P(0,9.1f,0),4.4f,10,.76f);
        Arch(P(0,3.38f,-.38f),1.9f,.44f,.87f,Slate);
        Arch(P(0,3.38f,-.87f),2.02f,.094f,.11f,Brass);
        Crest(P(0,4.78f,-.53f),.512f,Iris);
        Hoop(Brass,P(0,1.94f,-.39f),1.97f,.092f);
        Box(Wine,P(0,.054f,-3.4f),2.24f,.01f,6.8f);
        for(int i=0;i<5;i++){
            var p=P(0,.061f,-.7f-i*1.35f);
            Hoop(Brass,p,.41f,.018f,true,28);
            for(int j=0;j<4;j++){
                var u=R(j*90)*X;var v=R(j*90)*Z;
                Q(Brass,p+u*.02f,p+u*.28f+v*.09f,p+u*.53f,p+u*.28f-v*.09f);
            }
        }
        for(int i=0;i<24;i++){
            var a=PI*i/12;
            var p=P(Sin(a)*1.996f,1.94f+1.996f*Cos(a),-.443f);
            Box(i%6==0?Iris:Gilt,p,i%6==0?.21f:.107f,i%6==0?.21f:.107f,.086f,45-15*i);
        }
        for(int s=-1;s<=1;s+=2){
            Box(Brass,P(s*1.061f,.062f,-3.4f),.046f,.007f,6.78f);
            Box(Brass,P(s*.975f,.062f,-3.4f),.021f,.007f,6.78f);
        }
        Flush();
    }
    static void Apse(){
        StartBay("05 • Heart reliquary",P(-18.7f,0,18.8f),-90);
        Pavement(P(0,-.001f,-.48f),12.54f,14.51f);
        Box(Block,P(0,6,6.35f),13,15,.67f);Box(Dark,P(0,12.1f,0),14,.4f,17);
        for(int s=-1;s<=1;s+=2){
            Box(Block,P(6.16f*s,6,0),.7f,14,16);
            for(int j=0;j<4;j++)Column(P(s*4.78f,.05f,-6+j*3.57f),6.18f,.5f);
            Window(P(s*3.62f,.78f,5.94f),.84f,5.39f);
            Banner(P(s*2.03f,6.76f,5.2f),4.83f,1.23f);
            Column(P(s*2.51f,.05f,2.75f),5.74f,.45f);
            Brazier(P(s*2.79f,.054f,.97f),1.04f);
            Vigil(P(s*1.05f,.607f,-.18f));
            Vigil(P(s*1.49f,.235f,-.9f));
            Light("Lapis light",P(s*4.5f,5,3.58f),new Color(.08f,.39f,1),32,9);
        }
        Arch(P(0,5.74f,2.75f),2.24f,.48f,.83f,Slate);
        Arch(P(0,5.74f,2.25f),2.28f,.081f,.122f,Brass);
        foreach(float h in new[]{.05f,.235f,.424f}){
            float r=2.31f-1.86f*h;
            Drum(Dark,P(0,h,0),r,r-.091f,.183f,24);
            Drum(Brass,P(0,h+.144f,0),r-.028f,r-.028f,.032f,24);
        }
        foreach(float r in new[]{2.51f,2.62f,3.17f,3.22f})Hoop(Brass,P(0,.051f,0),r,.04f,true,60);
        Box(Dark,P(0,3.5f,5.87f),3.19f,8,.41f);
        for(int j=0;j<4;j++)Hoop(Brass,P(0,3.25f,5.61f),1.08f+j*.213f,.035f);
        Crest(P(0,3.25f,5.49f),1.36f,Brass);
        Light("Reliquary halo",P(0,4.61f,.4f),new Color(1,.57f,.23f),22,6);
        Light("Coffer fill",P(0,2,-2.76f),new Color(1,.81f,.5f),6,4);
        Flush();
    }
}
