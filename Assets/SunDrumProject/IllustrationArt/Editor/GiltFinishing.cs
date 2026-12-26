using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
public static partial class GiltStudio {
 static void PressedHide(){
  string path=Home+"InkMaps/PressedHide.png";if(File.Exists(path))return;
  const int n=1024;
  var t=new Texture2D(n,n,TextureFormat.RGBA32,false);var pixels=new Color32[n*n];
  for(int y=0;y<n;y++)for(int x=0;x<n;x++){
   float u=(x+.5f)*2/n-1,v=(y+.5f)*2/n-1;
   float a=Atan2(v,u);float d=Sqrt(u*u+v*v);
   float broad=PerlinNoise(2*u+19,2*v+67),grain=PerlinNoise(38*u+43,38*v+74);
   float r=d+(.53f-grain)*.012f+.006f*Sin(a*13)+.004f*Sin(a*17);
   float press=SmoothStep(0,1,InverseLerp(.76f,1,r));
   float fold=SmoothStep(0,1,InverseLerp(.93f,.96f,r+.031f*Cos(a*45)+.018f*Cos(a*54)));
   float ink=Max(0,1-Abs(r-.938f)*128)*.19f+Max(0,1-Abs(r-.9f)*165)*.06f;
   float worn=PerlinNoise(u*10+11,v*10+37);
   float tooth=PerlinNoise(u*230+238,v*230+250);
   float f=.62f*press+.23f*fold+ink+.108f*(.58f-broad)+.024f*(1-worn)+.05f*(1-grain)+.043f*(1-tooth);
   if(worn<.32f)f+=.031f;if(worn>.68f)f-=.026f;
   pixels[x+y*n]=Color.Lerp(Color.white,C("A95E30"),f);
  }
  t.SetPixels32(pixels);t.Apply();File.WriteAllBytes(path,t.EncodeToPNG());Object.DestroyImmediate(t);AssetDatabase.ImportAsset(path);
 }
 static void Retouch(bool sample){
  foreach(var name in new[]{"East","West"}){
   var m=AssetDatabase.LoadAssetAtPath<Material>(Home+"Trees/Tamarind_"+name+".mat");
   m.SetColor("_Ink",C("1B1113"));m.SetColor("_Dusk",C("301B20"));m.SetColor("_Wood",C(name=="East"?"351D19":"40231D"));
   m.SetColor("_Copper",C(name=="East"?"572F22":"5B3020"));m.SetColor("_Rim",C("DA8239"));
   m.SetColor("_Leaf",C("91411E"));m.SetColor("_LightLeaf",C("DF9446"));m.SetFloat("_Glaze",.62f);EditorUtility.SetDirty(m);
  }
  void Part(string name,V step){
    var tree=GameObject.Find(name);if(!tree)return;
    var t=tree.transform;var ground=Terrain.activeTerrain;
    V p=t.position+step;
    p.y=ground.SampleHeight(p)+ground.transform.position.y-.14f;
    t.position=p;if(name=="A_Tree_Canopy_1374")t.localScale=V.Scale(t.localScale,new V(1,1.15f,1));Mark(t);
  }
  Part("B_Tree_Canopy_013",new V(-2.67f,0,1.66f));
  Part("A_Tree_Canopy_1374",new V(.83f,0,.56f));
  void Roots(string parent,string side,float factor){
   var roots=GameObject.Find(parent+"/GiltTrees/"+side+"/ButtressRoots").transform;
   roots.localScale=new V(factor,1,.73f);Mark(roots);
  }
  Roots("02_Area_A_Opening","East_Copper",.51f);
  if(!sample){
   Roots("03_Area_B_Goddess","West_Umber",.53f);
   Roots("05_Area_C2_DrumWorkshop","East_Copper",.72f);
  }
  var cam=Camera.main;
  var list=Object.FindObjectsOfType<LODGroup>().Where(t=>t.name.Contains("Tree")).Select(t=>{
   V p=t.transform.position;V q=cam.WorldToViewportPoint(p+V.up*4);
   return new{t,p,q};
  }).Where(h=>h.q.x>.18&&h.q.x<1.23f&&h.p.z>-.4&&h.p.z<24).OrderBy(t=>t.p.z);
  File.WriteAllLines(GiltSurvey.root+"/Canopy.tsv",list.Select(h=>h.t.name+"\t"+h.p+"\t"+h.q+"\t"+h.t.size+"\t"+h.t.transform.localScale));
 }
}
