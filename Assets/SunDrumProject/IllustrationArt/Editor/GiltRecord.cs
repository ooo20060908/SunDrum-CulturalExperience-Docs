// Editor batch entry point: -batchmode -executeMethod GiltRecord.Begin -logFile <path>
// Requires a graphics device. The editor exits after capture. Do not pass -quit.
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using Unity.Profiling;
using V=UnityEngine.Vector3;
using O=UnityEngine.Object;
using Watch=System.Diagnostics.Stopwatch;
using Proc=System.Diagnostics.Process;
using static UnityEngine.Mathf;

public static class GiltRecord {
 const string Key="SunDrum.GiltPlay",Out="PreviewScreenshots/",LogFile="ProjectDocumentation/GiltPlay.txt";
 const int FPS=24,Width=1920,Height=1080;
 static readonly string work=Path.Combine(Path.GetTempPath(),"SunDrum-Gilt-1216");
 static readonly string frames=Path.Combine(work,"frames_out"),paths=Path.Combine(work,"paths");
 static readonly List<string> notes=new List<string>();
 static readonly string[] zones={"A_Opening","B_Goddess","C_Culture","C_DrumWorkshop","D_Plaza"};
 static readonly Dictionary<string,SunDrumView> marks=new Dictionary<string,SunDrumView>();
 static readonly List<Flight> routes=new List<Flight>();
 static Camera cam;
 static RenderTexture target;
 static Texture2D tex,pixel;
 static float bias;
 static bool fog;
 static int last=-1,written,rendered;
 static IEnumerator<int> run;
 static SunDrumView Lens(string key)=>marks[key];
 static void Report(string s){notes.Add(s);Debug.Log("GILT PLAY "+s);}
 static void Save()=>File.WriteAllLines(LogFile,notes);
 public static void Begin(){
  if(!Application.isBatchMode)return;
  Directory.CreateDirectory(frames);Directory.CreateDirectory(paths);
  Directory.CreateDirectory(Out+"Gilt4K");
  Directory.CreateDirectory("ProjectDocumentation");
  EditorSceneManager.OpenScene(SunWorld.Main);
  SessionState.SetBool(Key,true);
  EditorApplication.EnterPlaymode();
 }
 [InitializeOnLoadMethod] static void Resume(){
  if(!Application.isBatchMode||!SessionState.GetBool(Key,false))return;
  EditorApplication.update-=Tick;
  EditorApplication.update+=Tick;
 }
 static void Tick(){
  if(!Application.isPlaying||!EditorApplication.isPlaying||Time.frameCount<=last||Time.frameCount<7)return;
  try {
   last=Time.frameCount;
   if(run==null)run=Run().GetEnumerator();
   if(!run.MoveNext())Finish(0);
  }catch(Exception e){Debug.LogException(e);Report(e.ToString());Finish(1);}
 }
 static void Count(ScriptableRenderContext context,Camera c){if(c==cam)rendered++;}
 static void Finish(int code){
  EditorApplication.update-=Tick;
  SessionState.EraseBool(Key);
  RenderPipelineManager.endCameraRendering-=Count;
  try{
   if(cam){cam.targetTexture=null;cam.enabled=true;}
   if(target){target.Release();O.DestroyImmediate(target);}
   if(tex)O.DestroyImmediate(tex);
   if(pixel)O.DestroyImmediate(pixel);
   Time.captureFramerate=0;
   Save();
  }finally{EditorApplication.Exit(code);}
 }
 static void Read(Texture2D dest){
  var prev=RenderTexture.active;
  try{
   RenderTexture.active=target;
   dest.ReadPixels(new Rect(0,0,dest.width,dest.height),0,0,false);
  }finally{RenderTexture.active=prev;}
 }
 static void Jpeg(string file){cam.Render();Read(tex);File.WriteAllBytes(file,tex.EncodeToJPG(96));}

 // C1 Hermite through the authored waypoints. An arc length table keeps travel
 // speed independent of marker spacing. Attitude is authored separately from
 // velocity, so side moves can keep the exhibit in frame.
 sealed class Flight {
  public readonly string name,first,end;
  readonly List<V> poses=new List<V>();
  readonly List<float> metres=new List<float>();
  readonly AnimationCurve pitch=new AnimationCurve(),yaw=new AnimationCurve(),roll=new AnimationCurve(),fov=new AnimationCurve();
  float Length=>metres[metres.Count-1];
  public bool safe=true;
  static V Tangent(V a,V b){
   float d=a.magnitude,e=b.magnitude;
   return (a.normalized*e+b.normalized*d)/Max(.001f,d+e);
  }
  public Flight(string label,string a,string b){
   name=label;first=a;end=b;
   var path=GameObject.Find("07_TransitionPaths/"+name).transform;
   var knots=path.Cast<Transform>().Select(t=>t.position).ToArray();
   var stations=new float[knots.Length];
   poses.Add(knots[0]);metres.Add(0);
   for(int i=0;i<knots.Length-1;i++){
    V p=knots[i],q=knots[i+1],chord=q-p;
    V r=i==0?chord:chord.magnitude*Tangent(p-knots[i-1],chord);
    V s=i+2==knots.Length?chord:chord.magnitude*Tangent(chord,knots[i+2]-q);
    for(int j=1;j<=96;j++){
     float u=j/96f,v=1-u;
     V pt=V.Lerp(p,q,u*u*(3-2*u))+u*v*(r*v-s*u);
     metres.Add(Length+V.Distance(pt,poses[poses.Count-1]));
     poses.Add(pt);
    }
    stations[i+1]=Length;
   }
   Key(0,Lens(first));
   if(name=="Path_A_To_B"){
    Key(.44f,1.2f,19,0,46);
   }else if(name=="Path_C1_To_C2"){
    Key(.36f,4,41,0,48);Key(.57f,5,35,0,47);
   }else{
    Key(stations[2]/Length,Lens("C_TransitionStart"));
    Key(stations[4]/Length,Lens("C_TransitionEnd"));
   }
   Key(1,Lens(end));
   foreach(var curve in new[]{pitch,yaw,roll,fov}){
    for(int i=0;i<curve.length;i++){
     var key=curve[i];float m=0;
     if(i>0&&i<curve.length-1){
      var l=curve[i-1];var h=curve[i+1];
      float x=(key.value-l.value)/(key.time-l.time),y=(h.value-key.value)/(h.time-key.time);
      if(x*y>0)m=2*x*y/(x+y);
     }
     key.inTangent=key.outTangent=m;curve.MoveKey(i,key);
    }
   }
   Report($"{name} length={Length:F2}m, knots={knots.Length}, endpoint offsets to markers={V.Distance(knots[0],Lens(first).transform.position):F3}/{V.Distance(knots.Last(),Lens(end).transform.position):F3}m");
  }
  void Key(float t,SunDrumView v){
   var a=v.transform.eulerAngles;
   Key(t,DeltaAngle(0,a.x),DeltaAngle(0,a.y),DeltaAngle(0,a.z),v.verticalFov);
  }
  void Key(float t,float x,float y,float z,float f){
   pitch.AddKey(t,x);yaw.AddKey(t,y);roll.AddKey(t,z);fov.AddKey(t,f);
  }
  V At(float t){
   float d=Clamp01(t)*Length;
   int i=metres.BinarySearch(d);if(i>=0)return poses[i];
   i=Clamp(~i,1,poses.Count-1);
   return V.Lerp(poses[i-1],poses[i],InverseLerp(metres[i-1],metres[i],d));
  }
  public void Aim(float t){
   cam.transform.SetPositionAndRotation(At(t),Quaternion.Euler(pitch.Evaluate(t),yaw.Evaluate(t),roll.Evaluate(t)));
   cam.fieldOfView=fov.Evaluate(t);
  }
  public void Verify(){
   var terrain=Terrain.activeTerrain;var collisions=new HashSet<string>();
   int n=CeilToInt(Length*10);float min=float.PositiveInfinity;
   for(int j=0;j<=n;j++){
    var v=At(j/(float)n);
    min=Min(min,v.y-terrain.SampleHeight(v)-terrain.transform.position.y);
    foreach(var col in Physics.OverlapSphere(v,.12f,~0,QueryTriggerInteraction.Ignore))
     collisions.Add(col.name);
   }
   safe=min>.12f&&collisions.Count==0;
   Report($"{name} samples={n+1} min ground clearance={min:F3}m overlaps r=0.12m: {collisions.Count} {string.Join(", ",collisions)}. See 17 stills for render-only occluders.");
  }
  // Integrated smoothstep acceleration, steady cruise, symmetric braking.
  static float Ease(float t){
   const float k=.18f;
   float u=Min(t,1-t),r=u/k;
   float d=(u<k?k*r*r*r*(1-r*.5f):u-k*.5f)/(1-k);
   return t<.5f?d:1-d;
  }
  public void Travel(int i,int duration,int head,int tail){
   float t=Clamp01((i-head)/(float)(duration-head-tail-1));
   Aim(Ease(t));
  }
 }


 static string Stats(List<double> values){
  int n=values.Count;
  if(n==0)return "unavailable";
  values.Sort();
  return $"n={n} mean={values.Average():F2} p50={values[(n-1)/2]:F2} p95={values[(int)Math.Ceiling(.95*n)-1]:F2} max={values[n-1]:F2}";
 }
 static double Ms(long ticks)=>1000.0*ticks/Watch.Frequency;
 static IEnumerable<int> Benchmark(){
  const int pre=30,n=60;
  var timer=new FrameTiming[1];
  bool timing=FrameTimingManager.IsFeatureEnabled();
  Report($"PERF | Editor Play Mode batch. Main Game camera manually rendered once per tick. No encoding or screenshot I/O in sample windows. Time.captureFramerate={Time.captureFramerate} vSync={QualitySettings.vSyncCount} targetFrameRate={Application.targetFrameRate} FrameTimingManager={timing}");
  Report($"Each lens warms up for {pre} frames, then {n} samples. Wall includes scene updates, Editor loop and final 1 px GPU sync. CPU process time aggregates worker cores. CPU submit includes possible waits. Counters in milliseconds. These are editor measurements, not standalone player FPS.");
  using(var proc=Proc.GetCurrentProcess())
  using(var main=ProfilerRecorder.StartNew(ProfilerCategory.Internal,"Main Thread",1))
  using(var render=ProfilerRecorder.StartNew(ProfilerCategory.Internal,"Render Thread",1)){
   foreach(string key in zones){
    SunWorld.SetView(cam,Lens(key));
    var tick=new List<double>(n);var submit=new List<double>(n);var cpu=new List<double>(n);
    var gpu=new List<double>(n);var mainTimes=new List<double>(n);var renderTimes=new List<double>(n);
    ulong stamp=0;
    for(int i=0;i<pre;i++){
     if(timing)FrameTimingManager.CaptureFrameTimings();
     cam.Render();yield return 0;
    }
    Read(pixel);
    var startCpu=proc.TotalProcessorTime;
    int r0=rendered,f0=Time.frameCount;
    long start=Watch.GetTimestamp(),prev=start;
    for(int i=0;i<n;i++){
     long a=Watch.GetTimestamp();
     cam.Render();
     submit.Add(Ms(Watch.GetTimestamp()-a));
     if(timing)FrameTimingManager.CaptureFrameTimings();
     yield return 0;
     long now=Watch.GetTimestamp();
     tick.Add(Ms(now-prev));prev=now;
     if(main.Valid&&main.Count>0&&main.LastValue>0)mainTimes.Add(main.LastValue*1e-6);
     if(render.Valid&&render.Count>0&&render.LastValue>0)renderTimes.Add(render.LastValue*1e-6);
     if(timing&&FrameTimingManager.GetLatestTimings(1,timer)>0&&timer[0].frameStartTimestamp>stamp){
      var f=timer[0];stamp=f.frameStartTimestamp;
      if(f.cpuFrameTime>0)cpu.Add(f.cpuFrameTime);
      if(f.gpuFrameTime>0)gpu.Add(f.gpuFrameTime);
     }
    }
    Read(pixel);
    double elapsed=Ms(Watch.GetTimestamp()-start);
    double process=(proc.TotalProcessorTime-startCpu).TotalMilliseconds;
    Report($"{key} | Camera {cam.pixelWidth}x{cam.pixelHeight} scaled {cam.scaledPixelWidth}x{cam.scaledPixelHeight} | ticks={n} Unity frames={Time.frameCount-f0} SRP camera renders={rendered-r0}");
    Report($"  wall={elapsed:F2} ms, {elapsed/n:F2} ms/render, {1000.0*n/elapsed:F2} renders/s, process CPU={process/n:F2} core-ms/render");
    Report($"  Tick {Stats(tick)} | Camera.Render CPU {Stats(submit)}");
    Report($"  Profiler main {Stats(mainTimes)} | render thread {Stats(renderTimes)}");
    Report($"  FrameTimingManager CPU {Stats(cpu)} | GPU {Stats(gpu)}");
   }
  }
  Save();
 }
 public static void Proof(){
  Directory.CreateDirectory(Path.Combine(work,"proof"));
  cam=Camera.main;cam.aspect=16f/9;
  foreach(var v in O.FindObjectsOfType<SunDrumView>())marks.Add(v.name.Substring(7),v);
  Physics.SyncTransforms();RenderSettings.fog=true;
  var shots=new[]{new Flight("Path_A_To_B",zones[0],zones[1]),new Flight("Path_A_To_C1",zones[0],zones[2]),new Flight("Path_C1_To_C2",zones[2],zones[3])};
  foreach(var shot in shots){
   shot.Verify();
   for(int i=0;i<17;i++){shot.Aim(i/16f);SunWorld.Photo(cam,Path.Combine(work,"proof",shot.name+"_"+i.ToString("00")+".png"),720,405);}
  }
 }
 static IEnumerable<int> Run(){
  cam=Camera.main;
  if(!cam||SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)throw new Exception("Main camera and graphics device required");
  bias=QualitySettings.lodBias;fog=RenderSettings.fog;
  var list=O.FindObjectsOfType<SunDrumView>(true).Where(v=>v.name.StartsWith("Camera_",StringComparison.Ordinal)).OrderBy(v=>v.transform.GetSiblingIndex()).ToArray();
  foreach(var v in list)marks.Add(v.name.Substring("Camera_".Length),v);
  RenderPipelineManager.endCameraRendering+=Count;
  target=new RenderTexture(Width,Height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){name="Gilt Play 1080"};
  if(!target.Create())throw new Exception("Could not create capture target");
  tex=new Texture2D(Width,Height,TextureFormat.RGB24,false);
  pixel=new Texture2D(1,1,TextureFormat.RGB24,false);
  cam.enabled=false; // Keep the original Game camera and its URP stack, avoid double rendering.
  cam.aspect=Width/(float)Height;
  cam.targetTexture=target;
  QualitySettings.vSyncCount=0;
  Application.targetFrameRate=-1;
  Time.captureFramerate=0;
  Report($"Unity {Application.unityVersion}, PlayMode={Application.isPlaying}, scene={SceneManager.GetActiveScene().path}, listeners={O.FindObjectsOfType<AudioListener>().Length}, markers={list.Length}");
  Report($"CPU {SystemInfo.processorType} ({SystemInfo.processorCount} logical) RAM {SystemInfo.systemMemorySize} MB | GPU {SystemInfo.graphicsDeviceName} {SystemInfo.graphicsMemorySize} MB {SystemInfo.graphicsDeviceType}");
  var asset=GraphicsSettings.currentRenderPipeline;
  var scale=asset?new SerializedObject(asset).FindProperty("m_RenderScale"):null;
  Report($"Output RT={target.width}x{target.height} screen={Screen.width}x{Screen.height} pipeline={asset?.name} renderScale={scale?.floatValue} quality={QualitySettings.names[QualitySettings.GetQualityLevel()]}");
  foreach(var step in Benchmark())yield return step;
  Time.captureFramerate=FPS;
  foreach(var v in list){
   SunWorld.SetView(cam,v);
   bool map=v.name=="Camera_World_Aerial";
   RenderSettings.fog=!map&&fog;QualitySettings.lodBias=map?4:bias;
   for(int j=0;j<7;j++){cam.Render();yield return 0;}
   string file=v.name+".png";
   SunWorld.Photo(cam,Out+file,Width,Height);
   SunWorld.Photo(cam,Out+"Gilt4K/"+file,Width*2,Height*2);
   if(v.name=="Camera_A_Opening")File.Copy(Out+file,Out+"PlayMode.png",true);
   var ps=O.FindObjectsOfType<ParticleSystem>();
   Report($"{v.name} 1920x1080 + 3840x2160, frame {Time.frameCount}, emitters {ps.Count(p=>p.isPlaying)}/{ps.Length}, particles {ps.Sum(p=>p.particleCount)}");
  }
  RenderSettings.fog=fog;QualitySettings.lodBias=bias;
  Physics.SyncTransforms();
  routes.Add(new Flight("Path_A_To_B",zones[0],zones[1]));
  routes.Add(new Flight("Path_A_To_C1",zones[0],zones[2]));
  routes.Add(new Flight("Path_C1_To_C2",zones[2],zones[3]));
  foreach(var path in routes){
   path.Verify();
   for(int j=0;j<=16;j++){
    path.Aim(j/16f);
    cam.Render();yield return 0;
    Jpeg(Path.Combine(paths,path.name+"_"+j.ToString("00")+".jpg"));
    yield return 0;
   }
  }
  Save();
  foreach(var step in Reel())yield return step;
  var env=O.FindObjectOfType<AmberEnvironment>();
  if(env){
   bool original=env.environmentAnimationEnabled;
   foreach(bool enabled in new[]{false,true}){
    env.environmentAnimationEnabled=enabled;env.Apply();
    yield return 0;
    var ps=O.FindObjectsOfType<ParticleSystem>();
    Report($"Animation {enabled} motion={Shader.GetGlobalFloat("_SDMotion")} wind={(env.foliage?env.foliage.WindStrength:0)} paused={ps.Count(p=>p.isPaused)} playing={ps.Count(p=>p.isPlaying)}");
   }
   env.environmentAnimationEnabled=original;env.Apply();
  }
  Report($"Recorded {written} frames at {FPS} fps ({(float)written/FPS:F2}s), {target.width}x{target.height}, Unity frame {Time.frameCount}");
 }
 static IEnumerable<int> Reel(){
  var shots=new (string key,string alt,int n,Flight flight,int head,int tail)[]{
    ("A_Opening","",48,null,0,0),
    ("F_Linework","E_Motes",36,null,0,0),
    ("F_Bouquet","E_Blossom",40,null,0,0),
    ("E_Stream","",36,null,0,0),
    ("A_Opening","",192,routes[0],12,36),
    ("E_Cascade","",36,null,0,0),
    ("F_Understory","E_Motes",36,null,0,0),
    ("F_CultureDetail","C_Culture",48,null,0,0),
    ("C_Culture","",264,routes[2],48,48),
    ("D_TreeLine","D_PlazaOverview",32,null,0,0),
    ("D_Plaza","",72,null,0,0)
  };
  foreach(var shot in shots){
   var route=shot.flight;
   string k=marks.ContainsKey(shot.key)?shot.key:shot.alt;
   string label=route==null?k:route.name;
   Report($"Clip {label} JPEG {written:D4}..{written+shot.n-1:D4} safe={route?.safe}");
   SunWorld.SetView(cam,Lens(k));
   if(route!=null&&route.safe)route.Aim(0);
   for(int i=0;i<6;i++){cam.Render();yield return 0;}
   int prev=Time.frameCount-1;
   for(int j=0;j<shot.n;j++){
    if(route!=null){
     if(route.safe)route.Travel(j,shot.n,shot.head,shot.tail);
     else SunWorld.SetView(cam,Lens(j<shot.n/2?route.first:route.end));
    }
    if(Time.frameCount-prev!=1)Report($"Frame interval {Time.frameCount-prev} at {written}");
    prev=Time.frameCount;
    Jpeg(Path.Combine(frames,written.ToString("0000")+".jpg"));
    written++;yield return 0;
   }
  }
 }
}

