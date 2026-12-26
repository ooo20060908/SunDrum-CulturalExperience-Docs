using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

public static partial class SunWorld {
 // A repeatable static render sample, not a player framerate measurement.
 public static void Survey(){
  EditorSceneManager.OpenScene(Main);Check();
  var log=new List<string>{"SunDrum_MainWorld | 1920 x 1080 | "+SystemInfo.graphicsDeviceName,
    "Editor batch. Camera.Render x 30 per fixed position after warm-up. Includes a final GPU readback. Not player FPS."};
  var c=Object.Instantiate(Camera.main);c.enabled=false;Object.DestroyImmediate(c.GetComponent<AudioListener>());
  var rt=RenderTexture.GetTemporary(1920,1080,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
  var pixel=new Texture2D(1,1,TextureFormat.RGB24,false);var old=RenderTexture.active;
  void Finish(){RenderTexture.active=rt;pixel.ReadPixels(new Rect(0,0,1,1),0,0);RenderTexture.active=old;}
  try{
   c.targetTexture=rt;c.aspect=16f/9;
   foreach(string id in new[]{"A_Opening","B_Goddess","C_Culture","C_DrumWorkshop","D_Plaza"}){
    var view=GameObject.Find("Camera_"+id).GetComponent<SunDrumView>();SetView(c,view);
    for(int i=0;i<6;i++)c.Render();Finish();
    var timer=System.Diagnostics.Stopwatch.StartNew();
    for(int i=0;i<30;i++)c.Render();Finish();timer.Stop();
    log.Add($"{id}  {timer.Elapsed.TotalMilliseconds/30:F2} ms/render");
   }
  }finally{c.targetTexture=null;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(c.gameObject);Object.DestroyImmediate(pixel);}
  var terrain=Terrain.activeTerrain;Physics.SyncTransforms();
  log.Add("Route checks every 0.10 m. Terrain clearance and collider overlap in a 0.12 m radius.");
  foreach(Transform route in GameObject.Find("07_TransitionPaths").transform){
   if(route.name=="Path_B_To_D")continue;
   float distance=float.PositiveInfinity;var hits=new HashSet<string>();
   for(int i=1;i<route.childCount;i++){
    var a=route.GetChild(i-1).position;var b=route.GetChild(i).position;
    var n=Mathf.CeilToInt(Vector3.Distance(a,b)*10);
    for(int j=0;j<=n;j++){
     var pt=Vector3.Lerp(a,b,(float)j/n);
     float dh=pt.y-terrain.SampleHeight(pt)-terrain.transform.position.y;
     distance=Mathf.Min(dh,distance);
     foreach(var hit in Physics.OverlapSphere(pt,.12f))hits.Add(hit.name);
    }
   }
   log.Add($"{route.name}  min ground clearance {distance:F2} m, collider hits {hits.Count} {string.Join(", ",hits)}");
  }
  var drum=GameObject.Find("A_SunDrum_01");var box=BoundsOf(drum);var cam=Camera.main;cam.aspect=16f/9;
  var pt1=cam.WorldToViewportPoint(box.center+Vector3.up*box.extents.y);
  var pt2=cam.WorldToViewportPoint(box.center-Vector3.up*box.extents.y);
  log.Add($"Opening drum center x {cam.WorldToViewportPoint(box.center).x:F3} center-plane height {pt1.y-pt2.y:F3}");
  File.WriteAllLines("ProjectDocumentation/RenderSurvey.txt",log);Debug.Log(string.Join("\n",log));
 }
}
