using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SunStory
{
    public sealed class MythArt : MonoBehaviour
    {
        public Transform face;
        public Shader ink;
        public Texture2D[] people, offerings, captions;
        public Vector2[] layout={new Vector2(.58f,.73f),new Vector2(.85f,.477f),new Vector2(.608f,.293f),new Vector2(.855f,.146f)};
        public float[] widths={.116f,.247f,.153f,.204f};
        public float drift=.035f, frequency=1.38f, tilt=2.3f;
        public float diameter=1.36f;
        public float Figures {get;private set;}
        public float Visible {get;private set;}
        public int Current {get;private set;}
        public float Emphasis {get;private set;}
        readonly List<Material> owned=new List<Material>();
        readonly Material[] icons=new Material[4], cards=new Material[4], faces=new Material[3];
        readonly Renderer[] prints=new Renderer[3];
        readonly Vector3[] positions=new Vector3[4];
        readonly float[] size=new float[4];
        Mesh quad;
        Material pad;
        Quaternion rotation;

        Material Make(Texture2D tex,bool disc=false)
        {
            var m=new Material(ink){ mainTexture=tex };
            if(disc)m.SetFloat("_Disc",1);
            owned.Add(m);
            return m;
        }
        public void Prepare(StoryLens.Shot wide)
        {
            for(int i=0;i<3;i++)
            {
                var go=GameObject.CreatePrimitive(PrimitiveType.Quad);
                go.name=i==0?"Story • Drum skin":people[i-1].name;
                go.transform.SetParent(face,false);
                go.transform.localPosition=new Vector3(0,0,-i*.002f);
                go.transform.localScale=Vector3.one*diameter;
                Destroy(go.GetComponent<Collider>());
                prints[i]=go.GetComponent<MeshRenderer>();
                prints[i].shadowCastingMode=ShadowCastingMode.Off;
                prints[i].receiveShadows=false;
                quad=go.GetComponent<MeshFilter>().sharedMesh;
                faces[i]=Make(i==0?Texture2D.whiteTexture:people[i-1],true);
                faces[i].renderQueue=3100+i;
                prints[i].sharedMaterial=faces[i];
            }
            pad=Make(Texture2D.whiteTexture);
            rotation=Quaternion.Euler(wide.euler);
            for(int i=0;i<4;i++)
            {
                icons[i]=Make(offerings[i]);
                cards[i]=Make(captions[i]);
                float z=3.18f+i*.093f;
                float h=2*z*Mathf.Tan(wide.fov*Mathf.Deg2Rad*.5f);
                positions[i]=wide.position+rotation*new Vector3((layout[i].x-.5f)*h*16/9,(layout[i].y-.5f)*h,z);
                size[i]=widths[i]*h*16/9;
            }
            Portrait(0,0); Float(0);
        }
        public void Portrait(float background,float peopleOpacity)
        {
            Figures=peopleOpacity;
            for(int i=0;i<3;i++)
            {
                float a=i==0?background:peopleOpacity;
                prints[i].enabled=a>.001f;
                faces[i].color=i==0?new Color(.155f,.088f,.059f,a):new Color(1,1,1,a);
            }
        }
        public void Float(float alpha,int selected=-1,float strength=0)
        {
            Visible=alpha;Current=selected;Emphasis=strength;
        }
        void Paint(CommandBuffer cmd,Material m,Vector3 p,float w,Quaternion q,float a)
        {
            m.color=new Color(1,1,1,a);
            float h=w*m.mainTexture.height/m.mainTexture.width;
            cmd.DrawMesh(quad,Matrix4x4.TRS(p,q,new Vector3(w,h,1)),m,0,1);
        }
        public void Draw(CommandBuffer cmd)
        {
            if(Visible<.001f)return;
            for(int i=0;i<4;i++)
            {
                float phase=Time.time*frequency*(1+i*.09f)+i*1.93f;
                var p=positions[i]+rotation*Vector3.up*(drift*Mathf.Sin(phase));
                var q=rotation*Quaternion.Euler(0,0,tilt*Mathf.Sin(phase*.79f));
                float focus=Current==i?Emphasis:0;
                if(focus>0)
                {
                    pad.color=new Color(.155f,.076f,.028f,.88f*Visible*focus);
                    float r=size[i]*(i==0?1.1f:i==1?.415f:i==3?.53f:.81f);
                    cmd.DrawMesh(quad,Matrix4x4.TRS(p,rotation*Quaternion.Euler(0,0,45),new Vector3(r,r,1)),pad,0,1);
                    float span=size[i]/widths[i];
                    float offset=i==0?.193f:i==1?-.245f:i==2?.215f:-.24f;
                    var at=p+rotation*new Vector3(span*offset,i==0?.29f:i==2?.002f:i==3?-.12f:.115f,-.02f);
                    Paint(cmd,cards[i],at,span*.269f,rotation,focus*Visible);
                }
                Paint(cmd,icons[i],p,size[i]*(1+focus*.06f),q,Visible);
            }
        }
        void OnDestroy(){foreach(var material in owned)Destroy(material);}
    }
}
