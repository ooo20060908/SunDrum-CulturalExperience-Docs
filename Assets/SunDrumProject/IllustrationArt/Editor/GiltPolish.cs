using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering.Universal;
using System.IO;
using System.Linq;
using System;
using static UnityEngine.Mathf;
using O=UnityEngine.Object;
public static partial class GiltStudio{
 static void Leather(){
  string path=Home+"InkMaps/StretchedHide.png";
  if(!File.Exists(path)){
   const int n=1024;
   var t=new Texture2D(n,n,TextureFormat.RGBA32,false);
   var pixels=new Color32[n*n];
   for(int y=0;y<n;y++)for(int x=0;x<n;x++){
    float a=(x+.5f)/n*PI*2,v=(y+.5f)/n;
    float u=Cos(a)*v,w=Sin(a)*v;
    float blob=PerlinNoise(4*u+11,4*w+67);
    float grain=PerlinNoise(39*u+47,39*w+51);
    float jag=(grain-.5f)*.02f+Cos(5*a)*.022f;
    float tension=Abs(Sin(a*9));
    float r=v+jag+.13f*(1-tension);
    float rim=Max(0,1-Abs(v+.28f*jag-.972f)*132f);
    float fold=Max(0,1-tension*4)*SmoothStep(0,1,InverseLerp(.37f,.95f,v));
    float d=.24f+.08f*grain+.14f*(blob-.5f)+.3f*Pow(v,3)+.55f*fold+.22f*rim;
    if(r>.84f)d+=.14f;
    if(r>.975f)d-=.26f;
    if(blob>.62f)d+=.075f;
    pixels[y*n+x]=Color.Lerp(Color.white,C("74372E"),d);
   }
   t.SetPixels32(pixels);t.Apply();File.WriteAllBytes(path,t.EncodeToPNG());O.DestroyImmediate(t);AssetDatabase.ImportAsset(path);
   var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.wrapModeU=TextureWrapMode.Repeat;importer.wrapModeV=TextureWrapMode.Clamp;importer.SaveAndReimport();
  }
  var hide=AssetDatabase.LoadAssetAtPath<Material>(Home+"FlatKit/CulturalObject/MAT_Craft_BuffHide_Ink.mat");
  hide.SetTexture("_BaseMap",Map("StretchedHide"));hide.SetFloat("_TextureImpact",.92f);
  hide.SetColor("_BaseColor",C("EB9C54"));hide.SetColor("_ColorDim",C("B76B3B"));EditorUtility.SetDirty(hide);
 }
 public static void Polish(){
  if(!Application.isBatchMode)throw new Exception();
  var sc=EditorSceneManager.OpenScene(Review);
  var cam=Camera.main;cam.aspect=16f/9;
  Leather();
  var aa=cam.GetUniversalAdditionalCameraData();
  aa.antialiasing=AntialiasingMode.SubpixelMorphologicalAntiAliasing;
  aa.antialiasingQuality=AntialiasingQuality.High;Mark(aa);
  var items=O.FindObjectsOfType<Renderer>(true);
  var shaders=items.SelectMany(r=>r.sharedMaterials).Where(m=>m).Distinct().GroupBy(m=>m.shader.name);
  File.WriteAllLines(Docs+"ShaderGroups.tsv",shaders.Select(g=>g.Key+"\t"+g.Count()));
  var stray=items.Where(r=>r.sharedMaterials.Any(m=>!m||!m.shader||m.shader.name.StartsWith("TriForge")||m.shader.name=="SunDrum/Amber Grove"||m.shader.name.EndsWith("Lit")));
  Debug.Log("GILT legacy shader slots "+stray.Count());
  var guide=O.FindObjectsOfType<Transform>(true).Where(t=>t.name.Contains("Position")||t.name.Contains("Slot")||t.name.Contains("Actor")||t.name.Contains("Waypoint")||t.name.Contains("Elder")||t.GetComponent<SunDrumView>()).Select(t=>t.name+"\t"+t.position).ToArray();
  File.WriteAllLines(Docs+"Positions.tsv",guide);
  AssetDatabase.SaveAssets();if(!EditorSceneManager.SaveScene(sc))throw new Exception();
  EditorSceneManager.OpenScene(Review);SunWorld.Check();
  GiltSurvey.Photos("finalProof",true);
 }
 public static void AuditAndPlay(){
  if(!Application.isBatchMode)return;
  SunWorld.Survey();
  if(!File.ReadAllLines("ProjectDocumentation/Validation.txt").Contains("Errors 0")){EditorApplication.Exit(2);return;}
  GiltRecord.Begin();
 }
}
