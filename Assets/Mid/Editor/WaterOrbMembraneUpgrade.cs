using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DragonTreasure
{
    public static class WaterOrbMembraneUpgrade
    {
        const string Root="Assets/Mid";
        const string Source="Assets/Mid/CourseSource/W06_WaterBall/W06_HW";
        [MenuItem("용의 보물/기존 물 공으로 수막 개선")]
        public static string Apply()
        {
            var s=UnityEngine.Object.FindFirstObjectByType<DragonTreasureSequence>();s.SampleAt(0,true);
            var original=AssetDatabase.LoadAssetAtPath<Material>(Source+"/Materials/Mat_WaterOrb_HW.mat");
            var sourceSphere=AssetDatabase.LoadAssetAtPath<Mesh>(Source+"/Meshes/OrbSphere_HW.asset");
            if(!original||!sourceSphere)throw new Exception("W06 original water orb assets are missing.");
            var shader=Shader.Find("DragonTreasure/W06WaterMembrane");if(!shader)throw new Exception("Water membrane shader is not imported yet.");
            string materialPath=Root+"/Materials/W06_WaterOrb_DoorMembrane.mat";
            var material=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if(!material){material=new Material(original);AssetDatabase.CreateAsset(material,materialPath);}
            material.shader=shader;
            material.SetColor("_BaseColor",new Color(.09f,.42f,.56f,1));
            material.SetColor("_RimColor",new Color(.63f,.90f,1,1));
            material.SetFloat("_Opacity",.22f);material.SetFloat("_Refraction",.010f);
            material.SetFloat("_Reflection",.72f);material.SetFloat("_Smoothness",.97f);
            material.SetFloat("_IdleWobble",.028f);material.SetFloat("_TimeOverride",-1);
            var surface=s.waterRenderer;
            surface.sharedMaterial=material;
            surface.GetComponent<MeshFilter>().sharedMesh=MakeMembrane(sourceSphere);
            surface.shadowCastingMode=ShadowCastingMode.Off;
            var data=s.sceneCamera.GetUniversalAdditionalCameraData();data.requiresColorOption=CameraOverrideOption.On;data.requiresDepthOption=CameraOverrideOption.On;
            var bridge=s.GetComponent<CourseVfxBridge>();bridge.waterAlpha=.045f;
            foreach(var ring in s.rippleRings)if(ring)foreach(var renderer in ring.GetComponentsInChildren<Renderer>(true))renderer.enabled=false;

            var dropSource=AssetDatabase.LoadAssetAtPath<Material>(Source+"/Materials/Mat_WaterDrop_HW.mat");
            string dropPath=Root+"/Materials/W06_WaterOrb_Droplets.mat";
            var drops=AssetDatabase.LoadAssetAtPath<Material>(dropPath);
            if(!drops){drops=new Material(dropSource);AssetDatabase.CreateAsset(drops,dropPath);}
            drops.SetColor("_BaseColor",new Color(.62f,.88f,.97f,.75f));drops.SetFloat("_Opacity",.18f);drops.SetFloat("_Reflection",.78f);drops.SetFloat("_Refraction",.003f);
            var mesh=MakeDroplet();
            ConfigureSpray(s.arrowImpact,mesh,drops,420,.8f,.04f,.12f,1.8f,3.8f,.9f);
            s.arrowImpact.transform.localRotation=Quaternion.Euler(0,180,0);
            ConfigureSpray(s.waterSpray,mesh,drops,220,1.15f,.045f,.13f,.5f,2.8f,1.2f);

            var previous=s.stageRoot.Find("WaterOrb_ContinuousFlow_W06");if(previous)UnityEngine.Object.DestroyImmediate(previous.gameObject);
            var group=new GameObject("WaterOrb_ContinuousFlow_W06").transform;group.SetParent(s.stageRoot,false);group.localPosition=new Vector3(0,0,13);
            var top=Flow("Top_Feed_Drops",new Vector3(0,4.68f,-.15f),group,mesh,drops,42,new Vector3(4.05f,.05f,.07f),.025f,.052f,.62f,.45f);
            var left=Flow("Frame_Left_Drops",new Vector3(-2.05f,2.4f,-.14f),group,mesh,drops,14,new Vector3(.05f,4.4f,.07f),.018f,.045f,.48f,.32f);
            var right=Flow("Frame_Right_Drops",new Vector3(2.05f,2.4f,-.14f),group,mesh,drops,14,new Vector3(.05f,4.4f,.07f),.018f,.045f,.48f,.32f);
            var floor=Flow("Floor_Contact_Droplets",new Vector3(0,.08f,-.16f),group,mesh,drops,15,new Vector3(4.1f,.03f,.20f),.025f,.055f,.42f,.15f);
            var effects=s.GetComponent<WaterOrbMembraneEffects>();if(!effects)effects=s.gameObject.AddComponent<WaterOrbMembraneEffects>();
            effects.sequence=s;effects.surface=surface;effects.flowingDrops=new[]{top,left,right};effects.floorDrops=floor;
            s.SampleAt(5.5f,true);bridge.SampleAt(5.5f,true);effects.SampleAt(5.5f,true);
            PrepareRoomReflection(surface);
            s.sequenceTime=0;s.autoPlay=true;
            EditorUtility.SetDirty(material);EditorUtility.SetDirty(drops);
            EditorSceneManager.MarkSceneDirty(s.gameObject.scene);EditorSceneManager.SaveScene(s.gameObject.scene);AssetDatabase.SaveAssets();
            return "W06 water orb mesh, refractive material and mesh droplets adapted to the sealed doorway.";
        }
        static void PrepareRoomReflection(Renderer surface)
        {
            var probe=UnityEngine.Object.FindFirstObjectByType<ReflectionProbe>();if(!probe)return;
            string path=Root+"/Materials/Hydrolock_RoomReflection.exr";
            var texture=AssetDatabase.LoadAssetAtPath<Cubemap>(path);
            if(!texture)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                bool wasVisible=surface.enabled;surface.enabled=false;
                try
                {
                    probe.mode=ReflectionProbeMode.Baked;
                    if(!Lightmapping.BakeReflectionProbe(probe,path))throw new Exception("Room reflection bake failed.");
                    AssetDatabase.ImportAsset(path);
                    texture=AssetDatabase.LoadAssetAtPath<Cubemap>(path);
                }
                finally{surface.enabled=wasVisible;}
            }
            if(texture){probe.mode=ReflectionProbeMode.Custom;probe.customBakedTexture=texture;EditorUtility.SetDirty(probe);}
        }
        static Mesh MakeMembrane(Mesh source)
        {
            string path=Root+"/Meshes/W06_WaterOrb_RectangularMembrane.asset";
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool create=!mesh;if(create)mesh=UnityEngine.Object.Instantiate(source);
            mesh.name="W06 Water Orb - rectangular liquid membrane";
            var v=source.vertices;var uv=new Vector2[v.Length];
            // The homework bounds include padding for its impact deformation.
            // Measure the actual sphere so the liquid reaches the entire doorway.
            float radius=v.Max(p=>(p-source.bounds.center).magnitude);
            for(int i=0;i<v.Length;i++)
            {
                var n=(v[i]-source.bounds.center)/radius;
                float r=new Vector2(n.x,n.y).magnitude,m=Mathf.Max(Mathf.Abs(n.x),Mathf.Abs(n.y));
                float x=m>.00001f?n.x*r/m*.5f:0,y=m>.00001f?n.y*r/m*.5f:0;
                v[i]=new Vector3(x,y,n.z*.10f);uv[i]=new Vector2(x+.5f,y+.5f);
            }
            mesh.vertices=v;mesh.uv=uv;mesh.triangles=source.triangles;mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
            if(create)AssetDatabase.CreateAsset(mesh,path);else EditorUtility.SetDirty(mesh);return mesh;
        }
        static Mesh MakeDroplet()
        {
            // Same rounded droplet construction used by W06OrbBurst.MakeDroplet.
            string path=Root+"/Meshes/W06_RoundedWaterDrop.asset";var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(existing)return existing;
            const int rings=9,segments=12;var v=new System.Collections.Generic.List<Vector3>();var uv=new System.Collections.Generic.List<Vector2>();var tr=new System.Collections.Generic.List<int>();
            for(int y=0;y<=rings;y++)for(int x=0;x<=segments;x++)
            {
                float a=y/(float)rings*Mathf.PI,b=x/(float)segments*Mathf.PI*2,taper=Mathf.Lerp(.86f,1.05f,y/(float)rings);
                v.Add(new Vector3(Mathf.Sin(a)*Mathf.Cos(b)*taper,Mathf.Cos(a)*1.25f,Mathf.Sin(a)*Mathf.Sin(b)*taper)*.5f);uv.Add(new Vector2(x/(float)segments,y/(float)rings));
                if(y>0&&x>0){int i=y*(segments+1)+x,j=i-segments-1;tr.AddRange(new[]{i,j-1,j,i,i-1,j-1});}
            }
            var mesh=new Mesh{name="W06 rounded water droplet"};mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(tr,0);mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,path);return mesh;
        }
        static void ConfigureSpray(ParticleSystem ps,Mesh mesh,Material mat,float rate,float life,float minSize,float maxSize,float minSpeed,float maxSpeed,float gravity)
        {
            ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var m=ps.main;m.playOnAwake=false;m.startColor=new Color(.76f,.94f,1,.82f);m.startSize=new ParticleSystem.MinMaxCurve(minSize,maxSize);m.startLifetime=new ParticleSystem.MinMaxCurve(life*.6f,life);m.startSpeed=new ParticleSystem.MinMaxCurve(minSpeed,maxSpeed);m.gravityModifier=gravity;m.startRotation3D=true;m.startRotationX=new ParticleSystem.MinMaxCurve(0,6.28f);m.startRotationZ=new ParticleSystem.MinMaxCurve(0,6.28f);
            var em=ps.emission;em.rateOverTime=rate;
            var col=ps.colorOverLifetime;col.enabled=true;var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(new Color(.75f,.9f,1),1)},new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(.8f,.5f),new GradientAlphaKey(0,1)});col.color=gradient;
            var r=ps.GetComponent<ParticleSystemRenderer>();r.renderMode=ParticleSystemRenderMode.Mesh;r.mesh=mesh;r.sharedMaterial=mat;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
        }
        static ParticleSystem Flow(string name,Vector3 pos,Transform parent,Mesh mesh,Material mat,float rate,Vector3 box,float minSize,float maxSize,float life,float gravity)
        {
            var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.localPosition=pos;go.transform.localRotation=Quaternion.Euler(90,0,0);
            var ps=go.AddComponent<ParticleSystem>();ConfigureSpray(ps,mesh,mat,rate,life,minSize,maxSize,.05f,.25f,gravity);
            var main=ps.main;main.loop=true;main.duration=4;main.simulationSpace=ParticleSystemSimulationSpace.World;main.maxParticles=250;
            var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(box.x,box.z,box.y);
            ps.useAutoRandomSeed=false;ps.randomSeed=(uint)(2842+name.Length*37);return ps;
        }
    }
}
