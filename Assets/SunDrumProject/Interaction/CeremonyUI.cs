using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace SunStory
{
    /// <summary>祭祀、教学、卡片和单轨预览。时间与输入均来自 ExperienceFlowManager。</summary>
    public sealed class CeremonyUI : MonoBehaviour
    {
        [Tooltip("按照卡片上的编号排列，未指定时显示原设计的静态视频框。")]
        public VideoClip[] danceVideos = new VideoClip[6];
        [Range(0, 1)] public float readingShade = .46f, detailShade = .65f;
        public RectTransform Track { get; private set; }
        public Text Score { get; private set; }
        public Text Combo { get; private set; }
        public Text Clock { get; private set; }
        public RawImage Recognition { get; private set; }
        public RawImage VideoWindow { get; private set; }

        RectTransform screen, page, detail;
        readonly CanvasGroup[] lines = new CanvasGroup[4], offers = new CanvasGroup[4];
        readonly RectTransform[] fan = new RectTransform[6];
        readonly RawImage[] diamonds = new RawImage[6];
        CanvasGroup group, meter, next, enlarged;
        RawImage black, nextLabel, intro;
        readonly RawImage[] detailSlices = new RawImage[4];
        Text progress, nextText, seconds;
        int mode, current;
        VideoPlayer video;
        Font numbers;

        // 坐标以设计图的左上角为原点，所有内容限制在外层等比容器。
        RectTransform Area(RectTransform parent, string id, float x, float y, float width, float height)
        {
            var a = new GameObject(id, typeof(RectTransform)).GetComponent<RectTransform>();
            a.SetParent(parent, false);
            a.anchorMin = a.anchorMax = Vector2.up;
            a.sizeDelta = new Vector2(width, height);
            a.anchoredPosition = new Vector2(x + width * .5f, -y - height * .5f);
            return a;
        }
        RawImage Plate(RectTransform parent, string id, float x, float y, float w, float h, Color c)
        {
            var image = Area(parent,id,x,y,w,h).gameObject.AddComponent<RawImage>();
            image.color = c;
            image.raycastTarget = false;
            return image;
        }
        RawImage Art(string key, float x, float y, float width=0, RectTransform parent=null)
        {
            var tex = Resources.Load<Texture2D>("Lessons/" + key);
            float w = width > 0 ? width : tex.width;
            var view = Plate(parent ? parent : page,key,x,y,w,w * tex.height / tex.width,Color.white);
            view.texture = tex;
            return view;
        }
        Text Number(RectTransform parent, string id, float x, float y, float w, float h, int size, string value)
        {
            var label = Area(parent,id,x,y,w,h).gameObject.AddComponent<Text>();
            label.font = numbers;
            label.fontSize = size;
            label.fontStyle = FontStyle.Bold;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.alignment = TextAnchor.MiddleCenter;
            label.text = value;
            label.raycastTarget = false;
            label.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(2,-3);
            return label;
        }
        static Color Dark(float alpha) => new Color(.035f,.016f,.01f,alpha);
        static Color Gold => new Color(1,.54f,.02f);
        static float Smooth(float t) => Mathf.SmoothStep(0,1,t);
        public void Prepare(RectTransform screen)
        {
            this.screen = screen;
            numbers = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }
        public void Clear()
        {
            if (video) video.Stop();
            if (page) { page.gameObject.SetActive(false); Destroy(page.gameObject); }
            current = mode = 0;
            video = null;
            page = detail = Track = null;
            Score = Combo = Clock = null;
            VideoWindow = Recognition = null;
        }
        void Begin(int stage)
        {
            Clear();
            mode = stage;
            page = Area(screen,"Ceremony_"+stage,0,0,1920,1080);
            group = page.gameObject.AddComponent<CanvasGroup>();
            if (stage!=12) Plate(page,"Shade",0,0,1920,1080,Dark(readingShade));
        }
        public void Lesson(int stage, float t)
        {
            if (stage!=mode)
            {
                Begin(stage);
                bool elder = stage==8;
                float left=elder?88:47, right=elder?1890:1829;
                Plate(page,"Dialogue",left,654,right-left,362,Dark(.73f));
                for(int i=0;i<2;i++)
                    Plate(page,"Border",left,654+i*349,right-left,2,new Color(1,.81f,.57f,.78f));
                for(int i=-1;i<=1;i++)
                {
                    var diamond=Plate(page,"Ornament",(elder?752:1113)+i*60,640,26,26,new Color(1,.93f,.8f,.78f));
                    diamond.rectTransform.localRotation=Quaternion.Euler(0,0,45);
                }
                if(elder)
                {
                    Art("Ritual",44,39);
                    Art("RitualArc",489,370);
                    int[] ox={112,436,755,1117}, oy={278,160,89,177};
                    for(int i=0;i<4;i++)
                    {
                        offers[i]=Art("Offer"+(i+1),ox[i],oy[i]).gameObject.AddComponent<CanvasGroup>();
                        offers[i].alpha=0;
                    }
                    Art("ElderName",88,605);
                    Art("Elder",1212,425);
                }
                else
                {
                    Art("Help",67,28);
                    Art("Top"+stage,0,88);
                    Art("DancerName",1255,605);
                    Art("Dancer"+stage,0,370);
                }
                for(int i=0;i<4;i++)
                    lines[i]=Art("L"+stage+"_"+i,elder?215:stage==9?751:594,
                        (elder?722:stage==9?713:706)+i*63).gameObject.AddComponent<CanvasGroup>();
            }
            group.alpha=Smooth(t*9);
            for(int i=0;i<4;i++) lines[i].alpha=Smooth((t-.10f-i*.232f)*5);
        }
        public void Offering(int count,float t)
        {
            if(mode!=8) return;
            for(int i=0;i<4;i++)
            {
                float amount=i+1<count?1:i+1==count?Smooth(t):0;
                offers[i].alpha=amount;
                offers[i].transform.localScale=Vector3.one*(.85f+.15f*amount);
            }
        }

        public void Fan()
        {
            Begin(11);
            Art("Help",54,27);
            intro=Art("FanIntro",65,104);
            float[] x={82,355,650,938,1216,1359}, y={544,565,459,530,614,525},
                    angle={10,0,5,-6,4,-16}, w={469,468,528,515,440,453};
            foreach(int i in new[]{0,5,1,2,3,4})
            {
                fan[i]=Art("Step"+(i+1),x[i],y[i],w[i]).rectTransform;
                fan[i].localRotation=Quaternion.Euler(0,0,angle[i]);
            }
            black=Plate(page,"Blackout",0,0,1920,1080,Color.clear);
            var marks=Area(page,"Progress",0,0,1920,1080);
            meter=marks.gameObject.AddComponent<CanvasGroup>();
            meter.alpha=0;
            Art("Progress",153,159,0,marks);
            progress=Number(marks,"Step",265,351,260,104,77,"");
            for(int i=0;i<6;i++)
            {
                diamonds[i]=Plate(marks,"Progress "+(i+1),186+i*62,477,28,28,Color.gray);
                diamonds[i].rectTransform.localRotation=Quaternion.Euler(0,0,45);
            }
            var upcoming=Area(marks,"Up next",0,0,1920,1080);
            next=upcoming.gameObject.AddComponent<CanvasGroup>();
            Art("Next",1353,307,0,upcoming);
            nextText=Number(upcoming,"Next number",1375,488,400,95,63,"");
            nextLabel=Plate(upcoming,"Next name",1395,584,380,74,Color.white);
            nextLabel.uvRect=new Rect(.096f,.768f,.64f,.078f);
            detail=Area(page,"Dance detail",560,57,800,981);
            enlarged=detail.gameObject.AddComponent<CanvasGroup>();
            enlarged.alpha=0;
            // 从透明原卡分层留出视频位置，保持下方动作图和说明可见。
            Plate(detail,"Reading surface",29,24,742,933,Dark(.94f));
            Slice(0, "Number and name", 0,175,0,233);
            Slice(1, "Frame",175,468,233,349);
            Slice(2, "Dance poses",468,700,349,710);
            Slice(3, "Instructions",700,981,710,1030);
            VideoWindow=Art("Placeholder",95,173,610,detail);
            video=detail.gameObject.AddComponent<VideoPlayer>();
            video.playOnAwake=false;
            video.isLooping=true;
            video.renderMode=VideoRenderMode.APIOnly;
            video.prepareCompleted+=OnVideoReady;
        }
        void Slice(int id,string label,int y,int bottom,int srcTop,int srcBottom)
        {
            var view=Plate(detail,label,0,y,800,bottom-y,Color.white);
            view.uvRect=new Rect(0,1-srcBottom/1030f,1,(srcBottom-srcTop)/1030f);
            detailSlices[id]=view;
        }
        void OnVideoReady(VideoPlayer player)
        {
            if(player!=video||current==0||mode!=11) return;
            if(player.texture)VideoWindow.texture=player.texture;
            player.Play();
        }
        public void Card(int index,float t)
        {
            if(mode!=11||index<1||index>6)return;
            intro.enabled=false;
            bool outgoing=index>1&&t<.34f&&current==index-1;
            int shown=outgoing?index-1:index;
            int i=shown-1;
            float s=Smooth(index==1?t:outgoing?1-t/.34f:(t-.34f)/.66f);
            if(shown!=current)
            {
                if(current>0)fan[current-1].gameObject.SetActive(true);
                current=shown;
                fan[i].gameObject.SetActive(false);
                var step=fan[i].GetComponent<RawImage>().texture;
                foreach(var slice in detailSlices)slice.texture=step;
                video.Stop();
                VideoWindow.texture=Resources.Load<Texture2D>("Lessons/Placeholder");
                if(danceVideos!=null&&i<danceVideos.Length&&danceVideos[i])
                {
                    video.clip=danceVideos[i];
                    video.Prepare();
                }
                progress.text="<color=#ff8900>"+shown.ToString("00")+"</color><size=58>/06</size>";
                for(int k=0;k<6;k++)diamonds[k].color=k<=i?Gold:new Color(.7f,.66f,.63f);
                next.alpha=shown<6?1:0;
                if(shown<6)
                {
                    nextText.text="NEXT/"+(shown+1).ToString("00");
                    nextLabel.texture=fan[i+1].GetComponent<RawImage>().texture;
                    float cut=shown==2?.64f:shown<4?.58f:.245f;
                    nextLabel.uvRect=new Rect(.10f,.769f,cut,.078f);
                    nextLabel.rectTransform.sizeDelta=new Vector2(578*cut,55);
                }
            }
            detail.anchoredPosition=Vector2.Lerp(fan[i].anchoredPosition,new Vector2(960,-540),s);
            detail.localRotation=Quaternion.Slerp(fan[i].localRotation,Quaternion.identity,s);
            detail.localScale=Vector3.one*Mathf.Lerp(fan[i].sizeDelta.x/800,1,s);
            black.color=Dark(detailShade*(index==1?s:1));
            meter.alpha=Smooth((s-.42f)*2);
            enlarged.alpha=1;
            VideoWindow.color=new Color(1,1,1,Smooth((s-.5f)*2));
        }

        public void Hud(int number,float t)
        {
            if(mode!=12)
            {
                Begin(12);
                Art("HudTitle",18,14);
                Track=Area(page,"Single track",0,0,1920,1080);
                Art("HudTrack",0,64,0,Track);
                // 以下图分别来自用户的轨道示意稿，仅供静态预览，没有播放时间或判定。
                var mock=Area(Track,"Preview only",0,0,1920,1080);
                Art("BeatLeft",353,242,95,mock);
                Art("BeatRight",451,221,103,mock);
                Art("BeatHeavy",542,135,189,mock);
                Art("DanceCue",1360,184,510,mock).rectTransform.localRotation=Quaternion.Euler(0,0,-10);
                for(int i=0;i<3;i++) Art("HudTool"+i,1540+i*128,6);
                Plate(page,"Timer panel",1260,23,266,52,Dark(.73f));
                Clock=Number(page,"Time",1265,25,255,44,32,"00:00 / --:--");
                Art("Judge",603,266);
                Recognition=Art("Recognition",124,451);
                Art("HudMark",1757,610);
                Art("HudBottom",0,1030);
                Plate(page,"Score panel",1280,565,392,314,Dark(.65f));
                Art("HudRibbon",1259,494);
                Art("HudCombo",1401,594);
                Art("HudScore",1299,734);
                Combo=Number(page,"Combo",1515,576,144,95,78,"0");
                Score=Number(page,"Score",1440,721,204,64,51,"00000");
                for(int i=0;i<2;i++) Plate(page,"Gauge "+i,1339,804+45*i,250,12,new Color(.99f,.76f,.5f,.4f));
                black=Plate(page,"Countdown shade",0,0,1920,1080,Dark(.62f));
                seconds=Number(page,"Countdown",640,219,640,642,530,"");
            }
            bool show=number>=0;
            seconds.enabled=black.enabled=show;
            if(!show)return;
            seconds.text=number.ToString();
            seconds.color=new Color(1,1,1,1-Smooth((t-.78f)/.22f));
            seconds.rectTransform.localScale=Vector3.one*Mathf.Lerp(.78f,1.04f,Smooth(t*2));
        }
    }
}
