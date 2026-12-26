using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

public static class GiltPendants
{
    const string Root="Assets/SunDrumProject/IllustrationArt/Garlands/";
    sealed class Twig
    {
        readonly List<V> p=new List<V>();
        readonly List<Color32> colors=new List<Color32>();
        readonly List<Vector2> uv=new List<Vector2>();
        readonly List<int> idx=new List<int>();
        readonly System.Random rand;
        readonly int dir;
        public Twig(bool east){dir=east?-1:1;rand=new System.Random(east?3677:839);}
        float R(float a,float b)=>Mathf.Lerp(a,b,(float)rand.NextDouble());
        static Color C(int hex)=>new Color(((hex>>16)&255)/255f,((hex>>8)&255)/255f,(hex&255)/255f,1).linear;
        void Put(V q,Color c,int i,int j,int n,float x,float y)
        {
            p.Add(new V(q.x*dir,q.y,q.z));colors.Add(c);uv.Add(new Vector2(x,y));
            if(i==0||j==0)return;
            int k=p.Count-1,a=k-n;
            idx.Add(a-1);idx.Add(a);idx.Add(k);
            idx.Add(k);idx.Add(k-1);idx.Add(a-1);
        }
        void String(Func<float,V> path,float width,int steps,int dark,int bright)
        {
            for(int i=0;i<=steps;i++)
            {
                float t=(float)i/steps;
                V q=path(t),d=(path(t+.001f)-path(t-.001f)).normalized;
                V u=V.Cross(d,Abs(d.z)>.94f?V.right:V.forward).normalized,v=V.Cross(u,d);
                for(int j=0;j<=6;j++)
                {
                    float a=j*PI/3;
                    V n=u*Cos(a)+v*Sin(a);
                    Color c=Color.Lerp(C(dark),C(bright),t*.54f+(j==5||j==1?.46f:.04f));
                    Put(q+n*width*(1-.58f*t),c,i,j,7,.35f,1);
                }
            }
        }
        void Leaf(V q,V d,float radius,int hex)
        {
            V right=V.Cross(d,new V(.08f,R(-.53f,.53f),-1)).normalized*radius;
            V bend=new V(R(-.02f,.02f),.044f,R(-.064f,.018f));
            for(int i=0;i<=6;i++)
            {
                float t=i/6f;
                for(int j=0;j<3;j++)
                {
                    float x=j-1;
                    V m=q+d*t+ bend*Sin(PI*t)+right*x*Sin(PI*Pow(t,.79f));
                    if(j==1)m.z-=radius*.38f*Sin(PI*t);
                    Color c=Color.Lerp(C(0x5E3940),C(hex),(.53f+.43f*t)*(j==2?.61f:1));
                    Put(m,c,i,j,3,x,t);
                }
            }
        }
        void Bell(V top,float h,float lean)
        {
            V axis=new V(lean,-1,R(-.54f,.06f));axis.Normalize();
            V u=V.Cross(axis,V.forward).normalized,v=V.Cross(u,axis);
            float turn=R(0,PI);
            // Six flared scallops. Creased ribs in the corolla and fine ink at the hem.
            for(int n=0;n<6;n++)
            {
                for(int i=0;i<=6;i++)
                {
                    float t=i/6f;
                    for(int j=0;j<=4;j++)
                    {
                        float x=(j-2)*.5f,a=turn+(n+x*.53f)*PI/3;
                        float r=.083f+.42f*Sin(t*PI*.72f)+.195f*t*t*t*t-.046f*x*x;
                        V m=top+h*(axis*t*(1-.19f*t*x*x)+(u*Cos(a)+v*Sin(a))*r);
                        float light=.5f-.5f*Sin(a);
                        Color c=Color.Lerp(C(0xC47B40),C(0xFFDEA0),Min(1,t*1.8f)*(.61f+.39f*light));
                        if(i>=5)c=Color.Lerp(c,C(0xFFF2C4),j==2?.9f:.49f);
                        if(i==6)c=Color.Lerp(c,C(0xBF7F45),.32f);
                        Put(m,c,i,j,5,x,1.1f);
                    }
                }
            }
            for(int i=-1;i<=1;i++)
            {
                V ray=axis*(1.23f-.1f*Abs(i))+u*(i*.16f);
                String(t=>top+ray*t*h,h*.033f,2,0xDC9146,0xFFCD61);
                String(t=>top+ray*h*(.94f+t*.093f),h*.069f,2,0xD98B3C,0xFFDD80);
            }
        }
        public void Spray(V top,float length,float sweep,int blooms,float size)
        {
            float phase=R(0,PI*2);
            V Stem(float t)=>top+new V(sweep*t+.051f*(Sin(phase+7*t)-Sin(phase)),
                -length*t,-.16f*Sin(PI*t)-.12f*t+.04f*Sin(12*t));
            String(Stem,.013f,23,0x4F3042,0xCE783D);
            V Filament(float t)=>Stem(t)+new V(.036f*Sin(t*14),0,.023f*(Cos(t*14)-1));
            String(Filament,.0044f,33,0xBE7647,0xFFE39D);
            int count=CeilToInt(length*10);
            int[] palette={0xBA633A,0xDF9546,0x936051,0xFBD486,0xE6A15C};
            for(int i=0;i<count;i++)
            {
                float t=(i+.34f)/count;
                V q=Stem(t);
                float side=i%2==0?1:-1;
                float scale=R(.61f,1.21f)*(1-.27f*t);
                Leaf(q,new V(side*R(.063f,.141f),R(-.167f,-.082f),R(-.069f,.05f))*scale,
                    R(.025f,.064f)*scale,palette[rand.Next(palette.Length)]);
            }
            for(int k=0;k<blooms;k++)
            {
                float t=.17f+.79f*(k+R(.12f,.85f))/blooms;
                float side=k%2==0?1:-1;
                V q=Stem(t),offset=new V(side*R(.09f,.18f),R(-.105f,-.049f),R(-.117f,-.04f));
                String(s=>q+offset*s+V.up*(s*(1-s)*.138f),.007f,7,0x843F32,0xFAD085);
                float h=R(.089f,.15f)*size;
                Bell(q+offset,h,side*R(.04f,.53f));
                if(k%3==1)
                {
                    V toe=q+offset*.48f+V.down*.06f;
                    String(s=>q+offset*.48f+V.up*(.034f-.094f*s),.005f,3,0xBF733D,0xFCB971);
                    Bell(toe,h*.61f,-side*.13f);
                }
            }
        }
        public Mesh Draw(string name,bool east,bool simple)
        {
            float s=east?.31f:0;
            if(simple)
            {
                Spray(new V(1.57f,4.28f+s,.38f),1.22f,.053f,4,.86f);
                Spray(new V(1.86f,4.28f+s,.36f),.69f,.19f,2,.82f);
            }
            else if(east)
            {
                Spray(new V(.94f,4.08f+s,.13f),1.46f,-.09f,5,.94f);
                Spray(new V(1.52f,4.23f+s,.34f),1.11f,-.11f,4,1.05f);
                Spray(new V(1.86f,4.29f+s,.32f),.83f,.11f,3,.87f);
                Spray(new V(2.33f,4.28f+s,.19f),.74f,.08f,2,.83f);
            }
            else
            {
                Spray(new V(1.09f,4.12f,.19f),1.42f,.13f,3,.86f);
                Spray(new V(1.54f,4.25f,.33f),1.29f,.07f,4,.92f);
                Spray(new V(1.81f,4.29f,.32f),.75f,.17f,2,.74f);
                Spray(new V(2.95f,4.57f,-.042f),.81f,.21f,3,.82f);
            }
            var mesh=new Mesh{name=name};
            mesh.SetVertices(p);mesh.SetColors(colors);mesh.SetUVs(0,uv);mesh.SetTriangles(idx,0);
            mesh.RecalculateNormals();mesh.RecalculateBounds();
            return mesh;
        }
    }
    static GameObject Make(bool east,bool simple)
    {
        string key=(east?"East":"West")+(simple?"_Sprig":"_Corolla");
        string path=Root+key+".prefab";
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if(prefab)return prefab;
        var mat=AssetDatabase.LoadAssetAtPath<Material>(Root+"IvoryGold.mat");
        if(!mat)
        {
            mat=new Material(AssetDatabase.LoadAssetAtPath<Shader>(Root+"GarlandInk.shader")){name="IvoryGold"};
            AssetDatabase.CreateAsset(mat,Root+"IvoryGold.mat");
        }
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(Root+key+".asset");
        if(!mesh)
        {
            mesh=new Twig(east).Draw(key,east,simple);
            AssetDatabase.CreateAsset(mesh,Root+key+".asset");
        }
        var go=new GameObject(key);
        try
        {
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=go.AddComponent<MeshRenderer>();
            r.sharedMaterial=mat;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            return PrefabUtility.SaveAsPrefabAsset(go,path);
        }
        finally {UnityEngine.Object.DestroyImmediate(go);}
    }
    public static void Build(bool sample)
    {
        string[] areas={"02_Area_A_Opening","03_Area_B_Goddess","04_Area_C1_Culture","05_Area_C2_DrumWorkshop","06_Area_D_RitualPlaza"};
        for(int i=0;i<(sample?1:areas.Length);i++)
        {
            var sceneRoot=GameObject.Find(areas[i]);if(!sceneRoot)continue;
            var group=sceneRoot.transform.Find("GiltTrees");if(!group)continue;
            foreach(bool east in new[]{false,true})
            {
                if(i>0&&east!=(i%2==1))continue;
                var tree=group.Find(east?"East_Copper":"West_Umber");
                if(!tree)continue;
                var asset=Make(east,i>0);
                var t=group.Find(asset.name);
                if(!t)t=((GameObject)PrefabUtility.InstantiatePrefab(asset,group)).transform;
                t.SetPositionAndRotation(tree.position,tree.rotation);
                t.localScale=tree.localScale;
                PrefabUtility.RecordPrefabInstancePropertyModifications(t);
            }
        }
    }
}
