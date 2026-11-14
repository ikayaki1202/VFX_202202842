using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using TMPro;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.VFX;

namespace DragonTreasure
{
    public static class DragonTreasureBuilder
    {
        const string Root = "Assets/Mid";
        public const string ScenePath = Root + "/Scenes/202202842_황승경.unity";
        static Material stone, stoneAlt, darkStone, iron, gold, wood, dragon, wing, ivory, red, cyan, fire, smoke, water, cloth;
        static Mesh bevel;
        static int meshId;
        static System.Random rng;
        static DragonTreasureSequence seq;
        static CourseVfxBridge bridge;
        static Material trailMat;
        static readonly List<Renderer> eyes = new List<Renderer>();
        static readonly List<Transform> swords = new List<Transform>();
        static readonly List<TrailRenderer> trails = new List<TrailRenderer>();
        static readonly List<LineRenderer> arcs = new List<LineRenderer>();

        [MenuItem("용의 보물/씬 새로 구성")]
        public static void Build()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Directory.CreateDirectory(Root + "/Meshes");
            rng = new System.Random(2842); meshId = 0; eyes.Clear(); swords.Clear(); trails.Clear(); arcs.Clear();
            SetupMaterials();
            bevel = BevelBox(); SaveMesh(bevel, "BeveledStone");
            var manager = new GameObject("00_Sequence_202202842_황승경");
            seq = manager.AddComponent<DragonTreasureSequence>();
            bridge = manager.AddComponent<CourseVfxBridge>(); bridge.sequence = seq;
            seq.duration = 26;
            BuildLighting(); BuildDungeon(); BuildKnights(); BuildTorches(); BuildBarrier(); BuildDragon(); BuildTreasure(); BuildPlayer(); BuildCamera(); BuildUI();
            seq.swordPivots = swords.ToArray(); seq.swordTrails = trails.ToArray(); seq.eyeRenderers = eyes.ToArray();
            seq.swordArcRenderers = arcs.ToArray();
            // A preview of the alarm phase makes the saved scene immediately readable.
            seq.SampleAt(3.6f, true);
            bridge.SampleAt(3.6f, true);
            seq.sequenceTime = 0; seq.autoPlay = true;
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            EditorBuildSettings.RemoveConfigObject("com.unity.input.settings.actions");
            PlayerSettings.productName = "용의 보물 · 202202842 황승경";
            PlayerSettings.companyName = "202202842 황승경";
            PlayerSettings.defaultScreenWidth = 1600; PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.runInBackground = true;
            AssetDatabase.SaveAssets();
            if (SceneView.lastActiveSceneView != null)
            {
                SceneView.lastActiveSceneView.LookAt(new Vector3(0,2.6f,9), Quaternion.Euler(20,0,0), 15);
                SceneView.lastActiveSceneView.sceneLighting = true;
            }
            Debug.Log("[DragonTreasure] Scene built: " + ScenePath);
        }

        static Material Mat(string name, Color color, float metal=0, float smooth=.25f, Color? emission=null)
        {
            string path=Root+"/Materials/"+name+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(m==null){m=new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m,path);}
            m.SetColor("_BaseColor",color); m.SetFloat("_Metallic",metal);m.SetFloat("_Smoothness",smooth);
            if(emission.HasValue){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",emission.Value);}
            return m;
        }
        static Material CustomMat(string name,string shader,Color color)
        {
            var m=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Materials/"+name+".mat");
            if(m==null){var sh=Shader.Find(shader); if(sh==null) throw new Exception("Missing shader: "+shader);m=new Material(sh);AssetDatabase.CreateAsset(m,Root+"/Materials/"+name+".mat");}
            m.SetColor("_BaseColor",color);return m;
        }
        static void SetupMaterials()
        {
            stone=Mat("Stone_Basalt",new Color(.20f,.23f,.27f),.13f);
            stoneAlt=Mat("Stone_Moss",new Color(.27f,.29f,.28f),.1f);
            darkStone=Mat("Stone_Obsidian",new Color(.085f,.10f,.135f),.28f,.32f);
            iron=Mat("Knight_WeatheredIron",new Color(.28f,.32f,.36f),.72f,.33f);
            gold=Mat("Treasure_AntiqueGold",new Color(.83f,.47f,.09f),.8f,.55f);
            wood=Mat("Chest_Wood",new Color(.14f,.045f,.028f),.12f,.2f);
            dragon=Mat("Dragon_EmberScales",new Color(.23f,.075f,.055f),.46f,.28f);
            wing=Mat("Dragon_WingMembrane",new Color(.12f,.025f,.044f),.17f,.3f);
            ivory=Mat("Dragon_Horns",new Color(.48f,.39f,.24f),.4f,.3f);
            cloth=Mat("Ranger_Cloak",new Color(.035f,.13f,.16f),.08f,.3f);
            red=Mat("Alarm_Red",new Color(.7f,.01f,.008f),.2f,.4f,new Color(5,.015f,.005f));
            cyan=Mat("Water_Rune",new Color(.02f,.65f,.8f),.35f,.5f,new Color(.01f,2.2f,3));
            fire=CustomMat("Fire_EmissiveMask","DragonTreasure/SoftParticle",new Color(2.5f,1.7f,.7f,1));
            smoke=CustomMat("Smoke_Soft","DragonTreasure/SoftParticle",new Color(.08f,.07f,.065f,.2f));
            water=CustomMat("Water_Curtain_AdaptedW04","DragonTreasure/WaterCurtain",new Color(.025f,1.4f,1.9f,.7f));
            var sourceTrail=AssetDatabase.LoadAssetAtPath<Material>("Assets/Mid/CourseSource/W06_TraceAndMark/Mat_Trail.mat");
            trailMat=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Materials/W06_Trail_RedSword.mat");
            if(trailMat==null){trailMat=sourceTrail!=null?new Material(sourceTrail):new Material(red);AssetDatabase.CreateAsset(trailMat,Root+"/Materials/W06_Trail_RedSword.mat");}
            trailMat.SetColor("_BaseColor",new Color(2,.02f,.005f));trailMat.SetColor("_EmissionColor",new Color(3,.01f,0));
            trailMat.SetFloat("_Cull",0);
        }
        static Transform Group(string n,Transform p=null,Vector3? pos=null)
        {var t=new GameObject(n).transform;t.SetParent(p,false);if(pos.HasValue)t.localPosition=pos.Value;return t;}
        static GameObject Shape(string n,PrimitiveType type,Vector3 pos,Vector3 scale,Material mat,Transform p=null)
        {
            var go=GameObject.CreatePrimitive(type);go.name=n;go.transform.SetParent(p,false);go.transform.localPosition=pos;go.transform.localScale=scale;
            go.GetComponent<Renderer>().sharedMaterial=mat;var c=go.GetComponent<Collider>();if(c!=null)UnityEngine.Object.DestroyImmediate(c);return go;
        }
        static GameObject Box(string n,Vector3 pos,Vector3 scale,Material mat,Transform p=null)
        {
            var go=new GameObject(n,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(p,false);go.transform.localPosition=pos;go.transform.localScale=scale;
            go.GetComponent<MeshFilter>().sharedMesh=bevel;go.GetComponent<Renderer>().sharedMaterial=mat;return go;
        }
        static GameObject MeshObj(string n,Mesh mesh,Material mat,Transform p)
        {SaveMesh(mesh,n+"_"+(meshId++));var go=new GameObject(n,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(p,false);go.GetComponent<MeshFilter>().sharedMesh=mesh;go.GetComponent<Renderer>().sharedMaterial=mat;return go;}
        static void SaveMesh(Mesh m,string n)
        {string path=Root+"/Meshes/"+n+".asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(old!=null)AssetDatabase.DeleteAsset(path);AssetDatabase.CreateAsset(m,path);}
        static Light LightAt(string n,Vector3 pos,Color c,float intensity,float range,Transform p=null)
        {var t=Group(n,p,pos);var l=t.gameObject.AddComponent<Light>();l.type=LightType.Point;l.color=c;l.intensity=intensity;l.range=range;l.shadows=LightShadows.None;return l;}
        static void BuildLighting()
        {
            RenderSettings.skybox=null;RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.23f,.27f,.34f);RenderSettings.ambientIntensity=1;
            RenderSettings.fog=true;RenderSettings.fogColor=new Color(.013f,.019f,.035f);RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogDensity=.021f;
            var g=Group("01_Lighting_Atmosphere");
            var key=Group("Moonlight",g,new Vector3(0,8,10)).gameObject.AddComponent<Light>();key.type=LightType.Directional;key.color=new Color(.50f,.64f,.88f);key.intensity=.75f;key.transform.rotation=Quaternion.Euler(50,-32,0);key.shadows=LightShadows.Soft;
            LightAt("Entrance_SoftMoon",new Vector3(0,5,-1),new Color(.25f,.42f,.7f),4,14,g);
            LightAt("Water_Bounce",new Vector3(0,3,11),new Color(.025f,.65f,1),4.5f,10,g);
            LightAt("Dragon_Key",new Vector3(4,7,22),new Color(1,.44f,.16f),12,15,g);
            LightAt("Dragon_FaceFill",new Vector3(1,5,18),new Color(1,.65f,.32f),18,13,g);
            LightAt("Dragon_Rim",new Vector3(-4,5,28),new Color(.8f,.075f,.025f),14,14,g);
            LightAt("Treasure_Glow",new Vector3(0,2,26),new Color(1,.59f,.13f),5,12,g);
            var volume=g.gameObject.AddComponent<Volume>();volume.isGlobal=true;var profile=ScriptableObject.CreateInstance<VolumeProfile>();
            var bloom=profile.Add<Bloom>(true);bloom.intensity.Override(.6f);bloom.threshold.Override(1.1f);bloom.scatter.Override(.68f);
            var tone=profile.Add<Tonemapping>(true);tone.mode.Override(TonemappingMode.ACES);
            var vignette=profile.Add<Vignette>(true);vignette.intensity.Override(.22f);vignette.smoothness.Override(.65f);
            string path=Root+"/Materials/DragonTreasureVolume.asset";if(AssetDatabase.LoadAssetAtPath<VolumeProfile>(path)!=null)AssetDatabase.DeleteAsset(path);AssetDatabase.CreateAsset(profile,path);
            foreach(var component in profile.components)AssetDatabase.AddObjectToAsset(component,profile);volume.sharedProfile=profile;
        }
        static void BuildDungeon()
        {
            var env=Group("02_Dungeon_OneCorridor_OneTreasureRoom");
            var floors=Group("Floor_StoneTiles",env);
            for(int z=-3;z<14;z+=2) for(int x=-4;x<=4;x+=2) Box("Corridor_Tile",new Vector3(x,-.18f,z),new Vector3(1.96f,.32f,1.96f),rng.Next(3)==0?stoneAlt:stone,floors);
            for(int z=15;z<=31;z+=2) for(int x=-8;x<=8;x+=2) Box("Chamber_Tile",new Vector3(x,-.18f,z),new Vector3(1.96f,.32f,1.96f),rng.Next(4)==0?stoneAlt:stone,floors);
            var walls=Group("Walls_HandLaidBasalt",env);
            for(int side=-1;side<=1;side+=2)
            {
                for(int y=0;y<6;y++)for(int j=0;j<10;j++)Box("Corridor_Block",new Vector3(side*5.1f,y+.5f,-3+j*1.86f+(y%2)*.5f),new Vector3(.75f,.96f,1.82f),rng.Next(4)==0?stoneAlt:stone,walls);
                for(int y=0;y<8;y++)for(int j=0;j<10;j++)Box("Chamber_Block",new Vector3(side*9.1f,y+.5f,14+j*1.86f+(y%2)*.5f),new Vector3(.85f,.96f,1.82f),rng.Next(3)==0?stoneAlt:stone,walls);
            }
            for(int y=0;y<8;y++)for(int x=-8;x<=8;x+=2)Box("Rear_Block",new Vector3(x+(y%2)*.3f,y+.5f,32),new Vector3(1.95f,.96f,.8f),rng.Next(3)==0?stoneAlt:stone,walls);
            for(int side=-1;side<=1;side+=2)for(int y=0;y<7;y++)for(int i=0;i<3;i++)Box("Portal_Wall",new Vector3(side*(3.3f+i*1.1f),y+.5f,13.5f),new Vector3(1.05f,.96f,.9f),stone,walls);
            for(int y=5;y<7;y++)for(int x=-2;x<=2;x++)Box("Portal_Lintel_Masonry",new Vector3(x*1.08f,y+.5f,13.5f),new Vector3(1.05f,.96f,.9f),stone,walls);
            var arches=Group("Arches_RibbedVaults",env);
            foreach(float z in new[]{-2f,4f,10f}) Arch(arches,z,4.5f,3.8f,.42f);
            Arch(arches,13.1f,2.5f,3.6f,.55f);
            foreach(float z in new[]{18f,25f,31f})Arch(arches,z,8.2f,4.4f,.65f);
            // Bronze floor inlays establish the forward path.
            for(int i=0;i<8;i++)Box("Path_Inlay",new Vector3(0,.005f,-1+i*2),new Vector3(.1f,.025f,.45f),gold,env);
            for(int i=0;i<28;i++)
            {var o=Box("Fallen_Masonry",new Vector3((rng.NextDouble()>.5?1:-1)*(3.9f+(float)rng.NextDouble()*.4f),.13f,-2+(float)rng.NextDouble()*32),new Vector3(.24f+(float)rng.NextDouble()*.4f,.23f,.35f),darkStone,env);o.transform.localRotation=Quaternion.Euler(0,rng.Next(180),rng.Next(-8,9));}
            var dust=Particles("Dust_Motes",new Vector3(0,3,12),env,cyan,11,8,.025f,.03f,new Color(.18f,.35f,.4f,.25f));
            var shape=dust.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(9,5,26);var main=dust.main;main.playOnAwake=true;main.loop=true;
            var detector=Group("Entrance_AlarmTrigger_Once",env,new Vector3(0,1.5f,0));var col=detector.gameObject.AddComponent<BoxCollider>();col.isTrigger=true;col.size=new Vector3(8,3,1);
            var roomTrigger=Group("TreasureRoom_EntryTrigger",env,new Vector3(0,2,15));var c=roomTrigger.gameObject.AddComponent<BoxCollider>();c.isTrigger=true;c.size=new Vector3(8,4,1);
        }
        static void Arch(Transform p,float z,float radius,float spring,float depth)
        {
            for(int s=-1;s<=1;s+=2)
            {Box("Column_Base",new Vector3(s*radius,.2f,z),new Vector3(.95f,.4f,depth+ .55f),darkStone,p);Box("Column_Shaft",new Vector3(s*radius,spring*.5f,z),new Vector3(.6f,spring,depth),stoneAlt,p);Box("Column_Capital",new Vector3(s*radius,spring,z),new Vector3(.95f,.35f,depth+.3f),darkStone,p);}
            for(int i=0;i<13;i++)
            {float a=(i+.5f)/13*Mathf.PI;var block=Box("Arch_Voussoir",new Vector3(Mathf.Cos(a)*radius,spring+Mathf.Sin(a)*radius*.52f,z),new Vector3(radius*.25f,.55f,depth),i==6?gold:stoneAlt,p);block.transform.localRotation=Quaternion.Euler(0,0,(a*Mathf.Rad2Deg)-90);}
        }
        static void BuildKnights()
        {
            var g=Group("03_Sentinels_W06_RedSwordTrails");
            for(int s=-1;s<=1;s+=2)
            {
                var k=Group(s<0?"Knight_Left":"Knight_Right",g,new Vector3(s*3.35f,0,2));
                Box("Pedestal",new Vector3(0,.3f,0),new Vector3(1.7f,.6f,1.7f),darkStone,k);
                for(int foot=-1;foot<=1;foot+=2){Box("Greave",new Vector3(foot*.3f,1.13f,0),new Vector3(.43f,1.1f,.52f),iron,k);Box("Boot",new Vector3(foot*.3f,.7f,-.16f),new Vector3(.52f,.35f,.85f),darkStone,k);}
                Shape("Cuirass",PrimitiveType.Sphere,new Vector3(0,2.05f,0),new Vector3(1.25f,1.65f,.8f),iron,k);
                Box("Gorget",new Vector3(0,2.7f,0),new Vector3(.75f,.18f,.6f),gold,k);
                Box("Helmet",new Vector3(0,3.03f,0),new Vector3(.71f,.72f,.66f),iron,k);
                Box("Visor_Shadow",new Vector3(0,3.07f,-.345f),new Vector3(.56f,.10f,.04f),darkStone,k);
                for(int eye=-1;eye<=1;eye+=2){var e=Box("Alarm_Eye",new Vector3(eye*.18f,3.07f,-.37f),new Vector3(.13f,.045f,.025f),red,k);eyes.Add(e.GetComponent<Renderer>());}
                Box("Helmet_Crest",new Vector3(0,3.46f,0),new Vector3(.12f,.25f,.6f),gold,k);
                for(int arm=-1;arm<=1;arm+=2){Shape("Pauldron",PrimitiveType.Sphere,new Vector3(arm*.7f,2.5f,0),new Vector3(.63f,.57f,.65f),iron,k);Box("Arm",new Vector3(arm*.68f,2.0f,-.2f),new Vector3(.3f,.9f,.37f),iron,k);}
                var sword=Group("Sword_RaisePivot",k,new Vector3(0,1.8f,-.65f));swords.Add(sword);
                Box("Sword_Hilt",new Vector3(0,.13f,0),new Vector3(.16f,.6f,.16f),wood,sword);
                Box("Sword_Guard",new Vector3(0,.45f,0),new Vector3(.72f,.12f,.18f),gold,sword);
                Box("Sword_Blade",new Vector3(0,1.5f,0),new Vector3(.26f,2,.075f),iron,sword);
                var tip=Group("W06_TrailRenderer_RedCurved",sword,new Vector3(0,2.5f,0));var trail=tip.gameObject.AddComponent<TrailRenderer>();trail.sharedMaterial=trailMat;trail.time=.22f;trail.startWidth=.24f;trail.endWidth=0;trail.minVertexDistance=.015f;trail.emitting=false;trail.colorGradient=Gradient(new Color(4,.02f,.005f,1),new Color(.7f,0,0,0));trails.Add(trail);
                var arc=Group("W06_CurvedRibbon_PreviewSupport",g).gameObject.AddComponent<LineRenderer>();arc.sharedMaterial=trailMat;arc.useWorldSpace=true;arc.startWidth=.01f;arc.endWidth=.20f;arc.numCapVertices=3;arc.colorGradient=Gradient(new Color(.4f,0,0,0),new Color(4,.015f,0,1));arc.enabled=false;arcs.Add(arc);
            }
            var rune=Group("Alarm_EntranceRune",g,new Vector3(-4.7f,2.5f,.0f));rune.localRotation=Quaternion.Euler(0,90,0);
            for(int j=0;j<3;j++)Ring("Alarm_Ring",rune,Vector3.zero,.34f+j*.18f,.025f,red);
            seq.runeRenderer=Shape("Rune_Core",PrimitiveType.Sphere,Vector3.zero,new Vector3(.26f,.26f,.06f),red,rune).GetComponent<Renderer>();
            seq.alarmLight=LightAt("Alarm_RedFlash",new Vector3(-3.9f,2.5f,0),Color.red,0,9,g);
        }
        static void BuildTorches()
        {
            var g=Group("04_Torches_FourQuarterSecondCues");var flames=new List<ParticleSystem>();var smokes=new List<ParticleSystem>();var lights=new List<Light>();var courseFlames=new List<VisualEffect>();
            for(int i=0;i<4;i++)
            {
                int side=i%2==0?-1:1;float z=3.8f+i*2.15f;var t=Group("Torch_0"+(i+1)+"_Delay_"+(i*.25f).ToString("0.00"),g,new Vector3(side*4.65f,2.8f,z));
                Box("Sconce_Backplate",Vector3.zero,new Vector3(.12f,.85f,.55f),iron,t);var handle=Box("Torch_Handle",new Vector3(-side*.32f,-.1f,0),new Vector3(.16f,.9f,.16f),wood,t);handle.transform.localRotation=Quaternion.Euler(0,0,side*15);
                Shape("Brazier",PrimitiveType.Cylinder,new Vector3(-side*.4f,.25f,0),new Vector3(.36f,.16f,.36f),gold,t);
                var f=Particles("Flame_W05_Adaptation",new Vector3(-side*.4f,.45f,0),t,fire,38,.65f,.0f,.34f,new Color(1,.65f,.18f,.65f));var shape=f.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.angle=10;shape.radius=.12f;f.transform.localRotation=Quaternion.Euler(-90,0,0);var main=f.main;main.startSpeed=new ParticleSystem.MinMaxCurve(.6f,1.5f);flames.Add(f);
                var sm=Particles("Smoke",new Vector3(-side*.4f,.65f,0),t,smoke,7,2,.6f,.6f,new Color(.25f,.22f,.2f,.12f));sm.transform.localRotation=Quaternion.Euler(-90,0,0);smokes.Add(sm);
                lights.Add(LightAt("Warm_Flicker",new Vector3(-side*.6f,.65f,0),new Color(1,.43f,.12f),6,7.5f,t));
                var vf=CourseEffect("VFX_HitMetal_Flame",t,new Vector3(-side*.4f,.43f,0),Vector3.one);if(vf!=null)courseFlames.Add(vf);
            }
            seq.torchFlames=flames.ToArray();seq.torchSmoke=smokes.ToArray();seq.torchLights=lights.ToArray();
            bridge.torchFlames=courseFlames.ToArray();
        }
        static void BuildBarrier()
        {
            var g=Group("05_WaterBarrier_W04_ThreeArrowHits",null,new Vector3(0,0,13));
            var wall=Shape("WaterCurtain_Hero_ImpactDissolve",PrimitiveType.Quad,new Vector3(0,2.4f,-.02f),new Vector3(4.35f,4.8f,1),water,g);
            seq.waterBarrier=wall;seq.waterRenderer=wall.GetComponent<Renderer>();var col=wall.AddComponent<BoxCollider>();col.size=new Vector3(1,1,.08f);seq.waterCollider=col;
            var sourceWater=AssetDatabase.LoadAssetAtPath<Material>("Assets/Mid/CourseSource/W04_IntroductionToShader/Mat_SG_Water.mat");
            if(sourceWater!=null){var wm=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Materials/W04_Water_VerticalFlow.mat");if(wm==null){wm=new Material(sourceWater);AssetDatabase.CreateAsset(wm,Root+"/Materials/W04_Water_VerticalFlow.mat");}wm.SetFloat("_Water_Alpha",.18f);var flow=Shape("W04_OriginalScrollingWater_BackLayer",PrimitiveType.Quad,new Vector3(0,0,.015f),Vector3.one,wm,wall.transform);bridge.courseWater=flow.GetComponent<Renderer>();}
            for(int s=-1;s<=1;s+=2){Box("Water_Channel",new Vector3(s*2.2f,2.4f,0),new Vector3(.06f,4.8f,.09f),cyan,g);}
            Box("Water_Lintel",new Vector3(0,4.8f,0),new Vector3(4.5f,.055f,.1f),cyan,g);
            var ripple=new List<Transform>();for(int i=0;i<3;i++){var ring=Ring("Impact_Ripple_"+(i+1),g,new Vector3(0,2,-.11f),1,.018f,cyan);ring.gameObject.SetActive(false);ripple.Add(ring);}seq.rippleRings=ripple.ToArray();
            var ps=Particles("Water_Shatter_Spray",new Vector3(0,2.7f,-.1f),g,fire,180,.9f,4,.10f,new Color(.01f,.8f,1,.75f));var sh=ps.shape;sh.shapeType=ParticleSystemShapeType.Box;sh.scale=new Vector3(4.2f,5.2f,.1f);var main=ps.main;main.gravityModifier=1.25f;seq.waterSpray=ps;
            seq.arrowImpact=Particles("Arrow_Impact_Splash",new Vector3(0,2,-.25f),g,fire,70,.4f,3,.10f,new Color(.02f,.7f,1,1));
            seq.arrows=new Transform[3];for(int i=0;i<3;i++){var a=Group("Arrow_0"+(i+1),null,new Vector3(0,2,7));Box("Shaft",Vector3.zero,new Vector3(.045f,.045f,.85f),wood,a);Shape("Arrowhead",PrimitiveType.Sphere,new Vector3(0,0,.49f),new Vector3(.14f,.06f,.23f),iron,a);Box("Fletching",new Vector3(0,0,-.34f),new Vector3(.18f,.025f,.2f),ivory,a);seq.arrows[i]=a;a.gameObject.SetActive(false);}
        }
        static void BuildDragon()
        {
            var g=Group("06_Dragon_OriginalEditableMesh");
            Shape("Dragon_Torso",PrimitiveType.Sphere,new Vector3(0,2.3f,26.5f),new Vector3(5.4f,4.2f,5.7f),dragon,g);
            Shape("Dragon_Belly",PrimitiveType.Sphere,new Vector3(0,1.8f,24.5f),new Vector3(3.4f,2.8f,2.2f),ivory,g);
            Tube("Dragon_Neck",new[]{new Vector3(0,2.6f,25),new Vector3(0,3.3f,23.6f),new Vector3(0,4.1f,22.7f)},new[]{1.25f,1.02f,.85f},dragon,g,12);
            var head=Group("Dragon_Head_AwakePivot",g,new Vector3(0,4.05f,22.25f));seq.dragonHead=head;
            Shape("Cranium",PrimitiveType.Sphere,new Vector3(0,.05f,0),new Vector3(2.35f,1.45f,2.1f),dragon,head);
            Box("Snout_Upper",new Vector3(0,-.2f,-1.05f),new Vector3(1.8f,.52f,1.45f),dragon,head);
            var jaw=Group("Dragon_Jaw_BreathPivot",head,new Vector3(0,-.55f,-.25f));seq.dragonJaw=jaw;Box("Lower_Jaw",new Vector3(0,0,-.7f),new Vector3(1.62f,.30f,1.65f),dragon,jaw);
            for(int s=-1;s<=1;s+=2)
            {
                Shape("Brow",PrimitiveType.Sphere,new Vector3(s*.8f,.24f,-.72f),new Vector3(.77f,.35f,.68f),darkStone,head);
                Shape("Dragon_Eye",PrimitiveType.Sphere,new Vector3(s*.94f,.1f,-.93f),new Vector3(.21f,.15f,.21f),red,head);
                Tube("Crown_Horn",new[]{new Vector3(s*.78f,.5f,.05f),new Vector3(s*1.2f,1.2f,.55f),new Vector3(s*1.28f,1.85f,1.05f)},new[]{.25f,.17f,.015f},ivory,head,8);
                for(int i=0;i<5;i++)Tube("Fang",new[]{new Vector3(s*.68f,-.40f,-.45f-i*.25f),new Vector3(s*.65f,-.75f,-.45f-i*.25f)},new[]{.09f,.005f},ivory,head,6);
                Shape("ForeLeg",PrimitiveType.Sphere,new Vector3(s*2.0f,.95f,24.1f),new Vector3(1.3f,2,1.5f),dragon,g);
                Box("ForePaw",new Vector3(s*2.1f,.35f,23.5f),new Vector3(1.35f,.65f,1.6f),dragon,g);
                for(int claw=0;claw<3;claw++)Tube("Claw",new[]{new Vector3(s*2.1f+(claw-1)*.32f,.33f,22.85f),new Vector3(s*2.1f+(claw-1)*.32f,.17f,22.25f)},new[]{.12f,.006f},ivory,g,6);
                // The membrane is a double sided angular fan between articulated wing bones.
                Vector3 root=new Vector3(s*1.45f,3,26.4f), elbow=new Vector3(s*3.8f,6.8f,27), tip=new Vector3(s*7.25f,7.5f,28.7f);
                var verts=new[]{root,elbow,tip,new Vector3(s*6.8f,3.3f,29),new Vector3(s*4.6f,3.8f,29.6f),new Vector3(s*2.7f,2.9f,29.5f)};
                var m=new Mesh();m.vertices=verts;m.triangles=new[]{0,1,2,0,2,3,0,3,4,0,4,5,2,1,0,3,2,0,4,3,0,5,4,0};m.RecalculateNormals();MeshObj("Wing_Membrane",m,wing,g);
                Tube("Wing_LeadingBone",new[]{root,elbow,tip},new[]{.22f,.16f,.035f},dragon,g,8);
                foreach(int i in new[]{3,4,5})Tube("Wing_Finger",new[]{elbow,verts[i]},new[]{.10f,.025f},ivory,g,6);
            }
            var tailPts=new List<Vector3>();var radii=new List<float>();for(int i=0;i<15;i++){float t=i/14f;tailPts.Add(new Vector3(Mathf.Sin(t*3.6f)*4.8f,1.8f-t*1.5f,27.5f+t*3.1f));radii.Add(Mathf.Lerp(.85f,.02f,t));}Tube("Curled_Tail",tailPts.ToArray(),radii.ToArray(),dragon,g,10);
            for(int i=0;i<8;i++)Tube("Spine",new[]{new Vector3(0,4.25f-i*.1f,24+i*.6f),new Vector3(0,5-i*.12f,24.25f+i*.6f)},new[]{.22f,.01f},ivory,g,6);
            var mouth=Group("Mouth_ForwardMinusZ",head,new Vector3(0,-.5f,-1.7f));mouth.rotation=Quaternion.LookRotation(new Vector3(0,-.22f,-1));seq.mouth=mouth;
            seq.breathFire=Particles("Breath_W05_Flame_Directional",Vector3.zero,mouth,fire,230,.72f,12,.58f,new Color(1,.54f,.095f,.8f));var shape=seq.breathFire.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.angle=13;shape.radius=.22f;
            var r=seq.breathFire.GetComponent<ParticleSystemRenderer>();r.renderMode=ParticleSystemRenderMode.Stretch;r.lengthScale=1.5f;r.velocityScale=.07f;
            seq.breathSmoke=Particles("Breath_W05_Smoke",Vector3.zero,mouth,smoke,40,2.0f,4,1.1f,new Color(.24f,.15f,.11f,.2f));
            seq.chargeParticles=Particles("Mouth_Charge_0_8s",Vector3.zero,mouth,fire,65,.38f,.5f,.23f,new Color(1,.5f,.04f,.7f));var cs=seq.chargeParticles.shape;cs.shapeType=ParticleSystemShapeType.Sphere;cs.radius=.5f;
            seq.mouthLight=LightAt("Breath_Light",Vector3.zero,new Color(1,.34f,.045f),0,14,mouth);
            bridge.breathFlame=CourseEffect("VFX_HitMetal_Flame",mouth,Vector3.zero,new Vector3(3,5,3));if(bridge.breathFlame!=null)bridge.breathFlame.transform.localRotation=Quaternion.Euler(90,0,0);
            bridge.breathSmoke=CourseEffect("VFX_HitMetal_Smoke",mouth,Vector3.zero,new Vector3(2.6f,3.5f,2.6f));if(bridge.breathSmoke!=null)bridge.breathSmoke.transform.localRotation=Quaternion.Euler(90,0,0);
            seq.embers=Particles("Aftermath_Embers",new Vector3(0,.4f,18),g,fire,25,2.5f,1,.065f,new Color(1,.22f,.02f,.7f));seq.embers.transform.rotation=Quaternion.Euler(-90,0,0);
        }
        static void BuildTreasure()
        {
            var g=Group("07_Treasure_Unreachable");
            for(int i=0;i<110;i++)
            {float a=(float)rng.NextDouble()*Mathf.PI*2,r=Mathf.Sqrt((float)rng.NextDouble())*3.3f;float x=Mathf.Cos(a)*r,z=26+Mathf.Sin(a)*r;float h=Mathf.Max(0,1-r/3.5f)*.85f;var c=Shape("Gold_Coin",PrimitiveType.Cylinder,new Vector3(x,.06f+h,z),new Vector3(.35f,.06f,.35f),gold,g);c.transform.localRotation=Quaternion.Euler(rng.Next(-15,16),rng.Next(180),rng.Next(-15,16));}
            var chest=Group("Treasure_Chest",g,new Vector3(-3.4f,.4f,25));Box("Oak_Chest",new Vector3(0,.55f,0),new Vector3(1.7f,.95f,1),wood,chest);var lid=Box("Chest_Lid",new Vector3(0,1.07f,.08f),new Vector3(1.8f,.23f,1.1f),wood,chest);lid.transform.localRotation=Quaternion.Euler(-18,0,0);
            foreach(float x in new[]{-.65f,.65f})Box("Gold_Band",new Vector3(x,.6f,-.52f),new Vector3(.13f,1,.07f),gold,chest);Box("Lock",new Vector3(0,.75f,-.56f),new Vector3(.3f,.36f,.1f),gold,chest);
        }
        static void BuildPlayer()
        {
            var p=Group("08_Ranger_Player",null,new Vector3(0,0,-3));seq.player=p;var body=Group("Body_CollapsePivot",p);seq.playerBody=body;
            Box("Left_Boot",new Vector3(-.2f,.15f,0),new Vector3(.3f,.3f,.47f),wood,body);Box("Right_Boot",new Vector3(.2f,.15f,0),new Vector3(.3f,.3f,.47f),wood,body);
            Shape("Leg_L",PrimitiveType.Capsule,new Vector3(-.19f,.6f,0),new Vector3(.27f,.55f,.27f),darkStone,body);Shape("Leg_R",PrimitiveType.Capsule,new Vector3(.19f,.6f,0),new Vector3(.27f,.55f,.27f),darkStone,body);
            Shape("Leather_Torso",PrimitiveType.Sphere,new Vector3(0,1.22f,0),new Vector3(.85f,1.05f,.55f),cloth,body);
            Shape("Hood",PrimitiveType.Sphere,new Vector3(0,1.9f,0),new Vector3(.65f,.65f,.61f),cloth,body);Box("Face",new Vector3(0,1.85f,.25f),new Vector3(.38f,.37f,.1f),ivory,body);
            var cape=Box("Cloak",new Vector3(0,1.03f,-.3f),new Vector3(.76f,1.25f,.09f),cloth,body);cape.transform.localRotation=Quaternion.Euler(-8,0,0);
            Shape("Arm_Left",PrimitiveType.Capsule,new Vector3(-.48f,1.25f,.12f),new Vector3(.22f,.48f,.22f),cloth,body);Shape("Arm_Right",PrimitiveType.Capsule,new Vector3(.48f,1.25f,.12f),new Vector3(.22f,.48f,.22f),cloth,body);
            var bow=Group("Bow",body,new Vector3(.58f,1.35f,.4f));var points=new List<Vector3>();var rad=new List<float>();for(int i=0;i<9;i++){float a=-Mathf.PI*.5f+i/8f*Mathf.PI;points.Add(new Vector3(Mathf.Cos(a)*.3f,Mathf.Sin(a)*.64f,0));rad.Add(.035f);}Tube("Curved_WoodBow",points.ToArray(),rad.ToArray(),wood,bow,6);Tube("Bowstring",new[]{points[0],points[8]},new[]{.008f,.008f},ivory,bow,4);
            seq.playerHitLight=LightAt("Player_ImpactFlash",new Vector3(0,1.3f,0),new Color(1,.2f,.02f),0,6,p);
        }
        static void BuildCamera()
        {
            var c=Group("09_CinematicCamera").gameObject.AddComponent<Camera>();c.tag="MainCamera";c.nearClipPlane=.15f;c.farClipPlane=90;c.fieldOfView=55;c.clearFlags=CameraClearFlags.SolidColor;c.backgroundColor=new Color(.008f,.012f,.022f);c.allowHDR=true;
            var data=c.gameObject.AddComponent<UniversalAdditionalCameraData>();data.renderPostProcessing=true;data.antialiasing=AntialiasingMode.SubpixelMorphologicalAntiAliasing;c.gameObject.AddComponent<AudioListener>();seq.sceneCamera=c;
            c.transform.position=new Vector3(1.8f,3,-6);c.transform.LookAt(new Vector3(0,2,7));
        }
        static VisualEffect CourseEffect(string name,Transform parent,Vector3 pos,Vector3 scale)
        {var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Mid/CourseSource/W05_HitEffect/"+name+".prefab");if(prefab==null)return null;var go=(GameObject)PrefabUtility.InstantiatePrefab(prefab);go.name=name+"_Adapted";go.transform.SetParent(parent,false);go.transform.localPosition=pos;go.transform.localRotation=Quaternion.identity;go.transform.localScale=scale;return go.GetComponentInChildren<VisualEffect>();}
        static void BuildUI()
        {
            var canvas=new GameObject("10_CinematicCaptions",typeof(Canvas),typeof(UnityEngine.UI.CanvasScaler));var c=canvas.GetComponent<Canvas>();c.renderMode=RenderMode.ScreenSpaceOverlay;
            var scaler=canvas.GetComponent<UnityEngine.UI.CanvasScaler>();scaler.uiScaleMode=UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;
            var font=MakeFont();
            var top=Panel("Letterbox_Top",canvas.transform,new Vector2(0,1),new Vector2(1,1),new Vector2(0,1),new Vector2(0,100),Color.black);top.anchoredPosition=Vector2.zero;
            var bottom=Panel("Letterbox_Bottom",canvas.transform,Vector2.zero,new Vector2(1,0),Vector2.zero,new Vector2(0,125),Color.black);
            seq.titleText=Text("Title",canvas.transform,font,"용의 보물",new Vector2(55,-34),new Vector2(750,55),34,new Color(.86f,.72f,.46f),TextAlignmentOptions.Left,true);
            Text("Author",canvas.transform,font,"202202842  황승경",new Vector2(-55,-36),new Vector2(600,50),22,new Color(.55f,.58f,.63f),TextAlignmentOptions.Right,true,true);
            seq.statusText=Text("StageCaption",canvas.transform,font,"어둠 속, 보물을 향하여",new Vector2(55,46),new Vector2(1400,65),29,new Color(.8f,.83f,.86f),TextAlignmentOptions.Left,false);
            Text("Controls",canvas.transform,font,"SPACE 일시정지     R 다시보기     1 경보 / 2 수막 / 3 화염",new Vector2(-55,14),new Vector2(1000,38),18,new Color(.43f,.47f,.51f),TextAlignmentOptions.Right,false,true);
            var fade=Panel("FadeToBlack",canvas.transform,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero,new Color(0,0,0,0));seq.fadeImage=fade.GetComponent<UnityEngine.UI.Image>();
            seq.endText=Text("Ending",canvas.transform,font,"보물 탈취 실패",Vector2.zero,new Vector2(1500,240),66,new Color(.86f,.72f,.46f,1),TextAlignmentOptions.Center,false);seq.endText.rectTransform.anchorMin=seq.endText.rectTransform.anchorMax=new Vector2(.5f,.5f);seq.endText.rectTransform.pivot=new Vector2(.5f,.5f);
        }
        static TMP_FontAsset MakeFont()
        {
            string path=Root+"/Materials/Korean_CaptionFont.asset";var existing=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);if(existing!=null)return existing;
            var f=TMP_FontAsset.CreateFontAsset("C:/Windows/Fonts/malgun.ttf",0,64,7,GlyphRenderMode.SDFAA,2048,2048);
            f.atlasPopulationMode=AtlasPopulationMode.DynamicOS;
            string chars="용의 보물202202842 황승경어둠속향하여침입감지붉은경보기사상검잔광횃불순차점화수막첫번째두세명중작은파문큰출렁임붕괴통과각성예열분사쓰러짐실패다시보기일시정지화염입구공격종료· /:0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz";
            chars+=File.ReadAllText(Root+"/Scripts/DragonTreasureSequence.cs");chars=new string(chars.Where(ch=>ch>=' ' && (ch<='~'||ch>='가'&&ch<='힣'||ch=='·')).Distinct().ToArray());
            f.TryAddCharacters(chars,out string missing);f.atlasPopulationMode=AtlasPopulationMode.Static;f.name="Korean_CaptionFont";AssetDatabase.CreateAsset(f,path);AssetDatabase.AddObjectToAsset(f.material,f);foreach(var tex in f.atlasTextures)AssetDatabase.AddObjectToAsset(tex,f);if(!string.IsNullOrEmpty(missing))Debug.LogWarning("Font missing: "+missing);return f;
        }
        static RectTransform Panel(string n,Transform p,Vector2 amin,Vector2 amax,Vector2 pivot,Vector2 size,Color color)
        {var go=new GameObject(n,typeof(RectTransform),typeof(UnityEngine.UI.Image));var rt=go.GetComponent<RectTransform>();rt.SetParent(p,false);rt.anchorMin=amin;rt.anchorMax=amax;rt.pivot=pivot;rt.sizeDelta=size;go.GetComponent<UnityEngine.UI.Image>().color=color;go.GetComponent<UnityEngine.UI.Image>().raycastTarget=false;return rt;}
        static TextMeshProUGUI Text(string n,Transform p,TMP_FontAsset font,string value,Vector2 pos,Vector2 size,float fs,Color color,TextAlignmentOptions align,bool top,bool right=false)
        {var go=new GameObject(n,typeof(RectTransform),typeof(TextMeshProUGUI));var rt=go.GetComponent<RectTransform>();rt.SetParent(p,false);rt.anchorMin=rt.anchorMax=new Vector2(right?1:0,top?1:0);rt.pivot=new Vector2(right?1:0,top?1:0);rt.anchoredPosition=pos;rt.sizeDelta=size;var text=go.GetComponent<TextMeshProUGUI>();text.font=font;text.text=value;text.fontSize=fs;text.color=color;text.alignment=align;text.raycastTarget=false;return text;}
        static Gradient Gradient(Color a,Color b)
        {var g=new Gradient();g.SetKeys(new[]{new GradientColorKey(a,0),new GradientColorKey(b,1)},new[]{new GradientAlphaKey(a.a,0),new GradientAlphaKey(a.a,.15f),new GradientAlphaKey(b.a,1)});return g;}
        static ParticleSystem Particles(string n,Vector3 pos,Transform p,Material mat,float rate,float life,float speed,float size,Color color)
        {
            var go=Group(n,p,pos);var ps=go.gameObject.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);var main=ps.main;main.playOnAwake=false;main.loop=true;main.duration=5;main.startLifetime=new ParticleSystem.MinMaxCurve(life*.65f,life);main.startSpeed=speed;main.startSize=new ParticleSystem.MinMaxCurve(size*.6f,size);main.startColor=color;main.simulationSpace=ParticleSystemSimulationSpace.World;main.maxParticles=1500;ps.useAutoRandomSeed=false;ps.randomSeed=(uint)rng.Next(1,100000);
            var em=ps.emission;em.rateOverTime=rate;var sh=ps.shape;sh.shapeType=ParticleSystemShapeType.Cone;sh.radius=.12f;sh.angle=20;
            var col=ps.colorOverLifetime;col.enabled=true;col.color=Gradient(Color.white,new Color(.8f,.12f,.02f,0));
            var sizes=ps.sizeOverLifetime;sizes.enabled=true;sizes.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.EaseInOut(0,.2f,1,1));
            var r=go.GetComponent<ParticleSystemRenderer>();r.sharedMaterial=mat;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;return ps;
        }
        static Transform Ring(string n,Transform p,Vector3 pos,float radius,float thickness,Material mat)
        {
            var g=Group(n,p,pos);var pts=new Vector3[65];for(int i=0;i<65;i++){float a=i/64f*Mathf.PI*2;pts[i]=new Vector3(Mathf.Cos(a)*radius,Mathf.Sin(a)*radius,0);}var rs=Enumerable.Repeat(thickness,pts.Length).ToArray();Tube(n+"_Mesh",pts,rs,mat,g,5);return g;
        }
        static void Tube(string n,Vector3[] points,float[] radii,Material mat,Transform p,int sides)
        {
            var verts=new List<Vector3>();var tris=new List<int>();
            for(int i=0;i<points.Length;i++)
            {var tangent=(points[Math.Min(i+1,points.Length-1)]-points[Math.Max(i-1,0)]).normalized;var side=Vector3.Cross(tangent,Mathf.Abs(tangent.y)>.95f?Vector3.right:Vector3.up).normalized;var up=Vector3.Cross(side,tangent).normalized;
                for(int j=0;j<sides;j++){float a=j/(float)sides*Mathf.PI*2;verts.Add(points[i]+(side*Mathf.Cos(a)+up*Mathf.Sin(a))*radii[i]);}
                if(i>0)for(int j=0;j<sides;j++){int a=(i-1)*sides+j,b=(i-1)*sides+(j+1)%sides,c=i*sides+j,d=i*sides+(j+1)%sides;tris.AddRange(new[]{a,c,b,b,c,d});}
            }
            var m=new Mesh();m.SetVertices(verts);m.SetTriangles(tris,0);m.RecalculateNormals();m.RecalculateBounds();MeshObj(n,m,mat,p);
        }
        static Mesh BevelBox()
        {
            var v=new List<Vector3>();var tr=new List<int>();float h=.5f,k=.445f;
            Action<Vector3[]> face=points=>{int start=v.Count;v.AddRange(points);for(int j=1;j<points.Length-1;j++)tr.AddRange(new[]{start,start+j,start+j+1});};
            // Inset square faces.
            for(int axis=0;axis<3;axis++)for(int sign=-1;sign<=1;sign+=2)
            {Vector3 normal=axis==0?Vector3.right:axis==1?Vector3.up:Vector3.forward;normal*=sign;Vector3 a=axis==0?Vector3.up:Vector3.right;Vector3 b=Vector3.Cross(normal,a);face(new[]{normal*h-a*k-b*k,normal*h+a*k-b*k,normal*h+a*k+b*k,normal*h-a*k+b*k});}
            for(int ax=0;ax<3;ax++)for(int s1=-1;s1<=1;s1+=2)for(int s2=-1;s2<=1;s2+=2)
            {int b=(ax+1)%3,c=(ax+2)%3;Vector3[] q=new Vector3[4];for(int i=0;i<4;i++){var x=Vector3.zero;x[ax]=(i<2?-k:k);x[b]=s1*(i%2==0?h:k);x[c]=s2*(i%2==0?k:h);q[i]=x;}var points=new[]{q[0],q[1],q[3],q[2]};if(Vector3.Dot(Vector3.Cross(points[1]-points[0],points[2]-points[0]),(points[0]+points[1]+points[2])/3)<0)Array.Reverse(points);face(points);}
            for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2)for(int z=-1;z<=1;z+=2){var q=new[]{new Vector3(x*h,y*k,z*k),new Vector3(x*k,y*h,z*k),new Vector3(x*k,y*k,z*h)};if(Vector3.Dot(Vector3.Cross(q[1]-q[0],q[2]-q[0]),q[0])<0)Array.Reverse(q);face(q);}
            var m=new Mesh();m.name="Beveled_UnitStone";m.SetVertices(v);m.SetTriangles(tr,0);m.RecalculateNormals();m.RecalculateBounds();return m;
        }
        public static string Capture(float t,string file,int width=1600,int height=900)
        {
            var s=UnityEngine.Object.FindFirstObjectByType<DragonTreasureSequence>();
            s.SampleAt(t,true);var b=s.GetComponent<CourseVfxBridge>();if(b!=null)b.SampleAt(t,true);
            var pose=s.GetComponent<SentinelArmPose>();if(pose)pose.Sample();
            var waterEffects=s.GetComponent<WaterOrbMembraneEffects>();if(waterEffects)waterEffects.SampleAt(t,true);
            var cam=s.sceneCamera;var canvas=UnityEngine.Object.FindFirstObjectByType<Canvas>();
            var oldMode=canvas.renderMode;canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=cam;canvas.planeDistance=.4f;Canvas.ForceUpdateCanvases();
            var rt=new RenderTexture(width,height,24,RenderTextureFormat.ARGB32);rt.Create();var previous=RenderTexture.active;cam.targetTexture=rt;cam.Render();cam.Render();RenderTexture.active=rt;
            var tex=new Texture2D(width,height,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,width,height),0,0);tex.Apply();
            string output=Path.GetFullPath(file);Directory.CreateDirectory(Path.GetDirectoryName(output));File.WriteAllBytes(output,tex.EncodeToPNG());
            cam.targetTexture=null;RenderTexture.active=previous;canvas.renderMode=oldMode;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(tex);return output;
        }
        public static string RenderPreviewBatch(int start,int count)
        {
            for(int i=start;i<Mathf.Min(624,start+count);i++)Capture(i/24f,"Preview/Frames/frame_"+i.ToString("D4")+".png",1280,720);
            return "Rendered frames "+start+" to "+Mathf.Min(623,start+count-1);
        }
    }
}
