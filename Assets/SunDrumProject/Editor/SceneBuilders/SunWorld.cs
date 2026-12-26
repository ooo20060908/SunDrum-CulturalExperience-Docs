using System;
using System.Linq;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using static SD;
using V=UnityEngine.Vector3;
using Object=UnityEngine.Object;

public static partial class SunWorld {
 static void Paths(){
  var p=Node("07_TransitionPaths").transform;
  void Route(Transform parent,string name,params V[] vs){
   var path=Marks(parent,name,true);int j=0;
   foreach(var v in vs)Group(path,"Waypoint_"+(++j).ToString("00"),v);
  }
  Route(p,"Path_A_To_B",Opening,new V(.63f,1.9f,-3.4f),new V(2,2.24f,.22f),new V(5.41f,2.65f,4.51f),BView);
  V[] guide={Opening,new V(3.46f,2.26f,-4.86f),new V(6.5f,2.04f,-4.63f),new V(13,2.23f,-3.01f),new V(21.3f,2.05f,-5.1f),new V(32,2.03f,-7.86f)};
  Route(p,"Path_A_To_C1",guide);
  Route(p,"Path_C1_To_C2",guide[5],new V(38,2,-4.9f),new V(45,2.5f,-5.8f),new V(54,4.53f,-10.84f));
  Route(p,"Path_C1_ExhibitWalk",new V(25.5f,2.05f,0),new V(28,2,0),new V(32,2,0),new V(36,2,0),new V(38,2.2f,-2),new V(41,2.23f,-5));var road=Marks(p,"Path_B_To_D",true);
  for(int j=0;j<=17;j++){
   float z=29+j;Group(road,"Trail_"+(j+1).ToString("00"),G(Trail(z),z,.18f));
  }
  var fx=Node("11_FutureInteraction").transform;
  var myth=Marks(fx,"Mythology_Anchors");Group(myth,"Myth_Focus",drumPosition+V.up*1.5f);
  var lights=Marks(fx,"GuidingLight_Anchors");Group(lights,"GuidingLight_01",drumPosition+new V(-.42f,1.5f,-1));
  Group(lights,"GuidingLight_02",drumPosition+new V(.27f,1.5f,-1));Route(fx,"GuidingPath",guide.Skip(1).Concat(new[]{new V(41,2,-3),new V(54,2,1)}).ToArray());
  Group(fx,"Rain_FX_Root",new V(7,16,11));Group(fx,"Ring_FX_Root",drumPosition+new V(0,1.5f,-.97f));Group(fx,"FutureInteraction_Anchors");
 }
 static void Prepare(){
  Models();LoadStock();ResetCache();
 }
 static void Build(string path,bool first){
  var sc=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
  Prepare();
  var settings=Node("00_WorldSettings").transform;
  Group(settings,"World_Configuration");
  var env=Node("Environment_Settings",settings).AddComponent<TriForge.TFFWFoliageController>();env.WindStrength=0;env.EnableGrassWind=false;
  var shared=Node("01_SharedEnvironment").transform;Group(shared,"Terrain_Background");Group(shared,"SkyEnvironment");
  TerrainAndRiver(shared);Forest(shared,"Shared");
  for(int k=0;k<areas.Length;k++){Area(k);Debug.Log("Built "+areas[k]);}
  Paths();Cameras();Lights();GameObject.Find("11_FutureInteraction").transform.SetAsLastSibling();Node("12_ManualEdits");
  AssetDatabase.SaveAssets();
  if(!EditorSceneManager.SaveScene(sc,path))throw new Exception("Scene not saved");
  if(first)EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(path,true)};
  Debug.Log("Saved SunDrum "+path);
 }
 public static void FirstBatch(){
  if(File.Exists(Main))throw new Exception("Existing scene protected");
  Build(Main,true);Check();Capture();
 }
 [MenuItem(Menu+"Build All Scenes")]
 static void NewBuild(){
  bool first=!File.Exists(Main);
  if(!first&&!EditorUtility.DisplayDialog("完整重建","当前主场景和手工修改会保留。将在 Scenes 内另建一份全新场景。","新建副本","取消"))return;
  if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())Build(AssetDatabase.GenerateUniqueAssetPath(Main),first);
 }
 static void Rebuild(int i){
  if(!SceneManager.GetActiveScene().path.StartsWith(Root+"Scenes/")||EditorApplication.isPlaying)return;
  if(!EditorUtility.DisplayDialog("新区域副本","将在当前场景另建一个已禁用的区域，旧区域及手工修改保留。可手动比较、替换和保存。","生成","取消"))return;
  Prepare();var g=Area(i);g.name+="_Draft_"+DateTime.Now.ToString("HHmmss");g.SetActive(false);Undo.RegisterCreatedObjectUndo(g,"Add area variant");Selection.activeGameObject=g;AssetDatabase.SaveAssets();
 }
 [MenuItem(Menu+"Build Area A - Opening")]static void A()=>Rebuild(0);
 [MenuItem(Menu+"Build Area B - Goddess")]static void B()=>Rebuild(1);
 [MenuItem(Menu+"Build Area C1 - Culture")]static void C1()=>Rebuild(2);
 [MenuItem(Menu+"Build Area C2 - Drum Workshop")]static void C2()=>Rebuild(3);
 [MenuItem(Menu+"Build Area D - Ritual Plaza")]static void D()=>Rebuild(4);
 [MenuItem(Menu+"Organize Hierarchy")]
 static void Organize(){
  var sc=SceneManager.GetActiveScene();if(!sc.path.StartsWith(Root+"Scenes/"))return;
  if(!GameObject.Find("12_ManualEdits"))Undo.RegisterCreatedObjectUndo(Node("12_ManualEdits"),"Manual group");
  var group=sc.GetRootGameObjects().Where(o=>o.name.Length>2&&o.name[2]=='_').OrderBy(o=>o.name).ToArray();
  foreach(var o in group){Undo.RegisterFullObjectHierarchyUndo(o,"Sort scene");o.transform.SetAsLastSibling();}
  EditorSceneManager.MarkSceneDirty(sc);
 }
}



