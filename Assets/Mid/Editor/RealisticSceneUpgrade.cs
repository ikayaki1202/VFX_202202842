using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.VFX;
using TMPro;

namespace DragonTreasure
{
    public static class RealisticSceneUpgrade
    {
        const string Root="Assets/Mid";
        const string Models=Root+"/RealisticModels";
        const string Pistol="Assets/90_ThirdParty_ReadOnly/Pistol 92";
        static DragonTreasureSequence s;
        static Transform stage;
        static Material steel,amber,red,cyan,dark;
        [Serializable] class Manifest { public Entry[] materials; }
        [Serializable] class Entry { public string exported_material_name; public float[] base_color;public float metallic=1,roughness=1;public bool double_sided;public Tex textures; }
        [Serializable] class Tex { public string base_color,normal,unity_metallic_smoothness; }

        [MenuItem("용의 보물/산업시설 연출과 상세 모델 적용")]
        public static string Build()
        {
            s=UnityEngine.Object.FindFirstObjectByType<DragonTreasureSequence>();stage=s.stageRoot;
            if(!stage)throw new Exception("Migrate to the original practice map first.");
            s.SampleAt(0,true);s.RestoreAuthoredRestPose();
            steel=Mat("Steel_Gunmetal",new Color(.19f,.23f,.27f),.8f,.48f);
            dark=Mat("Rubber_Dark",new Color(.018f,.025f,.03f),.08f,.36f);
            amber=Mat("Worklamp_Warm",new Color(.5f,.25f,.06f),.45f,.4f,new Color(4,2,.6f));
            red=Mat("Beacon_Red",new Color(.35f,.008f,.004f),.2f,.45f,new Color(6,.02f,.003f));
            cyan=Mat("Containment_Cyan",new Color(.015f,.4f,.5f),.4f,.5f,new Color(.01f,2,3));
            foreach(var name in new[]{"Dragon","Knight","Coffer","Sword","Hand_R","Hand_L"})PrepareModel(name);
            IndustrialSetDressing.Build(stage);
            if(!stage.Find("06_Dragon_Realistic"))ReplaceDragon();
            if(!stage.Find("03_ArtifactSentinels_Realistic"))ReplaceKnights();
            PoseSentinels();
            ReplaceTreasure();
            SetupWorklights();
            SetupPistol();
            ConfigureCameraAndLight();
            BakeCaptionCharacters();
            foreach(var pivot in s.swordPivots)if(pivot)pivot.localRotation=Quaternion.identity;
            foreach(var ring in s.rippleRings)if(ring)ring.localScale=Vector3.one;
            s.RebindSceneReferences();s.SampleAt(0,true);s.GetComponent<CourseVfxBridge>().SampleAt(0,true);s.autoPlay=true;
            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();AssetDatabase.SaveAssets();
            return IndustrialSetDressing.LastBuildReport+"; realistic dragon, recovered armor, original Pistol92 and FPS sequence installed.";
        }
        static void PrepareModel(string model)
        {
            string folder=Models+"/"+model, json=folder+"/material_manifest.json";
            if(!File.Exists(json))return;
            var data=JsonUtility.FromJson<Manifest>(File.ReadAllText(json));
            foreach(var e in data.materials)
            {
                SetupTexture(folder+"/"+e.textures.base_color,true,false);
                SetupTexture(folder+"/"+e.textures.normal,false,true);
                SetupTexture(folder+"/"+e.textures.unity_metallic_smoothness,false,false);
                string path=folder+"/"+e.exported_material_name+"_URP.mat";
                var m=AssetDatabase.LoadAssetAtPath<Material>(path);
                if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}
                m.SetColor("_BaseColor",Color.white);
                m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(folder+"/"+e.textures.base_color));
                m.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(folder+"/"+e.textures.normal));m.SetFloat("_BumpScale",.8f);m.EnableKeyword("_NORMALMAP");
                m.SetTexture("_MetallicGlossMap",AssetDatabase.LoadAssetAtPath<Texture2D>(folder+"/"+e.textures.unity_metallic_smoothness));m.SetFloat("_Metallic",1);m.SetFloat("_Smoothness",1);m.EnableKeyword("_METALLICSPECGLOSSMAP");
                m.SetFloat("_Cull",e.double_sided?0:2);EditorUtility.SetDirty(m);
            }
        }
        static void SetupTexture(string path,bool srgb,bool normal)
        {
            var i=AssetImporter.GetAtPath(path) as TextureImporter;if(i==null)return;
            bool changed=i.sRGBTexture!=srgb||i.textureType!=(normal?TextureImporterType.NormalMap:TextureImporterType.Default)||i.maxTextureSize!=4096;
            if(!changed)return;i.sRGBTexture=srgb;i.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;i.maxTextureSize=4096;i.SaveAndReimport();
        }
        static Material Mat(string name,Color c,float metal,float smooth,Color? emit=null)
        {
            string folder=Root+"/Materials/Realistic";Directory.CreateDirectory(folder);string path=folder+"/"+name+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}m.SetColor("_BaseColor",c);m.SetFloat("_Metallic",metal);m.SetFloat("_Smoothness",smooth);
            if(emit.HasValue){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",emit.Value);}return m;
        }
        static Transform Group(string name,Transform p,Vector3 pos)
        {var g=new GameObject(name).transform;g.SetParent(p,false);g.localPosition=pos;return g;}
        static GameObject Box(string n,Vector3 pos,Vector3 scale,Material m,Transform p)
        {var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=n;go.transform.SetParent(p,false);go.transform.localPosition=pos;go.transform.localScale=scale;go.GetComponent<Renderer>().sharedMaterial=m;UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());return go;}
        static Transform Find(Transform root,string name)=>root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name==name);
        static GameObject Model(string name,Transform p,Vector3 pos,float scale=1)
        {
            var asset=AssetDatabase.LoadAssetAtPath<GameObject>(Models+"/"+name+"/"+name+".fbx");if(!asset)throw new Exception("Missing model "+name);
            var go=(GameObject)PrefabUtility.InstantiatePrefab(asset);go.name=name+"_Detailed";go.transform.SetParent(p,false);go.transform.localPosition=pos;go.transform.localScale=Vector3.one*scale;
            var manifest=JsonUtility.FromJson<Manifest>(File.ReadAllText(Models+"/"+name+"/material_manifest.json"));
            var mats=manifest.materials.Select(e=>AssetDatabase.LoadAssetAtPath<Material>(Models+"/"+name+"/"+e.exported_material_name+"_URP.mat")).ToArray();
            foreach(var r in go.GetComponentsInChildren<Renderer>(true))
            {r.sharedMaterials=Enumerable.Repeat(mats[0],Math.Max(1,r.sharedMaterials.Length)).ToArray();r.reflectionProbeUsage=ReflectionProbeUsage.BlendProbesAndSkybox;r.shadowCastingMode=ShadowCastingMode.On;if(r is SkinnedMeshRenderer skin)skin.updateWhenOffscreen=true;}
            foreach(var animator in go.GetComponentsInChildren<Animator>(true))animator.enabled=false;
            return go;
        }
        static void ReplaceDragon()
        {
            var old=stage.Find("06_Dragon_OriginalEditableMesh");
            var oldMouth=s.mouth;
            var parent=Group("06_Dragon_Realistic",stage,new Vector3(0,0,25.6f));
            var model=Model("Dragon",parent,Vector3.zero,1.8f);
            var marker=Find(model.transform,"MouthMarker");
            if(marker){var local=model.transform.InverseTransformPoint(marker.position);if(local.z>0)model.transform.localRotation=Quaternion.Euler(0,180,0);}
            var head=Find(model.transform,"Head");var neck=Find(model.transform,"Neck");
            if(!head)throw new Exception("Dragon Head bone missing.");
            s.dragonHead=head;s.dragonJaw=null;s.dragonSleepPitch=10;s.dragonAwakePitch=-8;s.dragonHeadLift=.045f;
            var mouth=Group("Mouth_ForwardToPlayer",marker?marker:head,Vector3.zero);
            if(oldMouth)
                foreach(var child in oldMouth.Cast<Transform>().ToArray())child.SetParent(mouth,false);
            s.mouth=mouth;
            if(s.embers)s.embers.transform.SetParent(stage,true);
            if(old)UnityEngine.Object.DestroyImmediate(old.gameObject);
            // Warm facial light reveals the sculpted scales without flattening the silhouette.
            Point("Dragon_WarmFace",new Vector3(2.5f,6,20),new Color(1,.55f,.26f),48,17,parent.parent);
            Point("Dragon_CoolRim",new Vector3(-5,7,27),new Color(.10f,.55f,1),58,20,parent.parent);
        }
        static void ReplaceKnights()
        {
            var old=stage.Find("03_Sentinels_W06_RedSwordTrails");
            var group=Group("03_ArtifactSentinels_Realistic",stage,Vector3.zero);
            // Preserve the authored sword timing and course trail components.
            foreach(var pivot in s.swordPivots)if(pivot)pivot.SetParent(group,true);
            foreach(var arc in s.swordArcRenderers)if(arc)arc.transform.SetParent(group,true);
            if(s.alarmLight)s.alarmLight.transform.SetParent(group,true);
            var newEyes=new List<Renderer>();
            for(int i=0;i<2;i++)
            {
                int sign=i==0?-1:1;var stand=Group("Recovered_Armor_0"+(i+1),group,new Vector3(sign*3.35f,0,2));
                Box("Concrete_ArtifactStand",new Vector3(0,.2f,0),new Vector3(1.8f,.4f,1.8f),steel,stand);
                var knight=Model("Knight",stand,new Vector3(0,.4f,0),1.5f);knight.transform.localRotation=Quaternion.Euler(0,180,0);
                var eye=Box("Red_Visor_Alarm",new Vector3(0,1.70f,.19f),new Vector3(.19f,.025f,.025f),red,knight.transform);newEyes.Add(eye.GetComponent<Renderer>());
                var sword=s.swordPivots[i];
                foreach(var child in sword.Cast<Transform>().Where(t=>t.GetComponent<TrailRenderer>()==null).ToArray())UnityEngine.Object.DestroyImmediate(child.gameObject);
                var weapon=Model("Sword",sword,Vector3.zero,1);
                weapon.transform.localRotation=Quaternion.Euler(0,0,90);
                var b=BoundsIn(weapon,sword);float factor=2.1f/b.size.y;weapon.transform.localScale*=factor;b=BoundsIn(weapon,sword);weapon.transform.localPosition+=new Vector3(0,1.3f,0)-b.center;
            }
            var beacon=Group("Checkpoint_AlarmBeacon",group,new Vector3(-3.8f,2.7f,-.4f));
            Box("Beacon_Backplate",Vector3.zero,new Vector3(.55f,.8f,.18f),steel,beacon);
            s.runeRenderer=Box("Red_Strobe",new Vector3(0,.12f,-.13f),new Vector3(.30f,.28f,.16f),red,beacon).GetComponent<Renderer>();
            s.eyeRenderers=newEyes.ToArray();
            if(old)UnityEngine.Object.DestroyImmediate(old.gameObject);
        }
        static Bounds BoundsIn(GameObject go,Transform root)
        {
            bool first=true;Bounds b=default;
            foreach(var r in go.GetComponentsInChildren<Renderer>())foreach(var v in Corners(r.bounds))
            {var p=root.InverseTransformPoint(v);if(first){b=new Bounds(p,Vector3.zero);first=false;}else b.Encapsulate(p);}return b;
        }
        static IEnumerable<Vector3> Corners(Bounds b)
        {for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2)for(int z=-1;z<=1;z+=2)yield return b.center+Vector3.Scale(b.extents,new Vector3(x,y,z));}
        static void PoseSentinels()
        {
            var driver=s.GetComponent<SentinelArmPose>();if(!driver)driver=s.gameObject.AddComponent<SentinelArmPose>();
            var uppers=new List<Transform>();var fore=new List<Transform>();var hands=new List<Transform>();var targets=new List<Transform>();
            for(int i=0;i<2;i++)
            {
                var armor=stage.Find("03_ArtifactSentinels_Realistic/Recovered_Armor_0"+(i+1)+"/Knight_Detailed");
                var pivot=s.swordPivots[i];var pos=pivot.localPosition;pos.z=1.9f;pivot.localPosition=pos;
                var sword=Find(pivot,"Sword_Detailed");sword.localRotation=Quaternion.Euler(0,0,90);
                var bounds=BoundsIn(sword.gameObject,pivot);sword.localPosition+=new Vector3(0,1.3f,0)-bounds.center;
                for(int side=0;side<2;side++)
                {
                    string prefix=side==0?"Left":"Right";uppers.Add(Find(armor,prefix+"Arm"));fore.Add(Find(armor,prefix+"ForeArm"));hands.Add(Find(armor,prefix+"Hand"));
                    string targetName="Hilt_Hand_"+prefix;var target=Find(pivot,targetName);if(!target)target=Group(targetName,pivot,new Vector3(0,.30f+side*.13f,0));targets.Add(target);
                }
            }
            driver.upperArms=uppers.ToArray();driver.foreArms=fore.ToArray();driver.hands=hands.ToArray();driver.targets=targets.ToArray();driver.CaptureRest();
        }
        static void ReplaceTreasure()
        {
            var old=stage.Find("07_Treasure_Unreachable");if(!old)return;
            foreach(var t in old.Cast<Transform>().Where(t=>t.name=="Treasure_Chest").ToArray())UnityEngine.Object.DestroyImmediate(t.gameObject);
            if(!Find(old,"Coffer_Detailed"))Model("Coffer",old,new Vector3(-3.8f,.6f,27.2f),.85f);
            // The recovered artifact travels in a facility transport case.
            if(!Find(old,"Artifact_TransportPlinth"))Box("Artifact_TransportPlinth",new Vector3(-3.8f,.32f,27.2f),new Vector3(2.5f,.64f,1.9f),steel,old);
        }
        static void SetupWorklights()
        {
            var old=stage.Find("04_Torches_FourQuarterSecondCues");
            if(old)UnityEngine.Object.DestroyImmediate(old.gameObject);
            var existing=stage.Find("04_Worklights_SequentialPower");if(existing)UnityEngine.Object.DestroyImmediate(existing.gameObject);
            var g=Group("04_Worklights_SequentialPower",stage,Vector3.zero);var lights=new List<Light>();var lamps=new List<Renderer>();
            for(int i=0;i<4;i++)
            {
                int side=i%2==0?-1:1;var lamp=Group("Worklamp_0"+(i+1),g,new Vector3(side*3.9f,0,3.8f+i*2.1f));
                Box("Tripod_Center",new Vector3(0,1.4f,0),new Vector3(.08f,2.8f,.08f),steel,lamp);
                for(int j=0;j<3;j++){float a=j*120*Mathf.Deg2Rad;var leg=Box("Tripod_Foot",new Vector3(Mathf.Cos(a)*.3f,.12f,Mathf.Sin(a)*.3f),new Vector3(.65f,.08f,.10f),steel,lamp);leg.transform.localRotation=Quaternion.Euler(0,-j*120,0);}
                Box("Lamp_Housing",new Vector3(0,2.7f,0),new Vector3(.68f,.46f,.22f),steel,lamp);
                lamps.Add(Box("Lamp_PoweredPanel",new Vector3(0,2.7f,-.13f),new Vector3(.56f,.33f,.035f),amber,lamp).GetComponent<Renderer>());
                lights.Add(Point("Warm_SequentialLamp",new Vector3(0,2.7f,-.3f),new Color(1,.56f,.24f),18,12,lamp));
            }
            s.torchLights=lights.ToArray();s.torchLampRenderers=lamps.ToArray();s.torchFlames=Array.Empty<ParticleSystem>();s.torchSmoke=Array.Empty<ParticleSystem>();
            s.GetComponent<CourseVfxBridge>().torchFlames=Array.Empty<VisualEffect>();
        }
        static void SetupPistol()
        {
            var previous=s.sceneCamera.transform.Find("CoursePistol92_FirstPerson");if(previous)UnityEngine.Object.DestroyImmediate(previous.gameObject);
            var gunRoot=Group("CoursePistol92_FirstPerson",s.sceneCamera.transform,Vector3.zero);
            var recoil=Group("RecoilPivot",gunRoot,new Vector3(.24f,-.15f,.50f));s.pistolRecoilPivot=recoil;
            var asset=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/20_TuneOnly/Items/Prefabs/Usable_Pistol.prefab");
            var gun=(GameObject)PrefabUtility.InstantiatePrefab(asset);gun.name="OriginalCourse_Usable_Pistol92";gun.transform.SetParent(recoil,false);gun.transform.localPosition=Vector3.zero;gun.transform.localRotation=Quaternion.identity;gun.transform.localScale=Vector3.one*1.3f;
            foreach(var behaviour in gun.GetComponentsInChildren<MonoBehaviour>(true))if(behaviour)behaviour.enabled=false;
            foreach(var col in gun.GetComponentsInChildren<Collider>(true))col.enabled=false;
            foreach(var rb in gun.GetComponentsInChildren<Rigidbody>(true)){rb.isKinematic=true;rb.useGravity=false;}
            s.pistolMuzzlePoint=Find(gun.transform,"MuzzlePoint");
            if(!s.pistolMuzzlePoint)s.pistolMuzzlePoint=Group("MuzzlePoint",gun.transform,new Vector3(0,.06f,.15f));
            var sourceMat=AssetDatabase.LoadAssetAtPath<Material>(Pistol+"/Materials/Pistol Black Mat.mat");
            var gunMat=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Materials/Realistic/Pistol92_Course_URP.mat");if(!gunMat){gunMat=new Material(sourceMat);AssetDatabase.CreateAsset(gunMat,Root+"/Materials/Realistic/Pistol92_Course_URP.mat");}gunMat.DisableKeyword("_EMISSION");gunMat.SetColor("_EmissionColor",Color.black);
            foreach(var r in gun.GetComponentsInChildren<Renderer>())r.sharedMaterial=gunMat;
            AddHands(recoil);
            var flashMat=AssetDatabase.LoadAssetAtPath<Material>("Assets/Mid/CourseSource/W03_PS_Muzzle/Mat_MuzzleFlash.mat");if(!flashMat)flashMat=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Materials/Fire_EmissiveMask.mat");
            s.pistolMuzzleFlash=Particles("W03_MuzzleFlash",s.pistolMuzzlePoint,flashMat,700,.045f,.02f,.16f,new Color(2,1,.25f,.85f));
            var smokeMat=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Materials/Smoke_Soft.mat");s.pistolSmoke=Particles("Pistol_Smoke",s.pistolMuzzlePoint,smokeMat,24,.6f,.5f,.08f,new Color(.6f,.65f,.7f,.25f));
            s.pistolShells=Particles("Pistol92_EjectedCases",recoil,AssetDatabase.LoadAssetAtPath<Material>(Pistol+"/Materials/Pistol BulletMat.mat"),28,.9f,1.4f,.045f,Color.white);
            s.pistolShells.transform.localPosition=new Vector3(.04f,.08f,.02f);s.pistolShells.transform.localRotation=Quaternion.Euler(0,85,0);var main=s.pistolShells.main;main.gravityModifier=1.8f;
            var shellMesh=AssetDatabase.LoadAllAssetsAtPath(Pistol+"/Models/Pistol BulletShell.fbx").OfType<Mesh>().FirstOrDefault();
            if(shellMesh){var r=s.pistolShells.GetComponent<ParticleSystemRenderer>();r.renderMode=ParticleSystemRenderMode.Mesh;r.mesh=NormalizedCase(shellMesh);var mm=s.pistolShells.main;mm.startSize=1;mm.startRotation3D=true;mm.startRotationX=new ParticleSystem.MinMaxCurve(0,6.28f);mm.startRotationY=new ParticleSystem.MinMaxCurve(0,6.28f);}
            s.pistolAudio=gunRoot.gameObject.AddComponent<AudioSource>();s.pistolAudio.playOnAwake=false;s.pistolAudio.spatialBlend=0;s.pistolAudio.volume=.65f;
            s.pistolShot=MakeShotAudio();
            var glow=Point("Weapon_SoftFill",new Vector3(.05f,.2f,.2f),new Color(.45f,.65f,1),.6f,2,gunRoot);glow.shadows=LightShadows.None;
            if(s.playerBody)s.playerBody.gameObject.SetActive(false);
            foreach(var arrow in s.arrows)if(arrow)
            {
                foreach(var child in arrow.Cast<Transform>().ToArray())UnityEngine.Object.DestroyImmediate(child.gameObject);
                var line=arrow.gameObject.GetComponent<LineRenderer>();if(!line)line=arrow.gameObject.AddComponent<LineRenderer>();line.useWorldSpace=false;line.positionCount=2;line.SetPosition(0,new Vector3(0,0,-.5f));line.SetPosition(1,new Vector3(0,0,.5f));line.startWidth=.014f;line.endWidth=.004f;
                var tracerMat=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Materials/Realistic/Pistol_Tracer_W06.mat");if(!tracerMat){tracerMat=new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/Mid/CourseSource/W06_TraceAndMark/Mat_Trail.mat"));AssetDatabase.CreateAsset(tracerMat,Root+"/Materials/Realistic/Pistol_Tracer_W06.mat");}tracerMat.SetColor("_BaseColor",new Color(3,2,.3f));tracerMat.SetFloat("_Cull",0);line.sharedMaterial=tracerMat;line.startColor=Color.white;line.endColor=new Color(1,1,1,0);arrow.name="Pistol_BulletTracer";
            }
        }
        static void AddHands(Transform recoil)
        {
            var right=Model("Hand_R",recoil,new Vector3(-.0275f,-.02f,-.1372f),1.1f);
            right.transform.localRotation=Quaternion.Euler(0,-90,0);
            var left=Model("Hand_L",recoil,new Vector3(-.0125f,-.02f,-.1072f),1.1f);
            left.transform.localRotation=Quaternion.Euler(0,90,0);
        }
        static Mesh NormalizedCase(Mesh source)
        {
            string path=Root+"/Meshes/Pistol92_Case_22mm.asset";var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(mesh)return mesh;
            mesh=UnityEngine.Object.Instantiate(source);mesh.name="Pistol92_Case_22mm";float factor=.0225f/Mathf.Max(source.bounds.size.x,source.bounds.size.y,source.bounds.size.z);var vertices=mesh.vertices;for(int i=0;i<vertices.Length;i++)vertices[i]*=factor;mesh.vertices=vertices;mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,path);return mesh;
        }
        static ParticleSystem Particles(string name,Transform parent,Material mat,float rate,float life,float speed,float size,Color color)
        {
            var t=Group(name,parent,Vector3.zero);var ps=t.gameObject.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);var m=ps.main;m.playOnAwake=false;m.loop=true;m.duration=3;m.startLifetime=life;m.startSpeed=speed;m.startSize=size;m.startColor=color;m.simulationSpace=ParticleSystemSimulationSpace.World;m.maxParticles=300;
            ps.useAutoRandomSeed=false;ps.randomSeed=2842;var em=ps.emission;em.rateOverTime=rate;var sh=ps.shape;sh.shapeType=ParticleSystemShapeType.Cone;sh.angle=10;sh.radius=.015f;var r=ps.GetComponent<ParticleSystemRenderer>();r.sharedMaterial=mat;r.shadowCastingMode=ShadowCastingMode.Off;return ps;
        }
        static AudioClip MakeShotAudio()
        {
            string folder=Root+"/Audio";Directory.CreateDirectory(folder);string path=folder+"/Pistol92_Shot.wav";
            if(!File.Exists(path))
            {
                const int rate=48000;int n=(int)(.65f*rate);float[] dry=new float[n];var rnd=new System.Random(92);float low=0;
                for(int i=0;i<n;i++){float t=i/(float)rate,noise=(float)(rnd.NextDouble()*2-1);low=low*.82f+noise*.18f;dry[i]=noise*Mathf.Exp(-t*82)*.75f+low*Mathf.Exp(-t*16)*2.0f+Mathf.Sin(t*2*Mathf.PI*90)*Mathf.Exp(-t*25)*.55f;}
                using(var bw=new BinaryWriter(File.Open(path,FileMode.Create))){bw.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));bw.Write(36+n*2);bw.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));bw.Write(16);bw.Write((short)1);bw.Write((short)1);bw.Write(rate);bw.Write(rate*2);bw.Write((short)2);bw.Write((short)16);bw.Write(System.Text.Encoding.ASCII.GetBytes("data"));bw.Write(n*2);for(int i=0;i<n;i++){float value=dry[i];foreach(var d in new[]{(delay:.075f,gain:.26f),(delay:.14f,gain:.13f),(delay:.23f,gain:.07f)}){int j=i-(int)(d.delay*rate);if(j>=0)value+=dry[j]*d.gain;}bw.Write((short)(Math.Tanh(value)*27000));}}
                AssetDatabase.ImportAsset(path);
            }
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }
        static Light Point(string name,Vector3 pos,Color c,float power,float range,Transform parent)
        {var g=Group(name,parent,pos);var l=g.gameObject.AddComponent<Light>();l.type=LightType.Point;l.color=c;l.intensity=power;l.range=range;l.shadows=LightShadows.None;return l;}
        static void ConfigureCameraAndLight()
        {
            s.firstPersonFall=true;s.sceneCamera.nearClipPlane=.035f;s.sceneCamera.farClipPlane=150;
            s.cameraKeys=new[]{
                Key(0,new Vector3(0,1.72f,-7),new Vector3(0,2.3f,5),60),
                Key(2,new Vector3(.15f,1.75f,-2.4f),new Vector3(-3.35f,2.2f,2),60),
                Key(3.6f,new Vector3(.1f,1.75f,-2),new Vector3(3.35f,2.4f,2),60),
                Key(5,new Vector3(.1f,1.72f,7.2f),new Vector3(0,2.4f,13),55),
                Key(11.7f,new Vector3(.1f,1.72f,8),new Vector3(0,2.4f,13),55),
                Key(14f,new Vector3(.1f,1.72f,15),new Vector3(0,4.0f,23),60),
                Key(15.5f,new Vector3(3.8f,2.5f,17),new Vector3(0,4.0f,23),61),
                Key(17.2f,new Vector3(3.8f,2.5f,17),new Vector3(0,4.0f,23),61),
                Key(19.2f,new Vector3(3.2f,2.3f,16.8f),new Vector3(0,2.7f,23),61),
                Key(22,new Vector3(3.2f,2.3f,16.8f),new Vector3(0,2.7f,23),61)};
            foreach(var light in stage.GetComponentsInChildren<Light>(true))if(light.type==LightType.Directional){light.shadows=LightShadows.None;light.intensity=.85f;}
            RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.26f,.30f,.38f);RenderSettings.fogDensity=.011f;
            var sky=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Materials/Realistic/IndustrialNightSky.mat");if(!sky){sky=new Material(Shader.Find("Skybox/Procedural"));AssetDatabase.CreateAsset(sky,Root+"/Materials/Realistic/IndustrialNightSky.mat");}sky.SetColor("_SkyTint",new Color(.12f,.20f,.34f));sky.SetColor("_GroundColor",new Color(.05f,.06f,.08f));sky.SetFloat("_Exposure",.28f);RenderSettings.skybox=sky;DynamicGI.UpdateEnvironment();
            s.titleText.color=new Color(.74f,.85f,.91f);s.endText.color=new Color(.95f,.3f,.08f);
            var probe=stage.Find("Industrial_ReflectionProbe");if(!probe)probe=Group("Industrial_ReflectionProbe",stage,new Vector3(0,4,17));var rp=probe.GetComponent<ReflectionProbe>();if(!rp)rp=probe.gameObject.AddComponent<ReflectionProbe>();rp.mode=ReflectionProbeMode.Realtime;rp.refreshMode=ReflectionProbeRefreshMode.OnAwake;rp.resolution=128;rp.size=new Vector3(45,25,70);rp.boxProjection=true;rp.RenderProbe();
        }
        static DragonTreasureSequence.CameraKey Key(float t,Vector3 p,Vector3 target,float fov)=>new DragonTreasureSequence.CameraKey(t,p,target,fov);
        static void BakeCaptionCharacters()
        {
            var font=s.titleText.font;font.atlasPopulationMode=AtlasPopulationMode.DynamicOS;
            var chars=new string(File.ReadAllText(Root+"/Scripts/DragonTreasureSequence.cs").Where(ch=>ch>=' '&&(ch<='~'||ch>='가'&&ch<='힣'||ch=='·')).Distinct().ToArray());
            font.TryAddCharacters(chars,out _);font.atlasPopulationMode=AtlasPopulationMode.Static;EditorUtility.SetDirty(font);foreach(var tex in font.atlasTextures)EditorUtility.SetDirty(tex);
        }
    }
}
