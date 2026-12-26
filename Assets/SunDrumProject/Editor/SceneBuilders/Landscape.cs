using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using static UnityEngine.Mathf;
using static SD;

public static partial class SunWorld {
 public const float PlazaRadius=14.5f, RoadWidth=2.75f, Density=1, EdgeDensity=1;
 const float DX=5.6f,DZ=60,Span=144,X0=-49,Z0=-37;
 static float D(float x,float z,float x0,float z0)=>Sqrt((x-x0)*(x-x0)+(z-z0)*(z-z0));
 static float Smooth(float a,float b,float t)=>SmoothStep(0,1,InverseLerp(a,b,t));
 static float Flow(float z)=>1.95f+1.72f*Sin(.36f*z+.42f)+1.3f*Sin(z*.67f-.6f)-9*Smooth(4,17,z)+6*Smooth(-3,-11,z)-19*Smooth(23,44,z);
 static float Width(float z)=>1.68f+.4f*Sin(z*.34f)+.22f*Cos(z*.62f);
 static float Lane(float x)=>-3.75f-.84f*Sin(x*.33f);
 static float Trail(float z)=>5.6f+6*Sin((z-26)*.163f);
 static float Road(float x,float z){
  float a=Abs(z-Lane(x))+Max(0,Max(-x,x-55));
  float b=Abs(x-(z*.36f+1.25f))+Max(0,Max(-1-z,z-20));
  float c=Abs(x-Trail(z))+Max(0,Max(27-z,z-47));
  float d=Abs(z-54)+Max(0,Abs(x-DX)-23);
  float exhibit=Abs(z)*1.7f+Max(0,Max(26-x,x-38));return Min(exhibit,Min(Min(a,b),Min(c,d)));
 }
 static float Ground(float x,float z){
  float n=PerlinNoise(x*.038f+38,z*.038f+53);
  float fine=PerlinNoise(x*.23f+76,z*.23f+44);
  float outer=Smooth(41,70,Max(Abs(z-31),Abs(x-22)));
  float h=n*3.1f+fine*.65f+.18f*Sin(x*.4f)+outer*(5+12*n);
  h+=Smooth(27,37,z)*Smooth(47,39,z)*(2.6f+3*n);
  h=Lerp(h,(n-.5f)*.86f+(fine-.5f)*.34f,Smooth(22,10,D(x,z,1,1)));
  h=Lerp(h,.01f,Smooth(4,2,D(x,z,-1.8f,.4f)));
  h=Lerp(h,.18f+.13f*Sin(x*.3f)+.11f*Cos(z*.32f),Smooth(14,5,Abs(z+2)+Max(0,Max(11-x,x-55))));
  h=Lerp(h,.24f,Smooth(17,11,D(x,z,54,3)));
  h=Lerp(h,1.28f,Smooth(7,0,Max(Abs(x-9)-11.5f,Abs(z-24)-7.5f)));
  h=Lerp(h,1.32f+.38f*Sin((z-26)*.21f),Smooth(5,1.4f,Abs(x-Trail(z)))*Smooth(27,31,z)*Smooth(52,44,z));
  h=Lerp(h,1.2f,Smooth(PlazaRadius+5,PlazaRadius+.45f,D(x,z,DX,DZ)));
  float river=Abs(x-Flow(z))/Width(z);
  h=Lerp(h,-.12f+(fine-.5f)*.22f,Smooth(2.7f,1,river));
  h=Lerp(h,-.86f+.15f*fine,Smooth(1.13f,.69f,river));
  return h;
 }
 static Vector3 G(float x,float z,float extra=0)=>new Vector3(x,Ground(x,z)+extra,z);
 static T Vendor<T>(string name) where T:UnityEngine.Object {
  var path=AssetDatabase.FindAssets(name,new[]{"Assets/TriForge Assets"}).Select(AssetDatabase.GUIDToAssetPath).First(p=>System.IO.Path.GetFileNameWithoutExtension(p)==name);
  return AssetDatabase.LoadAssetAtPath<T>(path);
 }
 static string Fresh(string file)=>AssetDatabase.GenerateUniqueAssetPath(Root+file);
 static Material Custom(string path,string shader){
  path=Root+path+".mat"; Dir(System.IO.Path.GetDirectoryName(path));var m=AssetDatabase.LoadAssetAtPath<Material>(path);
  if(!m){m=new Material(Shader.Find(shader));AssetDatabase.CreateAsset(m,path);}return m;
 }
 static void TerrainAndRiver(Transform root){
  int n=513,r=512;
  var td=new TerrainData{heightmapResolution=n,alphamapResolution=r,size=new Vector3(Span,32,Span),baseMapResolution=1024};
  AssetDatabase.CreateAsset(td,Fresh("Terrain/TerrainData/TD_Rainforest.asset"));var heights=new float[n,n];var alpha=new float[r,r,5];
  for(int j=0;j<n;j++)for(int i=0;i<n;i++){
   float x=X0+Span*i/(n-1),z=Z0+Span*j/(n-1);
   heights[j,i]=(Ground(x,z)+3)/32;
   if(i>=r||j>=r)continue;
   float f=PerlinNoise(x*.28f+47,z*.28f+80),g=PerlinNoise(x*.117f+36,z*.117f+29);
   float path=Smooth(RoadWidth*.85f,RoadWidth*.23f,Road(x,z)+.66f*(f-.5f));
   float bed=Smooth(Width(z)+.9f,Width(z)*.6f,Abs(x-Flow(z))+.32f*(f-.5f));
   float earth=Max(path,Max(Smooth(PlazaRadius+1,PlazaRadius-1,D(x,z,DX,DZ)),Smooth(8,2,D(x,z,54,4))*.83f));
   float moss=Smooth(.53f,.18f,g)*.73f,grass=Smooth(.16f,.65f,f*.49f+g*.51f);
   alpha[j,i,4]=bed;alpha[j,i,3]=earth*(1-bed);
   float rest=(1-bed)*(1-earth);alpha[j,i,2]=rest*moss;alpha[j,i,1]=rest*(1-moss)*grass;alpha[j,i,0]=rest*(1-moss)*(1-grass);
  }
  var layers=new List<TerrainLayer>();
  foreach(string s in new[]{"ForestGround_01","Grass_01","TerrainMoss_01","Soil_01","Rock_01"}){
   var path=Root+"Terrain/TerrainLayers/TL_"+s+".terrainlayer";var l=AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
   if(!l){l=UnityEngine.Object.Instantiate(Vendor<TerrainLayer>("TL_fwOF_"+s));l.tileSize=Vector2.one*(s.StartsWith("Grass")?3.4f:4.6f);l.normalScale=.68f;AssetDatabase.CreateAsset(l,path);}
   layers.Add(l);
  }
  td.terrainLayers=layers.ToArray();td.SetHeights(0,0,heights);td.SetAlphamaps(0,0,alpha);td.SetBaseMapDirty();EditorUtility.SetDirty(td);
  
  var terrain=Terrain.CreateTerrainGameObject(td);terrain.name="Terrain";terrain.transform.SetParent(root);terrain.transform.position=new Vector3(X0,-3,Z0);
  var t=terrain.GetComponent<Terrain>();t.drawInstanced=true;t.heightmapPixelError=2;t.basemapDistance=120;
  t.materialTemplate=Custom("Materials/Environment/MAT_ForestFloor","Universal Render Pipeline/Terrain/Lit");
  var sh=new Shape();for(int i=0;i<=720;i++){
   float z=Z0+Span*i/720,x=Flow(z),w=Width(z)*1.13f;
   sh.V(new Vector3(x-w,-.262f,z),0,z);int k=sh.V(new Vector3(x+w,-.262f,z),1,z);
   if(i>0)sh.Q(k-3,k-1,k,k-2);
  }
  var stream=Custom("Materials/Water/MAT_River","SunDrum/River");
  if(!stream.GetTexture("_Grain"))stream.SetTexture("_Grain",Mat("River_Bed","#6d917e","stone").GetTexture("_BaseMap"));
  var river=Part(Group(root,"SharedRiver"),"River_ShallowChannel",sh.Done("River"),stream);
  river.layer=4;river.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
  StoreMeshes(river,Fresh("Models/Environment/SM_River.asset"));
 }
 static void LightPools(Transform group){
  var m=Custom("Materials/Environment/MAT_Sunbeams","SunDrum/LightShaft");
  var sh=new Shape();sh.Q(sh.V(new Vector3(-1,0,0),0,0),sh.V(new Vector3(1,0,0),1,0),sh.V(new Vector3(.55f,1,0),1,1),sh.V(new Vector3(-.55f,1,0),0,1));
  var mesh=sh.Done("SunShaft");AssetDatabase.CreateAsset(mesh,Fresh("Models/Environment/SM_SunShaft.asset"));
  foreach(var p in new[]{new Vector3(-5,-1,2),new Vector3(0,-1,6),new Vector3(6,0,15),new Vector3(11,0,19),new Vector3(24,0,4),new Vector3(34,0,6),new Vector3(48,0,7),new Vector3(56,0,8),new Vector3(2,0,63),new Vector3(-3,0,58)}){
   for(int j=0;j<3;j++){
    var go=Part(group,"Light_Shaft_"+group.childCount,mesh,m,p+new Vector3(j*1.26f,0,.25f*j));
    go.transform.localScale=new Vector3(j==0?1.58f:j==1?.34f:.72f,18,1);
    go.transform.rotation=Quaternion.Euler(-8,0,-33);go.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
   }
  }
 }
}



