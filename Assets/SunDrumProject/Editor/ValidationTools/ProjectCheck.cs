using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;
using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using Object=UnityEngine.Object;
public static partial class SunWorld {
 [MenuItem(Menu+"Validate Project")]
 public static void Check(){
  var sc=SceneManager.GetActiveScene();var all=sc.GetRootGameObjects().SelectMany(x=>x.GetComponentsInChildren<Transform>(true)).ToArray();
  var errors=new List<string>();var log=new List<string>();var objects=new List<string>{"Hierarchy\tAsset"};int prefabCount=0;
  var materials=new HashSet<Material>();var models=new HashSet<Mesh>();int listeners=0,cameras=0;
  foreach(var t in all){
   var g=t.gameObject;
   string path=t.name;var parent=t.parent;while(parent){path=parent.name+"/"+path;parent=parent.parent;}
   if(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(g)>0)errors.Add("Script "+path);
   if(PrefabUtility.GetPrefabInstanceStatus(g)==PrefabInstanceStatus.MissingAsset)errors.Add("Prefab "+path);
   string source=PrefabUtility.IsAnyPrefabInstanceRoot(g)?PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(g):"";
   if(source.Length>0)prefabCount++;
   objects.Add(path+"\t"+source);
   if(g.TryGetComponent(out AudioListener ear)&&ear.isActiveAndEnabled)listeners++;
   if(g.TryGetComponent(out Camera cam)&&cam.isActiveAndEnabled)cameras++;
   if(g.TryGetComponent(out MeshFilter f)){if(!f.sharedMesh||!AssetDatabase.Contains(f.sharedMesh))errors.Add("Mesh "+path);else models.Add(f.sharedMesh);}
   if(g.TryGetComponent(out Renderer renderer)){
    foreach(var m in renderer.sharedMaterials){
     if(!m||!m.shader||!m.shader.isSupported||m.shader.name.Contains("InternalErrorShader"))errors.Add("Material "+path);
     else materials.Add(m);
    }
   }
  }
  foreach(var m in materials){
   if(ShaderUtil.ShaderHasError(m.shader))errors.Add("Shader "+m.shader.name);
   var so=new SerializedObject(m);var prop=so.GetIterator();
   while(prop.Next(true))if(prop.propertyType==SerializedPropertyType.ObjectReference&&!prop.objectReferenceValue&&prop.objectReferenceInstanceIDValue!=0)errors.Add("Material reference "+m.name+" / "+prop.propertyPath);
  }
  foreach(string key in new[]{"A_SunDrum_01","B_GoddessStatue_01","B_StiltHouse_01","C1_CultureObjects","C2_HideDryingRack_001","C2_TotemPillar_001","D_TotemPillar_01","D_SunDrum_01","Participant_08","12_ManualEdits","Goddess_FocusPoint","SharedRiver","Camera_A_Opening","Interaction_Center"})
   if(!all.Any(t=>t.name==key))errors.Add("Missing "+key);
  if(cameras!=1||listeners!=1)errors.Add("Camera/audio count");
  if(!Terrain.activeTerrain||!Terrain.activeTerrain.terrainData||!Terrain.activeTerrain.materialTemplate)errors.Add("Missing terrain data or material");
  foreach(var kv in Registry()){
   var asset=AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(kv.Key));
   if(!asset||asset.GetComponentsInChildren<MeshFilter>(true).Any(f=>!f.sharedMesh))errors.Add("Model "+kv.Key);
  }
  log.Add($"Validation {sc.path} | Unity {Application.unityVersion} | {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
  log.Add($"Objects {all.Length}, Prefab instances {prefabCount}, unique meshes {models.Count}, renderer materials {materials.Count}, active cameras {cameras}, listeners {listeners}, camera markers {Object.FindObjectsOfType<SunDrumView>().Length}");
  log.Add($"Camera {Camera.main?.transform.position} | GPU {SystemInfo.graphicsDeviceName}");
    var td=Terrain.activeTerrain.terrainData;
  var maps=td.GetAlphamaps(0,0,td.alphamapResolution,td.alphamapResolution);
  for(int i=0;i<td.terrainLayers.Length;i++){
   float sum=0;for(int u=0;u<td.alphamapResolution;u+=4)for(int v=0;v<td.alphamapResolution;v+=4)sum+=maps[u,v,i];
   log.Add(td.terrainLayers[i].name+" mean "+(sum*16/td.alphamapResolution/td.alphamapResolution).ToString("F3"));
   if(sum<.001f)errors.Add("Terrain paint "+td.terrainLayers[i].name);
  }
  foreach(var name in names){var o=GameObject.Find(name);if(o)log.Add(name+"  "+o.GetComponentsInChildren<Transform>(true).Length);}
  log.Add("Errors "+errors.Count);log.AddRange(errors);Directory.CreateDirectory("ProjectDocumentation");File.WriteAllLines("ProjectDocumentation/Validation.txt",log);
  File.WriteAllLines("ProjectDocumentation/Hierarchy.tsv",objects);
  if(errors.Count>0)Debug.LogError("Validation errors "+errors.Count+" "+errors.First());else Debug.Log("Validation OK "+log[1]);
 }
 public static void Recheck(){
  EditorSceneManager.OpenScene(Main);Check();Capture();
 }
 const string Key="SunDrum.Smoke";
 static int frames;
 public static void PlayCheck(){
  EditorSceneManager.OpenScene(Main);Check();
  SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();
 }
 [InitializeOnLoadMethod] static void ResumeTest(){
  if(!Application.isBatchMode||!SessionState.GetBool(Key,false))return;
  EditorApplication.update+=Tick;
 }
 static void Tick(){
  if(!EditorApplication.isPlaying||!Application.isPlaying||Camera.main==null||Time.frameCount<12||frames++<8)return;
  EditorApplication.update-=Tick;SessionState.EraseBool(Key);
  var log=$"PlayCheck active={Application.isPlaying} scene={SceneManager.GetActiveScene().name} frames={Time.frameCount} camera={Camera.main.name} listeners={Object.FindObjectsOfType<AudioListener>().Length} device={SystemInfo.graphicsDeviceName}";
  Photo(Camera.main,Pictures+"PlayMode.png");Debug.Log(log);
  File.WriteAllText("ProjectDocumentation/PlayMode.txt",log);EditorApplication.Exit(0);
 }
 public static void OpenForEditing(){
  EditorSceneManager.OpenScene(Main);EditorApplication.delayCall+=FocusOpening;
 }
 static void FocusOpening(){
  var cam=Camera.main;var view=SceneView.lastActiveSceneView;
  if(view&&cam){
   var t=cam.transform;view.in2DMode=false;
   view.LookAt(t.position+t.forward*9,t.rotation,5.25f,false,true);view.sceneLighting=true;view.Repaint();
  }
  Selection.activeObject=null;EditorApplication.ExecuteMenuItem("Window/General/Game");
  Debug.Log("OPEN_SUNDRUM "+SceneManager.GetActiveScene().path+" | "+cam.name+" | "+cam.transform.position);
 }
}


