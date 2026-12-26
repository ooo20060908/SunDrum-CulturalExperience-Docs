using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using static SD;
using static UnityEngine.Mathf;
public static partial class SunWorld {
 static readonly Dictionary<string,GameObject> stock=new Dictionary<string,GameObject>();
 static void LoadStock(){
  stock.Clear();
  foreach(var guid in AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/TriForge Assets"})){
   var go=AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));if(go)stock[go.name.Substring(7)]=go;
  }
  foreach(var n in jungle)stock[n]=AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(n));
 }
 static string Zone(float x,float z){
  if(D(x,z,DX,DZ)<26)return "D";
  if(x>43&&D(x,z,54,2)<26)return "C2";
  if(x>20&&D(x,z,32,0)<23)return "C1";
  if(z>11&&D(x,z,8,23)<23)return "B";
  if(D(x,z,2,0)<28)return "A";
  return "Shared";
 }
 static bool Protected(float x,float z,bool tall){
  if(Abs(x-Flow(z))<Width(z)+.25f||Road(x,z)<(tall?2.1f:1.28f))return true;
  if(D(x,z,DX,DZ)<PlazaRadius+(tall?1:.42f))return true;
  if(Abs(x-DX)<(tall?2.1f:1)&&z>36&&z<46)return true;
  if(z>16&&z<30&&x>-2.5f&&x<19)return true;
  if(tall){
   if(z>-9&&z<18&&x>-5.7f-.2f*z&&x<Min(21,Max(6,6+z*1.05f)))return true;
   if(z>-13&&z<11&&x>18&&x<66)return true;
  }else{
   if(z>-8&&z<4&&x>-3.55f&&x<1.8f)return true;
   if(z>6&&z<20&&x>-1.4f&&x<18)return true;
   if(z>-10&&z<6&&x>26&&x<38)return true;
   if(z>-12&&z<9&&x>45&&x<63)return true;
  }
  return false;
 }
 static void Forest(Transform root,string area){
  var random=new System.Random(1409+Array.IndexOf(new[]{"Shared","A","B","C1","C2","D"},area));
  float R(float a,float b)=>Lerp(a,b,(float)random.NextDouble());
  int N(int a,int b)=>random.Next(a,b+1);
  string RandomID(string n,int k)=>n+N(1,k).ToString("00");
  var trees=Group(root,area=="D"?"D_BoundaryTrees":area=="Shared"?"DistantForest":area+"_Trees");
  var big=Group(trees,"LargeTrees");var medium=Group(trees,"MediumTrees");var small=Group(trees,"SmallTrees");
  var plants=Group(root,area+"_Plants");var ferns=Group(plants,"Ferns");var broad=Group(plants,"BroadleafPlants");var vines=Group(plants,"Vines");var grass=Group(plants,"Grass");var bush=Group(plants,"Bushes");
  var rocks=Group(root,area=="Shared"?"BackgroundRocks":area+"_Rocks");var floor=Group(root,area+"_GroundDetails");
  int id=0;
  Transform Grow(Transform parent,string model,string kind,float x,float z,float scale=1,float y=0,float? angle=null){
   if(!stock.TryGetValue(model,out var source))throw new Exception("Forest model "+model+" missing");
   return Place(source,parent,area+"_"+kind+"_"+(++id).ToString("000"),G(x,z,y),angle??R(0,360),scale).transform;
  }
  void Fern(float x,float z,float s)=>Grow(ferns,RandomID("Fern_",3),"Plant_Fern",x,z,s,-.02f);
  void Stone(float x,float z,float s)=>Grow(rocks,RandomID("RockMossy_",6),"Rock_Moss",x,z,s,-.03f);
  void Banana(float x,float z,float s)=>Grow(broad,"WildBanana","WildBanana",x,z,s,-.08f);
  void Tree(float x,float z,float s,bool old=false){
   var o=Grow(old?big:medium,old?"Tree_M_"+N(1,2):RandomID("Tree_B_",11),old?"Tree_Canopy":"Tree_Forest",x,z,s,-.12f);
   o.localScale=Vector3.Scale(o.localScale,new Vector3(1,R(.99f,1.32f),1));PrefabUtility.RecordPrefabInstancePropertyModifications(o);
   if(old&&area!="Shared"&&R(0,1)<.62f){
    Grow(floor,"ButtressRoots","Roots",x,z,s,-.08f);
    Grow(vines,"ForestVine","Vine",x+.56f,z-.31f,R(.76f,1.25f),R(4.4f,6));
   }
  }
  float step=4.3f/Sqrt(Density);
  for(float x=-45;x<92;x+=step)for(float z=-34;z<104;z+=step){
   float xx=x+R(-1.67f,1.67f),zz=z+R(-1.66f,1.66f);
   if(Zone(xx,zz)!=area||Protected(xx,zz,true)||R(0,1)<.12f)continue;
   if(area!="Shared"&&R(0,1)<.145f)Grow(small,"Palm","Areca",xx,zz,R(.78f,1.36f),-.13f);
   else Tree(xx,zz,R(.76f,1.42f),R(0,1)<.46f);
  }
  if(area=="Shared")return;
  // Local clumps follow the clearings. The central walking and staging ribbons stay free.
  for(int i=0;i<11500*Density;i++){
   float x=R(-24,75),z=R(-20,84);
   if(Zone(x,z)!=area||Protected(x,z,false))continue;
   if(area=="D"&&D(x,z,DX,DZ)>22)continue;
   if(area=="A"&&x<1&&x>-7&&z<1&&z>-7)continue;
   if(area=="C1"&&z<-6&&x>23&&x<42)continue;
   float k=R(0,1),s=R(.65f,1.44f);bool light=Protected(x,z,true);
   if(light&&k<.31f)continue;
   if(k<.075f)Banana(x,z,s);
   else if(k<.18f)Grow(bush,RandomID("Bush_",3),"Shrub",x,z,s*.76f);
   else if(k<.28f)Stone(x,z,s*1.62f);
   else if(k<.34f)Grow(broad,"BirdsNest","Rosette",x,z,s);
   else if(k<.5f)Fern(x,z,s);
   else if(k<.58f)Grow(broad,RandomID("Plant_A_",5),"Understory",x,z,s*.79f);
   else if(k<.63f)Grow(grass,"Flowers_02_A","Blossoms",x,z,s);
   else if(k<.72f)Grow(floor,RandomID("Leaf_Pile_",2),"FallenLeaves",x,z,s,.018f);
   else Grow(grass,"Grass_L_"+N(1,3),"Grass",x,z,s,-.02f);
  }
  if(area=="A"||area=="B"){
   for(int i=0;i<160;i++){
    float z=area=="A"?R(-8,11):R(11,29);
    float x=Flow(z)+(Width(z)+R(.05f,1.16f))*(N(0,1)==0?1:-1);
    if(D(x,z,-1.8f,.45f)<2.1f||Road(x,z)<.95f||D(x,z,0,-7)<1.3f)continue;
    if(i%3==0)Stone(x,z,R(.35f,1.43f));
    else if(i%3==1)Fern(x,z,R(.57f,1.38f));
    else Grow(rocks,RandomID("Stone_Group_",3),"RiverPebbles",x,z,R(.4f,1.3f));
   }
  }
  if(area=="A"){
   Tree(-5.55f,1.4f,1.41f,true);Tree(-7.5f,7,1.21f,true);Tree(5.95f,1,1.17f,true);
   Banana(-4.48f,1.72f,1.04f);Banana(5.4f,1.5f,.94f);Banana(-4.15f,5.7f,1.56f);
   Grow(vines,"ForestVine","Vine",-3.72f,.7f,1,6.36f,14);
   Grow(vines,"ForestVine","Vine",5.56f,.49f,1.05f,6.93f,20);
   Grow(small,"Palm","Areca",-3.9f,6,1.32f);Grow(small,"Palm","Areca",7.7f,3.6f,1.2f);
   for(int i=0;i<24;i++){
    float x=R(-4.7f,-3.37f),z=R(-3.9f,2.3f);
    if(i%4==0)Stone(x,z,R(.38f,.94f));else Fern(x,z,R(.7f,1.4f));
   }
   for(int i=0;i<12;i++)Grow(floor,"Leaf_Pile_01","LeafCluster",R(-2.8f,.4f),R(-2.8f,-1.3f),R(.47f,1.03f),.019f);
      for(int i=0;i<47;i++){
    float z=R(-3.7f,1.4f),x=Flow(z)-Width(z)-R(.1f,.53f);
    if(x<-.66f||D(x,z,drumPosition.x,drumPosition.z)<1.7f)continue;
    if(i%4==0)Grow(rocks,"Stone_Group_01","Shore",x,z,R(.44f,.81f));
    else if(i%7==0)Fern(x,z,.62f);
    else Grow(grass,"Grass_M_1","Grass",x,z,R(.52f,1.05f));
   }
   Fern(-2.72f,-3.45f,1.32f);Fern(2.1f,-3.9f,1.34f);Stone(-3,-3.12f,.89f);
   Grow(broad,"BirdsNest","FramePlant",-2.21f,-4.4f,1.3f);Grow(broad,"BirdsNest","FramePlant",2.28f,-4.24f,1.49f);
  }else if(area=="B"){
   for(int i=0;i<11;i++){float x=-4+i*2.53f;if(Abs(x-Trail(33))>1.7f)Tree(x,33+R(-1,1),R(.81f,1.23f),i%2==0);}
   for(int i=0;i<48;i++){
    float x=R(-2,20),z=R(11,17);if(Abs(x-5.6f)<1.6f||Road(x,z)<1)continue;
    if(i%4==0)Stone(x,z,.87f);else Fern(x,z,1.25f);
   }
   for(int i=0;i<83;i++){
    float x=R(-.8f,18.8f),z=R(8,18.8f);if(Abs(x-5.6f)<1.5f||Road(x,z)<1.1f)continue;
    if(i%7==0)Grow(bush,"Bush_03","Shrub",x,z,R(.35f,.64f));else if(i%4==0)Grow(grass,"Flowers_02_A","Blossoms",x,z,.96f);else Grow(grass,"Grass_L_2","Grass",x,z,R(.76f,1.46f));
   }
   Stone(12,15.7f,1.54f);Banana(11.8f,17.1f,.47f);Banana(17.9f,15,.68f);
   Grow(broad,"BirdsNest","FramePlant",5.7f,10.24f,1.59f);Grow(broad,"BirdsNest","FramePlant",11.6f,10.36f,1.52f);
      Banana(2.12f,12.2f,.79f);Fern(12.65f,15.7f,1.2f);Fern(14.6f,13.4f,1.25f);
   for(int i=0;i<33;i++){
    float x=R(4,13),z=R(8.8f,11.9f);
    if(Abs(x-z*.36f-1.25f)<1.08f)continue;
    if(i%5==0)Stone(x,z,.6f);else if(i%3==0)Fern(x,z,1.17f);
    else Grow(broad,"Plant_A_02","Ginger",x,z,.84f);
   }
   Banana(.23f,13.6f,1.17f);Banana(17.1f,14,.87f);Grow(small,"Palm","Palm",-2.4f,19,1.45f);
  }else if(area=="D"){
      for(int j=-1;j<=1;j+=2){
    Banana(DX+j*3.2f,DZ-14.73f,1.06f);
    Grow(broad,"BirdsNest","FramePlant",DX+j*3.18f,DZ-14.52f,1.41f);
   }
   int count=RoundToInt(39*EdgeDensity);
   for(int i=0;i<count;i++){
    float t=PI*2*i/count,r=PlazaRadius+R(1.45f,3.47f),x=DX+r*Cos(t),z=DZ+r*Sin(t);
    if(Road(x,z)<2.3f||Abs(x-DX)<3.25f&&z<DZ)continue;
    if(i%5==0)Grow(small,"Palm","Palm",x,z,R(.9f,1.31f));else Tree(x,z,R(.88f,1.24f),i%3==0);
    Banana(x-Cos(t),z-Sin(t),R(.88f,1.42f));
   }
  }else{
   float cx=area=="C1"?32:54;
   for(int i=0;i<36;i++){
    float x=cx+R(-10,10),z=R(8.5f,13.1f);
    if(i%9==0)Grow(small,"Palm","Palm",x,z,1.27f);else if(i%3==0)Banana(x,z,1.11f);else Grow(bush,RandomID("Bush_",3),"Shrub",x,z,1.28f);
   }
   if(area=="C1"){
    Banana(25.46f,.32f,.94f);Banana(38.86f,.91f,1.04f);
    Grow(broad,"BirdsNest","FramePlant",29,-3.86f,1.19f);Grow(broad,"BirdsNest","FramePlant",35.46f,-3.72f,1.21f);
   }
   for(int i=0;i<56;i++){
    float x=cx+R(-9,9),z=R(-1.4f,6);if(area=="C2"&&Abs(x-cx)<7)continue;
    if(i%5==0)Fern(x,z,.71f);else Grow(grass,"Grass_M_1","Grass",x,z,R(.44f,.93f));
   }
  }
 }
}


