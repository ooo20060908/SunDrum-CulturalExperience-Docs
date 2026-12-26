using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace SunStory
{
    public sealed class StoryEmbers : MonoBehaviour
    {
        public Shader sparks;
        [Range(1000,15000)] public int countPerFigure=8500;
        [Min(.1f)] public float dissolveSeconds=1.65f,gatherSeconds=1.52f,travelSeconds=7.4f;
        [Range(.05f,1)] public float height=.43f;
        [Range(.1f,1.5f)] public float trailSeconds=1.14f;
        [Range(1,8)] public float turns=4.6f;
        readonly Material[] mats=new Material[2];
        readonly Mesh[] clouds=new Mesh[2];
        readonly GameObject[] roots=new GameObject[2];
        readonly LineRenderer[,] ribbons=new LineRenderer[2,2];
        MythArt art;
        StoryLens rig;

        // Each point starts on the original PNG alpha, and owns its own destination inside the orb.
        Mesh Sample(Texture2D tex,int side)
        {
            int count=Clamp(countPerFigure,100,15000);
            var pixels=tex.GetPixels32();
            var rng=new System.Random(801+side);
            float Unit()=>(float)rng.NextDouble();
            var pts=new Vector3[count*4];
            var uv=new Vector2[pts.Length];var color=new Color32[pts.Length];
            var to=new List<Vector4>(pts.Length);var tris=new int[6*count];
            for(int j=0;j<count;j++)
            {
                int px=0;
                for(int k=0;k<1024;k++){px=rng.Next(pixels.Length);if(pixels[px].a>=126)break;}
                var point=new Vector3((px%tex.width+.5f)/tex.width-.5f,(px/tex.width+.5f)/tex.height-.5f,-.022f)*art.diameter;
                float phi=Unit()*2*PI,y=2*Unit()-1,r=Sqrt(1-y*y);
                float dist=Pow(Unit(),.54f)*.099f*(Unit()<.014f?1.9f:1);
                var destination=new Vector4(r*Cos(phi)*dist,y*dist,r*Sin(phi)*dist,Unit());
                int v=j*4;
                for(int u=0;u<4;u++){
                    pts[v+u]=point;to.Add(destination);color[v+u]=pixels[px];
                    uv[v+u]=new Vector2(u==0||u==3?-1:1,u<2?-1:1);
                }
                int idx=j*6;
                tris[idx]=v;tris[idx+1]=v+1;tris[idx+2]=v+2;
                tris[idx+3]=v;tris[idx+4]=v+2;tris[idx+5]=v+3;
            }
            var mesh=new Mesh{name="Embers • "+tex.name,vertices=pts,uv=uv,colors32=color,triangles=tris};
            mesh.SetUVs(1,to);
            mesh.bounds=new Bounds(Vector3.zero,Vector3.one*100);
            mesh.UploadMeshData(true);
            return mesh;
        }
        public void Prepare()
        {
            art=GetComponent<MythArt>();rig=GetComponent<StoryLens>();
            for(int i=0;i<2;i++)
            {
                var g=roots[i]=new GameObject("Embers • "+art.people[i].name);
                g.transform.SetParent(art.face,false);
                g.AddComponent<MeshFilter>().sharedMesh=clouds[i]=Sample(art.people[i],i);
                var r=g.AddComponent<MeshRenderer>();
                r.shadowCastingMode=ShadowCastingMode.Off;
                r.sharedMaterial=mats[i]=new Material(sparks);
                for(int j=0;j<2;j++)
                {
                    var line=ribbons[i,j]=new GameObject(j==0?"Gold thread":"Soft edge").AddComponent<LineRenderer>();
                    line.transform.SetParent(g.transform,false);
                    line.useWorldSpace=true;line.positionCount=64;
                    line.widthCurve=AnimationCurve.EaseInOut(0,0,1,1);
                    line.widthMultiplier=j==0?.032f:.105f;
                    line.shadowCastingMode=ShadowCastingMode.Off;
                    var m=new Material(art.ink){mainTexture=Texture2D.whiteTexture,renderQueue=3140+j};
                    m.color=j==0?new Color(1.7f,1.32f,.95f):new Color(1.54f,1.1f,.6f);
                    line.sharedMaterial=m;
                }
            }
            Clear();
        }
        public void Clear(){foreach(var g in roots)g.SetActive(false);}
        Vector3 Center(int i,float progress)
        {
            float sign=i==0?1:-1;
            float u=SmoothStep(0,1,progress);
            var origin=art.face.TransformPoint(new Vector3(-sign*.215f,sign*.138f,-.23f));
            // The path runs behind the near trunks. Camera and embers have separate positions.
            var basePoint=rig.Sample(rig.wide,rig.crossing,rig.exhibitFar,progress);
            var end=basePoint.position+Quaternion.Euler(basePoint.euler)*new Vector3(1.09f,0,5.28f);
            float phase=u*turns*PI*2;
            var axis=Vector3.Lerp(origin,end,SmoothStep(0,1,progress*4.6f));
            return axis+new Vector3(0,sign*height*Sin(phase),sign*.195f*Cos(phase))*SmoothStep(0,1,progress*8);
        }
        public void Render(float opacity,float gather,float progress)
        {
            for(int i=0;i<2;i++)
            {
                var c=Center(i,progress);
                roots[i].SetActive(true);
                mats[i].SetFloat("_Opacity",opacity);
                mats[i].SetVector("_Portal",new Vector4(c.x,c.y,c.z,gather));
                for(int j=0;j<2;j++)
                {
                    var line=ribbons[i,j];line.enabled=progress>0;
                    if(!line.enabled)continue;
                    line.startColor=new Color(1,1,1,0);
                    line.endColor=new Color(1,1,1,opacity*(j==0?1:.22f));
                    for(int k=0;k<line.positionCount;k++)
                    {
                        float delay=trailSeconds*(1-k/(float)(line.positionCount-1))/travelSeconds;
                        line.SetPosition(k,Center(i,Max(0,progress-delay)));
                    }
                }
            }
        }
        void OnDestroy()
        {
            for(int i=0;i<2;i++)
            {
                if(roots[i])Destroy(roots[i]);
                Destroy(mats[i]);Destroy(clouds[i]);
                for(int j=0;j<2;j++)if(ribbons[i,j])Destroy(ribbons[i,j].sharedMaterial);
            }
        }
    }
}
