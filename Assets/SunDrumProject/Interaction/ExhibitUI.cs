using UnityEngine;
using UnityEngine.UI;

namespace SunStory
{
    // 说明文字索引与《各类物品解析》逐行对应，第二行取自服装解析图。
    public sealed class ExhibitUI : MonoBehaviour
    {
        [Range(170,340)] public float labelWidth=258;
        [Range(.8f,1.3f)] public float ringScale=1;
        [Range(500,720)] public float craftWidth=620;

        static readonly string[] ItemNames={
            "Ornament","Costume","Textile","Mask","HornSkull","ShoulderBag",
            "BambooCup","BambooRice","StickyRice","TeaLeaves","WovenBasket","BronzeBell"
        };
        readonly Renderer[][] targets=new Renderer[12][];
        readonly Texture2D[] descriptions=new Texture2D[12];
        readonly RawImage[] craft=new RawImage[2];
        Camera lens;
        RectTransform screen,world;
        RawImage focus,banner,label;
        int activeIndex;
        float visibility;

        static Texture2D Read(string key) => Resources.Load<Texture2D>("Exhibits/"+key);
        static RawImage CreatePicture(Transform parent,string name,Texture2D image)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(RawImage));
            go.transform.SetParent(parent,false);
            var view=go.GetComponent<RawImage>();
            view.texture=image;
            view.raycastTarget=false;
            return view;
        }

        public void Prepare(RectTransform screen)
        {
            if(this.screen)return;
            this.screen=screen;
            lens=GetComponent<StoryLens>().lens;
            var group=GameObject.Find("C1_CultureObjects");
            var items=group?group.GetComponentsInChildren<Transform>(true):new Transform[0];
            for(int i=0;i<ItemNames.Length;i++)
            {
                string key="C1_"+ItemNames[i]+"_001";
                foreach(var item in items)
                    if(item.name==key){targets[i]=item.GetComponentsInChildren<Renderer>();break;}
                if(targets[i]==null || targets[i].Length==0)
                    Debug.LogWarning("文化物品缺少锚点 "+key,this);
                descriptions[i]=Read("Meaning"+(i+1).ToString("00"));
            }

            // 光圈位于展品背面，由场景深度决定遮挡。文字从展品边界投影到主画布。
            var c=new GameObject("Exhibit • Focus",typeof(RectTransform),typeof(Canvas)).GetComponent<Canvas>();
            c.renderMode=RenderMode.WorldSpace;
            c.worldCamera=lens;
            world=(RectTransform)c.transform;
            world.SetParent(transform,false);
            world.sizeDelta=Vector2.one;
            focus=CreatePicture(world,"Selection",Read("Focus"));
            focus.rectTransform.sizeDelta=Vector2.one;
            banner=CreatePicture(screen,"Exhibit • Banner",Read("Banner"));
            label=CreatePicture(banner.transform,"Meaning",descriptions[0]);
            for(int i=0;i<2;i++)craft[i]=CreatePicture(screen,"Craft "+(i+1),Read("Craft"+(i+1)));
            Clear();
        }

        public void Clear()
        {
            activeIndex=0;
            visibility=0;
            if(!world)return;
            world.gameObject.SetActive(false);
            banner.gameObject.SetActive(false);
            foreach(var view in craft)view.gameObject.SetActive(false);
        }

        public void Detail(int index,float t)
        {
            if(index<1 || index>12)return;
            bool exit=index>1 && t<.34f;
            activeIndex=exit?index-1:index;
            visibility=Mathf.SmoothStep(0,1,index==1?t:exit?1-t/.34f:(t-.34f)/.66f);
            label.texture=descriptions[activeIndex-1];
            Place();
        }

        void LateUpdate(){if(activeIndex>0)Place();}

        void Place()
        {
            var models=targets[activeIndex-1];
            if(models==null || models.Length==0)return;
            var box=models[0].bounds;
            for(int i=1;i<models.Length;i++)box.Encapsulate(models[i].bounds);
            var cam=lens.transform;
            var p=lens.WorldToScreenPoint(box.center);
            bool show=visibility>0 && p.z>0;
            world.gameObject.SetActive(show);
            banner.gameObject.SetActive(show);
            if(!show)return;

            float size=Mathf.Max(box.size.x,box.size.y);
            float diameter=1.38f*size*ringScale;
            float z=p.z+box.extents.z+.04f;
            var center=lens.ScreenToWorldPoint(new Vector3(p.x,p.y,z));
            world.SetPositionAndRotation(center,cam.rotation);
            world.localScale=Vector3.one*(diameter*z/p.z*Mathf.Lerp(.86f,1,visibility));
            focus.color=new Color(1,1,1,visibility);

            RectTransformUtility.ScreenPointToLocalPointInRectangle(screen,p,lens,out var anchor);
            var over=lens.WorldToScreenPoint(box.center+cam.up*size*.48f);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(screen,over,lens,out var top);
            float ymax=screen.rect.yMax-18;
            float width=Mathf.Min(labelWidth,Mathf.Max(170,ymax-top.y-28));
            float x=Mathf.Clamp(anchor.x,screen.rect.xMin+width*.5f+8,screen.rect.xMax-width*.5f-8);
            float bottom=Mathf.Min(top.y-12,ymax-width-42);
            var card=banner.rectTransform;
            card.sizeDelta=new Vector2(width,width+42);
            card.anchoredPosition=new Vector2(x,bottom+card.sizeDelta.y*.5f-14*(1-visibility));
            label.rectTransform.sizeDelta=new Vector2(width*.92f,width*.92f*label.texture.height/label.texture.width);
            label.rectTransform.anchoredPosition=Vector2.up*5;
            banner.color=label.color=new Color(1,1,1,visibility);
        }

        public void Craft(int index,float t)
        {
            for(int i=0;i<craft.Length;i++){
                var view=craft[i];
                float alpha=i+1<index?1:i+1==index?Mathf.SmoothStep(0,1,t):0;
                view.gameObject.SetActive(alpha>0);
                if(alpha<=0)continue;
                var card=view.rectTransform;
                card.pivot=new Vector2(.5f,1);
                card.sizeDelta=new Vector2(craftWidth,craftWidth*view.texture.height/view.texture.width);
                card.anchoredPosition=new Vector2((i==0?-420:522)+(i==0?-36:36)*(1-alpha),i==0?476:446);
                view.color=new Color(1,1,1,alpha);
            }
        }
    }
}
