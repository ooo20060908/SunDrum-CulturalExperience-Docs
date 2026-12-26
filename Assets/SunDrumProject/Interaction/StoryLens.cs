using UnityEngine;
namespace SunStory
{
    public sealed class StoryLens : MonoBehaviour
    {
        [System.Serializable] public struct Shot
        {
            public Vector3 position,euler;
            [Range(20,70)]public float fov;
            public Shot(float x,float y,float z,float pitch,float yaw,float angle)
            {
                position=new Vector3(x,y,z);
                euler=new Vector3(pitch,yaw,0);
                fov=angle;
            }
        }
        public Camera lens;
        public float AuthoredFov {get;private set;}
        // Fit the 16:9 composition into narrower Game views without losing the rightmost object.
        void LateUpdate()=>Fit();
        void Fit()
        {
            if(!lens || AuthoredFov<=0)return;
            float factor=Mathf.Max(1,(16f/9)/Mathf.Max(lens.aspect,.3f));
            lens.fieldOfView=2*Mathf.Rad2Deg*Mathf.Atan(factor*Mathf.Tan(.5f*Mathf.Deg2Rad*AuthoredFov));
        }
        public Shot home=new Shot(.24f,1.69f,-7.15f,-.69f,7.1f,42);
        public Shot opening=new Shot(0,1.69f,-7.15f,-.69f,2.1f,42);
        public Shot[] approach={
            new Shot(.63f,1.9f,-3.4f,-1,7,43),
            new Shot(2,2.24f,.22f,-2,10,45),
            new Shot(4.87f,2.79f,4.38f,-2,6,47),
            new Shot(7.9f,3.86f,6.01f,-.04f,-1,50),
            new Shot(7.22f,3.87f,10.83f,-2,-6,47),
            new Shot(6.15f,3.82f,13.52f,-2,-2,45),
            new Shot(8.77f,4.02f,13.69f,-3,24,47)
        };
        public Shot wide=new Shot(-1.15f,1.69f,-5.05f,0,6,42);
        public Shot statue=new Shot(11.58f,4.18f,14.18f,-5,23,45);
        public Shot[] returnVia={
            new Shot(9.21f,4.12f,10.27f,-3,13,47),
            new Shot(7.9f,3.86f,6.01f,-.04f,-1,50),
            new Shot(4.87f,2.92f,4.38f,-.7f,5,48),
            new Shot(2,2.24f,.22f,-1,10,46),
            new Shot(.45f,1.9f,-3.3f,-.8f,8,44)
        };
        public Shot[] crossing={
            new Shot(1.1f,1.92f,-5.32f,-1,9,44),
            new Shot(3.46f,2.26f,-4.86f,1,12,46),
            new Shot(6.5f,2.04f,-4.63f,0,18,47),
            new Shot(10.3f,2.5f,-3.73f,1,44,46),
            new Shot(13,2.79f,-3.01f,.5f,55,46),
            new Shot(17.2f,2.53f,-4.13f,.3f,47,46),
            new Shot(21.3f,2.1f,-5.1f,.66f,34,46)
        };
        public Shot exhibitFar=new Shot(24.5f,2.13f,-7.12f,-.45f,29,47);
        public Shot[] browse={
            new Shot(27.8f,2.37f,-5.2f,0,13,43),
            new Shot(29.04f,2.24f,-4.35f,0,4,43),
            new Shot(31.5f,2.2f,-4.64f,0,1,44),
            new Shot(33.5f,2.16f,-4.68f,0,0,44),
            new Shot(35.25f,2.18f,-4.58f,0,-7,43)
        };
        public Shot exhibit=new Shot(32,2.03f,-7.86f,.66f,0,41);
        public Shot[] toWorkshop={
            new Shot(35.25f,2.14f,-5.96f,1,10,44),
            new Shot(38,2,-4.9f,3,16,47),
            new Shot(41.5f,2.32f,-5.25f,3,13,47),
            new Shot(45,2.5f,-5.8f,3,11,47),
            new Shot(49.88f,3.64f,-8.72f,4,8,43)
        };
        public Shot workshop=new Shot(54,4.53f,-10.84f,4.14f,0,40);
        public Shot square=new Shot(5.6f,3.11f,44.71f,-4.19f,0,45);
        public Shot ritual=new Shot(5.6f,3.15f,46.15f,-3,0,45);
        public Shot ready=new Shot(5.6f,3.27f,50.45f,-.6f,0,45);
        public void Aim(Shot shot)
        {
            lens.transform.SetPositionAndRotation(shot.position,Quaternion.Euler(shot.euler));
            AuthoredFov=shot.fov;Fit();
        }
        static Vector3 Cubic(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float t)
        {
            return Vector3.Lerp(b,c,t*t*(3-2*t))+.5f*t*(1-t)*((1-t)*(c-a)-t*(d-b));
        }
        public void Move(Shot start,Shot[] via,Shot end,float progress)=>Aim(Sample(start,via,end,progress));
        public Shot Sample(Shot start,Shot[] via,Shot end,float progress)
        {
            int last=(via?.Length??0)+1;
            Shot At(int k)=>k<=0?start:k>=last?end:via[k-1];
            float value=Mathf.SmoothStep(0,1,progress)*last;
            int i=Mathf.Min(last-1,(int)value);
            float t=value-i;
            var a=At(i-1);var b=At(i);var c=At(i+1);var d=At(i+2);
            var shot=new Shot{
                position=Cubic(a.position,b.position,c.position,d.position,t),
                euler=Cubic(a.euler,b.euler,c.euler,d.euler,t),
                fov=Cubic(Vector3.one*a.fov,Vector3.one*b.fov,Vector3.one*c.fov,Vector3.one*d.fov,t).x
            };
            return shot;
        }
    }
}
