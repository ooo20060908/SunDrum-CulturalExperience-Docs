using UnityEngine;
using System;
using System.Collections;

namespace SunStory
{
    public sealed class ExperienceFlowManager : MonoBehaviour
    {
        public enum Stage { Home, Forest, Goddess, Rain, Portrait, Clearing, Exhibits, Craft, Ceremony, Beats, Dance, Cards, Ready, Countdown, Preview }
        public Stage State {get;private set;}
        public int Count {get;private set;}
        public bool Busy {get;private set;}
        [Min(.1f)] public float enterSeconds=5.4f,restoreSeconds=3.25f,fadeSeconds=.45f;
        [Header("Story timing / seconds")]
        [Min(.1f)] public float openingSeconds=1.9f,approachSeconds=8.2f,browseSeconds=8.4f,workshopSeconds=5.5f,plazaSeconds=2.5f;
        [Min(.1f)] public float cardSeconds=.68f,lineSeconds=.9f,numberSeconds=1;
        [Min(0)] public float danceHold=5;
        public bool startAtGoddess,extraHint;
        public bool autoPreview=true;
        public int Number {get;private set;}=-1;
        bool confirmed;
        StoryDisplay ui;
        HomeUI home;
        ExhibitUI exhibits;
        CeremonyUI lessons;
        DrumInputManager input;
        StoryLens rig;
        Monsoon storm;
        MythArt myth;
        StoryEmbers sparks;
        void Start()
        {
            rig=GetComponent<StoryLens>();
            storm=GetComponent<Monsoon>();
            input=GetComponent<DrumInputManager>();
            myth=GetComponent<MythArt>();
            myth.Prepare(rig.wide);
            sparks=GetComponent<StoryEmbers>();sparks.Prepare();
            ui=GetComponent<StoryDisplay>();ui.Prepare(rig.lens);
            home=GetComponent<HomeUI>();home.Prepare(ui.Screen);
            exhibits=GetComponent<ExhibitUI>();exhibits.Prepare(ui.Screen);
            lessons=GetComponent<CeremonyUI>();lessons.Prepare(ui.Screen);
#if UNITY_EDITOR
            input.PreviewMyth+=PreviewMyth;
#endif
            input.LeftHit+=Left;
            input.RightHit+=Right;
            input.ResetRequested+=Restart;
            Restart();
        }
        void Restart()
        {
            StopAllCoroutines();Busy=false;sparks.Clear();
            storm.Set(0);myth.Float(0);myth.Portrait(0,0);
            ui.HideCue();exhibits.Clear();lessons.Clear();
            Number=-1;confirmed=false;
            if(startAtGoddess){Goddess();return;}
            rig.Aim(rig.home);Set(Stage.Home);home.Show(0,1);
        }
        void PreviewMyth()
        {
            Restart();Goddess();
        }
        void Goddess()
        {
            home.Show(0,0);
            rig.Aim(rig.statue);Set(Stage.Goddess);
            ui.Hint(.711f,.551f,3);
        }
        void Set(Stage s){State=s;Count=0;}
        void Left()
        {
            if(Busy)return;
            switch(State){
                case Stage.Home: Run(Open());break;
                case Stage.Forest:
                    if(extraHint&&!confirmed){confirmed=true;ui.Hint(.39f,.445f,3);}
                    else Run(Approach());
                    break;
                case Stage.Portrait: Run(Fly());break;
                case Stage.Clearing: Run(Browse());break;
                case Stage.Exhibits: if(Count==12)Run(Workshop());break;
                case Stage.Craft: if(Count==2)Run(Ceremony());break;
                case Stage.Ceremony: if(Count==4)Run(TeachBeats());break;
                case Stage.Beats: Run(TeachDance());break;
                case Stage.Cards: if(Count==6)Run(Ready());break;
                case Stage.Ready: Run(Countdown());break;
                case Stage.Countdown: if(!autoPreview)Preview();break;
                case Stage.Goddess: Run(Enter());break;
                case Stage.Rain: if(Count==4)Run(Restore());break;
            }
        }
        void Right()
        {
            if(Busy)return;
            switch(State)
            {
                case Stage.Home: Run(Cycle());break;
                case Stage.Rain: if(Count<4)Run(SelectOffering(Count++));break;
                case Stage.Exhibits: Reveal(12,exhibits.Detail,cardSeconds);break;
                case Stage.Craft: Reveal(2,exhibits.Craft,fadeSeconds);break;
                case Stage.Ceremony: Reveal(4,lessons.Offering,fadeSeconds);break;
                case Stage.Cards: Reveal(6,lessons.Card,cardSeconds);break;
            }
        }
        void Reveal(int max,Action<int,float> show,float seconds)
        {
            if(Count>=max)return;
            int index=++Count;
            Run(Animate(seconds,t=>show(index,t)));
        }
        void Run(IEnumerator routine){ui.HideCue();Busy=true;StartCoroutine(Guard(routine));}
        IEnumerator Guard(IEnumerator routine){yield return routine;Busy=false;}
        static IEnumerator Animate(float seconds,Action<float> apply)
        {
            float elapsed=0;
            while(elapsed<seconds){apply(elapsed/seconds); yield return null;elapsed+=Time.deltaTime;}
            apply(1);
        }
        static float Ease(float t)=>Mathf.SmoothStep(0,1,t);
        IEnumerator Cycle()
        {
            yield return Animate(cardSeconds,t=>home.Cycle(Count,t));
            Count=(Count+1)%5;home.Show(Count,1);
        }
        IEnumerator Open()
        {
            yield return Animate(openingSeconds,t=>{
                home.Show(Count,1-Ease(t*1.7f));
                rig.Move(rig.home,null,rig.opening,t);
            });
            Set(Stage.Forest);
            if(!extraHint)ui.Hint(.39f,.445f,3);
        }
        IEnumerator Approach()
        {
            yield return Animate(approachSeconds,t=>rig.Move(rig.opening,rig.approach,rig.statue,t));
            Goddess();
        }
        IEnumerator Enter()
        {
            yield return Animate(enterSeconds,t=>{
                storm.Set(t);
                rig.Move(rig.statue,rig.returnVia,rig.wide,t);
                var alpha=Ease((t-.8f)/.16f);
                myth.Portrait(alpha,alpha);
                myth.Float(Ease((t-.902f)/.098f));
            });
            Set(Stage.Rain);
        }
        IEnumerator SelectOffering(int index)
        {
            if(index>0)yield return Animate(fadeSeconds*.42f,t=>myth.Float(1,index-1,1-Ease(t)));
            yield return Animate(fadeSeconds*.58f,t=>myth.Float(1,index,Ease(t)));
        }
        IEnumerator Restore()
        {
            yield return Animate(restoreSeconds,t=>{
                storm.Set(1-t);myth.Float(1-Ease(t*2.6f),3,1-Ease(t*4));
            });
            yield return new WaitForSeconds(.48f);
            yield return Animate(sparks.dissolveSeconds,t=>{
                myth.Portrait(1,1-Ease(t));sparks.Render(Ease(t*1.38f),0,0);
            });
            Set(Stage.Portrait);
        }
        IEnumerator Fly()
        {
            yield return Animate(sparks.gatherSeconds,t=>sparks.Render(1,Ease(t),0));
            yield return Animate(sparks.travelSeconds,t=>{
                rig.Move(rig.wide,rig.crossing,rig.exhibitFar,t);
                sparks.Render(1-Ease((t-.88f)/.12f),1,t);
                myth.Portrait(1-Ease((t-.18f)/.18f),0);
            });
            sparks.Clear();Set(Stage.Clearing);ui.Hint(.665f,.476f,3);
        }
        IEnumerator Browse()
        {
            yield return Animate(browseSeconds,t=>rig.Move(rig.exhibitFar,rig.browse,rig.exhibit,t));
            Set(Stage.Exhibits);
        }
        IEnumerator Workshop()
        {
            exhibits.Clear();
            yield return Animate(workshopSeconds,t=>rig.Move(rig.exhibit,rig.toWorkshop,rig.workshop,t));
            Set(Stage.Craft);
        }
        IEnumerator Ceremony()
        {
            exhibits.Clear();
            Set(Stage.Ceremony);rig.Aim(rig.square);
            yield return Animate(plazaSeconds*.6f,t=>rig.Move(rig.square,null,rig.ritual,t));
            yield return Animate(4*lineSeconds,t=>lessons.Lesson(8,t));
        }
        IEnumerator TeachBeats()
        {
            Set(Stage.Beats);
            yield return Animate(4*lineSeconds,t=>lessons.Lesson(9,t));
        }
        IEnumerator TeachDance()
        {
            Set(Stage.Dance);
            yield return Animate(4*lineSeconds,t=>lessons.Lesson(10,t));
            yield return new WaitForSeconds(danceHold);
            Set(Stage.Cards);lessons.Fan();
        }
        IEnumerator Ready()
        {
            lessons.Clear();
            yield return Animate(plazaSeconds,t=>rig.Move(rig.ritual,null,rig.ready,t));
            Set(Stage.Ready);
        }
        IEnumerator Countdown()
        {
            Set(Stage.Countdown);
            for(int n=3;n>=0;n--)
            {
                Number=n;
                yield return Animate(numberSeconds,t=>lessons.Hud(n,t));
            }
            if(autoPreview)Preview();else lessons.Hud(0,.5f);
        }
        void Preview()
        {
            Number=-1;Set(Stage.Preview);lessons.Hud(-1,1);
        }
    }
}
