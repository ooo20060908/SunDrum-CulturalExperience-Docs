using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
using System.Linq;
using System.Collections.Generic;
public static class GiltSurvey {
 public static readonly string root=Path.Combine(Path.GetTempPath(),"SunDrum-Gilt-1216");
 public static void Before(){
  EditorSceneManager.OpenScene(SunWorld.Main);
  var ls=new List<string>();
  foreach(var k in Object.FindObjectsOfType<Renderer>(true).SelectMany(r=>r.sharedMaterials.Where(m=>m).Select(m=>(r,m))).GroupBy(g=>g.m).OrderBy(g=>g.Key.shader.name)){
   var m=k.Key;var sh=m.shader;
   string Line(int i){
    string n=sh.GetPropertyName(i);
    if(sh.GetPropertyType(i)==UnityEngine.Rendering.ShaderPropertyType.Texture){var t=m.GetTexture(n);return t?n+"="+t.name:"";}
    if(sh.GetPropertyType(i)==UnityEngine.Rendering.ShaderPropertyType.Color)return n+"="+ColorUtility.ToHtmlStringRGBA(m.GetColor(n));
    return (n=="_Mode"||n.Contains("Clip")||n.Contains("Cutoff"))?n+"="+m.GetFloat(n):"";
   }
   ls.Add(sh.name+"\t"+m.name+"\t"+k.Count()+"\t"+k.First().r.name+"\t"+string.Join(" ",Enumerable.Range(0,sh.GetPropertyCount()).Select(Line).Where(l=>l.Length>0)));
  }
  File.WriteAllLines(root+"/materials.tsv",ls);
  foreach(var t in Terrain.activeTerrains)Debug.Log("GILT "+t.name+" "+t.terrainData.size+" layers "+t.terrainData.terrainLayers.Length+" details "+t.terrainData.detailPrototypes.Length+" trees "+t.terrainData.treeInstanceCount);
  Photos("before");
 }
 public static void Photos(string name, bool all=false){
  AmberFX.Preview(); var c=Camera.main;c.aspect=16f/9;
  Directory.CreateDirectory(root+"/"+name);
  foreach(var v in Object.FindObjectsOfType<SunDrumView>().OrderBy(o=>o.name)){
   if(!all&&v.name!="Camera_A_Opening"&&v.name!="Camera_B_Goddess"&&!v.name.StartsWith("Camera_F_"))continue;
   SunWorld.SetView(c,v);RenderSettings.fog=v.name!="Camera_World_Aerial";
   SunWorld.Photo(c,root+"/"+name+"/"+v.name+".png");Debug.Log("GILT "+v.name);
  }
  RenderSettings.fog=true;
 }
}

