using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using static UnityEngine.Mathf;

// Each bay bakes to a scene mesh with world-density UVs. All dimensions are in metres.
public static partial class FinalDungeon
{
    const string path="Assets/Final/Chapel/";
    const int Slate=0, Dark=1, Brass=2, Block=3, Flagstone=4, Wine=5, Glow=6, Blue=7, Wax=8, Iris=9, Gilt=10, Void=11;
    static Material[] pal;
    static Transform root;
    static Vector3 origin;
    static Quaternion rot;
    static string bay;
    static List<Vector3> verts=new(), normals=new();
    static List<Vector2> tex=new();
    static List<int>[] tris;
    static readonly List<Vector3> bowls=new(),candles=new(),wicks=new();
    static int faceCount;
    static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
    static Vector3 P(float x,float y,float z)=>new Vector3(x,y,z);
    static Quaternion R(float y)=>Quaternion.Euler(0,y,0);
    static Material Surface(string id,Color tone,float metal,float gloss,float glow=0,int tile=0)
    {
        string key=path+id+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(key);
        if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,key);}
        m.SetColor("_BaseColor",tone);m.SetFloat("_Smoothness",gloss);m.SetFloat("_Metallic",metal);
        if(glow>0){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",tone*glow);}
        if(tile!=0){
            string stem="Assets/90_ThirdParty_ReadOnly/Industrial_Zone_Modular_Pack/Textures/Ground_Textures/Ground_Concrete_0"+tile+"/Industrial_Zone_Ground_Concrete_0"+tile;
            m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(stem+".png"));
            m.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(stem+"_Normal.png"));
            m.EnableKeyword("_NORMALMAP");m.SetFloat("_BumpScale",tile==3?1.5f:.7f);
        }
        EditorUtility.SetDirty(m);
        return m;
    }
    static void Palette(){
        pal=new[]{
            Surface("Blue limestone",new Color(.63f,.7f,.79f),.15f,.45f,0,1),
            Surface("Obsidian",new Color(.24f,.26f,.34f),.34f,.6f,0,1),
            Surface("Antique brass",new Color(.85f,.53f,.19f),.68f,.62f,.047f),
            Surface("Ashlar",new Color(.52f,.594f,.73f),.09f,.26f,0,3),
            Surface("Wet flagstone",new Color(.78f,.8f,.91f),.24f,.69f,0,3),
            Surface("Pomegranate",new Color(.38f,.039f,.061f),.03f,.24f),
            Surface("Firelight",new Color(1,.39f,.066f),0,.23f,5.9f),
            Surface("Stained glass",new Color(.11f,.46f,.82f),.07f,.62f,1.69f),
            Surface("Ivory",new Color(.83f,.69f,.46f),.1f,.47f),
            Surface("Amethyst",new Color(.55f,.19f,1),.3f,.4f,2.8f),
            Surface("Leaf gold",new Color(.98f,.61f,.15f),.53f,.51f,.25f),
            Surface("Deep vault",new Color(.017f,.032f,.078f),0,.1f,.43f)};
    }
    static void StartBay(string name,Vector3 basePoint,float yaw=0){
        origin=basePoint;rot=R(yaw);bay=name;
        verts.Clear();normals.Clear();tex.Clear();
        tris=new List<int>[pal.Length];for(int i=0;i<pal.Length;i++)tris[i]=new List<int>();
    }
    static Vector3 Local(Vector3 p)=>origin+rot*p;
    static void Flush()
    {
        string key=path+bay+".asset";
        Mesh mesh=AssetDatabase.LoadAssetAtPath<Mesh>(key);
        if(!mesh){mesh=new Mesh{name=bay};AssetDatabase.CreateAsset(mesh,key);}else mesh.Clear();
        mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(verts);mesh.SetNormals(normals);mesh.SetUVs(0,tex);
        var used=new List<Material>();
        for(int i=0;i<pal.Length;i++)if(tris[i].Count>0)used.Add(pal[i]);
        mesh.subMeshCount=used.Count;
        int id=0;for(int i=0;i<pal.Length;i++)if(tris[i].Count>0)mesh.SetTriangles(tris[i],id++);
        mesh.RecalculateBounds();mesh.RecalculateTangents();
        faceCount+=verts.Count/2;EditorUtility.SetDirty(mesh);
        var go=new GameObject(bay);go.transform.SetParent(root,false);go.transform.localPosition=origin;go.transform.localRotation=rot;
        go.AddComponent<MeshFilter>().sharedMesh=mesh;
        go.AddComponent<MeshRenderer>().sharedMaterials=used.ToArray();
    }
    static void Q(int mat,Vector3 a,Vector3 b,Vector3 c,Vector3 d)
    {
        var normal=Vector3.Cross(b-a,c-a).normalized;
        int m=verts.Count;
        int axis=Abs(normal.y)>.68f?1:Abs(normal.x)>Abs(normal.z)?0:2;
        void Add(Vector3 p){
            verts.Add(p);normals.Add(normal);
            var uv=axis==1?new Vector2(p.x,p.z):axis==0?new Vector2(p.z,p.y):new Vector2(p.x,p.y);
            tex.Add(Vector2.Scale(uv,mat==Block?new Vector2(.185f,.368f):mat==Flagstone?new Vector2(.17f,.242f):Vector2.one*.215f));
        }
        Add(a);Add(b);Add(c);Add(d);
        var t=tris[mat];t.Add(m);t.Add(m+1);t.Add(m+2);t.Add(m);t.Add(m+2);t.Add(m+3);
    }
    static void Solid(int m,Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 depth){
        Q(m,d,c,b,a);Q(m,a+depth,b+depth,c+depth,d+depth);
        Q(m,a,b,b+depth,a+depth);Q(m,b,c,c+depth,b+depth);Q(m,c,d,d+depth,c+depth);Q(m,d,a,a+depth,d+depth);
    }
    static void Box(int m,Vector3 p,float w,float h,float d,float turn=0){
        var x=X*Cos(turn*Deg2Rad)+Y*Sin(turn*Deg2Rad);
        var y=Vector3.Cross(Z,x);x*=w*.5f;y*=h*.5f;
        p-=Z*d*.5f;Solid(m,p-x-y,p+x-y,p+x+y,p-x+y,Z*d);
    }
    static void Strut(int m,Vector3 from,Vector3 to,float w,float d){
        var dv=to-from;Box(m,(from+to)*.5f,dv.magnitude,w,d,Atan2(dv.y,dv.x)*Rad2Deg);
    }
    static void Drum(int mat,Vector3 p,float r,float top,float h,int n=12){
        for(int j=0;j<n;j++){
            var u=R(360f*j/n)*Z;var v=R(360f*(j+1)/n)*Z;
            Q(mat,p+u*r,p+v*r,p+Y*h+v*top,p+Y*h+u*top);
            Q(mat,p+Y*h,p+Y*h+u*top,p+Y*h+v*top,p+Y*h);
            Q(mat,p,p+v*r,p+u*r,p);
        }
    }
    static void Column(Vector3 foot,float h,float r)
    {
        Box(Dark,foot+Y*.15f,r*2.95f,.3f,r*2.95f);
        Drum(Slate,foot+.3f*Y,r*1.55f,r*1.18f,.27f,8);
        Drum(Brass,foot+.57f*Y,1.3f*r,1.24f*r,.087f);
        Drum(Slate,foot+Y*.65f,r,r*.91f,h-1.28f);
        for(int i=0;i<6;i++)Drum(Dark,foot+Y*.65f+R(i*60)*Z*r*.93f,r*.17f,r*.17f,h-1.29f,6);
        foreach(float y in new[]{.77f,h-.85f,h-.67f})Drum(Brass,foot+Y*y,r*1.18f,r*1.18f,.073f);
        Drum(Slate,foot+Y*(h-.61f),r,1.42f*r,.33f,8);
        Drum(Brass,foot+Y*(h-.28f),r*1.46f,r*1.46f,.073f,8);
        Box(Dark,foot+Y*(h-.11f),3*r,.22f,3*r);
    }
    // Two circular arcs meet at the apex of each pointed arch.
    static void Arch(Vector3 p,float r,float band,float thick,int mat,int count=9){
        for(int i=0;i<2;i++){
            float s=i==0?1:-1;
            Vector3 At(float a,float b){
                float q=(60f*a)*Deg2Rad;
                return p+X*(s*((2*r+b)*Cos(q)-r))+Y*((2*r+b)*Sin(q))-Z*thick*.5f;
            }
            for(int j=0;j<count;j++){
                float l=(float)j/count,u=(j+.998f)/count;
                var a=At(l,0);var b=At(l,band);var c=At(u,band);var d=At(u,0);
                if(s>0)Solid(mat,a,b,c,d,Z*thick);else Solid(mat,d,c,b,a,Z*thick);
            }
        }
        Box(mat,p+Y*(r*1.73205f+band*.47f),band*1.1f,band*1.1f,thick*1.06f,45);
    }
    static void Hoop(int mat,Vector3 p,float radius,float width,bool ground=false,int n=48){
        for(int j=0;j<n;j++){
            float a=2*PI*j/n,b=2*PI*(j+1)/n;
            Vector3 u=ground?P(Sin(a),0,Cos(a)):P(Sin(a),Cos(a),0);
            Vector3 v=ground?P(Sin(b),0,Cos(b)):P(Sin(b),Cos(b),0);
            Q(mat,p+u*radius,p+u*(radius+width),p+v*(radius+width),p+v*radius);
        }
    }
    static void Crest(Vector3 p,float size,int metal){
        for(int i=0;i<4;i++){
            var k=Quaternion.Euler(0,0,90*i);
            var tip=k*Y*size;var branch=k*X*size;
            Strut(metal,p+tip,p+tip*.37f+branch*.24f,.037f*size,.025f);
            Strut(metal,p+tip,p+tip*.37f-branch*.24f,.037f*size,.025f);
            Strut(metal,p+tip*.98f,p+tip*.14f,.04f*size,.025f);
        }
        Box(metal,p,.34f*size,.34f*size,.07f,45);
    }
    static void Banner(Vector3 top,float height,float w){
        Box(Wine,top-Y*height*.5f,w,height,.075f);
        Box(Wine,top-Y*height,w*.705f,w*.705f,.072f,45);
        for(int i=-1;i<=1;i+=2){
            Box(Brass,top+X*(w*.45f*i)-Y*(height*.5f)-Z*.05f,.028f,height,.025f);
            Strut(Brass,top+X*(w*.45f*i)-Y*height-Z*.05f,top-Y*(height+w*.45f)-Z*.05f,.028f,.025f);
        }
        Box(Brass,top,w+.26f,.095f,.22f);
        Crest(top-Y*(height*.62f)-Z*.067f,w*.396f,Gilt);
    }
    static void Brazier(Vector3 p,float scale=1){
        Drum(Dark,p,.51f*scale,.36f*scale,.22f*scale,8);
        Drum(Brass,p+Y*.22f*scale,.32f*scale,.21f*scale,.13f*scale);
        Drum(Dark,p+Y*.35f*scale,.23f*scale,.31f*scale,.57f*scale);
        Drum(Brass,p+Y*.92f*scale,.36f*scale,.71f*scale,.29f*scale);
        Drum(Dark,p+Y*1.21f*scale,.72f*scale,.72f*scale,.065f*scale);
        Drum(Glow,p+Y*1.28f*scale,.57f*scale,.46f*scale,.041f*scale);
        bowls.Add(Local(p+Y*1.31f*scale));
    }
    static void Vigil(Vector3 at){
        for(int i=0;i<7;i++){
            var p=at+P(Sin(i*2.42f)*.47f,0,Cos(i*2.42f)*.28f);float h=.16f+.26f*Abs(Sin(i*7.21f+.34f));
            Drum(Wax,p,.062f,.059f,h,7);wicks.Add(Local(p+Y*h));
        }
        candles.Add(Local(at+Y*.48f));
    }
}
