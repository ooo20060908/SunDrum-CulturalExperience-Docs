using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using static SD;
using V=UnityEngine.Vector3;
using Obj=UnityEngine.Object;

/// <summary>
/// One-time edit to the original world. The active sculpt and the untouched
/// source TerrainData are separate assets. All distances are world metres.
/// </summary>
public static class AmberLand
{
    const string Directory=SD.Root+"ArtEnhancement/Terrain";
    const float Water=-.262f,HouseLevel=1.85f,StoneLevel=2.55f;
    static Terrain ground;
    static TerrainData original,sculpt;
    static V origin,span;
    static System.Random rng;
    static readonly Dictionary<string,GameObject> stoneSources=new Dictionary<string,GameObject>();
    static float R(float a,float b)=>Lerp(a,b,(float)rng.NextDouble());
    static float S(float a,float b,float x)=>SmoothStep(0,1,InverseLerp(a,b,x));
    static float Len(float x,float z)=>Sqrt(x*x+z*z);
    static float Dist(float x,float z,float cx,float cz)=>Len(x-cx,z-cz);
    static float Hill(float x,float z,float cx,float cz,float w,float d)=>S(1,0,Len((x-cx)/w,(z-cz)/d));
    static float BoxMask(float x,float z,float cx,float cz,float w,float d,float falloff)
        =>S(falloff,0,Max(Abs(x-cx)-w,Abs(z-cz)-d));
    static float Deflect(float z)=>2.6f*S(16.9f,21,z)*S(26.4f,22.7f,z);
    static float Flow(float z)=>1.95f-Deflect(z)+1.72f*Sin(.36f*z+.42f)+1.3f*Sin(z*.67f-.6f)-9*S(4,17,z)+6*S(-3,-11,z)-19*S(23,44,z);
    static float Width(float z)=>1.68f+.4f*Sin(z*.34f)+.22f*Cos(z*.62f);
    static float Trail(float z)=>5.6f+6*Sin((z-26)*.163f);
    static float Lane(float x)=>-3.75f-.84f*Sin(x*.33f);
    static float PathZ(float x)=>17.56f-.42f*Sin((x-5.6f)*.52f)+2.35f*S(9,16,x);
    static float Route(float x,float z)=>Abs(z-PathZ(x))+Max(0,Max(5.25f-x,x-16));
    static float PathY(float x)=>Lerp(HouseLevel,StoneLevel,S(7.3f,14.75f,x));
    static float MainEdge(float x,float z)=>Abs(x-Flow(z))-.953f*Width(z);

    // X, Z, half width. A broad turn in front of the longhouse returns to the old stream.
    static readonly V[] Bend={
        new V(-1.53f,20.25f,1.08f), new V(-1.49f,18.65f,1.43f), new V(-.13f,16.06f,1.08f),
        new V(3.97f,14.16f,1.17f), new V(8.52f,12.60f,1.26f), new V(10.99f,10.92f,1.33f),
        new V(10.34f,9.65f,1.04f),new V(7.95f,8.81f,.986f),new V(4.14f,7.65f,.92f),
        new V(1.07f,6.45f,.95f),new V(.95f,6.32f,.74f)
    };
    static readonly List<V> spine=new List<V>();
    static readonly List<float> stations=new List<float>();
    static void PrepareCurve(){
        if(spine.Count!=0)return;
        for(int i=0;i<Bend.Length-1;i++){
            V a=Bend[Max(i-1,0)],b=Bend[i],c=Bend[i+1],d=Bend[Min(i+2,Bend.Length-1)];
            for(int j=0;j<9;j++){
                float t=j/9f;
                spine.Add(.5f*(2*b+t*((-a+c)+t*((2*a-5*b+4*c-d)+t*(-a+3*b-3*c+d)))));
            }
        }
        spine.Add(Bend[Bend.Length-1]);stations.Add(0);
        for(int i=1;i<spine.Count;i++){
            V v=spine[i]-spine[i-1];stations.Add(stations[i-1]+Len(v.x,v.y));
        }
    }
    static float Branch(float x,float z,out float u,out float v){
        u=.5f;v=0;
        if(x< -6||x>16||z<2||z>25)return 80;
        PrepareCurve();float nearest=10000;
        for(int i=1;i<spine.Count;i++){
            V a=spine[i-1],d=spine[i]-a;
            float dx=x-a.x,dz=z-a.y;
            if(Abs(dx)>5.4f||Abs(dz)>5.4f)continue;
            float t=Clamp01((dx*d.x+dz*d.y)/(d.x*d.x+d.y*d.y));
            float l=dx-d.x*t,k=dz-d.y*t;
            float dist=l*l+k*k;
            if(dist>=nearest)continue;
            nearest=dist;
            float r=a.z+t*d.z;
            u=Clamp01(.5f+.5f*(-d.y*l+d.x*k)/(r*Len(d.x,d.y)));
            v=Lerp(stations[i-1],stations[i],t);
        }
        if(nearest>9900)return 80;
        // A symmetric signed distance in metres, including rounded end caps.
        int index=stations.BinarySearch(v);
        if(index<0)index=~index;
        index=Clamp(index,1,spine.Count-1);
        float radius=Lerp(spine[index-1].z,spine[index].z,InverseLerp(stations[index-1],stations[index],v));
        return Sqrt(nearest)-radius;
    }
    static float Branch(float x,float z)=>Branch(x,z,out _,out _);
    public static float WaterEdge(float x,float z){
        float cascade=Max(Abs(x+1.78f)-1.13f,Abs(z-22.74f)-2.38f);
        return Min(cascade,Min(MainEdge(x,z),Branch(x,z)));
    }
    static float Sample(TerrainData td,float x,float z)=>origin.y+td.GetInterpolatedHeight((x-origin.x)/span.x,(z-origin.z)/span.z);
    public static float Height(float x,float z)=>Sample(sculpt,x,z);
    static float Sculpt(float x,float z,float h){
        // Move the upper reach around the spring cliff without disturbing the opening.
        float diversion=Deflect(z);
        if(diversion>.0001f)h=Lerp(h,Sample(original,x+diversion,z),S(5.5f,3.05f,Abs(x-Flow(z)-.5f*diversion)));
        float n=PerlinNoise(31+x*.061f,63+z*.061f),f=PerlinNoise(38+x*.31f,z*.31f+27);
        float grit=f-.5f;
        float rough=.12f*Sin(.9f*x+.33f*z)+.16f*Sin(.63f*z-.17f*x)+.45f*grit;
        float edge=S(39,77,Max(Abs(x-22),Abs(z-31)));
        float rise=edge*(4.6f+10.3f*n+rough);
        // The ridge behind the roof screens the plaza, which retains its original datum.
        rise+=Hill(x,z,-3,37,18,10)*6.55f+Hill(x,z,20,36,13,12)*8.85f;
        rise+=Hill(x,z,-16,7,12,17)*6.6f+Hill(x,z,-8.8f,-2,5.85f,11)*2.1f;
        rise+=Hill(x,z,18.8f,8.85f,8.1f,7.49f)*2.8f+Hill(x,z,9.8f,-11.1f,8.24f,5.5f)*3.1f;
        rise+=Hill(x,z,23.4f,24,9,10)*5.25f+Hill(x,z,35.6f,17,9,10)*6.35f;
        rise+=Hill(x,z,47,13.4f,8,9)*4.15f+Hill(x,z,61,18,12,9)*5.42f+Hill(x,z,70,3.8f,9,13)*4.7f;
        rise+=Hill(x,z,31,-15.4f,10,7.2f)*3.95f+Hill(x,z,54,-19.4f,12,8.7f)*5.03f;
        float r=Dist(x,z,5.6f,60);
        rise+=S(15,21,r)*S(29,21,r)*(1.2f+4.2f*n+1.1f*Sin(.21f*z+.31f*x));
        float relief=(rise+(1.42f*n+rough))*S(3.2f,10,Dist(x,z,-1.8f,.47f));
        float keep=Max(BoxMask(x,z,30.5f,-2,13.95f,4.4f,4.2f),BoxMask(x,z,54,2.8f,7.9f,5.22f,4.6f));
        keep=Max(keep,BoxMask(x,z,32,-7,4.2f,2.9f,4.1f));
        keep=Max(keep,BoxMask(x,z,54,-9.25f,5.3f,4.1f,3.1f));
        keep=Max(keep,S(3.85f,.94f,Abs(z-Lane(x)))*S(64,53,x)*S(-6,3,x));
        keep=Max(keep,BoxMask(x,z,3.37f,-.58f,3.7f,6.3f,4.51f));
        keep=Max(keep,BoxMask(x,z,8,-4,5.2f,2.3f,3.84f));
        keep=Max(keep,S(18.85f,15.27f,r));
        keep=Max(keep,BoxMask(x,z,5.6f,43,2.85f,3.56f,2.6f));
        keep=Max(keep,BoxMask(x,z,5.6f,54,23,.96f,2.61f));
        keep=Max(keep,S(5.25f,1.15f,Abs(x-Trail(z)))*S(24,30,z)*S(52,45,z));
        keep=Max(keep,S(3.3f,.58f,MainEdge(x,z)));
        float y=h+(1-keep)*relief;
        // Maintain a graded landing for the two off-plaza entrances, and keep
        // the B-D trail clear where it crosses the southern edge of the ring.
        y=Lerp(y,1.20f,BoxMask(x,z,5.6f,54,17.72f,2.09f,2.85f));
        y=Lerp(y,1.20f,BoxMask(x,z,5.6f,44.28f,2.72f,2.37f,2.21f));
        y=Lerp(y,.48f+.16f*rough,BoxMask(x,z,6.2f,11.2f,6.33f,3.7f,3.5f));
        float terrace=BoxMask(x,z,5.6f,24,6.12f,4.12f,4.05f);
        y=Lerp(y,HouseLevel,terrace);
        y=Lerp(y,HouseLevel,BoxMask(x,z,5.6f,18.94f,1.37f,1.76f,1.91f));
        float shelf=Len((x-15.88f)/3.54f,(z-22.7f)/2.47f);
        y=Lerp(y,StoneLevel,S(2.1f,1,shelf));
        y=Lerp(y,PathY(x),S(2.14f,.72f,Route(x,z)));
        // Stone stair and abutments; match the landings before cutting the channel.
        float stairY=Lerp(.46f,HouseLevel,Clamp01((z-15.42f)/2.12f));
        y=Lerp(y,stairY,BoxMask(x,z,5.6f,16.59f,.84f,1.39f,.84f));
        y=Lerp(y,.217f,BoxMask(x,z,5.6f,11.06f,.82f,.45f,1));
        float bank=Branch(x,z);
        y=Lerp(y,.08f+.17f*grit,S(1.2f,.04f,bank));
        y=Lerp(y,-.97f+.13f*f,S(.24f,-.37f,bank));
        // The spring emerges from a separate upper shelf; its lip is set back behind the sheet.
        float plateau=BoxMask(x,z,-2.04f,24.05f,1.2f,1.12f,1.06f);
        y=Lerp(y,3.86f+.24f*grit,plateau);
        y=Lerp(y,4.69f+rough,Hill(x,z,-2.26f,26.46f,2.49f,3.54f));
        float face=S(1.42f,.84f,Abs(x+1.81f))*S(19.82f,20.63f,z)*S(23.09f,22.62f,z);
        y=Lerp(y,Lerp(-.77f,3.82f,S(20.75f,22.80f,z)),face);
        // Last constraint protects every footing, especially the one next to the spring.
        y=Lerp(y,HouseLevel,BoxMask(x,z,5.6f,24,5.91f,3.78f,.42f));
        y=Lerp(y,h,S(.4f,-.04f,MainEdge(x,z))*S(-.03f,.64f,bank));
        return Clamp(y,origin.y+.15f,origin.y+span.y-.38f);
    }
    static void Paint(TerrainData td){
        int n=td.alphamapResolution;float[,,] weights=original.GetAlphamaps(0,0,n,n);
        if(weights.GetLength(2)!=5)return;
        for(int j=0;j<n;j++)for(int i=0;i<n;i++){
            float x=origin.x+span.x*(i+.5f)/n,z=origin.z+span.z*(j+.5f)/n;
            float n0=PerlinNoise(x*.52f+36,z*.52f+82);
            void Mix(int index,float t){
                for(int k=0;k<5;k++)weights[j,i,k]*=1-t;
                weights[j,i,index]+=t;
            }
            float slope=td.GetSteepness((i+.5f)/n,(j+.5f)/n);
            Mix(4,.46f*S(21,54,slope));
            Mix(2,.57f*S(49,22,slope)*S(.45f,.81f,n0)*S(15,16,Dist(x,z,5.6f,60)));
            float path=Min(Route(x,z),Abs(x-5.6f)+Max(0,Max(z-18,11.2f-z)));
            Mix(3,.94f*S(1.44f,.45f,path+n0*.45f));
            Mix(4,.85f*S(1.15f,.31f,Len((x-15.88f)/3.25f,(z-22.7f)/2.27f)));
            Mix(4,S(.89f,.11f,WaterEdge(x,z)+.36f*(n0-.5f)));
        }
        td.SetAlphamaps(0,0,weights);td.SetBaseMapDirty();
    }
    static void UpgradeTerrain(){
        string path=Directory+"/TD_AmberRidges.asset";
        original=ground.terrainData;origin=ground.transform.position;span=original.size;
        if(AssetDatabase.GetAssetPath(original)==path)throw new InvalidOperationException("Please use the original terrain as sculpt source.");
        sculpt=AssetDatabase.LoadAssetAtPath<TerrainData>(path);
        if(!sculpt){
            if(!AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(original),path))throw new Exception("Cannot copy terrain.");
            sculpt=AssetDatabase.LoadAssetAtPath<TerrainData>(path);
        }
        int n=original.heightmapResolution;
        float[,] heights=original.GetHeights(0,0,n,n);
        for(int j=0;j<n;j++)for(int i=0;i<n;i++){
            float x=origin.x+i*span.x/(n-1),z=origin.z+j*span.z/(n-1);
            float h=Sculpt(x,z,origin.y+heights[j,i]*span.y);
            heights[j,i]=(h-origin.y)/span.y;
        }
        sculpt.SetHeights(0,0,heights);Paint(sculpt);EditorUtility.SetDirty(sculpt);
        ground.terrainData=sculpt;ground.heightmapPixelError=1;ground.basemapDistance=155;
        var collider=ground.GetComponent<TerrainCollider>();
        if(collider){collider.terrainData=sculpt;EditorUtility.SetDirty(collider);}
        ground.Flush();EditorUtility.SetDirty(ground);
    }
    // Only replace generated meshes with the same stable key. A scene already
    // carrying the edit marker is left alone by Build, including hand edits.
    static Mesh SaveMesh(Mesh mesh,string key){
        string path=Directory+"/SM_"+key+".asset";
        mesh.name="SM_"+key;
        Mesh saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(!saved){AssetDatabase.CreateAsset(mesh,path);return mesh;}
        EditorUtility.CopySerialized(mesh,saved);EditorUtility.SetDirty(saved);Obj.DestroyImmediate(mesh);
        return saved;
    }
    static Transform Group(Transform p,string id)=>Node(id,p).transform;
    static void WaterMesh(Transform g,string id,Shape q,Material m){
        var go=Part(g,id,SaveMesh(q.Done(id),id),m);
        go.layer=4;var r=go.GetComponent<MeshRenderer>();
        r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=true;
    }
    static void Hydrology(Transform root,Material river,Material falls){
        Transform old=root.Find("River_ShallowChannel");
        if(old)old.gameObject.SetActive(false);
        var springs=Group(root,"AmberHydrology");
        var main=new Shape();float distance=0;V prior=V.zero;
        const int rows=900,cols=8;
        for(int j=0;j<=rows;j++){
            float z=origin.z+span.z*(1-(float)j/rows),x=Flow(z);
            V here=new V(x,Water,z);
            if(j!=0)distance+=V.Distance(prior,here);prior=here;
            for(int i=0;i<=cols;i++){
                float u=(float)i/cols;
                int k=main.V(here+V.right*((2*u-1)*Width(z)*1.153f),u,distance);
                if(i!=0&&j!=0)main.Q(k-cols-2,k-cols-1,k,k-1);
            }
        }
        WaterMesh(springs,"River_MainReach",main,river);
        // A grid rather than a swept strip keeps the tight oxbow from folding over itself.
        var bend=new Shape();const float step=.128f;
        const int nx=145,nz=141;int[,] key=new int[nz+1,nx+1];
        for(int j=0;j<=nz;j++)for(int i=0;i<=nx;i++){
            float x=-4.2f+i*step,z=22.63f-j*step;
            float d=Branch(x,z,out float u,out float v);
            if(d>.46f || MainEdge(x,z)<-.14f){key[j,i]=-1;continue;}
            key[j,i]=bend.V(new V(x,Water-.004f,z),u,v);
            if(i==0||j==0)continue;
            int a=key[j-1,i-1],b=key[j-1,i],c=key[j,i],e=key[j,i-1];
            if(a>=0&&b>=0&&e>=0)bend.Q(a,b,c,e);
        }
        WaterMesh(springs,"B_RiverBend",bend,river);
        // One continuous spring falling into a pool, plus a separate smaller strand.
        var pool=new Shape();
        const int cross=19;
        for(int j=0;j<=26;j++){
            float t=j/26f;
            for(int i=0;i<=cross;i++){
                float u=(float)i/cross;
                int k=pool.V(new V(-1.9f+(2*u-1)*Lerp(1.1f,.904f,t),3.94f,Lerp(25.88f,22.90f,t)),u,t*2.98f);
                if(i*j!=0)pool.Q(k-cross-2,k-cross-1,k,k-1);
            }
        }
        WaterMesh(springs,"B_Spring",pool,river);
        for(int s=0;s<2;s++){
            var sheet=new Shape();float arc=0;
            const int panel=24;
            for(int j=0;j<=54;j++){
                float t=j/54f;
                V center=new V(-1.90f+.37f*S(0,1,t),3.94f-4.375f*t*t,22.91f-2.70f*t);
                if(j!=0)arc+=V.Distance(center,prior);prior=center;
                for(int i=0;i<=panel;i++){
                    float u=(float)i/panel;
                    float phase=19*u+5*t;
                    float w=s==0?.9f-.17f*Sin(PI*t)+.071f*Sin(t*15)*t:.152f+.09f*t;
                    float jitter=.046f*Sin(phase)+.033f*Sin(u*59-9*t);
                    float offset=s==0?0f:-1.05f+.075f*Sin(t*13);
                    V p=center+new V((2*u-1)*w+offset+t*.064f*Sin(t*12),t*jitter*.54f,t*jitter);
                    int k=sheet.V(p,u,arc);
                    if(j*i!=0)sheet.Q(k-panel-2,k-panel-1,k,k-1);
                }
            }
            WaterMesh(springs,s==0?"B_Cascade":"B_Cascade_Side",sheet,falls);
        }
    }
    static void Shift(Transform t,V delta){
        if(delta.sqrMagnitude<.00000025f)return;
        t.position+=delta;EditorUtility.SetDirty(t);
        if(PrefabUtility.IsPartOfPrefabInstance(t))PrefabUtility.RecordPrefabInstancePropertyModifications(t);
    }
    static bool IsGarden(Transform t){
        for(var p=t.parent;p;p=p.parent){
            string n=p.name;
            if(n=="DistantForest"||n=="BackgroundRocks"||n=="D_BoundaryTrees"||n.EndsWith("_Trees")||n.EndsWith("_GroundDetails")||n.EndsWith("_Plants")||n.EndsWith("_Rocks"))return true;
        }
        return false;
    }
    static int Settle(){
        int number=0;
        // Delta preserves authored vertical offsets: trunk depth, root placement,
        // hanging vine clearance and the tilt of individual meshes.
        foreach(var tr in Obj.FindObjectsOfType<Transform>()){
            string root=tr.root.name;
            if(root!="01_SharedEnvironment"&&root!="02_Area_A_Opening"&&root!="03_Area_B_Goddess"
                &&root!="04_Area_C1_Culture"&&root!="05_Area_C2_DrumWorkshop"&&root!="06_Area_D_RitualPlaza")continue;
            string id=tr.name;
            if(id=="B_Path_To_Plaza"||id=="B_Water"){
                V a=tr.position;
                float target=id=="B_Water"?Water:Height(a.x,a.z);
                Shift(tr,V.up*(target-Sample(original,a.x,a.z)));continue;
            }
            if(id=="B_StiltHouse_01"){Shift(tr,V.up*(HouseLevel-1.28f));continue;}
            if(id=="B_GoddessStatue_01"||id=="Goddess_FocusPoint"||id=="Goddess_TransformCenter"){
                Shift(tr,V.up*(StoneLevel-1.28f));continue;
            }
            if(!IsGarden(tr)||!PrefabUtility.IsOutermostPrefabInstanceRoot(tr.gameObject))continue;
            V p=tr.position;float x=p.x,z=p.z,offset=p.y-Sample(original,x,z);
            bool rock=id.Contains("Rock")||id.Contains("Pebble")||id.Contains("Shore");
            bool hanging=id.Contains("_Vine");
            if(x<0 && x>-8 && z>16 && z<27 && Abs(x-Flow(z)-Deflect(z))<3.42f)x-=Deflect(z);
            if(id.Contains("Palm")&&Dist(x,z,-2.4f,19)<.9f){x=-4.31f;z=20.24f;}
            if(x>-4.65f&&x<17.9f&&z>6&&z<25.52f){
                // Move existing plants off the new flood bed, stairs and footpath.
                if(!rock && !hanging){
                    float q=WaterEdge(x,z);
                    if(q<.09f){
                        float u=WaterEdge(x+.045f,z)-WaterEdge(x-.045f,z);
                        float v=WaterEdge(x,z+.045f)-WaterEdge(x,z-.045f);
                        float d=Max(.0001f,Len(u,v));float push=.3f-q;
                        x+=u/d*push;z+=v/d*push;
                    }
                }
                if(z>10.53f&&z<18 && Abs(x-5.6f)<1.12f)x=5.6f+Sign(x-5.6f)*R(1.34f,1.88f);
                if(x>5.4f&&x<16.16f&&Abs(z-PathZ(x))<.84f)z=PathZ(x)+Sign(z-PathZ(x))*R(1.08f,1.44f);
                if(z>19&&z<22.8f&&x> -2.9f&&x<-.32f){x=-3.26f-R(0,.43f);}
            }
            if(!hanging){
                offset=Clamp(offset,-.29f,.025f);
                if(id.Contains("Leaf")||id.Contains("Leaves")){
                    offset=-.009f;
                    V n=sculpt.GetInterpolatedNormal((x-origin.x)/span.x,(z-origin.z)/span.z);
                    tr.rotation=Quaternion.FromToRotation(tr.up,n)*tr.rotation;
                }
            }
            Shift(tr,new V(x,Height(x,z)+offset,z)-p);number++;
        }
        var trail=GameObject.Find("07_TransitionPaths/Path_B_To_D");
        if(trail)foreach(Transform t in trail.transform){
            V p=t.position;Shift(t,V.up*(Height(p.x,p.z)-Sample(original,p.x,p.z)));
        }
        return number;
    }
    static void LoadStones(){
        stoneSources.Clear();
        foreach(string guid in AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/TriForge Assets"})){
            string path=AssetDatabase.GUIDToAssetPath(guid);
            string id=System.IO.Path.GetFileNameWithoutExtension(path);
            if(id.StartsWith("P_fwOF_Rock")||id.StartsWith("P_fwOF_Stone"))stoneSources[id.Substring(7)]=AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }
    }
    static Transform Boulder(Transform g,string source,string name,float x,float z,float scale,float rise=0,
            float? y=null,float? yaw=null,float widen=1,float vertical=1,float depth=1){
        var go=(GameObject)PrefabUtility.InstantiatePrefab(stoneSources[source],g);
        go.name=name+"_"+g.childCount.ToString("000");
        var t=go.transform;
        t.position=new V(x,(y??Height(x,z))+rise,z);
        t.rotation=Quaternion.Euler(R(-6,6),yaw??R(0,360),R(-4,4));
        t.localScale=V.Scale(t.localScale,new V(widen,vertical,depth))*scale;
        PrefabUtility.RecordPrefabInstancePropertyModifications(t);
        PrefabUtility.RecordPrefabInstancePropertyModifications(go);
        return t;
    }
    static string Moss(int id)=>"RockMossy_"+(1+id%6).ToString("00");
    static string Pebbles(int id)=>"Stone_Group_"+(1+id%3).ToString("00");
    static void Outcrops(){
        Transform Local(string path,string name)=>Group(GameObject.Find(path).transform,name);
        var ridge=Local("01_SharedEnvironment/Terrain_Background","Amber_RidgeOutcrops");
        var a=Local("02_Area_A_Opening/A_Rocks","A_ValleyStone");
        var b=Local("03_Area_B_Goddess/B_Rocks","B_TerraceStone");
        var c1=Local("04_Area_C1_Culture/C1_Rocks","C1_EdgeStone");
        var c2=Local("05_Area_C2_DrumWorkshop/C2_Rocks","C2_EdgeStone");
        var d=Local("06_Area_D_RitualPlaza/D_Rocks","D_ForestSkirt");
        var bank=Group(b,"B_CreekBanks");var cliff=Group(b,"B_SpringOutcrop");var plinth=Group(b,"B_LimestoneLedge");
        var walls=Group(b,"B_Fieldstone");
        void Ridge(Transform parent,string n,float x,float z,float size,int type,float angle){
            Boulder(parent,"Rock_L_"+type.ToString("00"),n,x,z,size,-.34f*size,null,angle);
        }
        Ridge(ridge,"Ridge_West",-23,32,1.72f,2,48);Ridge(ridge,"Ridge_AboveFalls",-6.2f,36,1.36f,3,-9);
        Ridge(ridge,"Ridge_HighPass",17.7f,38.6f,1.33f,1,33);Ridge(ridge,"Ridge_East",28.5f,38,1.27f,3,122);
        Ridge(ridge,"Ridge_South",34,25,1.35f,2,69);Ridge(ridge,"Ridge_Horizon",54,27.1f,2.04f,3,13);
        Ridge(ridge,"Ridge_Peak",59,27.9f,1.46f,1,-11);Ridge(ridge,"Ridge_North",10,89,2.28f,2,170);
        Ridge(a,"A_RockSlope",-10.7f,6.8f,.79f,2,22);Ridge(a,"A_ValleyRim",-8.19f,.31f,.64f,1,87);
        Ridge(b,"B_FarCliff",23.8f,24.74f,.92f,2,51);Ridge(b,"B_Ridge",22.2f,27.9f,.91f,1,-13);
        Ridge(c1,"C1_Knoll",24.7f,9.32f,.62f,1,34);Ridge(c1,"C1_Knoll",40.91f,12.5f,.85f,2,48);
        Ridge(c2,"C2_Slope",45.83f,13.05f,.76f,1,46);Ridge(c2,"C2_Slope",65.04f,13.2f,.74f,3,-18);
        Ridge(d,"D_RingCliff",-14.5f,62.71f,.88f,1,75);Ridge(d,"D_RingCliff",17.65f,78,.98f,2,114);
        Ridge(d,"D_RingCliff",24.6f,65,.74f,1,-9);
        // Shoulder rocks frame the moving sheet; the flatter stones form the lip.
        Boulder(cliff,"Rock_L_01","B_CascadeRib",-3.88f,22.26f,.72f,0,1.44f,17,.55f,.86f,.98f);
        Boulder(cliff,"Rock_L_01","B_CascadeRib",-.61f,22.48f,.63f,0,1.41f,-6,.39f,.91f,.76f);
        Boulder(cliff,"RockMossy_05","B_Headrock",-2.63f,25.69f,2.05f,0,4.02f,11,1.09f,.69f,.87f);
        Boulder(cliff,"RockMossy_04","B_Headrock",-1.51f,26.54f,1.64f,0,4.11f,5);
        Boulder(cliff,"RockMossy_05","B_Sill",-1.84f,22.76f,1.55f,0,3.14f,-8,1.04f,.62f,.78f);
        Boulder(cliff,"RockMossy_03","B_StoneShelf",-2.02f,21.91f,1.5f,0,1.53f,17,1.11f,.84f,.68f);
        Boulder(cliff,"RockMossy_06","B_StoneShelf",-3.36f,20.23f,1.63f,0,.48f,5);
        Boulder(cliff,"RockMossy_04","B_StoneShelf",-.32f,19.42f,1.21f,0,.48f,58,.81f,1.33f,1);
        for(int j=0;j<16;j++){
            float t=PI*.02f+(PI-.02f)*j/15;
            float x=15.86f+3.51f*Cos(t),z=22.68f-2.36f*Sin(t)+R(-.17f,.17f);
            if(Abs(x-15.53f)<.98f&&Sin(t)>.45f)continue;
            Boulder(plinth,Moss(2+j%4),"B_Ledge",x,z,R(.79f,1.36f),0,2.14f+R(-.085f,.18f),R(-23,23),1,.91f,.71f);
        }
        for(int j=0;j<28;j++){
            float x=R(.16f,12.35f),z=R(18.68f,20.21f);
            if(Abs(x-5.6f)<1.32f||Route(x,z)<.86f)continue;
            Boulder(walls,Moss(j),"B_FoundationStone",x,z,R(.33f,.83f),-.061f);
        }
        for(int s=-1;s<=1;s+=2)for(int i=0;i<6;i++){
            float z=15.57f+i*.368f;
            Boulder(walls,Moss(i+1),"B_StairEdge",5.6f+s*R(.96f,1.24f),z,R(.49f,.85f),.019f);
        }
        for(int i=0;i<113;i++){
            float k=R(1,spine.Count-3);
            int j=(int)k;
            V q=V.Lerp(spine[j],spine[j+1],k-j),v=spine[j+1]-spine[j-1];
            float across=(q.z+R(-.18f,.43f))*(i%2==0?1:-1)/Len(v.x,v.y);
            float x=q.x-across*v.y,z=q.y+across*v.x;
            if((Abs(x-5.6f)<1.18f&&z>10.2f)||(z<10.5f && x>5.76f&&x<8.94f)||x<-.32f&&z>18)continue;
            bool small=(i%3)!=0;
            Boulder(bank,small?Pebbles(i):Moss(i),"B_Waterline",x,z,small?R(.4f,.94f):R(.34f,.78f),-.03f);
        }
        for(int i=0;i<98;i++){
            float z=R(-5.68f,12.62f),x=Flow(z)+(Width(z)+R(-.22f,.27f))*(i%2==0?1:-1);
            if(Dist(x,z,-1.8f,.47f)<2.08f)continue;
            Boulder(a,i%5==0?Moss(i):Pebbles(i),"A_StreamBed",x,z,R(.24f,.77f),-.019f);
        }
        void Cluster(Transform g,string n,float x,float z,float r,float amplitude){
            for(int j=0;j<11;j++){
                float dx=x+R(-r,r),dz=z+R(-r,r);
                if(WaterEdge(dx,dz)<.64f||Dist(dx,dz,5.6f,60)<15.66f)continue;
                Boulder(g,j%4==0?Pebbles(j):Moss(j),n,dx,dz,amplitude*R(.47f,1.21f),-.067f);
            }
        }
        Cluster(a,"A_Upland",-6.72f,2.1f,1.63f,1.45f);Cluster(a,"A_PalmRise",8.57f,2.37f,1.31f,.77f);
        Cluster(c1,"C1_PathEdge",23.42f,3.54f,1.48f,1.11f);Cluster(c1,"C1_PathEdge",38.33f,4.63f,1.53f,1.14f);
        Cluster(c2,"C2_WorkshopRidge",45.1f,6.4f,1.54f,1.02f);Cluster(c2,"C2_WorkshopRidge",62.6f,6.2f,1.67f,.88f);
        for(int j=0;j<10;j++){
            float a0=(j+.19f)*PI*.2f,x=5.6f+17.84f*Cos(a0),z=60+17.84f*Sin(a0);
            if(Abs(z-54)<4.24f||z<45&&Abs(x-5.6f)<4.72f)continue;
            Cluster(d,"D_OuterStones",x,z,1.41f,1.17f);
        }
    }
    // Chipped, bevelled flagstones in three independently reusable profiles.
    static Mesh Flag(int variant){
        var piece=new Shape();
        Vector2[] rim={new Vector2(-.38f,-.5f),new Vector2(-.5f,-.26f),new Vector2(-.48f,.29f),
            new Vector2(-.32f,.495f),new Vector2(.34f,.5f),new Vector2(.51f,.27f),
            new Vector2(.49f,-.41f),new Vector2(.29f,-.487f)};
        for(int i=0;i<rim.Length;i++)rim[i]+=new Vector2(R(-.037f,.028f),R(-.04f,.04f));
        V Point(int i,int level){
            Vector2 p=rim[i%rim.Length];
            float w=level==0?.935f:level==1?1:.92f;
            return new V(p.x*w,level==0?0:level==1?-.18f:-1,p.y*w);
        }
        for(int i=0;i<rim.Length;i++){
            V a=Point(i,0),b=Point(i+1,0);
            int mid=piece.V(V.zero,.5f,.5f);
            int v1=piece.V(a,.5f+a.x,.5f+a.z),v2=piece.V(b,.5f+b.x,.5f+b.z);
            piece.Tri(mid,v1,v2);
            for(int j=0;j<2;j++)piece.Face(Point(i,j),Point(i,j+1),Point(i+1,j+1),Point(i+1,j));
            piece.Tri(piece.V(V.down,.5f,.5f),piece.V(Point(i+1,2),1,1),piece.V(Point(i,2),0,1));
        }
        return SaveMesh(piece.Done("Paver"),"HillFlag_"+variant);
    }
    static Material Mat(string id,string color,string grain="wood"){
        string folder=SD.Dir(Directory+"/Materials"),path=folder+"/MAT_"+id+".mat";
        var persistent=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(persistent)return persistent;
        var mat=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="MAT_"+id,enableInstancing=true};
        mat.SetColor("_BaseColor",SD.Hex(color));mat.SetFloat("_Smoothness",.22f);
        string tile=SD.Root+"Textures/CoreModels/T_"+grain;
        mat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(tile+"_BaseColor.png"));
        mat.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(tile+"_Normal.png"));
        mat.EnableKeyword("_NORMALMAP");mat.SetFloat("_BumpScale",.5f);
        AssetDatabase.CreateAsset(mat,path);
        return mat;
    }
    static void Crossings(){
        var yard=Group(GameObject.Find("03_Area_B_Goddess").transform,"B_HillsideWalk");
        Transform path=Group(yard,"B_ContourPath"),steps=Group(yard,"B_StoneStairs");
        Mesh[] slabs={Flag(1),Flag(2),Flag(3)};
        Material[] stones={Mat("Hill_Gneiss","#9E9886","stone"),Mat("Hill_Lichen","#88876D","stone"),Mat("Hill_Sandstone","#B0A082","stone")};
        void Slab(Transform g,string name,float x,float y,float z,float angle,float width,float depth,float thickness){
            int id=g.childCount;
            var go=Part(g,name+"_"+(id+1).ToString("00"),slabs[id%3],stones[rng.Next(3)],new V(x,y,z));
            go.transform.localRotation=Quaternion.Euler(0,angle,0);go.transform.localScale=new V(width,thickness,depth);
            var c=go.AddComponent<BoxCollider>();c.center=V.down*.51f;c.size=new V(.924f,.987f,.916f);
        }
        for(int i=0;i<8;i++){
            float z=15.5f+i*.278f;
            Slab(steps,"StoneTread",5.6f+R(-.03f,.03f),.644f+i*.177f,z,R(-2.2f,2.2f),R(1.46f,1.63f),.414f,.321f);
        }
        for(int i=0;i<=18;i++){
            float x=5.83f+i*.541f,z=PathZ(x)+R(-.077f,.077f);
            float t=Atan2(PathZ(x+.22f)-PathZ(x-.22f),.44f)*Rad2Deg;
            Slab(path,"Limestone",x,Height(x,z)+R(.054f,.093f),z,-t+R(-5,5),R(.464f,.553f),R(1.02f,1.31f),.24f);
        }
        var bridge=Node("B_TimberFootbridge",yard,new V(5.6f,.238f,11.24f)).transform;
        Transform deck=Group(bridge,"Deck"),posts=Group(bridge,"Trestles"),handrail=Group(bridge,"Rail");
        Material wood=Mat("Bridge_Ironwood","#70462E"),cane=Mat("Bridge_Cane","#C3925F");
        Material[] boards={Mat("Bridge_DeckHoney","#B58153"),Mat("Bridge_DeckBark","#94623E"),Mat("Bridge_DeckSun","#C08D62")};
        float H(float t)=>.286f*t+.073f*Sin(PI*t);
        const float length=4.17f;
        for(int j=0;j<18;j++){
            float t=(j+.5f)/18f;
            var board=SD.Box(deck,"Plank_"+(j+1).ToString("00"),new V(R(-.028f,.028f),H(t)-.047f,t*length),new V(R(1.39f,1.51f),.1f,.221f),boards[rng.Next(3)]);
            board.transform.localRotation=Quaternion.Euler(-Atan((.286f+.073f*PI*Cos(PI*t))/length)*Rad2Deg,R(-.7f,.7f),R(-.41f,.41f));
            board.AddComponent<BoxCollider>().size=board.GetComponent<MeshFilter>().sharedMesh.bounds.size;
        }
        for(int s=-1;s<=1;s+=2){
            string side=s<0?"West":"East";
            for(int j=0;j<=3;j++){
                float t=j/3f;
                float x=s*.67f;
                var p=new V(x,H(t),length*t);
                Beam(posts,side+"_Pier_"+(j+1),new V(x,-1.42f,length*t),p+V.up*.68f,.086f,wood,10,.069f);
                for(int k=0;k<3;k++)Beam(handrail,side+"_Lashing_"+(j+1)+"_"+(k+1),p+V.up*(.46f+.036f*k),p+V.up*(.49f+.036f*k),.096f,cane,10);
                if(j==3)continue;
                V next=new V(x,H(t+1/3f),length*(t+1/3f));
                Beam(handrail,side+"_Bamboo_"+(j+1),p+V.up*.552f,next+V.up*.552f,.042f,cane);
                Beam(posts,side+"_Stringer_"+(j+1),p*.99f-V.up*.169f,next-V.up*.169f,.104f,wood);
            }
        }
        int index=0;
        var parts=bridge.GetComponentsInChildren<MeshFilter>().GroupBy(f=>f.sharedMesh).ToArray();
        foreach(var part in parts){
            var mesh=SaveMesh(part.Key,"Footbridge_"+(++index).ToString("00"));
            foreach(var filter in part)filter.sharedMesh=mesh;
        }
    }
    public static void Build(Material river,Material falls){
        var shared=GameObject.Find("01_SharedEnvironment");
        if(!shared||!river||!falls)throw new InvalidOperationException("Expected the original SunDrum world and both water materials.");
        var reach=shared.transform.Find("SharedRiver");
        if(reach.Find("AmberHydrology")){Debug.Log("Amber terrain already present; retained scene edits.");return;}
        ground=shared.transform.Find("Terrain").GetComponent<Terrain>();
        SD.Dir(Directory);SD.ResetCache();rng=new System.Random(52091);
        PrepareCurve();LoadStones();UpgradeTerrain();
        int settled=Settle();
        Hydrology(reach,river,falls);Outcrops();Crossings();
        SD.ResetCache();AssetDatabase.SaveAssets();
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(shared.scene);
        Debug.Log($"Amber terrain | {settled} existing nature instances aligned | house {Height(5.6f,24):F3} | monument {Height(15.88f,22.7f):F3} | branch bed {Height(8.5f,12.6f):F3}");
    }
}
