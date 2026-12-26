using UnityEngine;
using UnityEngine.UI;
namespace SunStory
{
    // UI sits on the one scene camera. The hit prompt is a depth-tested world canvas.
    public sealed class StoryDisplay : MonoBehaviour
    {
        public float breathingSpeed=2.2f;
        [Range(.25f,1)] public float hintSize=.74f;
        public RectTransform Screen {get;private set;}
        RawImage cue;
        Camera lens;
        RectTransform frame;
        float scale;
        public void Prepare(Camera cam)
        {
            lens=cam;
            var plane=new GameObject("Story • Screen",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));
            plane.transform.SetParent(transform,false);
            var canvas=plane.GetComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceCamera;
            canvas.worldCamera=lens;
            canvas.planeDistance=lens.nearClipPlane+.06f;
            canvas.sortingOrder=120;
            var scaler=plane.GetComponent<CanvasScaler>();
            scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1920,1080);
            scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
            frame=plane.GetComponent<RectTransform>();
            Screen=new GameObject("Design • 1920 × 1080",typeof(RectTransform)).GetComponent<RectTransform>();
            Screen.SetParent(frame,false);
            Screen.sizeDelta=scaler.referenceResolution;
            Screen.gameObject.AddComponent<RectMask2D>();
            var marker=new GameObject("Story • Strike",typeof(RectTransform),typeof(Canvas)).GetComponent<Canvas>();
            marker.transform.SetParent(transform,false);
            marker.renderMode=RenderMode.WorldSpace;
            marker.worldCamera=lens;
            cue=new GameObject("Pulse",typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();
            cue.transform.SetParent(marker.transform,false);
            cue.rectTransform.sizeDelta=Vector2.one;
            cue.texture=Resources.Load<Texture2D>("Home/Hint");
            cue.raycastTarget=false;
            HideCue();
        }
        public void HideCue()=>cue.transform.parent.gameObject.SetActive(false);
        public void Hint(float x,float y,float depth)
        {
            Transform t=cue.transform.parent;
            t.gameObject.SetActive(true);
            scale=hintSize*2*depth*Mathf.Tan(GetComponent<StoryLens>().AuthoredFov*Mathf.Deg2Rad*.5f);
            var point=lens.transform.TransformPoint(new Vector3((x-.5f)*scale*16/(9*hintSize),(y-.5f)*scale/hintSize,depth));
            t.SetPositionAndRotation(point,lens.transform.rotation);
        }
        void LateUpdate()
        {
            var s=frame.rect.size;
            Screen.localScale=Vector3.one*Mathf.Min(s.x/1920,s.y/1080);
            if(!cue.gameObject.activeInHierarchy)return;
            float t=.5f+.5f*Mathf.Sin(Time.time*breathingSpeed);
            cue.color=new Color(1,1,1,Mathf.Lerp(.62f,.95f,t));
            cue.transform.localScale=Vector3.one*(scale*Mathf.Lerp(.95f,1.045f,t));
        }
    }
}
