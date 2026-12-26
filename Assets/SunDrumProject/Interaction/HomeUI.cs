using UnityEngine;
using UnityEngine.UI;

namespace SunStory
{
    // Original reference sheet uses top-left coordinates. Each slot keeps the same
    // artwork shear while the entire stack follows a shallow arc.
    public sealed class HomeUI : MonoBehaviour
    {
        [Range(0,10)] public float labelFloat = 3f;
        [Range(.2f,3f)] public float floatSpeed = 1.5f;

        sealed class Card
        {
            public RectTransform root;
            public RawImage gray, frame, picture, label;
        }
        readonly Card[] cards = new Card[5];
        readonly Vector3[] slots = {
            new Vector3(1345,346,252), new Vector3(1244,459,254),
            new Vector3(1177,571,312), new Vector3(1245,690,253), new Vector3(1342,828,252)
        };
        readonly float[] motifWidth = {.875f,.62f,.703f,.635f,.843f};
        CanvasGroup group;

        static RectTransform Node(Transform parent,string id)
        {
            var r = (RectTransform)new GameObject(id,typeof(RectTransform)).transform;
            r.SetParent(parent,false);
            r.anchorMin = r.anchorMax = r.pivot = Vector2.one*.5f;
            return r;
        }
        static RawImage Art(Transform parent,string id)
        {
            var item = Node(parent,id).gameObject.AddComponent<RawImage>();
            item.texture = Resources.Load<Texture2D>("Home/"+id);
            item.raycastTarget = false;
            return item;
        }
        static void Place(RawImage item,float x,float y,float width,float height=0)
        {
            item.rectTransform.anchoredPosition = new Vector2(x,y);
            if(height<=0 && item.texture) height = width*item.texture.height/item.texture.width;
            item.rectTransform.sizeDelta = new Vector2(width,height);
        }
        public void Prepare(RectTransform screen)
        {
            if(group) return;
            var top = Node(screen,"首页");
            top.sizeDelta = new Vector2(1920,1080);
            group = top.gameObject.AddComponent<CanvasGroup>();
            group.interactable = group.blocksRaycasts = false;
            Place(Art(top,"Shade"),0,0,1920,1080);
            Place(Art(top,"Arc"),-490,14,944);
            Place(Art(top,"Wheel"),798,32,324,1014);
            Place(Art(top,"Foot"),0,-506,1920,68);
            Place(Art(top,"Title"),424,367,636);
            var frame = Node(top,"目录");
            for(int i=0;i<cards.Length;i++)
            {
                var card = cards[i] = new Card();
                card.root = Node(frame,"Chapter "+(i+1));
                card.root.sizeDelta = new Vector2(312,222);
                card.gray = Art(card.root,"Idle"+i);
                card.frame = Art(card.root,"Frame");
                card.picture = Art(card.root,"Motif"+i);
                card.label = Art(card.root,"Label"+i);
                Place(card.gray,0,0,312);
                Place(card.frame,0,0,312);
                Place(card.picture,i==0?-5:14,-2,312*motifWidth[i]);
                Place(card.label,-127,60,149);
                var shadow = card.label.gameObject.AddComponent<Shadow>();
                shadow.effectColor = new Color(0,0,0,.74f);
                shadow.effectDistance = new Vector2(1,-2);
            }
            Show(0,0);
        }

        static void Tint(RawImage image,float alpha)
        {
            image.enabled = alpha>.001f;
            image.color = new Color(1,1,1,alpha);
        }
        void Layout(int selected,float t)
        {
            int next = (selected+1)%5;
            for(int slot=0;slot<5;slot++)
            {
                int id = (selected+slot+3)%5;
                var card = cards[id];
                var pos = Vector3.Lerp(slots[slot],slots[(slot+4)%5],t);
                float opacity = 1;
                if(slot==0)
                {
                    // The top card swings back behind the stack as it wraps.
                    float arc = Mathf.Sin(Mathf.PI*t);
                    pos.x += 120*arc;
                    pos.z *= 1-.23f*arc;
                    opacity -= .71f*arc;
                }
                card.root.anchoredPosition = new Vector2(pos.x*(1920f/1691)-960,540-pos.y*(1080f/1016));
                card.root.localScale = Vector3.one*(pos.z*(1920f/1691)/312);
                float active = id==selected ? 1-t : id==next ? t : 0;
                Tint(card.gray,(1-active)*opacity*.89f);
                Tint(card.frame,active);
                Tint(card.picture,active);
                Tint(card.label,active*active);
            }
            // Order by distance from the central slot. Keep the returning card behind.
            int boundary = t<.5f ? selected : next;
            cards[(boundary+3)%5].root.SetAsFirstSibling();
            cards[(boundary+2)%5].root.SetAsFirstSibling();
            cards[boundary].root.SetAsLastSibling();
        }
        public void Show(int selected,float alpha)
        {
            group.alpha = Mathf.Clamp01(alpha);
            group.gameObject.SetActive(alpha>0);
            if(alpha>0) Layout(selected,0);
        }
        public void Cycle(int from,float t)
        {
            group.gameObject.SetActive(true);
            group.alpha = 1;
            Layout(from,Mathf.SmoothStep(0,1,t));
        }
        void LateUpdate()
        {
            if(!group || !group.gameObject.activeInHierarchy) return;
            float y=60+Mathf.Sin(Time.time*floatSpeed)*labelFloat;
            foreach(var card in cards) if(card.label.enabled)
                card.label.rectTransform.anchoredPosition=new Vector2(-127,y);
        }
    }
}
