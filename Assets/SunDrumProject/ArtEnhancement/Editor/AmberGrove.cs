using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Object=UnityEngine.Object;

// Static authoring step. Scene geometry and prefabs persist without this class at runtime.
public static class AmberGrove
{
    const string PlantRoot="Assets/SunDrumProject/ArtEnhancement/FantasyPlants/";
    const string Poly="Assets/PolygonNatureBiomes/PNB_Enchanted_Forest/";
    const string Atlas="PolygonNatureBiomesS2_Texture_01.png";
    const string Mask="Emissive/PolygonNatureBiomesS2_Emissive_01_A.png";
    const string Fern="Fern_2_TGA.tga", Under="Undergrowth.tga";
    const string Amber="GlowFlower_Amber_01", Tiger="GlowFlower_Amber_02", Plume="GlowFlower_Golden_01";
    const string Drift="GlowFlower_Hanging_01", Cluster="GlowFlower_Cluster_01";
    const string Mushroom="GlowMushroom_Golden_01", Bonnet="GlowMushroom_Amber_02";
    const string Spore="GlowFern_Koru", Tree="TreeFern", Moss="MossGarden", Ledge="MossShelf";
    const string Liana="TrailingVine", Veil="DrapedVine";
    const float Tau=2*PI;
    static readonly string[] leaves={"ShellFern","Roundleaf","FanLeaf","BowedLeaf"};
    static readonly string[] region={"02_Area_A_Opening","03_Area_B_Goddess","04_Area_C1_Culture","05_Area_C2_DrumWorkshop","06_Area_D_RitualPlaza"};
    static readonly string[] shortNames={"A","B","C1","C2","D"};
    static readonly Dictionary<string,GameObject> prefabs=new Dictionary<string,GameObject>();
    static readonly Dictionary<string,Mesh> geometry=new Dictionary<string,Mesh>();
    static Terrain terrain;
    static System.Random rng;
    static float Rand(float a,float b)=>Lerp(a,b,(float)rng.NextDouble());
    static V P(float x=0,float y=0,float z=0)=>new V(x,y,z);
    static V Ray(float a)=>new V(Sin(a),0,-Cos(a));
    static Transform Node(Transform p,string n,V v=default)=>SD.Node(n,p,v).transform;
    static T Read<T>(string path) where T:Object
    {
        var obj=AssetDatabase.LoadAssetAtPath<T>(path);
        if(!obj)throw new FileNotFoundException("Amber Grove asset",path);
        return obj;
    }

    static Material Paint(string key,int mode,string tint,string baseTone,string glow,float brightness,
                          float wind,string texture=null,Mesh source=null,bool inverted=false)
    {
        string path=SD.Dir(PlantRoot+"Materials")+"/MAT_"+key+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(m)return m;
        var sh=Shader.Find("SunDrum/Amber Grove");
        if(!sh)throw new InvalidOperationException("Amber Grove shader missing");
        m=new Material(sh){name="MAT_"+key,enableInstancing=true};
        m.SetFloat("_Mode",mode);
        m.SetColor("_BaseColor",SD.Hex(tint));
        m.SetColor("_HeartColor",SD.Hex(baseTone));
        m.SetColor("_EmissionColor",SD.Hex(glow));
        m.SetFloat("_EmissionStrength",brightness);
        m.SetFloat("_Pulse",mode==4?.17f:.119f);
        m.SetFloat("_Rate",mode==4?.87f:1.06f);
        m.SetFloat("_Wind",wind);
        if(texture!=null)m.SetTexture("_BaseMap",Read<Texture2D>(texture.StartsWith("Assets/")?texture:Poly+"Textures/"+texture));
        if(mode==4)m.SetTexture("_EmissionMap",Read<Texture2D>(Poly+"Textures/"+Mask));
        if(source){
            var b=source.bounds;
            float inv=1/Max(.001f,b.size.y);
            m.SetVector("_YMap",new Vector4(inv,-b.min.y*inv,0,0));
        }else if(inverted)m.SetVector("_YMap",new Vector4(-.77f,0,0,0));
        AssetDatabase.CreateAsset(m,path);
        return m;
    }
    static Mesh Model(string stem)
    {
        if(geometry.TryGetValue(stem,out var m))return m;
        var source=Read<GameObject>(Poly+"Models/SM_Env_"+stem+".fbx");
        var all=source.GetComponentsInChildren<MeshFilter>(true);
        var f=all.FirstOrDefault(q=>q.name.EndsWith("_LOD0",StringComparison.OrdinalIgnoreCase))??all.OrderByDescending(q=>q.sharedMesh.vertexCount).First();
        geometry.Add(stem,f.sharedMesh);
        return f.sharedMesh;
    }
    static Transform Fit(Transform parent,string name,Mesh mesh,Material mat,float span,float inset,V origin=default,bool crown=false)
    {
        Bounds b=mesh.bounds;
        float scale=span/Max(b.size.x,b.size.y,b.size.z,.001f);
        var offset=P(b.center.x,crown?b.max.y:b.min.y,b.center.z);
        var o=SD.Part(parent,name,mesh,mat,origin-offset*scale+V.up*inset).transform;
        o.localScale=V.one*scale;
        return o;
    }
    static void Save(string key,string section,Action<Transform> make,bool shade=false)
    {
        string dir=SD.Dir(PlantRoot+section);
        string name="PF_"+key, path=dir+"/"+name+".prefab";
        var old=AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if(old){prefabs[key]=old;return;}
        var g=SD.Node(name);
        try {
            make(g.transform);
            foreach(var r in g.GetComponentsInChildren<MeshRenderer>(true))
            {
                r.shadowCastingMode=shade?ShadowCastingMode.TwoSided:ShadowCastingMode.Off;
                r.lightProbeUsage=LightProbeUsage.Off;
                r.reflectionProbeUsage=ReflectionProbeUsage.Off;
            }
            SD.StoreMeshes(g,AssetDatabase.GenerateUniqueAssetPath(dir+"/SM_"+key+".asset"));
            var asset=PrefabUtility.SaveAsPrefabAsset(g,path,out var ok);
            if(!ok||!asset)throw new InvalidOperationException(path);
            prefabs.Add(key,asset);
        }finally{Object.DestroyImmediate(g);}
    }
    static void PolySpecies(string key,string source,float span,float inset,int mode,string main,string shade,string light,
                            float emission,float wind,string tex,string section="ForestFloor")
    {
        Save(key,section,p=>{
            var m=Model(source);
            var paint=Paint(key,mode,main,shade,light,emission,wind,tex,m);
            Fit(p,"Synty_"+source,m,paint,span,inset,default,mode==10);
        },mode==5||mode==6||mode==8);
    }
    static void Species()
    {
        string clear="000000",ink="423321";
        PolySpecies("LaceFern","Fern_01",1.84f,-.091f,3,"dcedc9",ink,clear,0,.036f,Fern);
        PolySpecies("BankFern","Fern_03",1.11f,-.049f,3,"cdedd1",ink,clear,0,.039f,Fern);
        PolySpecies(Spore,"Fern_Koru_01",.835f,-.08f,7,"f3ba4b","587034","ff9b24",.74f,.037f,Atlas);
        PolySpecies(Tree,"Fern_Tree_02",4.85f,-.154f,8,"e3f0ae","825839",clear,0,.069f,Fern);
        foreach(int n in new[]{1,3,5,7}){
            int j=n/2;
            PolySpecies(leaves[j],"Undergrowth_Fern_0"+n,1.08f,-.027f,3,j%2==0?"f2e7a1":"d1ebbf",ink,clear,0,.023f,Under);
        }
        PolySpecies(Liana,"Vines_01",2.85f,.134f,10,"6b8a3f","4e4b28",clear,0,.045f,Atlas,"HangingFlowers");
        PolySpecies(Veil,"Vines_02",2.49f,.125f,10,"708849","5b502d",clear,0,.061f,Atlas,"HangingFlowers");
        PolySpecies(Mushroom,"Mushroom_Small_Group_01",.87f,-.021f,4,"ec7924","c49058","ffb43f",1.37f,.009f,Atlas,"GlowMushrooms");
        PolySpecies(Bonnet,"Mushroom_Small_Group_04",.58f,-.018f,4,"f39327","9d7344","ff9435",.85f,.012f,Atlas,"GlowMushrooms");
        PolySpecies("HollowWindfall","Log_02",2.72f,-.29f,5,"ad7850",ink,clear,0,0,Atlas);
        PolySpecies("CrookedWindfall","Log_04",3.82f,-.24f,5,"bb8552",ink,clear,0,0,Atlas);
        PolySpecies("Branch","Branch_02",1.13f,-.065f,5,"b2874c",ink,clear,0,0,Atlas);
        PolySpecies("Roots","Roots_Cluster_01",2.41f,-.195f,5,"a3794f","674627",clear,0,0,Atlas);
        PolySpecies("LowRoots","Roots_Low_01",2.14f,-.114f,5,"af8550","714027",clear,0,0,Atlas);
        PolySpecies(Moss,"Moss_Lumps_01",1.71f,-.155f,6,"7d993a","685342",clear,0,0,"Moss_Enchanted_Texture_01.png");
        PolySpecies(Ledge,"Moss_Lumps_03",1.36f,-.117f,6,"96a544","664f44",clear,0,0,"Moss_Enchanted_Texture_01.png");
        // Existing painted TriForge flower atlases carry leaf, stem and blossom on a single UV set.
        for(int j=2;j<=4;j++)
        {
            int n=j;
            Save("Meadow_0"+n,"GlowFlowers",p=>{
                const string folder="Assets/TriForge Assets/Fantasy Worlds - Forest/";
                var path=AssetDatabase.FindAssets("P_fwOF_Flowers_0"+n+"_A t:Prefab",new[]{folder.TrimEnd('/')}).First();
                var mesh=Read<GameObject>(AssetDatabase.GUIDToAssetPath(path)).GetComponentInChildren<MeshFilter>(true).sharedMesh;
                var m=Paint("Meadow_0"+n,9,n==2?"ffd986":"ffb027","d35816","ffc059",.68f,.022f,
                    folder+"Textures/Foliage/T_fwOF_Flowers_01_BC.png",mesh);
                Fit(p,"MeadowFlower_0"+n,mesh,m,.443f,-.018f);
            });
        }
        Flower(Amber,0); Flower(Tiger,1); Flower(Plume,2); Flower(Drift,3); Flower(Cluster,4);
    }

    // Parametric flower parts. All vertices are in the same local frame to keep motion coherent.
    static void Grid(SD.Shape s,int w,int h,Func<float,float,V> point)
    {
        for(int j=0;j<=h;j++)
        for(int k=0;k<=w;k++){
            float u=(float)k/w,v=(float)j/h;
            int a=s.V(point(u,v),u,v);
            if(j*k>0)s.Q(a-w-2,a-1,a,a-w-1);
        }
    }
    static void Stem(SD.Shape s,Func<float,V> branch,float radius,int cuts=10)
    {
        Grid(s,7,cuts,(u,v)=>{
            var dir=(branch(Min(1,v+.01f))-branch(Max(0,v-.01f))).normalized;
            return branch(v)+Quaternion.FromToRotation(V.up,dir)*Ray(Tau*u)*(radius*(1-.41f*v));
        });
    }
    static void Orb(SD.Shape s,V pos,V up,float r,float height)
    {
        var q=Quaternion.FromToRotation(V.up,up);
        Grid(s,9,5,(u,v)=>pos+q*(Ray(u*Tau)*r*Sin(v*PI)-V.up*height*Cos(v*PI)));
    }
    static void Petal(SD.Shape s,V pos,Quaternion q,float angle,float length,float halfWidth,float arch,float curl)
    {
        V dir=Ray(angle), side=Ray(angle+.5f*PI);
        Grid(s,6,9,(u,v)=>{
            float l=u*2-1;
            float shape=Pow(Max(0,Sin(PI*(.026f+.965f*v))),.68f)*(.58f+.64f*v);
            float width=halfWidth*shape;
            float bend=arch*v+curl*Sin(v*PI)+width*(l*l*.34f+.1f*Sin(angle+v*PI));
            float crease=.02f*length*Sin(4*PI*v+angle)*l;
            V a=dir*(length*v+.012f-width*.1f*l*l)+side*(width*l)+P(0,bend+crease);
            return pos+q*a;
        });
    }
    static void Flower(string key,int style)
    {
        bool hanging=style==3;
        Save(key,hanging?"HangingFlowers":"GlowFlowers",p=>{
            var stem=new SD.Shape();var petals=new SD.Shape();var heart=new SD.Shape();var leaf=new SD.Shape();
            var colours=new[]{"ffb933","ff8a1b","ffe363","ffdf88","ffd25a"};
            var shades=new[]{"d8470c","b52c0a","da750e","dc6223","de530e"};
            var petal=Paint(key,1,colours[style],shades[style],style==1?"ff7914":"ffbc42",hanging?.89f:.70f,.027f,null,null,hanging);
            var pollen=Paint(key+"_Pollen",2,"ffd97a","ef9b24","ffce56",1.56f,.027f,null,null,hanging);
            var stalk=Paint(key+"_Stems",0,"668738","3e562b","000000",0,.027f,null,null,hanging);
            var leavesMat=Paint(key+"_Leaves",0,style%2==0?"679639":"518b46","38512a","000000",0,.027f,null,null,hanging);
            void FlowerHead(V c,V axis,float size,int count,float offset,bool doubleRow)
            {
                Quaternion q=Quaternion.FromToRotation(V.up,axis);
                for(int j=0;j<count;j++)
                {
                    float a=j*Tau/count+offset;
                    Petal(petals,c,q,a,size*(1+.07f*Cos(a*3)),size*(count==5?.53f:.33f),
                        size*(.26f+.13f*Sin(a*2.2f)),size*(.27f+Cos(a)*.04f));
                    if(doubleRow)Petal(petals,c,q,a+PI/count,size*.72f,size*.261f,size*.46f,size*.16f);
                }
                Orb(heart,c+q*P(0,size*.178f),axis,size*.26f,size*.2f);
                for(int j=0;j<5;j++)
                {
                    V tip=q*(Ray(j*Tau/5)*size*.29f+P(0,size*.45f+size*.07f*Sin(j)));
                    Stem(heart,v=>c+tip*v,size*.023f,2);
                    Orb(heart,c+tip,axis,size*.044f,size*.058f);
                }
            }
            if(style==0||style==1||style==4){
                int n=style==4?5:style==0?2:1;
                for(int j=0;j<n;j++)
                {
                    float a=j*2.401f+style*.49f;
                    float height=style==4?.46f+.147f*Cos(a):style==0?.57f-.151f*j:.79f;
                    float spread=style==4?.212f:style==0?.144f:.1f;
                    V Branch(float v)=>Ray(a)*(spread*v*v+.031f*Sin(PI*v))+P(0,height*v);
                    Stem(stem,Branch,.014f);
                    FlowerHead(Branch(1),(P(0,1,-.73f)+Ray(a)*.52f).normalized,
                        style==4?.103f:style==1?.266f:.154f-.032f*j,style==1?10:5,a,style==1);
                    for(int i=0;i<(n>=4?2:4);i++)
                        Petal(leaf,Branch(.22f+i*.133f),Quaternion.identity,a+2.44f*i,.191f-.013f*i,.057f,.11f,.065f);
                }
            }else if(hanging){
                for(int j=0;j<3;j++){
                    float len=1.61f-j*.291f;
                    V Trail(float v)=>P((j-1)*.243f*v+.055f*Sin(v*6+j),-len*v,.105f*Cos(j+v*4));
                    Stem(stem,Trail,.018f,15);
                    for(int i=0;i<11;i++){
                        float t=(i+1)/11f;
                        if(i<5)Petal(leaf,Trail(t),Quaternion.identity,i*2.39f+j,.202f,.066f,-.101f,.036f);
                        else{
                            float angle=i*2.4f+j;
                            V off=Ray(angle)*.088f+P(0,-.052f);
                            V pos=Trail(t);
                            Stem(stem,v=>pos+off*v,.0085f,3);
                            var q=Quaternion.FromToRotation(V.up,off.normalized);
                            for(int k=0;k<4;k++)Petal(petals,pos+off,q,Tau*k/4,.05f,.041f,.112f,.007f);
                            Orb(heart,pos+off+off.normalized*.102f,off.normalized,.024f,.042f);
                        }
                    }
                }
            }else{
                for(int j=0;j<3;j++){
                    float phase=j*2.39f;
                    V Spike(float v)=>P(0,(1.04f-.153f*j)*v)+Ray(phase)*(.201f*v*v);
                    Stem(stem,Spike,.016f,12);
                    for(int k=0;k<16;k++){
                        float a=k*2.4f+phase;
                        float t=k/16f;
                        V pos=Spike(.53f+.47f*t);
                        Petal(petals,pos,Quaternion.identity,a,.102f-.07f*t,.043f,.105f,.022f);
                        Orb(heart,pos+Ray(a)*(.089f-.066f*t)+P(0,.101f),V.up,.018f,.031f);
                    }
                    for(int i=0;i<3;i++)Petal(leaf,Spike(.1f+.14f*i),Quaternion.identity,phase+2.4f*i,.231f,.059f,.172f,.067f);
                }
            }
            SD.Part(p,"Green_Stems",stem.Done("Green_Stems"),stalk);
            SD.Part(p,"Blade_Leaves",leaf.Done("Blade_Leaves"),leavesMat);
            SD.Part(p,"Petal_Corolla",petals.Done("Petal_Corolla"),petal);
            SD.Part(p,"Luminous_Stamens",heart.Done("Luminous_Stamens"),pollen);
            if(!hanging){
                var m=Model("Undergrowth_Fern_0"+new[]{1,3,5,0,7}[style]);
                var green=Paint(key+"_Rosette",3,"e4f5c6","4c7839","000000",0,.011f,Under,m);
                Fit(p,"Basal_Rosette",m,green,style==1?.86f:.706f,-.009f);
            }
        });
    }

    static float Ground(float x,float z)=>terrain.SampleHeight(P(x,0,z))+terrain.transform.position.y;
    static bool Land(float x,float z)=>AmberLand.WaterEdge(x,z)>-.085f&&Ground(x,z)>-.255f;
    static int count;
    static Transform Place(Transform anchor,string key,V pos,float scale,float yaw,string id=null,bool incline=false)
    {
        var g=(GameObject)PrefabUtility.InstantiatePrefab(prefabs[key],anchor);
        count++;
        g.name=id??key+"_"+count.ToString("0000");
        var t=g.transform;
        Quaternion q=Quaternion.Euler(0,yaw,0);
        if(incline){
            var local=pos-terrain.transform.position;
            var data=terrain.terrainData;
            V normal=data.GetInterpolatedNormal(Clamp01(local.x/data.size.x),Clamp01(local.z/data.size.z));
            q=Quaternion.FromToRotation(V.up,V.RotateTowards(V.up,normal,.47f,0))*q;
        }
        t.SetPositionAndRotation(pos,q);t.localScale=V.one*scale;
        PrefabUtility.RecordPrefabInstancePropertyModifications(g);
        PrefabUtility.RecordPrefabInstancePropertyModifications(t);
        return t;
    }

    // Each clump has its own origin and independent, terrain-snapped prefab instances.
    sealed class Stand
    {
        public readonly string prefix;
        public readonly Transform Flowers,Plants,Fungi,Vines,Edge,Foot,Shore;
        int patch;
        bool Allow(float x,float z)
        {
            if(prefix=="D"){
                if(P(x-5.6f,0,z-60).magnitude<14.86f || Abs(z-54)<2.12f || (Abs(x-5.6f)<2&&z<48))return false;
            }
            if(prefix=="A"&&P(x+1.79f,0,z-.47f).magnitude<1.34f)return false;
            if(prefix=="B"&&Abs(x-5.6f)<1.58f&&z>16.1f&&z<22)return false;
            return Land(x,z);
        }
        public Stand(Transform parent,string zone){
            prefix=zone;
            Transform Section(string key)=>Node(parent,zone+"_"+key);
            Flowers=Section("GlowFlowers");
            Plants=Section("FantasyPlants");
            Fungi=Section("GlowMushrooms");
            Vines=Section("HangingVines");
            Edge=zone=="B"?Section("GoddessFlowerClusters"):zone=="C1"?Section("PathFlowers"):
                zone=="D"?Section("PlazaBoundaryFlowers"):Flowers;
            Foot=zone=="B"?Section("StiltHousePlants"):zone=="D"?Section("PlazaFantasyPlants"):Plants;
            Shore=(zone=="B"||zone=="A")?Section("RiverbankPlants"):Plants;
        }
        public void Put(Transform group,string id,float x,float z,float scale,float yaw=-999,bool align=false)
        {
            if(!Allow(x,z))return;
            Place(group,id,P(x,Ground(x,z)-.016f,z),scale,yaw<=-998?Rand(0,360):yaw,null,align);
        }
        public void Bloom(Transform group,float x,float z,float size,int count=4,string primary=Amber,string label=null)
        {
            if(!Allow(x,z)&&label==null)return;
            V p=P(x,Ground(x,z),z);
            var patchRoot=Node(group,prefix+"_"+(label??"PetalBank_"+(++patch).ToString("000")),p);
            bool hero=label=="DrumBank"||label=="PlinthRight";
            Place(patchRoot,primary,p-P(0,.014f),size,hero?5:Rand(-41,41),hero?prefix+"_HeroLily":null);
            float skew=Rand(0,Tau);
            for(int k=0;k<count;k++){
                float angle=skew+2.392f*k;
                float radius=size*(.345f+.126f*k)*Rand(.84f,1.13f);
                float a=x+radius*Cos(angle), b=z+radius*Sin(angle)*.79f;
                var species=k==0?Cluster:k==2&&count>4?Amber:"Meadow_0"+rng.Next(2,5);
                float s=size*Rand(.61f,.96f);
                Put(patchRoot,species,a,b,s,k==0?Rand(-62,62):Rand(0,360));
            }
            if(count>=4){
                Put(patchRoot,leaves[patch%4],x+size*.35f,z+.24f*size,size*.85f,Rand(0,360),true);
                Put(patchRoot,"BankFern",x-size*.49f,z+size*.344f,size*.86f,Rand(0,360),true);
            }
        }
        public void Grove(Transform group,float x,float z,float s,bool tall=false,bool bare=false)
        {
            if(!Allow(x,z))return;
            var clump=Node(group,prefix+"_Understory_"+(++patch).ToString("000"),P(x,Ground(x,z),z));
            if(tall)Put(clump,Tree,x,z,s*Rand(.8f,1.28f));
            Put(clump,patch%2==0?Ledge:Moss,x-.45f*s,z+.21f*s,s*.95f,Rand(0,360),true);
            Put(clump,"LaceFern",x+.28f*s,z,s*Rand(.78f,1.32f),Rand(0,360),true);
            Put(clump,leaves[rng.Next(4)],x+.19f*s,z-.43f*s,s*.95f,Rand(0,360),true);
            if(bare)return;
            Put(clump,Spore,x+.104f*s,z-.341f*s,s*.91f,Rand(-42,62));
            if(patch%2==0)Put(clump,Spore,x+.33f*s,z-.47f*s,s*.63f,Rand(-42,62));
            if(patch%3==0)Put(clump,"Branch",x+.78f*s,z-.34f*s,s*1.03f,Rand(-90,50),true);
            if(tall)Put(clump,patch%2==0?"Roots":"LowRoots",x-.15f*s,z-.33f*s,s,54,true);
        }
        public void Drip(float x,float y,float z,float s,bool back=false)
        {
            V p=P(x,y,z);
            var g=Node(Vines,prefix+"_VineCrown_"+(++patch).ToString("00"),p);
            Place(g,back?Veil:Liana,p,s,back?32:8);
            Place(g,Drift,p+P(-.167f*s,-.416f*s,-.05f*s),1.07f*s,17);
            Place(g,Drift,p+P(.22f*s,-.028f*s,-.11f*s),.85f*s,-16);
        }
        public void Shade(float x,float z,float s){
            if(!Allow(x,z))return;
            var g=Node(Fungi,prefix+"_FungiBed_"+(++patch).ToString("00"),P(x,Ground(x,z),z));
            Put(g,patch%2==0?Bonnet:Mushroom,x,z,s,Rand(-55,70));
            Put(g,patch%2==0?Mushroom:Bonnet,x+.324f*s,z-.254f*s,s*.576f,34);
            Put(g,leaves[patch%4],x-.285f*s,z+.12f*s,s*.82f,Rand(0,360),true);
        }
        public void Driftwood(float x,float z,float yaw,float s=1){
            Put(Plants,patch%2==0?"HollowWindfall":"CrookedWindfall",x,z,s,yaw,true);
            Shade(x+.13f*s,z-.7f*s,.89f*s);
            Grove(Plants,x-.94f*s,z+.16f*s,s*.74f,false,true);
        }
    }

    static void Opening(Stand a)
    {
        a.Bloom(a.Flowers,-3.19f,-1.48f,1.06f,5,Tiger,"DrumBank");
        a.Bloom(a.Flowers,-2.66f,-2.47f,.82f,4,Amber);
        a.Bloom(a.Flowers,-3.68f,.45f,1.12f,3,Plume);
        a.Bloom(a.Flowers,-.18f,-.27f,.79f,3,Amber);
        a.Bloom(a.Flowers,-.62f,-1.05f,.74f,3,Cluster);
        a.Bloom(a.Flowers,-3.91f,1.63f,1.27f,4,Tiger);
        a.Bloom(a.Flowers,2.68f,-2.83f,1.08f,5,Tiger);
        a.Bloom(a.Flowers,3.56f,-1.24f,1.14f,4,Plume);
        a.Bloom(a.Flowers,3.9f,.45f,1.02f,3,Cluster);
        a.Shade(-3.71f,-1.01f,1.05f);a.Shade(3.41f,-2.05f,.89f);
        a.Grove(a.Plants,-4.235f,-.14f,1.19f);
        a.Grove(a.Plants,3.36f,-1.87f,.85f);
        a.Grove(a.Plants,5.16f,.28f,1.19f);
        a.Grove(a.Plants,-4.84f,4.3f,1.33f,true);
        a.Grove(a.Plants,6.94f,2.66f,1.04f,true);
        a.Driftwood(-4.71f,2.27f,74,.92f);a.Driftwood(5.89f,1.48f,43,.92f);
        a.Drip(-4.86f,5.64f,1.47f,1.21f);a.Drip(5.15f,5.61f,.76f,1.31f,true);
        // Trace both banks of the old rain channel by its signed distance. Pick landward samples.
        for(int i=0;i<17;i++)
        {
            float z=-2.3f+i*.88f;
            for(int j=0;j<2;j++){
                if((i+j)%4==1)continue;
                float sign=j==0?-1:1;
                for(float x=-8;x<10;x+=.14f){
                    if(AmberLand.WaterEdge(x,z)>0 || AmberLand.WaterEdge(x+sign*.16f,z)<0)continue;
                    float px=x+sign*Rand(.21f,.58f);
                    if(z<1.25f&&j==0&&px<-.69f)break;
                    if((i+j)%3==0)a.Bloom(a.Shore,px,z,Rand(.67f,1.03f),2,i%2==0?Amber:Cluster);
                    else a.Put(a.Shore,i%3==1?"BankFern":leaves[rng.Next(4)],px,z,Rand(.56f,1.06f),Rand(0,360),true);
                    break;
                }
            }
        }
        for(int i=0;i<10;i++){
            float x=7.2f+i*1.86f,z=i%2==0?-1.09f:-7.13f;
            a.Grove(a.Plants,x,z,Rand(.7f,1.41f),i==0||i==6);
            if(i%3!=1)a.Bloom(a.Flowers,x-.47f,z+(i%2==0?-1:1),Rand(.86f,1.27f),4,i%2==0?Amber:Plume);
        }
        a.Shade(14.1f,-1.94f,.98f);
    }

    static void Goddess(Stand b)
    {
        b.Bloom(b.Edge,18.05f,20.96f,1.07f,5,Tiger,"PlinthRight");
        b.Bloom(b.Edge,13.43f,21.14f,1.37f,5,Plume,"PlinthLeft");
        b.Bloom(b.Edge,14.62f,20.93f,.84f,3,Amber);
        b.Bloom(b.Edge,16.8f,21.01f,.76f,3,Cluster);
        b.Bloom(b.Edge,18.88f,21.84f,1.31f,5,Plume);
        b.Bloom(b.Edge,12.4f,20.3f,.98f,4,Tiger);
        b.Shade(13.58f,20.76f,.78f);
        b.Grove(b.Edge,19.21f,22.69f,1.54f,true);
        b.Grove(b.Edge,12.78f,22.57f,1.09f);
        b.Grove(b.Edge,18.56f,20.69f,.98f);
        b.Grove(b.Edge,20.13f,18.36f,1.42f,true);
        b.Drip(1.42f,6.29f,19.42f,.87f);
        b.Drip(11.42f,6.34f,19.23f,.83f,true);
        b.Drip(-1.07f,6.31f,21.79f,1.19f,true);
        b.Grove(b.Foot,-.21f,19.74f,1.25f);
        b.Grove(b.Foot,2.77f,20.05f,.9f);b.Grove(b.Foot,10.51f,19.94f,.79f);
        b.Shade(3.38f,19.02f,.94f);
        b.Shade(10.99f,19.78f,.96f);
        b.Bloom(b.Foot,1.12f,19.18f,1.07f,4,Plume);
        b.Bloom(b.Foot,3.64f,18.73f,.88f,4,Amber);
        b.Bloom(b.Foot,7.33f,18.98f,.93f,4,Cluster);
        b.Bloom(b.Foot,9.62f,19.09f,1.03f,5,Tiger);
        b.Bloom(b.Foot,11.23f,19.5f,.77f,3,Amber);
        b.Bloom(b.Flowers,7.95f,16.31f,.84f,3,Amber);
        b.Bloom(b.Flowers,10.68f,16.23f,1.05f,5,Plume);
        b.Bloom(b.Flowers,13.52f,17.18f,1.05f,4,Tiger);
        b.Grove(b.Plants,11.42f,16.94f,.98f);
        b.Grove(b.Plants,3.46f,16.79f,.92f);
        b.Grove(b.Plants,-3.27f,20.47f,1.42f,true);
        b.Grove(b.Plants,-2.31f,18.46f,1.2f);
        b.Bloom(b.Flowers,-2.83f,20.16f,1.25f,4,Tiger);
        b.Bloom(b.Flowers,-.19f,20.16f,1.18f,4,Plume);
        b.Driftwood(.73f,17.59f,57,.83f);
        b.Driftwood(14.68f,13.55f,37,.98f);
        b.Grove(b.Plants,12.45f,10.45f,1.31f);
        b.Grove(b.Plants,2.19f,9.82f,1.28f);
        b.Bloom(b.Flowers,11.82f,9.89f,1.08f,5,Tiger);
        b.Bloom(b.Flowers,3.22f,10.63f,1.12f,6,Tiger);
        b.Bloom(b.Flowers,3.99f,10.12f,.91f,3,Amber);
        b.Bloom(b.Flowers,12.73f,10.71f,1.07f,4,Plume);
        b.Shade(2.34f,10.42f,.78f);
        // Complement the creek with low, irregular ribbons and occasional taller plumes.
        for(int i=0;i<15;i++){
            float x=-.35f+i*.884f,z=16.12f-.417f*x;
            for(int side=-1;side<=1;side+=2){
                float pos=z;
                while(AmberLand.WaterEdge(x,pos)<Rand(.16f,.48f)&&Abs(z-pos)<3.7f)pos+=side*.126f;
                if((i+side)%4==0)b.Bloom(b.Shore,x,pos,Rand(.72f,1.09f),3,i%3==0?Plume:Cluster);
                else if((i+side)%4==1)b.Grove(b.Shore,x,pos,Rand(.61f,.92f),false,true);
                else b.Put(b.Shore,leaves[rng.Next(4)],x,pos,Rand(.73f,1.14f),Rand(0,360),true);
            }
        }
        for(int i=0;i<8;i++){
            var marker=GameObject.Find("Trail_"+(2+i*2).ToString("00"));
            if(!marker)continue;
            V path=marker.transform.position;
            float offset=i%2==0?2.1f:-2.1f;
            b.Bloom(b.Flowers,path.x+offset,path.z,.82f,3,i%2==0?Cluster:Amber);
            if(i%3==0)b.Grove(b.Plants,path.x-offset,path.z,1.2f,true);
        }
    }
    static void Exhibits(Stand c,bool workshop)
    {
        float cx=workshop?54:32;
        for(int sign=-1;sign<=1;sign+=2){
            for(int j=0;j<5;j++){
                float z=-5+3.21f*j;
                float x=cx+sign*((workshop?8.24f:5.93f)+Rand(-.43f,.63f));
                c.Grove(c.Foot,x,z,Rand(.91f,1.44f),j>=3);
                if(j%2==0)c.Bloom(c.Edge,x-sign*.88f,z-.56f,workshop?.82f:1.02f,3,j==2?Plume:Cluster);
            }
            float x0=cx+sign*(workshop?6.21f:3.86f);
            c.Bloom(c.Edge,x0,workshop?-2.21f:-2.1f,workshop?.89f:.86f,4,Amber);
            c.Bloom(c.Edge,x0+sign*.72f,-1.22f,.86f,3,workshop?Cluster:Tiger);
            c.Shade(cx+sign*(workshop?7.7f:4.58f),-.37f,.84f);
            float xt=cx+sign*(workshop?9.4f:8.6f);
            c.Put(c.Plants,Tree,xt,9.8f,1.53f);
            c.Drip(xt,Ground(xt,9.8f)+5.82f,9.8f,1.15f,sign>0);
        }
        if(!workshop){
            for(int k=0;k<6;k++){
                float x=27.35f+k*1.85f;
                c.Bloom(c.Edge,x,2.16f+Rand(-.61f,.9f),.78f,3,k%2==0?Cluster:Amber);
                c.Grove(c.Plants,x,3.69f+Rand(-.61f,.9f),.87f,false,true);
            }
            for(int k=0;k<5;k++){
                float x=38.8f+k*1.64f;
                c.Bloom(c.Edge,x,k%2==0?-2.31f:-8.11f,.93f,3,k%2==0?Tiger:Amber);
            }
        }else c.Driftwood(61.58f,2.98f,37,.91f);
    }
    static void Plaza(Stand d)
    {
        for(int j=0;j<37;j++){
            float a=(j+Rand(-.31f,.29f))*Tau/37;
            V v=Ray(a);
            V p=P(5.6f,0,60)+v*Rand(15.3f,16.3f);
            if(Abs(p.z-54)<2.21f||(p.z<48&&Abs(p.x-5.6f)<2.4f))continue;
            var tree=p+v*Rand(1.11f,2.31f);
            d.Grove(d.Foot,tree.x,tree.z,Rand(1.31f,1.96f),j%3!=1&&j%4!=0);
            if(j%3!=1)d.Bloom(d.Edge,p.x,p.z,Rand(1.16f,1.65f),5,j%2==0?Plume:Tiger);
            else d.Bloom(d.Edge,p.x,p.z,1.1f,2,Cluster);
            if(j%5==0)d.Shade(tree.x-.72f,tree.z-.38f,1.35f);
            if(j%4==0){
                d.Put(d.Plants,Tree,tree.x,tree.z,1.47f);
                d.Drip(tree.x,Ground(tree.x,tree.z)+5.69f,tree.z,1.31f,true);
            }
        }
    }

    public static void Build()
    {
        Shader.SetGlobalFloat("_SDGlow",1);Shader.SetGlobalFloat("_SDBreeze",1);Shader.SetGlobalFloat("_SDMotion",1);
        terrain=Terrain.activeTerrain;
        if(!terrain)throw new InvalidOperationException("AmberGrove requires the active Sun Drum Terrain");
        count=0;prefabs.Clear();geometry.Clear();
        Species();
        for(int i=0;i<region.Length;i++){
            var regionRoot=GameObject.Find(region[i]);
            if(!regionRoot)throw new InvalidOperationException("Missing area: "+region[i]);
            string name=shortNames[i]+"_FantasyEnvironment";
            if(regionRoot.transform.Find(name))continue; // Preserve hand edits.
            rng=new System.Random(2969+i*31);
            var p=Node(regionRoot.transform,name);
            var s=new Stand(p,shortNames[i]);
            switch(i){
                case 0:Opening(s);break;
                case 1:Goddess(s);break;
                case 2:Exhibits(s,false);break;
                case 3:Exhibits(s,true);break;
                case 4:Plaza(s);break;
            }
        }
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(terrain.gameObject.scene);
        AssetDatabase.SaveAssets();
        Debug.Log("AmberGrove complete | "+prefabs.Count+" species, "+count+" new instances, "+geometry.Count+" Polygon meshes.");
    }
}
