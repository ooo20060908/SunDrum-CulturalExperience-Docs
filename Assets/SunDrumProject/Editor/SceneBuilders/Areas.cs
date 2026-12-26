using UnityEngine;
using UnityEditor;
using static SD;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
public static partial class SunWorld {
 static readonly string[] areas={"A","B","C1","C2","D"};
 static readonly string[] names={"02_Area_A_Opening","03_Area_B_Goddess","04_Area_C1_Culture","05_Area_C2_DrumWorkshop","06_Area_D_RitualPlaza"};
 static Transform Marks(Transform p,string name,bool connect=false){
  var tr=Group(p,name);tr.gameObject.AddComponent<SunDrumPath>().connect=connect;return tr;
 }
 static readonly V drumPosition=new V(-1.79f,.01f,.47f);
 static readonly V goddessPosition=new V(15.88f,1.28f,22.7f);
 static GameObject Area(int n){
  var a=areas[n];var tr=Node(names[n]).transform;
  if(n==0){
   var drum=Spawn("SunDrum",Group(tr,"A_SunDrum"),"A_SunDrum_01",drumPosition,14);
   var focus=drum.transform.TransformPoint(new V(0,1.5f,-.95f));
   var fx=Marks(tr,"A_FX_Anchors");Group(fx,"SunDrum_TransformCenter",focus);
   var myth=Marks(tr,"A_MythologyObjects");
   Group(myth,"MythCharacter_01_Anchor",focus-V.right*.21f);Group(myth,"MythCharacter_02_Anchor",focus+V.right*.21f);
   var items=Group(myth,"MythItems_Root",focus);
   int i=0;foreach(string id in new[]{"BronzeBell","SmallKnife","StickyRice","Egg"}){
    float t=PI*.25f+i++*PI*.5f;var o=Spawn(id,items,"Myth_"+id,new V(Cos(t)*1.38f,Sin(t)*1.17f,-.24f),10,.68f);
    o.SetActive(false);PrefabUtility.RecordPrefabInstancePropertyModifications(o);
   }
   Group(tr,"A_Water");Group(tr,"A_TerrainDetails");
  }else if(n==1){
   Spawn("StiltHouse",Group(tr,"B_StiltHouse"),"B_StiltHouse_01",new V(DX,1.28f,24));
   Spawn("GoddessStatue",Group(tr,"B_GoddessStatue"),"B_GoddessStatue_01",goddessPosition,17);
   var focus=Marks(tr,"B_FocusPoints");Group(focus,"Goddess_FocusPoint",goddessPosition+new V(-.4f,2.5f,-1.42f));
   Group(focus,"Goddess_TransformCenter",goddessPosition+V.up*2.7f);
   Group(tr,"B_Path_To_Plaza",G(Trail(29),29));Group(tr,"B_Water",G(Flow(16),16));
  }else if(n==2){
   Group(tr,"C1_TerrainDetails");
   var displays=Group(tr,"C1_CultureObjects");var anchors=Marks(tr,"C1_DisplayAnchors");
   var fabric=Group(displays,"Textile_Group",new V(29,0,0));
   var food=Group(displays,"Food_Group",new V(32,0,0));
   var objects=Group(displays,"TraditionalObjects_Group",new V(35,0,0));
   void Show(Transform group,string model,float x,float y,float z,float scale=1,float tilt=0,float roll=0){
    z=z>0?z+1.02f:z-.79f;float perspective=(7.86f+z)/(7.86f+(z>0?z-1.02f:z+.79f));x*=perspective;scale*=perspective;x+=32;var go=Spawn(model,group,"C1_"+model+"_001",new V(x,Ground(x,z)+y,z)-group.position,0,scale);
    go.transform.localRotation=Quaternion.Euler(tilt,(x-32)*3.6f,roll);PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);
   }
   Show(fabric,"Costume",-2.82f,1.26f,.35f,1.12f,0,-4);Show(fabric,"ShoulderBag",-3.96f,1.12f,-.18f,1.18f,2,7);
   Show(fabric,"Textile",-1.17f,1.22f,.65f,1.08f,1,5);Show(fabric,"Ornament",-3.95f,2.51f,.08f,.96f,0,-12);
   Show(food,"BambooRice",.52f,1.56f,-.45f,1.48f,-27,11);Show(food,"TeaLeaves",1.22f,1.13f,-.77f,1.43f,-31,-9);
   Show(food,"StickyRice",-.23f,1.08f,-.72f,1.3f,-27);Show(food,"BambooCup",1.61f,1.82f,-.21f,1.31f,-12,-11);
   Show(objects,"Mask",.48f,2.43f,.69f,1.04f,0,-6);Show(objects,"HornSkull",2.82f,2.16f,.61f,1.24f,0,7);
   Show(objects,"WovenBasket",2.68f,1.13f,-.26f,1.28f,-13,5);Show(objects,"BronzeBell",3.89f,1.67f,-.27f,1.47f,0,-8);
   foreach(var q in new[]{fabric,food,objects})Group(anchors,q.name+"_View",q.position+new V(0,1.95f,-3.2f));
  }else if(n==3){
   Transform cluster(string s)=>Group(tr,"C2_"+s);
   void Work(Transform p,string id,float x,float z,float yaw=0,float scale=1,float y=0)=>Spawn(id,p,"C2_"+id+"_001",new V(54+x,.24f+y,z),yaw,scale);
   Work(cluster("TotemPillar"),"TotemPillar",0,6.55f);
   var logs=cluster("RawMaterials");Work(logs,"RawLog",-5.71f,4.7f,-16,1.18f);Work(logs,"Offcuts",-6.75f,2.72f,20);
   Work(cluster("HollowedLogs"),"HollowedLog",-3.28f,3.28f,-12,1.18f);
   var table=cluster("WoodProcessing");Work(table,"Workbench",-4.75f,.97f,-6,1.17f);Work(table,"WoodShavings",-4.13f,-.03f,-13);
   var tools=cluster("DrumMakingTools");Work(tools,"WoodMallet",-5.09f,.78f,-23,1.14f,.88f);Work(tools,"WoodChisel",-4.3f,1.08f,9,1.2f,.88f);
   Work(cluster("HideDryingRacks"),"HideDryingRack",4.9f,4.37f,22,1.26f);
   Work(cluster("HideMaterials"),"HideRoll",4.85f,1.44f,32,1.36f);
   Work(cluster("SemiFinishedDrums"),"DrumShell",-1.59f,.8f,14,1.13f);
   Work(cluster("FinishedDrums"),"SunDrum",1.12f,1.8f,-18,1.06f);
  }else Plaza(tr);
  Forest(tr,a);return tr.gameObject;
 }
 static void Plaza(Transform tr){
  var ground=Group(tr,"D_PlazaGround",new V(DX,1.213f,DZ));
  var border=Group(tr,"D_PlazaBorder",ground.position);var patterns=Group(tr,"D_GroundPatterns",ground.position);
  var slate=Mat("Plaza_Slate","#8e8e7a","stone");var sand=Mat("Plaza_Sandstone","#afa38c","stone");
  var clay=Mat("Plaza_Brick","#ab6642","stone");var edge=Mat("Plaza_Border","#695e4c","stone");
  var mortar=Mat("Plaza_Earth","#655441","stone");
  float r=PlazaRadius;
  V Rad(float a,float z,float h)=>new V(Sin(a)*z,h,Cos(a)*z);
  void Band(Transform parent,string name,float inner,float outer,float h,Material m,int count,float gap){
   var s=new Shape();
   for(int i=0;i<count;i++){
    float a=2*PI*i/count+gap/outer,b=2*PI*(i+1)/count-gap/outer;
    s.Face(Rad(a,inner,h),Rad(a,outer,h),Rad(b,outer,h),Rad(b,inner,h),.5f);
   }
   Part(parent,name,s.Done(name),m);
  }
  Band(ground,"Compacted_Earth",0,r,0,mortar,192,0);
  var slabs=new[]{new Shape(),new Shape(),new Shape()};var rnd=new System.Random(37);
  float width=(r-.52f)/42;
  for(int i=0;i<42;i++){
   float start=i*width+.009f,end=(i+1)*width-.009f;
   int count=Max(16,RoundToInt(2*PI*end/.66f));float delta=2*PI/count;
   for(int j=0;j<count;j++){
    float a=(j+.5f*(i%2))*delta+.009f/end,b=a+delta-.018f/end;
    int mat=Abs(Sin((a+b)*2))<.44f&&i>5?2:rnd.Next(0,2);
    slabs[mat].Face(Rad(a,start,.012f),Rad(a,end,.012f),Rad(b,end,.012f),Rad(b,start,.012f),.63f);
   }
  }
  Part(ground,"Paving_Slate",slabs[0].Done("Paving"),slate);Part(ground,"Paving_Sandstone",slabs[1].Done("Sandstone"),sand);
  Part(patterns,"Inlaid_Clay",slabs[2].Done("Clay"),edge);
  for(int j=0;j<8;j++){
   var s=new Shape();float a=j*PI/4;var o=Rad(a,1.75f,.018f);var l=Rad(a-.124f,r-.54f,.018f);var k=Rad(a+.124f,r-.54f,.018f);
   for(int row=0;row<39;row++){
    float t0=(row+.025f)/39,t1=(row+.978f)/39;
    V Point(float t,float u)=>V.Lerp(o,V.Lerp(l,k,u),t);
    int cols=1+row/7;
    for(int col=0;col<cols;col++){
     float u0=(col+.017f)/cols,u1=(col+.983f)/cols;
     s.Face(Point(t0,u0),Point(t1,u0),Point(t1,u1),Point(t0,u1),.74f);
    }
   }
   Part(patterns,"Brick_Wedge_0"+(j+1),s.Done("Wedge"),clay);
  }
  Band(patterns,"Inner_Circle",1.73f,1.94f,.021f,edge,38,.01f);
  Band(border,"Curb_Inner",r-.52f,r-.34f,.019f,clay,124,.008f);Band(border,"Curb_Outer",r-.32f,r,.026f,edge,124,.009f);
  StoreMeshes(tr.gameObject,Fresh("Models/Environment/SM_PlazaPaving.asset"));
  var c=Group(tr,"D_RitualCenter",new V(DX,1.227f,DZ));
  Spawn("TotemPillar",Group(c,"D_TotemPillar"),"D_TotemPillar_01",V.zero);
  Spawn("SunDrum",Group(c,"D_SunDrum"),"D_SunDrum_01",V.back*3.2f);
  V Pt(float x,float z)=>new V(DX+x,1.23f,DZ+z);
  var routes=Marks(tr,"D_CharacterEntrances");Group(routes,"Elder_Entrance",Pt(-r-1,-6));Group(routes,"Elder_Exit",Pt(-r-1,-5.2f));Group(routes,"Participants_Entrance",Pt(r+1,-6));
  var stands=Marks(tr,"D_CharacterStandPoints");Group(stands,"Elder_StandPoint",Pt(-1.8f,-5.6f));
  for(int i=0;i<8;i++){
   float x=(i<4?-1:1)*(1.69f+1.22f*(i<4?3-i:i-4));
   var o=Group(stands,"Participant_"+(i+1).ToString("00"),Pt(x,-8.55f+.074f*x*x));o.LookAt(Pt(0,-3.2f));
  }
  Group(Marks(tr,"D_InteractionArea"),"Interaction_Center",Pt(0,-6.7f));
  Group(tr,"D_ConnectionPath",Pt(0,-r));
 }
}


