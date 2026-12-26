using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
using System.IO;
using System;
using Stage=SunStory.ExperienceFlowManager.Stage;
namespace SunStory
{
    public static class StoryCheck
    {
        const string Key="SunStory.Check";
        const string Folder="PreviewScreenshots/Interaction/";
        const string Scene="Assets/SunDrumProject/Scenes/SunDrum_Experience.unity";
        public static void Capture(){
            if(!Application.isBatchMode)return;
            SessionState.SetBool(Key+".Capture",true);
            Test();
        }
        public static void Test(){
            if(!Application.isBatchMode)return;
            Directory.CreateDirectory(Folder);
            EditorSceneManager.OpenScene(Scene);
            SessionState.SetBool(Key,true);
            EditorApplication.EnterPlaymode();
        }
        static int last=-1;
        static IEnumerator<int> steps;
        [InitializeOnLoadMethod] static void Resume(){
            if(Application.isBatchMode&&SessionState.GetBool(Key,false))EditorApplication.update+=Update;
        }
        static void Finish(int code){
            SessionState.EraseBool(Key);SessionState.EraseBool(Key+".Capture");EditorApplication.update-=Update;
            EditorApplication.Exit(code);
        }
        static void Update(){
            if(!Application.isPlaying || Time.frameCount<6 || Time.frameCount==last)return;
            last=Time.frameCount;
            try{
                if(steps==null)steps=(SessionState.GetBool(Key+".Capture",false)?Record():TestCore()).GetEnumerator();
                if(last>4300)throw new Exception("Story timeout");
                if(!steps.MoveNext())Finish(0);
            }catch(Exception err){Debug.LogException(err);Finish(2);}
        }
        // Fixed-step capture of the live camera. No scene assets or build settings are modified.
        static IEnumerable<int> Record()
        {
            var flow=UnityEngine.Object.FindObjectOfType<ExperienceFlowManager>();
            var input=flow.GetComponent<DrumInputManager>();
            var camera=Camera.main;
            var rt=new RenderTexture(1280,720,24);
            var texture=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
            camera.enabled=false;camera.targetTexture=rt;
            Time.captureFramerate=24;
            var path=Path.Combine(Application.temporaryCachePath,"Story_"+DateTime.Now.ToString("yyyyMMdd_HHmmss"));
            Directory.CreateDirectory(path);
            Debug.Log("STORY FRAMES "+path);
            input.JumpToMyth();
            for(int j=0;j<6;j++)yield return 0;
            int index=0,hold=0;
            for(;index<1100;index++)
            {
                if(!flow.Busy){
                    int wait=flow.State==Stage.Rain&&flow.Count==0?48:flow.State==Stage.Portrait?35:29;
                    if(++hold>wait){
                        if(flow.State==Stage.Clearing)break;
                        Debug.Log("STORY HIT "+index+" "+flow.State+" "+flow.Count);
                        if(flow.State==Stage.Rain&&flow.Count<4)input.StrikeRight();
                        else input.StrikeLeft();
                        hold=0;
                    }
                }
                camera.Render();
                var prev=RenderTexture.active;
                RenderTexture.active=rt;
                texture.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0,false);
                RenderTexture.active=prev;
                File.WriteAllBytes(Path.Combine(path,index.ToString("D4")+".jpg"),texture.EncodeToJPG(95));
                yield return 0;
            }
            camera.targetTexture=null;camera.enabled=true;rt.Release();
            if(flow.State!=Stage.Clearing)throw new Exception("Story capture incomplete");
            Debug.Log("STORY COMPLETE "+index);
        }
        static IEnumerable<int> TestCore(){
            var flow=UnityEngine.Object.FindObjectOfType<ExperienceFlowManager>();
            var input=flow.GetComponent<DrumInputManager>();
            var storm=flow.GetComponent<Monsoon>();
            var art=flow.GetComponent<MythArt>();
            var c=Camera.main;
            var rt=new RenderTexture(1280,720,24);
            var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
            c.targetTexture=rt;
            Time.captureFramerate=12;
            void Check(bool good,string what){if(!good)throw new Exception(what);Debug.Log("STORY PASS "+what);}
            void Shot(string label){
                Canvas.ForceUpdateCanvases();c.Render();var prev=RenderTexture.active;RenderTexture.active=rt;
                tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0,false);
                File.WriteAllBytes(Folder+label+".png",tex.EncodeToPNG());RenderTexture.active=prev;
                Debug.Log($"STORY {label} frame {Time.frameCount} {flow.State} {flow.Count} wave={storm.Progress} pos={c.transform.position}");
            }
            for(int n=0;n<5;n++)yield return 0;
            Check(Application.isPlaying&&Camera.allCamerasCount==1,"Play Mode, one active camera");
            IEnumerable<int> Hit(bool right=false){
                float due=Time.unscaledTime+input.debounce+.01f;
                while(Time.unscaledTime<due)yield return 0;
                input.KeysDown(!right,right);
                input.KeysDown(!right,right);
                yield return 0;while(flow.Busy)yield return 0;
                yield return 0;
            }
            int missing=0;
            foreach(var root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
                foreach(var tr in root.GetComponentsInChildren<Transform>(true))missing+=GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(tr.gameObject);
            Check(missing==0,"no missing scripts");
            Check(storm.goddess.GetComponentsInChildren<Renderer>().Length>=36&&storm.drum.GetComponentsInChildren<Renderer>().Length>=71,"subject renderers");
            input.KeysDown(true,true);yield return 0;
            Check(!flow.Busy&&flow.State==Stage.Home&&flow.Count==0,"simultaneous keyboard strokes ignored");
            Check(flow.State==Stage.Home,"start home");Shot("01_Home");
            for(int j=1;j<=5;j++){
                foreach(int tick in Hit(true))yield return tick;
                Check(flow.Count==j%5,"cycle "+j);Shot("01_Chapter"+j);
            }
            foreach(int tick in Hit())yield return tick;
            Check(flow.State==Stage.Forest,"forest");Shot("02_Forest");
            foreach(int tick in Hit())yield return tick;
            Check(flow.State==Stage.Goddess,"Goddess");
            Shot("03_Goddess");
            input.StrikeLeft();
            var marks=new[]{.095f,.21f,.35f,.51f,.72f,.91f};int k=0;
            while(flow.Busy){
                input.StrikeRight();
                if(k<marks.Length&&storm.Progress>=marks[k])Shot("03_Wave"+(++k));
                yield return 0;
            }
            Check(flow.State==Stage.Rain&&flow.Count==0&&art.Visible==1,"ignore during wave");
            Shot("03_Rain");
            for(int n=0;n<10;n++)yield return 0;
            Shot("03_Drift");
            var narrow=new RenderTexture(960,720,24);c.targetTexture=narrow;
            for(int n=0;n<4;n++)yield return 0;
            c.Render();var old=RenderTexture.active;RenderTexture.active=narrow;
            var small=new Texture2D(960,720,TextureFormat.RGB24,false);
            small.ReadPixels(new Rect(0,0,960,720),0,0,false);
            File.WriteAllBytes(Folder+"03_Narrow.png",small.EncodeToPNG());
            RenderTexture.active=old;c.targetTexture=rt;narrow.Release();
            for(int n=0;n<4;n++)yield return 0;
            for(int j=1;j<=4;j++){
                input.StrikeLeft();float until=Time.unscaledTime+input.debounce+.02f;while(Time.unscaledTime<until)yield return 0;
                Check(!flow.Busy&&flow.State==Stage.Rain,"early left "+j);
                input.StrikeRight();input.StrikeRight();while(flow.Busy)yield return 0;
                Check(flow.Count==j,"single right "+j);Shot("03_Meaning"+j);
            }
            {float due=Time.unscaledTime+.18f;while(Time.unscaledTime<due)yield return 0;}
            input.StrikeRight();{float due=Time.unscaledTime+.18f;while(Time.unscaledTime<due)yield return 0;}
            Check(flow.Count==4&&!flow.Busy,"extra right ignored");
            input.StrikeLeft();bool captured=false,color=false;
            while(flow.Busy){
                if(storm.Progress==0&&art.Figures==1&&!color){Shot("04_Color");color=true;}
                if(storm.Progress<.58f&&!captured){Shot("04_Return");captured=true;}
                yield return 0;
            }
            Check(storm.Progress==0&&art.Visible==0&&flow.State==Stage.Portrait,"restored");
            Shot("04_Particles");
            input.StrikeLeft();int frames=0;
            while(flow.Busy){
                if(frames++%9==0)Shot("05_Flight"+frames.ToString("D3"));
                yield return 0;
            }
            Check(flow.State==Stage.Clearing,"two orbs reach clearing");
            Shot("05_Clearing");
            foreach(int tick in Hit())yield return tick;
            Check(flow.State==Stage.Exhibits,"exhibit pan complete");
            Shot("06_Overview");
            for(int j=1;j<=12;j++){
                if(j==5){foreach(int tick in Hit())yield return tick;Check(flow.Count==4,"exhibit guard");}
                foreach(int tick in Hit(true))yield return tick;
                Check(flow.Count==j,"exhibit "+j);Shot("06_Detail"+j.ToString("D2"));
            }
            foreach(int tick in Hit())yield return tick;
            Check(flow.State==Stage.Craft,"workshop");Shot("07_Workshop");
            for(int j=1;j<=2;j++){
                foreach(int tick in Hit(true))yield return tick;
                Check(flow.Count==j,"craft "+j);Shot("07_Panels"+j);
            }
            {float due=Time.unscaledTime+.18f;while(Time.unscaledTime<due)yield return 0;}
            input.StrikeLeft();frames=0;
            while(flow.Busy){
                input.StrikeRight();if(++frames==2)Shot("08_Plaza");if(frames==40)Shot("08_Partial");yield return 0;
            }
            Check(flow.State==Stage.Ceremony&&flow.Count==0,"no early offering");Shot("08_Elder");
            for(int j=1;j<=4;j++){
                foreach(int tick in Hit(true))yield return tick;
                Check(flow.Count==j,"offering "+j);Shot("08_Offer"+j);
            }
            foreach(int tick in Hit())yield return tick;
            Check(flow.State==Stage.Beats,"beat lesson");Shot("09_Beats");
            bool dance=false;
            foreach(int tick in Hit()){
                if(flow.State==Stage.Dance&&!dance&&++frames>122){Shot("10_Dance");dance=true;}
                yield return tick;
            }
            Check(flow.State==Stage.Cards,"dance cards");Shot("10_Fan");
            for(int j=1;j<=6;j++){
                if(j==6){foreach(int tick in Hit())yield return tick;Check(flow.Count==5,"cards guard");}
                foreach(int tick in Hit(true))yield return tick;
                Check(flow.Count==j,"card "+j);Shot("10_Card"+j);
            }
            foreach(int tick in Hit())yield return tick;
            Check(flow.State==Stage.Ready,"ready");Shot("11_Ready");
            int previous=4;frames=0;
            foreach(int tick in Hit()){
                if(flow.Number>=0&&previous!=flow.Number&&++frames==5){
                    Check(flow.Number==previous-1,"countdown "+flow.Number);
                    previous=flow.Number;frames=0;Shot("12_Count"+flow.Number);
                }
                yield return tick;
            }
            Check(flow.State==Stage.Preview&&previous==0,"auto preview");
            Shot("12_Preview");input.ResetStory();yield return 0;
            Check(flow.State==Stage.Home&&flow.Count==0&&!flow.Busy&&storm.Progress==0,"full reset");
            Shot("13_Reset");
            foreach(int tick in Hit())yield return tick;
            foreach(int tick in Hit())yield return tick;
            input.StrikeLeft();input.StrikeRight();for(int n=0;n<14;n++)yield return 0;
            Check(flow.Busy&&storm.Progress>0,"second session");
            input.ResetStory();yield return 0;
            Check(flow.State==Stage.Home&&!flow.Busy&&storm.Progress==0,"reset mid-wave");
            input.JumpToMyth();yield return 0;
            Check(flow.State==Stage.Goddess&&!flow.Busy,"editor shortcut");
            c.targetTexture=null;rt.Release();Debug.Log("STORY DONE");
        }
    }
}
