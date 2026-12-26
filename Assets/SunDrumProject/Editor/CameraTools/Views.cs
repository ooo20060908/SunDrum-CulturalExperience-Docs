using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.SceneManagement;
using static SD;
using V=UnityEngine.Vector3;
using Object=UnityEngine.Object;
public static partial class SunWorld {
 static readonly V Opening=new V(0,1.69f,-7.15f), BView=new V(8.5f,3.15f,5.7f);
 static void Cameras(){
  Transform root=Node("08_Cameras").transform;
  Camera c=Node("MainCamera",root).AddComponent<Camera>();c.tag="MainCamera";c.nearClipPlane=.08f;c.farClipPlane=235;c.allowHDR=true;
  c.gameObject.AddComponent<AudioListener>();c.GetUniversalAdditionalCameraData().renderPostProcessing=true;
  var markers=Group(root,"CameraMarkers");
  SunDrumView View(string n,V p,V at,float fov){
   var v=Node("Camera_"+n,markers,p).AddComponent<SunDrumView>();v.transform.LookAt(at);v.verticalFov=fov;return v;
  }
  SetView(c,View("A_Opening",Opening,new V(.52f,1.86f,7),42));
  View("B_Goddess",BView,new V(8.6f,4.34f,23),44);
  View("A_MythReturn",new V(-.3f,1.79f,-7.84f),new V(-.86f,1.78f,1),42);
  View("C_TransitionStart",new V(6.5f,2.04f,-4.63f),new V(21,1.64f,-3.68f),48);
  View("C_TransitionEnd",new V(21.3f,2.05f,-5.1f),new V(33,1.9f,.73f),46);
  View("C_Culture",new V(32,2.03f,-7.86f),new V(32,1.94f,0),41);
  View("C_DrumWorkshop",new V(54,4.53f,-10.84f),new V(54,3.42f,4.5f),40);
  View("D_Plaza",new V(DX,3.02f,DZ-17.83f),new V(DX,4.24f,DZ),38);
  View("D_PlazaOverview",new V(DX,29,DZ-9),new V(DX,1.2f,DZ),64);
  View("World_Aerial",new V(23,169,20),new V(23,0,34),57);
 }
 public static void SetView(Camera c,SunDrumView v){
  c.transform.SetPositionAndRotation(v.transform.position,v.transform.rotation);c.fieldOfView=v.verticalFov;
 }
 static void Lights(){
  var tr=Node("09_Lighting").transform;
  var sun=Node("MainDirectionalLight",tr,new V(0,18,0)).AddComponent<Light>();sun.type=LightType.Directional;
  sun.transform.rotation=Quaternion.Euler(49,-56,0);sun.color=Hex("#ffe1a8");sun.intensity=2.15f;sun.shadows=LightShadows.Soft;
  sun.shadowStrength=.81f;sun.shadowBias=.06f;sun.shadowNormalBias=.27f;RenderSettings.sun=sun;
  RenderSettings.skybox=Custom("Lighting/MAT_MorningSky","Skybox/Procedural");
  RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=Hex("#aecbc5");RenderSettings.ambientEquatorColor=Hex("#a2b598");RenderSettings.ambientGroundColor=Hex("#79624b");
  RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogColor=Hex("#acc7ac");RenderSettings.fogDensity=.0178f;
  RenderSettings.reflectionIntensity=.61f;
  Transform a=Group(tr,"Area_A_Lights"),b=Group(tr,"Area_B_Lights"),c=Group(tr,"Area_C_Lights"),d=Group(tr,"Area_D_Lights");
  void Gold(Transform p,string id,V pos,float power,float range){
   var l=Node("Light_"+id,p,pos).AddComponent<Light>();l.type=LightType.Point;l.intensity=power;l.range=range;l.color=Hex("#ffdf9f");
  }
  Gold(a,"A_Drum",new V(-.8f,3,-2.65f),7,6);
  Gold(b,"B_Eaves",new V(5.5f,5.8f,16),19,10);Gold(b,"B_Focus",new V(14.3f,6.8f,19.37f),5.6f,6);
  Gold(c,"C1_Fabric",new V(31.5f,4,-3),8,7);
  Gold(c,"C2_Leather",new V(55,5.5f,-1.3f),22,9);
  Gold(c,"C2_Hide",new V(59,3.7f,1),5,5);Gold(d,"D_Drum",new V(6,4,54),10,8);
  LightPools(Group(tr,"Light_Shafts"));
  var probes=Group(tr,"ReflectionProbes");var probe=Node("Reflection_Stream",probes,new V(1.3f,2,6)).AddComponent<ReflectionProbe>();probe.size=new V(19,11,23);probe.mode=ReflectionProbeMode.Realtime;probe.refreshMode=ReflectionProbeRefreshMode.OnAwake;probe.resolution=128;probe.farClipPlane=48;probe.intensity=.42f;
  var lightProbes=Node("LightProbes",tr).AddComponent<LightProbeGroup>();var points=new System.Collections.Generic.List<V>();
  foreach(var centre in new[]{drumPosition,goddessPosition,new V(32,0,0),new V(54,0,3),new V(DX,1,DZ)})
   for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++)for(int h=0;h<=1;h++)points.Add(centre+new V(4*i,1+4*h,4*j));
  lightProbes.probePositions=points.ToArray();
  var pp=Node("10_PostProcessing").transform;var vol=Node("GlobalVolume",pp).AddComponent<Volume>();vol.isGlobal=true;Group(pp,"AreaVolumes");
  var path=Root+"PostProcessing/Sunrise.asset";var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
  if(!profile){
   profile=ScriptableObject.CreateInstance<VolumeProfile>();AssetDatabase.CreateAsset(profile,path);
   var bloom=profile.Add<Bloom>();bloom.threshold.Override(1.14f);bloom.intensity.Override(.22f);bloom.scatter.Override(.56f);
   var col=profile.Add<ColorAdjustments>();col.contrast.Override(11);col.saturation.Override(8);col.postExposure.Override(.18f);
   var tm=profile.Add<Tonemapping>();tm.mode.Override(TonemappingMode.Neutral);
   var vig=profile.Add<Vignette>();vig.intensity.Override(.23f);vig.smoothness.Override(.52f);
   foreach(var x in profile.components){x.name=x.GetType().Name;AssetDatabase.AddObjectToAsset(x,profile);}
   EditorUtility.SetDirty(profile);
  }
  vol.sharedProfile=profile;
 }
 [MenuItem(Menu+"Preview Cameras")]
 static void Previews()=>EditorWindow.GetWindow<SunDrumPreview>("太阳鼓 · 镜头");
 [MenuItem(Menu+"Capture Screenshots")]
 public static void Capture(){
  string dir=Pictures+(Application.isBatchMode?"":DateTime.Now.ToString("yyyyMMdd_HHmmss")+"/");
  var c=Object.Instantiate(Camera.main);c.enabled=false;Object.DestroyImmediate(c.GetComponent<AudioListener>());
  var fog=RenderSettings.fog;float old=QualitySettings.lodBias;
  try{
   foreach(var v in Object.FindObjectsOfType<SunDrumView>().OrderBy(o=>o.transform.GetSiblingIndex())){
    bool aerial=v.name=="Camera_World_Aerial";RenderSettings.fog=fog&&!aerial;QualitySettings.lodBias=aerial?4:old;
    SetView(c,v);c.aspect=16f/9;Photo(c,dir+v.name+".png");
   }
  }finally{QualitySettings.lodBias=old;RenderSettings.fog=fog;Object.DestroyImmediate(c.gameObject);}
 }
}
public class SunDrumPreview:EditorWindow {
 Vector2 scroll;
 static readonly System.Collections.Generic.Dictionary<string,string> labels=new System.Collections.Generic.Dictionary<string,string>{
   {"A_Opening","开场 · 太阳鼓"},{"B_Goddess","吊脚楼与女神像"},{"A_MythReturn","重回鼓前"},
   {"C_TransitionStart","雨林小径"},{"C_TransitionEnd","林间开阔地"},{"C_Culture","民族文化展品"},
   {"C_DrumWorkshop","制鼓工坊"},{"D_Plaza","祭祀广场"},{"D_PlazaOverview","广场俯视"},
   {"World_Aerial","全地图 · 打开无雾截图"},{"E_Sky","树海与暖金天空"},{"E_Stream","溪流与微光"},
   {"E_Blossom","琥珀花近景"},{"E_Motes","女神像与光粒"},{"E_Cascade","溪谷瀑布"},
   {"B_OriginalLens","吊脚楼 · 原观察点"},{"D_TreeLine","万神柱与树冠"},{"B_CreekWalk","溪谷木桥"}
 };
 [MenuItem("Tools/Sun Drum Project/Environment Controls")]
 static void EnvironmentControls(){
    var e=Object.FindObjectOfType<AmberEnvironment>(true);
    if(e){Selection.activeGameObject=e.gameObject;EditorGUIUtility.PingObject(e.gameObject);}
 }
 static void Show(Camera cam,SunDrumView v){
    if(!cam||!v)return;
    if(v.name=="Camera_World_Aerial"){
       var file=Path.GetFullPath("PreviewScreenshots/Camera_World_Aerial.png");
       if(File.Exists(file))EditorUtility.OpenWithDefaultApp(file);
       else Debug.Log("请先生成俯瞰图。");
       return;
    }
    Undo.RecordObjects(new Object[]{cam,cam.transform},"Change view");
    SunWorld.SetView(cam,v);
    EditorApplication.ExecuteMenuItem("Window/General/Game");
 }
 void OnEnable(){minSize=new Vector2(300,240);}
 void OnGUI(){
    var cam=Camera.main;
    if(!cam){EditorGUILayout.HelpBox("请打开 SunDrum_MainWorld",MessageType.Info);return;}
    var views=Object.FindObjectsOfType<SunDrumView>().OrderBy(v=>v.transform.GetSiblingIndex()).ToArray();
    EditorGUILayout.Space(6);
    EditorGUILayout.BeginHorizontal();
    if(GUILayout.Button("回到开场",GUILayout.Height(26)))Show(cam,views.FirstOrDefault(v=>v.name=="Camera_A_Opening"));
    if(GUILayout.Button("选择环境总控",GUILayout.Height(26)))EnvironmentControls();
    EditorGUILayout.EndHorizontal();
    EditorGUILayout.Space(4);
    scroll=EditorGUILayout.BeginScrollView(scroll);
    foreach(var v in views){
       string k=v.name.Replace("Camera_","");
       if(!labels.TryGetValue(k,out var title))title=k;
       if(k=="A_Opening"||k=="E_Sky")EditorGUILayout.LabelField(k=="A_Opening"?"主要机位":"环境细节与其他角度",EditorStyles.boldLabel);
       EditorGUILayout.BeginHorizontal();
       string label=position.width>=495?title+"    "+k:title;
       if(GUILayout.Button(new GUIContent(label,v.name),GUILayout.Height(26)))Show(cam,v);
       if(GUILayout.Button(new GUIContent("定位",v.name),GUILayout.Width(48),GUILayout.Height(26)))Selection.activeGameObject=v.gameObject;
       EditorGUILayout.EndHorizontal();
    }
    EditorGUILayout.EndScrollView();
    EditorGUILayout.HelpBox("在 Game 查看当前镜头，悬停可查节点名称。编辑模式下切换镜头会移动 MainCamera，保存前可点「回到开场」。",MessageType.None);
 }
}
