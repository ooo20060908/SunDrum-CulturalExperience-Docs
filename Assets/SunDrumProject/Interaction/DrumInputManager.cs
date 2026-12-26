using System;
using UnityEngine;

namespace SunStory
{
    public sealed class DrumInputManager : MonoBehaviour
    {
        [Range(0,.5f)] public float debounce=.14f;
        public event Action LeftHit,RightHit,RightHeavyHit,ResetRequested;
#if UNITY_EDITOR
        public event Action PreviewMyth;
        public void JumpToMyth()=>PreviewMyth?.Invoke();
#endif
        float last=-10;
        int frame=-1;
        // Call the three methods on Unity's main thread from any future input adapter.
        public void StrikeLeft()=>Dispatch(LeftHit);
        public void StrikeRight()=>Dispatch(RightHit);
        public void StrikeHeavy()=>Dispatch(RightHeavyHit);
        public void ResetStory(){last=-10;frame=Time.frameCount;ResetRequested?.Invoke();}
        void Dispatch(Action hit)
        {
            if(frame==Time.frameCount || Time.unscaledTime-last<debounce)return;
            frame=Time.frameCount;last=Time.unscaledTime;
            hit?.Invoke();
        }
        void Update()
        {
            if(Input.GetKeyDown(KeyCode.R)){ResetStory();return;}
#if UNITY_EDITOR
            if(Input.GetKeyDown(KeyCode.F8)){JumpToMyth();return;}
#endif
            KeysDown(Input.GetKeyDown(KeyCode.A),Input.GetKeyDown(KeyCode.D));
        }
        public void KeysDown(bool a,bool d)
        {
            if(a==d)return;
            if(a)StrikeLeft();else StrikeRight();
        }
    }
}
