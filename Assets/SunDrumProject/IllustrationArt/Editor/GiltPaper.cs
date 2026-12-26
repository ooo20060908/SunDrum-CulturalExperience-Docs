using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static SD;
using V = UnityEngine.Vector3;
using S = UnityEngine.Rendering.ShadowCastingMode;

public static class GiltPaper {
 const string Path=Root+"IllustrationArt/PaperVegetation";
 static System.Random rng;
 static float R(float a,float b)=>Lerp(a,b,(float)rng.NextDouble());
 static V U=V.up,F=V.forward,X=V.right;
 static V D(float a)=>X*Cos(a)+F*Sin(a);
 static Material Mat(string name,string root,string face,string rim,float light=0) {
  var path=Path+"/"+name+".mat";
  var m=AssetDatabase.LoadAssetAtPath<Material>(path);
  if(m)return m;
  m=new Material(Shader.Find("SunDrum/Gilt Paper Garden")){name=name,enableInstancing=true};
  m.SetColor("_Root",Hex(root));m.SetColor("_Face",Hex(face));m.SetColor("_Rim",Hex(rim));
  m.SetColor("_Ink",Hex("39242A"));m.SetFloat("_Light",light);
  AssetDatabase.CreateAsset(m,path);
  return m;
 }
 class Brush {
  List<V> p=new List<V>();
  List<Vector2> uv=new List<Vector2>(),data=new List<Vector2>();
  List<int> idx=new List<int>();
  public void Cut(V start,V length,V arc,V side,int kind,int n=6){
   int count=p.Count,cols=kind==0?7:kind==1?5:kind==2?3:2;
   V fold=V.Cross(length,side.normalized).normalized*side.magnitude;
   float t=R(.05f,.96f),ph=R(-2,2);
   for(int i=0;i<=n;i++){
    float y=(float)i/n,w=1;
    if(kind==0)w=Pow(Max(.0001f,Sin(PI*y)),.65f)*(1.34f-.87f*y)*(.93f+.07f*Cos(y*22+ph));
    if(kind==1)w=.09f+.91f*Pow(Max(0,Sin(PI*Pow(y,1.56f))),.48f);
    if(kind==2)w=.05f+(1-y)*(.67f+.78f*Sin(y*PI));
    V center=start+y*length+4*y*(1-y)*arc;
    for(int j=0;j<cols;j++){
     float x=2f*j/(cols-1)-1,ax=Abs(x);
     V a=center+w*(x*side+fold*(.23f*ax+.21f*x*Sin(y*3+ph)));
     if(kind==0)a-=length*(.42f*ax*ax*w*(1-y)*(1-y));
     if(kind==1)a+=length*(.057f*ax*Pow(y,4));
     int k=p.Count;
     p.Add(a);uv.Add(new Vector2(x,y));data.Add(new Vector2(kind,t));
     if(j>0 && i>0)idx.AddRange(new[]{k-cols-1,k-1,k,k-cols-1,k,k-cols});
    }
   }
  }
  public void Stem(V start,V length,V arc,float r){
   Cut(start,length,arc,X*r,3,6);Cut(start,length,arc,F*r,3,6);
  }
  public void Finish(GameObject root,Material m){
   if(p.Count==0)return;
   var mesh=new Mesh();mesh.SetVertices(p);mesh.SetUVs(0,uv);mesh.SetUVs(1,data);mesh.SetTriangles(idx,0);
   var b=mesh.bounds;b.Expand(.19f);mesh.bounds=b;
   var mr=Part(root.transform,m.name,mesh,m).GetComponent<MeshRenderer>();
   mr.shadowCastingMode=S.Off;mr.receiveShadows=false;
  }
 }
 static GameObject Make(int type,string name,Material[] palette) {
  string path=Path+"/"+name+".prefab";
  var g=AssetDatabase.LoadAssetAtPath<GameObject>(path);
  if(g)return g;
  rng=new System.Random(129+type);
  g=Node(name);
  var b=new Brush[palette.Length];for(int i=0;i<b.Length;i++)b[i]=new Brush();
  int hue=type==0?0:type==1?1:type==2?2:type==3?3:type==4?0:1;
  // Low brushstrokes at different inclines.
  for(int j=0;j<(type==3?32:11);j++){
   V d=D(2.4f*j);float h=R(.14f,.44f);
   b[j%4==0?3:hue].Cut(d*R(.01f,.23f),h*U+d*R(.09f,.28f),U*.065f-d*.04f,
    D(1.91f*j)*R(.022f,.056f),2,4);
  }
  if(type<2 || type>=4){
   float scale=type<2?1:.46f;
   for(int j=0;j<(type<2?10:6);j++){
    V d=D(2.4f*j),side=V.Cross(U,d);
    float h=R(.57f,.94f)*scale,r=(1-j*.07f)*scale;
    V foot=d*.055f,stem=(h*.43f*U+r*.24f*d);
    b[hue].Stem(foot,stem,-d*.04f,.013f);
    V axis=U*(h-r*.65f)+d*r*.63f;
    V cross=V.Cross(axis,side).normalized;
    b[j%4==0?2:hue].Cut(foot+stem,axis,(U*r-d*h)*.134f,(side+cross*R(-.45f,.45f)).normalized*h*.31f,0,15);
   }
  }
  if(type==2){
   for(int j=0;j<6;j++){
    V d=D(2.4f*j),lat=V.Cross(U,d);
    V axis=U*R(.38f,.89f)+d*R(.3f,.66f),arc=U*.18f-d*.11f;
    b[2].Stem(V.zero,axis,arc,.011f);
    for(int i=0;i<17;i++){
     float y=.2f+.043f*i;
     V pin=y*axis+4*y*(1-y)*arc;
     V up=(axis+4*(1-2*y)*arc).normalized;
     V side=lat*(i%2==0?1:-1);
     float width=.19f*Sin((.18f+y*.83f)*PI);
     b[j%3==0?3:2].Cut(pin,up*.119f+side*width,side*.032f,up*.037f,2,4);
    }
   }
   for(int j=0;j<2;j++){
    float h=.76f+j*.28f;V prev=U*h;
    b[3].Stem(V.zero,prev,X*.07f,.012f);
    for(int i=1;i<=26;i++){
     float t=i/26f;
     V q=.11f*(X-(1-.9f*t)*(X*Cos(t*8)+U*-Sin(t*8)))+U*h;
     b[3].Cut(prev,q-prev,V.zero,(F+V.Cross(q-prev,F).normalized)*.011f,3,1);
     prev=q;
    }
   }
  }
  if(type==3){
   for(int j=0;j<5;j++){
    V axis=U*R(.43f,.93f)+D(2.4f*j)*R(.18f,.36f),arc=U*.05f;
    b[3].Stem(V.zero,axis,arc,.007f);
    for(int i=0;i<9;i++){
     float t=.72f+.031f*i;
     V a=D(i*2.37f);
     b[i%3==0?5:3].Cut(axis*t+4*t*(1-t)*arc,U*.082f+a*.043f,V.zero,V.Cross(U,a)*.026f,1,4);
    }
   }
  }
  if(type>=4){
   for(int j=0;j<3;j++){
    V center=D(2.28f*j)*(.22f+.036f*j)+U*(.91f-.17f*j);
    b[0].Stem(V.zero,center,-X*.042f,.013f);
    float size=.225f-.037f*j;
    V n=(U*.78f-F+X*(1-j)*.54f).normalized;
    V right=V.Cross(n,U).normalized,up=V.Cross(right,n);
    for(int i=0;i<16;i++){
     float a=i*.7854f+(i>=8?.38f:0);
     V rad=right*Cos(a)+up*Sin(a),side=V.Cross(rad,n);
     float r=i<8?1:.64f;
     b[type==4?4:5].Cut(center+n*(i<8?0:.009f),size*(r*rad+n*(i<8?.12f:.41f)),size*n*R(.018f,.14f),side*size*r*.39f,1,9);
    }
    for(int i=0;i<16;i++){
     V d=right*Cos(i*2.4f)+up*Sin(i*2.4f),st=size*(n*R(.27f,.38f)+d*i*.018f);
     b[3].Cut(center,st,V.zero,V.Cross(d,n)*size*.021f,3,2);
     b[6].Cut(center+st,n*size*.133f,V.zero,V.Cross(d,n)*size*.079f,1,4);
    }
   }
  }
  for(int i=0;i<b.Length;i++)b[i].Finish(g,palette[i]);
  StoreMeshes(g,Path+"/"+name+".asset");
  var lod=g.AddComponent<LODGroup>();
  lod.SetLODs(new[]{new LOD(.022f,g.GetComponentsInChildren<Renderer>())});lod.RecalculateBounds();
  var asset=PrefabUtility.SaveAsPrefabAsset(g,path);
  Object.DestroyImmediate(g);
  return asset;
 }


 public static void Build(bool sample){
  Dir(Path);
  var palette=new[]{
    Mat("01_Russet","342229","A95232","E5AA69"),
    Mat("02_Bronze","402B25","BC8045","F0CD8E"),
    Mat("03_Mauve","30202B","85646B","D6AC91"),
    Mat("04_Ochre","54302C","C99555","F4D7A7"),
    Mat("05_Cinnabar","7B2830","D76839","FFC378",.085f),
    Mat("06_Apricot","A14A31","E5AB61","FFF0D5",.11f),
    Mat("07_Pollen","D68934","FFCB65","FFF2BA",.55f)
  };
  string[] names={"CopperTaro","GiltTaro","ScrollFern","Millet","VermilionStar","HoneyStar"};
  var prefabs=new GameObject[names.Length];
  for(int i=0;i<names.Length;i++)prefabs[i]=Make(i,"PF_"+names[i],palette);
  var terrain=Terrain.activeTerrain;
  rng=new System.Random(40352);
  Transform garden=null;
  string area="";
  int number=0,count=0;
  void Zone(string id,string name){
   var a=GameObject.Find(name);
   garden=Node(id+"_PaperGardens",a?a.transform:null).transform;
   area=id;number=0;
  }
  void Bed(float x,float z,float scale,int main,int under,int tufts=4,float yaw=0){
   Transform patch=null;
   void Plant(float px,float pz,int type,float s){
    if(AmberLand.WaterEdge(px,pz)<.04f)return;
    if(area=="D"&&Pow(px-5.6f,2)+Pow(pz-60,2)<15.3f*15.3f)return;
    var pos=new V(px,0,pz);
    pos.y=terrain.SampleHeight(pos)+terrain.transform.position.y;
    if(pos.y<-.16f)return;
    if(!patch){
     patch=Node("Bed_"+(++number).ToString("00")+"_"+names[main],garden).transform;
     patch.position=pos;
    }
    var t=((GameObject)PrefabUtility.InstantiatePrefab(prefabs[type],patch)).transform;
    t.position=pos-U*.033f*s;
    t.localScale=V.one*s;
    t.rotation=Quaternion.Euler(0,yaw+(type>=4?R(-21,21):R(-176,176)),0);
    PrefabUtility.RecordPrefabInstancePropertyModifications(t);
    count++;
   }
   Plant(x,z,main,scale);
   V dir=Quaternion.Euler(0,yaw,0)*X;
   V across=V.Cross(dir,U);
   float sign=R(0,1)<.5f?-1:1;
   for(int j=0;j<=tufts;j++){
    V off=scale*(dir*(j==0?.54f*sign:R(-1.11f,1.11f))+across*(j==0?-.18f:R(-.45f,.28f)));
    int species=j==0?under:j==1?2:j==2?(main+1)%2:3;
    Plant(x+off.x,z+off.z,species,scale*(j==0?.78f:R(.29f,.6f)));
   }
  }
  Zone("A","02_Area_A_Opening");
  Bed(-2.26f,-3.49f,1.25f,0,2);
  Bed(2.36f,-3.61f,1.11f,1,3);
  Bed(-1.53f,-2.53f,.78f,5,3);
  Bed(2.04f,-2.56f,.87f,4,2);
  Bed(-.83f,-1.57f,.56f,2,3);
  Bed(-3.89f,-1.58f,1.23f,1,3);
  Bed(-3.97f,.86f,1.44f,2,0);
  Bed(-4.1f,3.2f,1.53f,0,3);
  Bed(-2.9f,4.63f,.95f,4,3);
  Bed(-.22f,1.32f,.56f,3,0);
  Bed(.79f,3.39f,.96f,1,5);
  Bed(4.97f,.62f,1.16f,0,2);
  Bed(6.61f,3.53f,1.44f,2,1);
  Bed(4.74f,4.85f,.87f,5,3);
  Bed(-.73f,6.38f,1.2f,2,3);
  Bed(-2.83f,-1.64f,1.35f,3,4);
  Bed(-2.07f,-1.92f,.85f,5,3);
  Bed(-1.36f,-1.64f,.69f,3,5);
  Bed(-1.04f,-1.88f,.51f,4,0);
  Bed(-.81f,-.87f,.56f,0,5);
  Bed(-.24f,-.17f,.71f,4,1);
  Bed(-.08f,.56f,.72f,1,3);
  Bed(.48f,1.21f,.95f,5,0);
  Bed(-.42f,2.13f,.74f,4,3);
  Bed(.66f,3.08f,.75f,5,1);
  Bed(4.33f,1.37f,.96f,3,5);
  Bed(4.43f,2.78f,1.37f,1,4);
  Bed(5.34f,3.28f,1.05f,4,5);
  Bed(1.96f,-3.69f,.68f,5,3);
  Bed(2.44f,-1.75f,1.3f,4,1);
  Bed(2.97f,-.44f,1.17f,0,3);
  Bed(4.55f,6.44f,1.5f,5,3);
  Bed(5.8f,6.73f,1.02f,1,3);
  Bed(6.81f,7.36f,.92f,4,1);
  Bed(10.45f,9.81f,1.5f,5,1);
  Bed(11.4f,11.1f,1.53f,4,3);
  Bed(12.7f,13.5f,1.77f,0,3);
  Bed(14.24f,14.51f,1.42f,4,5);
  Bed(9.22f,14.17f,1.41f,1,3);
  Bed(7.36f,14.2f,.96f,4,2);
  Bed(2.7f,13.8f,1.4f,4,1);
  Bed(.9f,15.34f,1.89f,5,3);
  if(!sample){
   for(int i=0;i<14;i++){
    float x=7+i*1.36f;
    Bed(x,-3.75f-.84f*Sin(x*.33f)+(i%2==0?1:-1)*R(2.5f,3.18f),R(.63f,1.2f),i%6,(i+2)%4,3,90);
   }
   Zone("B","03_Area_B_Goddess");
   Bed(3.43f,9.76f,1.38f,1,2);
   Bed(2.1f,10.96f,.92f,5,1);
   Bed(8.19f,10.6f,.94f,3,5);
   Bed(11.12f,7.61f,1.48f,0,3);
   Bed(13.08f,10.33f,1.43f,1,2);
   Bed(10.66f,13.63f,1.32f,2,5);
   Bed(8.31f,15.13f,.86f,1,4);
   Bed(3.26f,16.51f,1.25f,5,3);
   Bed(1.7f,17.9f,1.41f,2,1);
   Bed(1.21f,20.66f,1.01f,4,1);
   Bed(10.83f,20.25f,1.24f,0,2);
   Bed(12.9f,21.97f,.87f,5,3);
   Bed(14.4f,17.55f,.88f,2,1);
   Bed(18.54f,20.44f,1.34f,1,3);
   Bed(19.43f,23.22f,1.43f,0,2);
   Zone("C1","04_Area_C1_Culture");
   Bed(28.72f,-3.68f,1.13f,1,4);
   Bed(28.27f,-2.35f,1.36f,3,0);
   Bed(29.36f,-3.92f,.96f,1,5);
   Bed(34.94f,-4.05f,1.04f,0,3);
   Bed(35.67f,-2.91f,1.33f,2,4);
   Bed(28.67f,2.38f,1.42f,0,3);
   Bed(33.28f,3.26f,1.22f,3,2);
   Bed(35.47f,4.86f,2.01f,0,3);
   Bed(35.27f,-3.45f,.95f,2,3);
   Bed(28.15f,-1.34f,.81f,5,0);
   Bed(36.92f,-.64f,1.27f,0,3);
   Bed(25.98f,2.8f,1.43f,2,1);
   Bed(39.2f,3.27f,1.21f,1,5);
   Bed(29.73f,7.11f,.89f,3,4);
   Bed(35.87f,7.96f,1.05f,1,2);
   Zone("C2","05_Area_C2_DrumWorkshop");
   Bed(48.84f,-3.32f,1.16f,0,3);
   Bed(47.67f,-1.71f,1.66f,0,3);
   Bed(47.39f,.17f,1.26f,2,3);
   Bed(59.41f,-1.7f,1.43f,3,0);
   Bed(58.66f,-2.66f,1.86f,0,3);
   Bed(49.3f,5.08f,1.81f,0,2);
   Bed(50.98f,6.36f,1.52f,2,3);
   Bed(57.3f,6.16f,1.44f,0,2);
   Bed(59.1f,5.96f,1.36f,1,3);
   Bed(50.28f,-2.19f,.81f,5,1);
   Bed(58.84f,-2.9f,1.24f,1,2);
   Bed(60.66f,-.17f,.95f,4,3);
   Bed(46.39f,1.44f,1.37f,2,0);
   Bed(48.82f,8.96f,1.28f,1,3);
   Bed(60.55f,8.3f,1.05f,2,5);
   Zone("D","06_Area_D_RitualPlaza");
   for(int i=-12;i<=12;i++){
    float a=i*.211f+R(-.043f,.043f),r=R(15.87f,17.56f);
    Bed(5.6f+r*Sin(a),60+r*Cos(a),R(.91f,1.64f),i%3==0?0:i%3==1?1:2,i%5==0?4:3,4,a*Rad2Deg);
   }
  }
  Debug.Log("GiltPaper | "+count+" linked botanical prefabs");
 }
}
