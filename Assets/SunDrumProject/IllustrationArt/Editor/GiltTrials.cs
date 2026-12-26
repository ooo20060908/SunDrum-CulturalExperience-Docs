using UnityEngine;
using UnityEditor;
using System.Linq;
using UnityEditor.SceneManagement;
// A/B tests in memory. These trials do not overwrite the source materials.
public static class GiltTrials{
 public static void Run(){
 EditorSceneManager.OpenScene(SunWorld.Main);
 var cam=Camera.main;cam.aspect=16f/9;
 var v=Object.FindObjectsOfType<SunDrumView>().First(x=>x.name=="Camera_A_Opening"); SunWorld.SetView(cam,v);
 var r=Object.FindObjectsOfType<MeshRenderer>().Where(x=>Vector3.Distance(x.bounds.center,new Vector3(-1.79f,1,.47f))<1.85f).ToArray();
 var sky=new Material(Shader.Find("FlatKit/GradientSkybox")); RenderSettings.skybox=sky;
 var t=Terrain.activeTerrain;t.materialTemplate=new Material(Shader.Find("FlatKit/Terrain"));
 var f=Shader.Find("FlatKit/Stylized Surface With Outline");var flat=Shader.Find("FlatKit/Stylized Surface");
 var ramp=new Texture2D(256,1,TextureFormat.RGBA32,false,true){wrapMode=TextureWrapMode.Clamp};
 var curve=Object.Instantiate(ramp);
 for(int i=0;i<256;i++){ramp.SetPixel(i,0,Color.white*(i<75?0:i<166?.55f:1));curve.SetPixel(i,0,Color.white*Mathf.SmoothStep(0,1,i/255f));}
 ramp.Apply();curve.Apply();
 var fern=Object.FindObjectsOfType<MeshRenderer>().Where(x=>x.sharedMaterial&&x.sharedMaterial.name=="M_fwOF_Ferns_01").OrderBy(x=>Vector3.Distance(x.bounds.center,cam.transform.position)).Take(8).ToArray();
 foreach(var a in fern){var m=new Material(flat);m.mainTexture=a.sharedMaterial.GetTexture("_ColorMap");m.SetFloat("_AlphaClip",1);m.SetFloat("_Cutoff",.51f);m.EnableKeyword("_ALPHATEST_ON");m.SetFloat("_Cull",0);m.renderQueue=2450;a.sharedMaterial=m;}
 var orig=r.Select(o=>o.sharedMaterials).ToArray();
 for(int j=0;j<3;j++){
  int idx=0;foreach(var a in r)a.sharedMaterials=orig[idx++].Select(src=>{
   if(!src||!src.name.StartsWith("MAT_Drum"))return src;
   var m=new Material(src); if(j==0)m.shader=f;
   foreach(string s in new[]{"SINGLE","STEPS","CURVE"})m.DisableKeyword("_CELPRIMARYMODE_"+s);
   m.EnableKeyword("_CELPRIMARYMODE_"+new[]{"SINGLE","STEPS","CURVE"}[j]);m.SetFloat("_CelPrimaryMode",j+1);
   m.SetTexture("_CelStepTexture",ramp);m.SetTexture("_CelCurveTexture",curve);
   m.SetColor("_ColorDimSteps",m.color*.57f);m.SetColor("_ColorDimCurve",m.color*.5f);
   if(j==0){m.EnableKeyword("DR_OUTLINE_ON");m.SetFloat("_OutlineEnabled",1);m.SetColor("_OutlineColor",Color.magenta);m.SetFloat("_OutlineWidth",2);}
   if(j==1){m.EnableKeyword("DR_GRADIENT_ON");m.SetFloat("_GradientEnabled",1);m.SetColor("_ColorGradient",new Color(.18f,.07f,.06f,.53f));m.SetFloat("_GradientSize",3);m.SetFloat("_GradientCenterY",1.4f);}
   if(j==2){m.EnableKeyword("DR_RIM_ON");m.SetFloat("_RimEnabled",1);m.EnableKeyword("DR_SPECULAR_ON");m.SetFloat("_SpecularEnabled",1);m.SetColor("_FlatSpecularColor",Color.white);}
   return m;}).ToArray();
  SunWorld.Photo(cam,GiltSurvey.root+"/test"+j+".png",1280,720);
 }
 Debug.Log("GILT tested meshes "+r.Length+" cutout="+fern.Length+" outline="+f.isSupported+" terrain="+t.materialTemplate.shader.isSupported+" water="+(Shader.Find("FlatKit/Water")!=null));
 }
}
