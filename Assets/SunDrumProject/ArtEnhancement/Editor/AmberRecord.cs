using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using O=UnityEngine.Object;

public static class AmberRecord {
 const string Key="SunDrum.AmberCapture", Output="PreviewScreenshots/";
 const int FPS=24, PerView=72;
 static readonly string[] reel={"A_Opening","E_Stream","E_Blossom","B_Goddess","E_Cascade","E_Motes","C_Culture","C_DrumWorkshop","D_Plaza"};
 static readonly string frames=Path.Combine(Path.GetTempPath(),"SunDrum-Art-1214","frames_out");
 static readonly List<string> checks=new List<string>();
 static SunDrumView[] still;
 static int prev=-1,frame=0,stage=0,warm=0;
 static RenderTexture rt;
 static Texture2D tex;
 static float bias;
 public static void Begin(){
   if(!Application.isBatchMode)return;
   Directory.CreateDirectory(frames);
   EditorSceneManager.OpenScene(SunWorld.Main);
   SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();
 }
 [InitializeOnLoadMethod] static void Resume(){
   if(!Application.isBatchMode||!SessionState.GetBool(Key,false))return;
   EditorApplication.update+=Tick;
 }
 static void Report(string s){checks.Add(s);Debug.Log("AMBER "+s);}
 static void Tick(){
   if(!Application.isPlaying||!EditorApplication.isPlaying||!Camera.main||Time.frameCount<=prev||Time.frameCount<6)return;
   try{
      var cam=Camera.main;
      if(still==null){
         Time.captureFramerate=FPS;
         QualitySettings.vSyncCount=0;
         bias=QualitySettings.lodBias;
         still=O.FindObjectsOfType<SunDrumView>().OrderBy(v=>v.transform.GetSiblingIndex()).ToArray();
         cam.aspect=16f/9;
         Report($"Unity {Application.unityVersion}, PlayMode {Application.isPlaying}, {SceneManager.GetActiveScene().path}, {SystemInfo.graphicsDeviceName}, listeners {O.FindObjectsOfType<AudioListener>().Length}");
      }
      int gap=Time.frameCount-prev;prev=Time.frameCount;
      if(stage<still.Length){
        var v=still[stage];
        if(warm==0){
           SunWorld.SetView(cam,v);
           bool map=v.name=="Camera_World_Aerial";RenderSettings.fog=!map;QualitySettings.lodBias=map?4:bias;
        }
        if(++warm<7)return;
        SunWorld.Photo(cam,Output+v.name+".png");
        if(v.name=="Camera_A_Opening")File.Copy(Output+v.name+".png",Output+"PlayMode.png",true);
        var ps=O.FindObjectsOfType<ParticleSystem>();
        Report($"{v.name} frame {Time.frameCount}  emitters {ps.Count(p=>p.isPlaying)}/{ps.Length}  particles {ps.Sum(p=>p.particleCount)}");
        stage++;warm=0;return;
      }
      if(frame>=reel.Length*PerView){
        var env=O.FindObjectOfType<AmberEnvironment>(); 
        if(warm==0){env.environmentAnimationEnabled=false;env.Apply();warm++;return;}
        if(warm==1){
          Report($"Animation OFF motion={Shader.GetGlobalFloat("_SDMotion")} wind={env.foliage.WindStrength} paused={O.FindObjectsOfType<ParticleSystem>().Count(p=>p.isPaused)}");
          env.environmentAnimationEnabled=true;env.Apply();warm++;return;
        }
        Report($"Animation ON motion={Shader.GetGlobalFloat("_SDMotion")} wind={env.foliage.WindStrength} playing={O.FindObjectsOfType<ParticleSystem>().Count(p=>p.isPlaying)}");
        Report($"Recorded {frame} frames at {FPS} fps 1920x1080, Unity frame {Time.frameCount}");
        File.WriteAllLines("ProjectDocumentation/PlayMode.txt",checks);
        EditorApplication.update-=Tick;SessionState.EraseBool(Key);
        cam.targetTexture=null;rt.Release();O.DestroyImmediate(rt);O.DestroyImmediate(tex);
        Time.captureFramerate=0;EditorApplication.Exit(0);return;
      }
      int shot=frame/PerView;
      if(frame%PerView==0&&warm<6){
         if(warm==0){
           SunWorld.SetView(cam,still.Single(v=>v.name=="Camera_"+reel[shot]));
           Report("clip "+reel[shot]+" / "+Time.frameCount);
           if(!rt){
               rt=new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);rt.Create();
               tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);cam.targetTexture=rt;
           }
         }
         warm++;return;
      }
      if(gap!=1)Report("Frame interval "+gap);
      warm=0;
      var prior=RenderTexture.active;
      cam.Render();RenderTexture.active=rt;
      tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0,false);
      RenderTexture.active=prior;
      File.WriteAllBytes(Path.Combine(frames,frame.ToString("0000")+".jpg"),tex.EncodeToJPG(96));
      frame++;
   }catch(Exception e){Debug.LogException(e);EditorApplication.update-=Tick;SessionState.EraseBool(Key);EditorApplication.Exit(1);}
 }
}
