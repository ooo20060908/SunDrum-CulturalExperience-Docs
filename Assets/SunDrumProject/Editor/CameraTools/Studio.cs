using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static SD;
using Object=UnityEngine.Object;

public static partial class SunWorld {
 public const string Pictures="PreviewScreenshots/";
 public static void Photo(Camera c,string path,int w=1920,int h=1080){
  var rt=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB,1);
  var old=RenderTexture.active;var before=c.targetTexture;
  var tex=new Texture2D(w,h,TextureFormat.RGB24,false);
  try{
   c.targetTexture=rt; c.Render(); c.Render(); RenderTexture.active=rt;
   tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();
   Directory.CreateDirectory(Path.GetDirectoryName(path));File.WriteAllBytes(path,tex.EncodeToPNG()); Debug.Log("Captured "+path);
  }finally{c.targetTexture=before;RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(tex);}
 }
 public static void Study(){
  EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
  Models();ReportAssets();
  RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=Hex("C8D5DD");RenderSettings.ambientEquatorColor=Hex("99A19B");RenderSettings.ambientGroundColor=Hex("A09888");
  RenderSettings.fog=false;
  var sun=Node("Studio_Key").AddComponent<Light>();sun.type=LightType.Directional;sun.transform.rotation=Quaternion.Euler(42,36,0);sun.intensity=1.56f;sun.shadows=LightShadows.Soft;
  var fill=Node("Studio_Rim").AddComponent<Light>();fill.type=LightType.Directional;fill.transform.rotation=Quaternion.Euler(46,211,0);fill.intensity=1.2f;
  var c=Node("StudyCamera").AddComponent<Camera>();c.clearFlags=CameraClearFlags.SolidColor;c.backgroundColor=Hex("#334140");c.fieldOfView=27;c.aspect=16f/9;
  var floor=Box(null,"StudioFloor",Vector3.down*.11f,new Vector3(100,.2f,100),Mat("StudioFloor","#536463","plain"));
  foreach(string key in new[]{"SunDrum","SunDrum_Side","SunDrum_Back","TotemPillar","StiltHouse","GoddessStatue","HideDryingRack"}){
   var source=AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(key.Split('_')[0]));
   var go=Object.Instantiate(source);
   var b=BoundsOf(go);Debug.Log($"Study: {key} {b.size}  min:{b.min}");
   float angle=key.EndsWith("Side")?83:key.EndsWith("Back")?160:key=="StiltHouse"?-21:key=="SunDrum"?-6:14;
   float dist=Mathf.Max(b.size.y*1.18f,b.size.x*.74f)/(.476f)+b.extents.z*.82f;
   c.transform.position=b.center+Quaternion.Euler(7,angle,0)*Vector3.back*dist;c.transform.LookAt(b.center);
   Photo(c,Pictures+"Models/"+key+".png",1536,864);
   Object.DestroyImmediate(go);
  }
  EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
 }
}
