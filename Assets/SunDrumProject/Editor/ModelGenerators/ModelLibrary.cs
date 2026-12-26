using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using static SD;
using Object=UnityEngine.Object;
public static partial class SunWorld {
 public const string Menu="Tools/Sun Drum Project/";
 public const string Main=Root+"Scenes/SunDrum_MainWorld.unity";
 static Transform Group(Transform p,string n,Vector3 pos=default)=>Node(n,p,pos).transform;
 static readonly string[] jungle={"WildBanana","Palm","ForestVine","ButtressRoots","BirdsNest"};
 static Dictionary<string,Func<GameObject>> Registry(){
  var all=new Dictionary<string,Func<GameObject>>{{"SunDrum",DrumPillar.Drum},{"TotemPillar",DrumPillar.Pillar},
   {"StiltHouse",HouseStatue.House},{"GoddessStatue",HouseStatue.Statue}};
  foreach(var kv in Craft.Catalog())all.Add(kv.Key,kv.Value);
  for(int i=0;i<jungle.Length;i++){int index=i;all.Add(jungle[i],()=>Canopy.Plant(index));}return all;
 }
 static string Category(string id){
  if(id=="SunDrum"||id=="TotemPillar"||id=="GoddessStatue")return "CoreModels";
  if(id=="StiltHouse")return "Buildings";if(jungle.Contains(id))return "Vegetation";
  return " HideDryingRack HideRoll RawLog HollowedLog DrumShell WoodMallet WoodChisel WoodShavings Offcuts Workbench ".Contains(" "+id+" ")?"DrumWorkshop":"CulturalObjects";
 }
 static string PrefabPath(string id)=>Root+"Prefabs/"+Category(id)+"/PF_"+id+".prefab";
 static GameObject Generate(string id,Func<GameObject> make,bool alternative=false){
  string cat=Category(id); Dir(Root+"Prefabs/"+cat);
  string path=PrefabPath(id);var old=AssetDatabase.LoadAssetAtPath<GameObject>(path);
  if(old&&!alternative&&old.GetComponentsInChildren<MeshFilter>(true).All(f=>f.sharedMesh&&f.GetComponent<Renderer>()&&f.GetComponent<Renderer>().sharedMaterials.All(m=>m)))return old;
  if(old)path=AssetDatabase.GenerateUniqueAssetPath(path);
  ResetCache();GameObject go=make();
  try{
   go.name=Path.GetFileNameWithoutExtension(path);
   var folder=Dir(Root+"Models/"+((cat=="CoreModels"||cat=="Buildings")?id:cat));
   StoreMeshes(go,AssetDatabase.GenerateUniqueAssetPath(folder+"/SM_"+id+".asset"));
   var asset=PrefabUtility.SaveAsPrefabAsset(go,path,out bool ok);
   if(!ok)throw new Exception(path);
   Debug.Log($"Created {path}, {go.GetComponentsInChildren<MeshFilter>(true).Length} mesh renderers.");
   return asset;
  }finally{Object.DestroyImmediate(go);}
 }
 [MenuItem(Menu+"Generate Missing Models")]
 public static void Models(){
  Dir(Root+"Models/Environment");Dir(Root+"Prefabs/Environment");
  foreach(var item in Registry())Generate(item.Key,item.Value);
  AssetDatabase.SaveAssets();
 }
 [MenuItem(Menu+"Generate Core Models")]
 static void NewModel(){
  var menu=new GenericMenu();
  foreach(var item in Registry()){
   var kv=item;
   menu.AddItem(new GUIContent(Category(kv.Key)+"/"+kv.Key+"  (new copy)"),false,()=>{
    Selection.activeObject=Generate(kv.Key,kv.Value,true);AssetDatabase.SaveAssets();EditorGUIUtility.PingObject(Selection.activeObject);
   });
  }
  menu.ShowAsContext();
 }
 public static GameObject Spawn(string id,Transform parent,string name,Vector3 pos,float yaw=0,float scale=1){
  var source=AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(id));
  if(!source)throw new Exception("Missing prefab "+id);
  return Place(source,parent,name,pos,yaw,scale);
 }
 static GameObject Place(GameObject source,Transform parent,string name,Vector3 pos,float yaw,float scale){
  var go=(GameObject)PrefabUtility.InstantiatePrefab(source,parent);
  go.name=name;var tr=go.transform;tr.localPosition=pos;tr.localRotation=Quaternion.Euler(0,yaw,0);tr.localScale*=scale;
  PrefabUtility.RecordPrefabInstancePropertyModifications(go);
  PrefabUtility.RecordPrefabInstancePropertyModifications(tr);return go;
 }
 public static Bounds BoundsOf(GameObject go){
  var rs=go.GetComponentsInChildren<MeshRenderer>();var bounds=rs.First().bounds;
  foreach(var r in rs)bounds.Encapsulate(r.bounds);return bounds;
 }
 public static void ReportAssets(){
  var lines=new List<string>();
  foreach(var guid in AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/TriForge Assets"})){
   var s=AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
   if(s&&s.GetComponentInChildren<MeshRenderer>()){
    var o=Object.Instantiate(s);var b=BoundsOf(o);lines.Add($"{s.name}\t{b.size:F2}\t{b.min.y:F2}");Object.DestroyImmediate(o);
   }
  }
  File.WriteAllLines("ProjectDocumentation/ForestBounds.tsv",lines.OrderBy(x=>x));
 }
}
