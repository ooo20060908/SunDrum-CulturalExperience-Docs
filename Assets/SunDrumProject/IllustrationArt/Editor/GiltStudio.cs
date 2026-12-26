using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using O=UnityEngine.Object;
using V=UnityEngine.Vector3;
public static partial class GiltStudio {
 const string Home="Assets/SunDrumProject/IllustrationArt/",Review="Assets/SunDrumProject/Scenes/GiltReview.unity",Docs="ProjectDocumentation/Gilt/";
 static Color C(string h,float a=1f){if(!ColorUtility.TryParseHtmlString("#"+h,out var c))throw new ArgumentException(h);c.a=a;return c;}
 static Material Make(string group,string name,string shader,Material src=null){
  var path=SD.Dir(Home+group)+"/"+name+".mat";
  var m=AssetDatabase.LoadAssetAtPath<Material>(path);var sh=Shader.Find(shader);
  if(!sh||!sh.isSupported||ShaderUtil.ShaderHasError(sh))throw new Exception("Shader not ready "+shader);
  if(!m){m=new Material(sh);AssetDatabase.CreateAsset(m,path);}
  m.shader=sh;if(src)m.CopyPropertiesFromMaterial(src);
  m.name=name; EditorUtility.SetDirty(m);return m;
 }
 static Texture2D Map(string n)=>AssetDatabase.LoadAssetAtPath<Texture2D>(Home+"InkMaps/"+n+".png");
 static void Mark(O o){EditorUtility.SetDirty(o);if(PrefabUtility.IsPartOfPrefabInstance(o))PrefabUtility.RecordPrefabInstancePropertyModifications(o);}
 static void Switch(Material m,string property,string feature,bool active){
  m.SetFloat(property,active?1f:0);if(active)m.EnableKeyword(feature);else m.DisableKeyword(feature);
 }
 static string[] Choices(string n){
  switch(n){
   case "DrumHide":return new[]{"FFE2B3","BB8062"};
   case "DrumStand":return new[]{"89462A","442324"};
   case "DrumRails":return new[]{"AD6333","65382A"};
   case "TuningWedge":return new[]{"A2562C","573125"};
   case "DrumInk":return new[]{"542D21","341E1A"};
   case "DrumPatina":return new[]{"93562E","56352B"};
   case "DrumBronze":return new[]{"EDAF54","B86830"};
   case "DrumBinding":return new[]{"82402B","472326"};
   case "DrumWrap":return new[]{"ECAE65","AB6335"};
   case "DrumTimber":return new[]{"E59A46","A65329"};
   case "House_OldTimber":return new[]{"B3713C","733C25"};
   case "House_HearthBrown":return new[]{"784128","482522"};
   case "House_DeepShade":return new[]{"4B2823","32191A"};
   case "House_ShinglesUmber":return new[]{"774331","43262B"};
   case "House_ShinglesOlive":return new[]{"844D36","49292A"};
   case "House_ShinglesSilver":return new[]{"9C6842","5A362E"};
   case "House_ShinglesAsh":return new[]{"8A583C","4C2C29"};
   case "House_Honey":return new[]{"E19A4F","A55A2E"};
   case "House_Cedar":return new[]{"BE7237","924425"};
   case "House_Bamboo":return new[]{"C07739","8D4C2B"};
   case "House_Walnut":return new[]{"B66736","693822"};
   case "House_PeeledBamboo":return new[]{"E3A951","AD6836"};
   case "House_Footings":return new[]{"948071","5C4948"};
   case "Goddess_CarvedLine":return new[]{"966D54","775248"};
   case "Goddess_Incision":return new[]{"68473C","4A3332"};
   case "Goddess_Facet":return new[]{"ECD3B5","C1A596"};
   case "Goddess_Limestone":return new[]{"FCE6C6","C8A38F"};
   case "Goddess_FreshCut":return new[]{"FFF4DB","F0D6B1"};
   case "Goddess_Mantle":return new[]{"D7B792","BE9E8C"};
   case "Goddess_Foundation":return new[]{"C1A390","867175"};
   case "PillarBlack":return new[]{"3A2323","21171B"};
   case "PillarCoolWhite":return new[]{"E8DAC4","B19685"};
   case "PillarOchre":return new[]{"D58D43","93522F"};
   case "PillarGold":return new[]{"E8AC57","A96130"};
   case "Plaza_Brick":return new[]{"AF613A","774237"};
   case "Plaza_Slate":return new[]{"9F8172","66505A"};
   case "Plaza_Earth":return new[]{"8F5D44","67423D"};
   case "Plaza_Border":return new[]{"725047","563835"};
   case "Plaza_Sandstone":return new[]{"D6AD77","AA7860"};
   case "Hill_Lichen":return new[]{"946E52","574447"};
   case "Hill_Gneiss":return new[]{"947D71","54414B"};
   case "Hill_Sandstone":return new[]{"CF9C68","896056"};
   case "Craft_TeaLight":return new[]{"D99B4F","A06232"};
   case "Craft_TeaLeaf":return new[]{"A05B32","643725"};
   case "Craft_TeaDark":return new[]{"67362B","42302D"};
   case "Craft_Wood":return new[]{"C17B40","7C4028"};
   case "Craft_Bark":return new[]{"935332","5A3027"};
   case "Craft_Cut":return new[]{"EBB570","9C6231"};
   case "Craft_BuffHide":return new[]{"C07845","9A5135"};
   case "Craft_Cane":return new[]{"CC8640","875331"};
   default:return null;
  }
 }
 static Material Culture(Material s){
  string n=s.name.Replace("MAT_","").Replace("_Cel","");
  bool drum=n.StartsWith("Drum")||n.StartsWith("Tuning"),house=n.StartsWith("House"),idol=n.StartsWith("Goddess"),pillar=n.StartsWith("Pillar"),plaza=n.StartsWith("Plaza"),hill=n.StartsWith("Hill");
  bool contour=drum||house||pillar||idol;
  string category=drum?"SunDrum":house?"StiltHouse":idol?"Goddess":pillar?"TotemPillar":plaza?"Plaza":hill?"Hill":n.StartsWith("Bridge")?"Bridge":"CulturalObject";
  var m=Make("FlatKit/"+category,s.name.Replace("_Cel","_Ink")+(s.shader.name.Contains("Pipeline")?"_Inlay":""),"FlatKit/Stylized Surface"+(contour?" With Outline":""));
  m.shaderKeywords=new string[0];
  var keys=Choices(n);
  Color face=keys==null?s.GetColor("_BaseColor"):C(keys[0]),shade=keys==null?Color.Lerp(face,C("2F1B24"),.29f):C(keys[1]);
  shade.a=1;face.a=1;
  m.SetColor("_BaseColor",face);m.SetColor("_ColorDim",shade);
  m.SetFloat("_CelPrimaryMode",1);m.EnableKeyword("_CELPRIMARYMODE_SINGLE");
  m.SetFloat("_SelfShadingSize",idol?.43f:house?.36f:.39f);m.SetFloat("_ShadowEdgeSize",idol?.046f:.024f);m.SetFloat("_Flatness",1f);
  m.SetFloat("_LightContribution",.018f);
  m.SetFloat("_UnityShadowMode",0);m.EnableKeyword("_UNITYSHADOWMODE_NONE");
  m.SetFloat("_UnityShadowPower",0);
  Switch(m,"_CelExtraEnabled","DR_CEL_EXTRA_ON",contour&&n!="DrumHide");
  m.SetColor("_ColorDimExtra",Color.Lerp(shade, C(idol?"9E8792":"321C21"),idol?.24f:.22f));
  m.SetFloat("_SelfShadingSizeExtra",.18f);m.SetFloat("_ShadowEdgeSizeExtra",.025f);m.SetFloat("_FlatnessExtra",1f);
  Switch(m,"_OutlineEnabled","DR_OUTLINE_ON",contour);
  m.SetColor("_OutlineColor",C(idol?"976856":drum?"47211B":house?"4B231C":"381C22"));
  m.SetFloat("_OutlineWidth",idol?.89f:drum?.85f:.65f);
  m.EnableKeyword("_OUTLINESPACE_SCREEN");m.SetFloat("_OutlineSpace",0);m.SetFloat("_CameraDistanceImpact",.16f);
  Switch(m,"_RimEnabled","DR_RIM_ON",false);Switch(m,"_SpecularEnabled","DR_SPECULAR_ON",false);
  Switch(m,"_GradientEnabled","DR_GRADIENT_ON",idol||n=="DrumHide");
  m.EnableKeyword("_GRADIENTSPACE_WORLD");
  m.SetFloat("_GradientSize",idol?15:4.8f);m.SetFloat("_GradientCenterY",idol?-2f:-.72f);
  m.SetColor("_ColorGradient",Color.Lerp(shade,face,.12f));
  string old=s.mainTexture?s.mainTexture.name:"";
  bool original=old.StartsWith("T_")&&!old.Substring(2).Contains("_")&&old!="T_DrumHide";
  var tex=original?s.mainTexture:n=="DrumHide"?Map("PressedHide"):Map(old.Contains("wood")||old.Contains("bark")?"Timber":plaza||hill?"Stone":"Parchment");
  m.SetTexture("_BaseMap",tex);m.EnableKeyword("_TEXTUREBLENDINGMODE_MULTIPLY");m.SetFloat("_TextureBlendingMode",0);
  m.SetTextureScale("_BaseMap",original?s.mainTextureScale:Vector2.one);
  m.SetTextureOffset("_BaseMap",original?s.mainTextureOffset:Vector2.zero);
  m.SetFloat("_TextureImpact",original||n=="DrumHide"?1:plaza?.73f:idol?.31f:drum?.72f:.83f);
  m.SetFloat("_Cull",s.HasProperty("_Cull")?s.GetFloat("_Cull"):0);
  m.enableInstancing=true;return m;
 }
 static Material Grove(Material s){
  string n=s.name,sh=s.shader.name;
  int mode=sh.Contains("Amber Grove")?(int)s.GetFloat("_Mode"):sh.EndsWith("Grass")?11:sh.EndsWith("Branch")?12:sh.EndsWith("Bark")?13:sh.StartsWith("FlatKit")?15:14;
  bool clip=mode==3||mode==8||mode==9||mode==11||mode==12;
  bool woody=mode==5||mode==10||mode==13;
  string layer=woody?"TreeTrunk":mode==12?"Canopy":mode==14?"Rock":mode==1||mode==2||mode==4?"GlowFlower":mode==11?"Grass":mode==6?"GroundCover":mode==15?"Palm":"Fern";
  var m=Make("Forest/"+layer,n.Replace("MAT_","").Replace("M_fwOF_","").Replace("_Cel","")+"_Paper","SunDrum/Illustration/Copper Forest");
  string t=sh.StartsWith("TriForge")?"_ColorMap":"_BaseMap";
  m.SetFloat("_Mode",mode); m.SetTexture("_BaseMap",s.HasProperty(t)?s.GetTexture(t):null);
  if(s.HasProperty(t)){m.SetTextureScale("_BaseMap",s.GetTextureScale(t));m.SetTextureOffset("_BaseMap",s.GetTextureOffset(t));}
  m.SetTexture("_LineMap",Map(woody?"Timber":"Stone"));
  if(s.HasProperty("_EmissionMap"))m.SetTexture("_EmissionMap",s.GetTexture("_EmissionMap"));
  m.SetFloat("_Cutoff",clip?s.GetFloat(sh.StartsWith("TriForge")?"_MaskClip":"_Cutoff"):0);
  m.SetVector("_YMap",s.HasProperty("_YMap")?s.GetVector("_YMap"):new Vector4(mode==12?.42f:mode==11?2.2f:1,0,0,0));
  m.SetFloat("_Wind",s.HasProperty("_Wind")?s.GetFloat("_Wind"):mode==12?.048f:mode==11?.019f:mode==15?.012f:0);
  int number=n.Sum(c=>(int)c);
  string[] blends={"42252A 97502B DF9040","3D2625 844D2C C8893D","522F27 B96630 EBA351","482C29 A2693A C89756","4C2B28 864C34 CD6530","483338 986042 EFBF77"};
  string swatch=blends[number%blends.Length];
  if(mode==12)swatch=n.Contains("Billboard")?"291C1A 55302A 925431":n.Contains("FW01")?"2E1D19 633522 AA5424":"37201E 693826 BC662B";
  if(woody)swatch=mode==10?"43251D 89502C CA8849":"26191B 4C2B24 855137";
  if(mode==14)swatch=n.Contains("Stone")?"423339 71545A 9C7A66":"34272F 59424A 906F5B";
  if(mode==6)swatch="38211B 744227 B7752F";
  if(mode==1)swatch=n.Contains("Hanging")?"984524 F4AD53 FFF1C1":n.Contains("Cluster")?"8B4223 E77731 FFB755":n.Contains("Golden")?"AD5725 EFAD57 FFEBAD":"853025 D95E27 FBA448";
  if(mode==2||mode==9)swatch="AF6129 F2B955 FFF1CA";
  if(mode==4)swatch=n.Contains("Golden")?"692E21 D67932 FFD88E":"762A22 BE4C26 FFAF51";
  if(mode==0)swatch=n.Contains("Stems")?"40221E 76412A BA6A30":"4D2A21 A35C2C E39741";
  if(mode==15)swatch=n.Contains("New")?"7F4027 CF792D F3B557":n.Contains("Ribs")?"954823 D58A36 FDD38A":n.Contains("Frond")?"54302A 9D5227 E29A40":n.Contains("Emerald")?"54291E 924323 D07829":"34211E 623224 985329";
  var c=swatch.Split(' ');
  m.SetColor("_Shade",C(c[0]));m.SetColor("_BaseColor",C(c[1]));m.SetColor("_Sun",C(c[2]));
  m.SetColor("_Nib",C(mode==14?"E3A05F":woody?"BD713D":"FFD38A",mode==12?.32f:mode==14?.76f:.66f));
  m.SetFloat("_Drawing",mode==12?.42f:.83f);
  m.SetFloat("_Variation",.92f);m.SetFloat("_EmissionStrength",mode==2?.77f:.43f);
  m.enableInstancing=true;m.renderQueue=clip?2450:2000;
  return m;
 }

 static void Ground(){
  var t=Terrain.activeTerrain;var original=t.terrainData; string dir=SD.Dir(Home+"Terrain")+"/";
  var td=AssetDatabase.LoadAssetAtPath<TerrainData>(dir+"Terraces.asset");
  if(!td){if(!AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(original),dir+"Terraces.asset"))throw new Exception("Could not copy terrain");td=AssetDatabase.LoadAssetAtPath<TerrainData>(dir+"Terraces.asset");}
  var layers=original.terrainLayers.ToArray();
  string[] shades={"9A5640","91523A","B97336","D69B60","785A53"};
  string[] names={"Umber","Clay","Ochre","Sand","Shore"};
  for(int j=0;j<layers.Length;j++){
   string path=dir+names[j];
   if(!File.Exists(path+".png")){
    var source=Map(j==4?"Stone":"Dust");var rt=RenderTexture.GetTemporary(512,512,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
    var old=RenderTexture.active;Graphics.Blit(source,rt);RenderTexture.active=rt;
    var tex=new Texture2D(512,512,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,512,512),0,0);RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);
    var colors=tex.GetPixels();var baseTint=C(shades[j]);
    for(int k=0;k<colors.Length;k++){
     int x=k%512,y=k/512;float px=x*(Mathf.PI/256),py=y*(Mathf.PI/256);
     float fleck=Mathf.Sin(px*3+Mathf.Cos(py*2))+Mathf.Sin(py*4+Mathf.Sin(px*5))* .56f;
     float strength=fleck>.8f?1.085f:fleck<-.95f?.9f:1;
     colors[k]=colors[k]*baseTint*strength;
    }
    tex.SetPixels(colors);tex.Apply();File.WriteAllBytes(path+".png",tex.EncodeToPNG());O.DestroyImmediate(tex);AssetDatabase.ImportAsset(path+".png");
   }
   var layer=AssetDatabase.LoadAssetAtPath<TerrainLayer>(path+".terrainlayer");
   if(!layer){layer=new TerrainLayer();AssetDatabase.CreateAsset(layer,path+".terrainlayer");}
   layer.diffuseTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(path+".png");layer.smoothness=0;layer.metallic=0;
   layer.tileSize=Vector2.one*(j==3?4.6f:5.6f+j*.61f);layer.tileOffset=Vector2.one*j*.731f;
   layers[j]=layer;EditorUtility.SetDirty(layer);
  }
  td.terrainLayers=layers;
  if(!Application.isPlaying&&!System.Array.Exists(layers,l=>l==null)){
   var size=td.size;V origin=t.transform.position;
   int n=td.alphamapResolution;var weights=original.GetAlphamaps(0,0,n,n);
   for(int y=0;y<n;y++)for(int x=0;x<n;x++){
    float px=origin.x+(x+.5f)*size.x/n,pz=origin.z+(y+.5f)*size.z/n;
    float weight=0f;
    for(int k=0;k<2;k++){
     float sx=(px-(k==0?32:54))/(k==0?6.3f:8.6f),sz=(pz-.6f)/6.3f;
     float length=Mathf.Sqrt(sx*sx+sz*sz);
     var spot=Mathf.PerlinNoise(px*.59f+45,pz*.54f+3);
     float bias=Mathf.Clamp01(1.65f-length*1.45f+(spot-.46f)*.82f);
     weight=Mathf.Max(weight,bias*(.52f+.29f*spot));
    }
    for(int i=0;i<5;i++)weights[y,x,i]*=1-weight;
    weights[y,x,3]+=weight;
   }
   td.SetAlphamaps(0,0,weights);
  }
  td.SetBaseMapDirty();EditorUtility.SetDirty(td);
  t.terrainData=td;t.basemapDistance=225;t.GetComponent<TerrainCollider>().terrainData=td;
  var m=Make("FlatKit","MAT_Toon_Terrain","FlatKit/Terrain");
  m.SetFloat("_CelPrimaryMode",1);m.EnableKeyword("_CELPRIMARYMODE_SINGLE");m.SetColor("_ColorDim",C("A17D80"));m.SetFloat("_SelfShadingSize",.64f);m.SetFloat("_ShadowEdgeSize",.06f);m.SetFloat("_Flatness",1);m.SetFloat("_LightContribution",.02f);
  t.materialTemplate=m;t.Flush();Mark(t);Mark(t.GetComponent<TerrainCollider>());
 }
 static void Atmosphere(){
  var sky=Make("Atmosphere","MAT_ApricotSky","FlatKit/GradientSkybox");
  sky.SetColor("_Color1",C("FFF0CF"));sky.SetColor("_Color2",C("D99E63"));sky.SetFloat("_NoiseIntensity",.008f);sky.SetFloat("_Exponent",.74f);sky.SetFloat("_Intensity",1.08f);sky.SetVector("_Direction",V.up);
  RenderSettings.skybox=sky;
  RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogColor=C("F4BB80");
  RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=C("4C3533");RenderSettings.ambientEquatorColor=C("382729");RenderSettings.ambientGroundColor=C("392428");RenderSettings.reflectionIntensity=0;
  var sun=O.FindObjectsOfType<Light>().First(l=>l.type==LightType.Directional);sun.intensity=1f;sun.color=C("FFEBCC");sun.transform.rotation=Quaternion.LookRotation(new V(-.49f,-.79f,.37f));sun.shadows=LightShadows.None;RenderSettings.sun=sun;
  foreach(var l in O.FindObjectsOfType<Light>())if(l!=sun){l.enabled=false;Mark(l);}
  var env=O.FindObjectOfType<AmberEnvironment>();env.windStrength=.74f;env.glowFlowerIntensity=.91f;env.baseFogDensity=.012f;env.fogIntensity=1;env.ambientParticleDensity=.74f;env.fireflyDensity=.65f;env.groundMistDensity=.48f;env.Apply();Mark(env);
  var ink=O.FindObjectOfType<AmberContours>();
  var stroke=Make("Atmosphere","MAT_Pen","SunDrum/Amber Contours");
  stroke.SetColor("_Ink",C("32171D",.72f));stroke.SetFloat("_Width",1.11f);stroke.SetFloat("_Reach",33f);stroke.SetFloat("_Contact",.36f);ink.linework=stroke;Mark(ink);
  foreach(var vol in O.FindObjectsOfType<Volume>()){
   if(!vol.sharedProfile)continue;
   string path=Home+"Atmosphere/"+vol.sharedProfile.name+"_Wash.asset";
   if(!File.Exists(path))AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(vol.sharedProfile),path);
   var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);vol.sharedProfile=profile;Mark(vol);
   foreach(var component in profile.components){
    if(component is Bloom b){b.threshold.Override(1.07f);b.intensity.Override(.164f);b.scatter.Override(.54f);b.tint.Override(C("FFDAAE"));}
    else if(component is Vignette vig){vig.intensity.Override(.264f);vig.color.Override(C("331724"));vig.smoothness.Override(.56f);}
    else if(component is ColorAdjustments ca){ca.postExposure.Override(0);ca.contrast.Override(8);ca.saturation.Override(-2);ca.colorFilter.Override(Color.white);ca.hueShift.Override(0);}
    else component.active=false;
    EditorUtility.SetDirty(component);
   }
   EditorUtility.SetDirty(profile);
  }
 }
 static Material Convert(Material s){
  if(!s)return null;
  string sh=s.shader.name;
  if(sh.StartsWith("TriForge")||sh.EndsWith("Grove")||s.name.Contains("Jungle_"))return Grove(s);
  if(sh.StartsWith("FlatKit")||sh.EndsWith("/Lit"))return Culture(s);
  if(sh.EndsWith("Amber Run"))return s;
  var m=Make("Atmosphere",s.name.Replace("GreenLeaf","RussetLeaf")+"_Gilt",sh,s);
  if(sh.EndsWith("LightShaft"))m.SetColor("_Color",C("FFBE69",.092f));
  if(sh.EndsWith("Contact shade"))m.SetColor("_Color",C("2D141E",.68f));
  if(sh.EndsWith("River")){m.SetColor("_Color",C("AE6337",.86f));m.SetColor("_Foam",C("FFDEA0"));}
  if(sh.EndsWith("AmberParticle")){
   m.SetFloat("_Energy",s.GetFloat("_Energy")*.62f);m.SetFloat("_Halo",s.GetFloat("_Halo")*.54f);
   m.SetFloat("_Opacity",s.GetFloat("_Opacity")*(s.name.Contains("Mist")?.51f:.85f));
  }
  return m;
 }
 static void Dress(bool sample){
  var cam=Camera.main;
  var a=O.FindObjectsOfType<SunDrumView>().First(v=>v.name=="Camera_A_Opening");
  var b=O.FindObjectsOfType<SunDrumView>().First(v=>v.name=="Camera_B_Goddess");
  var planes=new[]{a,b}.Select(v=>{SunWorld.SetView(cam,v);cam.aspect=16f/9;cam.fieldOfView+=13;return GeometryUtility.CalculateFrustumPlanes(cam);}).ToArray();
  SunWorld.SetView(cam,a);
  var sources=O.FindObjectsOfType<Renderer>(true);var cache=new Dictionary<Material,Material>();
  var log=new List<string>{"Instances\tSource\tNew\tShader"};
  int count=0;
  foreach(var r in sources){
   if(sample&&(!planes.Any(f=>GeometryUtility.TestPlanesAABB(f,r.bounds))||r.bounds.center.z>45f||r.bounds.center.x>25))continue;
   var ms=r.sharedMaterials;bool diff=false;
   for(int j=0;j<ms.Length;j++){
    var src=ms[j];if(!src)continue;
    if(!cache.TryGetValue(src,out var m)){m=cache[src]=Convert(src);}
    if(m==src)continue;
    diff=true;ms[j]=m;
   }
   if(!diff)continue;
   r.sharedMaterials=ms;count++;Mark(r);
   if(r is ParticleSystemRenderer&&r.TryGetComponent<ParticleSystem>(out var ps)){
    var main=ps.main;main.startSizeMultiplier*=ps.name.Contains("Mist")?.86f: .68f;
    if(ms.Any(m=>m&&m.name.Contains("Leaf")))main.startColor=new ParticleSystem.MinMaxGradient(C("AB4F25",.8f),C("FFD18B",.88f));
    Mark(ps);
   }
  }
  Debug.Log("GILT converted "+count+" of "+sources.Length+" renderers with "+cache.Count+" materials. Pilot="+sample);
  if(!sample)File.WriteAllLines(Docs+"Materials.tsv",new[]{"Source\tNew\tShader"}.Concat(cache.Where(k=>k.Key!=k.Value).Select(k=>AssetDatabase.GetAssetPath(k.Key)+"\t"+AssetDatabase.GetAssetPath(k.Value)+"\t"+k.Value.shader.name)));
 }
 static void NewView(string n,V pos,V target,float fov){
  var holder=GameObject.Find("CameraMarkers").transform;
  var v=SD.Node("Camera_F_"+n,holder).AddComponent<SunDrumView>();
  v.transform.position=pos;v.transform.LookAt(target);v.verticalFov=fov;
 }
 public static void Pilot()=>Build(true,"third");
 public static void Full()=>Build(false,"tuned");
 static void Build(bool sample,string folder){
  if(!Application.isBatchMode)throw new Exception("Batch preview only.");
  Directory.CreateDirectory(Docs);var sc=EditorSceneManager.OpenScene(SunWorld.Main);
  if(GameObject.Find("02_Area_A_Opening/GiltTrees"))throw new InvalidOperationException("This is already the illustrated scene. Build on a separate copy of the December 15 source world.");
  GiltPalette.Get();GiltPaperMaps.Build();PressedHide();Debug.Log("GILT textures");
  Atmosphere();Ground();Dress(sample);
  GiltTrees.Build(sample);GiltPendants.Build(sample);GiltPaper.Build(sample);GiltWater.Build(sample);Retouch(sample);
  NewView("Linework",new V(-2.68f,1.96f,-3.4f),new V(-4.1f,1.78f,-.32f),42);
  NewView("Bouquet",new V(-1.14f,1.01f,-3.75f),new V(-1.94f,.65f,-2.57f),42);
  NewView("Understory",new V(1.27f,.94f,-4.12f),new V(2.04f,.5f,-2.56f),49);
  NewView("CultureDetail",new V(31.08f,2.02f,-3.15f),new V(30,2.12f,-.12f),43);
  NewView("Drum",new V(-.46f,1.68f,-3.11f),new V(-1.86f,1.33f,.38f),43);
  NewView("Ivory",new V(12.3f,4.03f,15.38f),new V(15.88f,4.95f,22.7f),45);
  AssetDatabase.SaveAssets();Debug.Log("GILT library saved");
  if(!sample){
   if(!EditorSceneManager.SaveScene(sc,Review,true))throw new Exception("Review failed");
   EditorSceneManager.OpenScene(Review);SunWorld.Check();
  }
  GiltSurvey.Photos(folder,!sample);if(!sample)GiltRecord.Proof();
  Debug.Log("GILT "+folder+" rendered");
 }
}
