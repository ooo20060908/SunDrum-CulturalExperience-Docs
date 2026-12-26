using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Vector4;
using U=UnityEngine.Vector2;

/// <summary>Two bent forest guardians. The fourth knot coordinate controls local radius.</summary>
public static class GiltTrees
{
    const string Dir="Assets/SunDrumProject/IllustrationArt/Trees/";
    const int W=1024,H=2048;
    static System.Random rng;
    static float R(float a,float b)=>a+(b-a)*(float)rng.NextDouble();

    // Draw the woodcut plate in longitudinal UV space. R ink, G glints, B broad washes.
    // Wrap angular strokes across the seam. Subpixel feathering survives oblique views.
    static Texture2D Engrave()
    {
        string path=Dir+"Cambium.asset";
        var map=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if(map) return map;
        rng=new System.Random(8617);
        var plate=new Color32[W*H];
        void Row(float x,int y,float rad,int channel,float pressure)
        {
            if(y<0||y>=H) return;
            for(int i=(int)(x-rad-1);i<=x+rad+1;i++)
            {
                int p=(i&(W-1))+W*y;
                byte s=(byte)(Clamp01((rad+.75f-Abs(x-i))*.72f)*pressure*255);
                if(channel==0){if(plate[p].r<s)plate[p].r=s;}
                else if(channel==1){if(plate[p].g<s)plate[p].g=s;}
                else if(plate[p].b<s)plate[p].b=s;
            }
        }
        Q[] eyes={new Q(744,439,36,92),new Q(602,723,26,71),new Q(826,1110,33,110),
            new Q(68,370,22,59),new Q(528,298,18,54),new Q(180,1235,46,121),
            new Q(410,840,31,83),new Q(621,1654,29,67),new Q(283,522,23,70)};
        float Bend(float x,float y)
        {
            float flow=13*Sin(.0062f*y+2*PI*x/W)+6*Sin(.013f*y-6*PI*x/W)+1.2f*Sin(.039f*y+8*PI*x/W);
            x+=flow;
            foreach(var e in eyes)
            {
                float d=x-e.x;d-=W*Round(d/W);
                float v=(y-e.y)/e.w;
                if(Abs(v)>2.75f||Abs(d)>e.z*3.6f)continue;
                float deflect=1.26f*e.z*Exp(-.69f*v*v);
                x+=Clamp(d/3,-1,1)*(Sqrt(d*d+deflect*deflect)-Abs(d))*Clamp01(3.6f-Abs(d)/e.z);
            }
            return x;
        }
        void Stroke(float x,int start,int len,float width,float slope,float force,int channel)
        {
            for(int j=1;j<len;j++)
            {
                float t=(float)j/len;
                float w=width*Pow(Sin(PI*t),.66f)*(.89f+.11f*Sin(t*14.3f));
                int y=start+j;
                Row(Bend(x+slope*t,y),y,w,channel,force);
            }
        }
        for(float x=-25;x<W-25;x+=R(29,84))
        {
            int start=(int)R(-530,110);
            while(start<H)
            {
                int len=(int)R(320,1040);
                float line=x+R(-14,14),slope=R(-22,22),width=R(.98f,3.35f);
                Stroke(line,start,len,width,slope,R(.79f,1),0);
                Stroke(line+14,start,len,R(9,34),slope,R(.52f,.98f),2);
                int count=(int)R(1,5);
                for(int k=0;k<count;k++)
                {
                    int l=(int)(len*R(.12f,.82f)),a=(int)R(0,len-l);
                    float px=line+slope*a/len+(k+1)*R(4,9);
                    Stroke(px,start+a,l,R(.62f,1.86f),slope*l/len+R(-8,5),R(.51f,.95f),0);
                    if(k==0||R(0,1)<.2f)Stroke(px-3,start+a,l,R(.84f,2.08f),slope*l/len,R(.52f,.91f),1);
                }
                start+=len+(int)R(-140,47);
            }
        }
        foreach(var e in eyes)
        {
            // Broken flame-shaped loops leaning to one side, with a tiny pith and tail.
            for(int j=0;j<5;j++)
            {
                float r=1.09f-.224f*j;
                for(int step=0;step<760;step++)
                {
                    float t=2*PI*step/760;
                    if(j==1&&t>1.82f&&t<3.25f)continue;
                    if(j==3&&t<2.24f)continue;
                    float v=r*Cos(t);
                    float x=e.x+e.z*(r*Sin(t)*(.92f-.32f*v)+v*.28f+.07f*Sin(5*v));
                    int y=RoundToInt(e.y+v*e.w);
                    float rad=(j==4?4:j==0?2.34f:1.18f)*(.81f+.29f*Sin(2*t));
                    for(int dy=-(int)rad;dy<=(int)rad;dy++)
                        Row(x,y+dy,Sqrt(Max(0,rad*rad-dy*dy)),j==2||j==0?1:0,j==2?.84f:.97f);
                }
            }
        }
        map=new Texture2D(W,H,TextureFormat.RGBA32,true,true){name="Cambium",filterMode=FilterMode.Trilinear,anisoLevel=4,wrapModeU=TextureWrapMode.Repeat,wrapModeV=TextureWrapMode.Clamp};
        map.SetPixels32(plate);map.Apply(true,false);AssetDatabase.CreateAsset(map,path);
        return map;
    }

    sealed class Brush
    {
        readonly List<V> pos=new List<V>(),nor=new List<V>();
        readonly List<U> uv=new List<U>(),tint=new List<U>();
        readonly List<int> tris=new List<int>();
        readonly float sign;
        public Brush(bool reverse){sign=reverse?-1:1;}
        V Flip(V p)=>new V(sign*p.x,p.y,p.z);
        void Point(V p,V n,float u,float v,float leaf,float value)
        {
            pos.Add(Flip(p));nor.Add(Flip(n));uv.Add(new U(u,v));tint.Add(new U(leaf,value));
        }
        void Quad(int width)
        {
            int c=pos.Count-1,b=c-width;
            tris.Add(b-1);tris.Add(b);tris.Add(c);tris.Add(c);tris.Add(c-1);tris.Add(b-1);
        }
        static Q Cat(Q[] knots,float t)
        {
            int j=Min(knots.Length-2,(int)t);float u=t-j;
            Q a=knots[Max(j-1,0)],b=knots[j],c=knots[j+1],d=knots[Min(knots.Length-1,j+2)];
            return b+.5f*u*((c-a)+u*((2*a-5*b+4*c-d)+u*(3*b-3*c+d-a)));
        }
        public void Limb(int sides,params Q[] knots)
        {
            int seg=(knots.Length-1)*6;
            float length=0;
            for(int i=1;i<knots.Length;i++) length+=V.Distance(knots[i-1],knots[i]);
            float h=Clamp(length/8,.16f,1f),v0=R(0,1-h);
            float phase=sides>=30?(sign>0?-.012f:.164f):R(0,1);
            float seed=R(0,2*PI),distance=0;
            V axis=V.right,last=knots[0];
            for(int i=0;i<=seg;i++)
            {
                float t=i/6f,q=(float)i/seg;
                Q a=Cat(knots,t);
                V tangent=((V)(Cat(knots,Min(knots.Length-1,t+.018f))-Cat(knots,Max(0,t-.018f)))).normalized;
                if(i==0&&Abs(V.Dot(axis,tangent))>.8f) axis=V.forward;
                axis=V.ProjectOnPlane(axis,tangent).normalized;
                V z=V.Cross(axis,tangent);
                distance+=V.Distance(last,a);last=a;
                for(int j=0;j<=sides;j++)
                {
                    float k=(float)j/sides;
                    float angle=k*2*PI+.16f*Sin(q*6.2f+seed);
                    V n=axis*Cos(angle)+z*Sin(angle);
                    float scale=1+(.07f+.085f*Exp(-q*8))*Sin(angle*5+seed+q*5)+.045f*Sin(3*angle-3*q)+.028f*Sin(9*angle+seed);
                    Point((V)a+n*(Max(.004f,a.w)*scale),n,k+phase,v0+distance*h/length,0,q);
                    if(i>0&&j>0)Quad(sides+1);
                }
            }
        }
        public void Frond(V baseP,float angle,float length,float value)
        {
            V along=new V(Cos(angle),R(-.49f,.32f),Sin(angle)).normalized*length;
            V side=V.Cross(along,V.up).normalized;
            Q Midrib(float t){
                V node=baseP+t*along+V.up*(t*(1-t)*.67f*length);
                return P(node.x,node.y,node.z,(1.12f-t)*.013f*length);
            }
            Limb(5,Midrib(0),Midrib(.5f),Midrib(1));
            for(int k=0;k<10;k++)
            {
                float q=.11f+k*.088f;
                V p=baseP+q*along+V.up*(q*(1-q)*.67f*length);
                V d=along*.26f+side*(k%2==0?1:-1)*R(.17f,.43f)*length-V.up*R(.03f,.31f)*length;
                V n=V.Lerp(V.up,V.back,R(.1f,.96f)).normalized;
                V w=V.Cross(d,n).normalized*d.magnitude*R(.14f,.33f);
                float v=value+R(-.21f,.12f);
                for(int i=0;i<5;i++)for(int j=0;j<3;j++)
                {
                    float f=i*.25f;
                    V center=p+d*f+V.up*(f*(1-f)*.42f*length);
                    Point(center+w*((j-1)*Sin(PI*f)*(1.12f-.46f*f)),n,j*.5f,f,1,v);
                    if(i>0&&j>0)Quad(3);
                }
            }
        }
        public void Pendant(V top,float length,bool bells)
        {
            float wave=R(0,6.28f);
            V Along(float t)=>top+new V(.052f*(Sin(8*t+wave)-Sin(wave))+.06f*t,-length*t,.074f*Sin(t*4));
            Q Stem(float t)
            {
                V p=Along(t);return P(p.x,p.y,p.z,.012f-.0085f*t);
            }
            Limb(7,Stem(0),Stem(.25f),Stem(.5f),Stem(.75f),Stem(1));
            int count=RoundToInt(11*length);
            for(int j=0;j<count;j++)
            {
                float t=(j+R(.21f,.7f))/count;
                V p=Along(t);
                float dir=j%2==0?-1:1;
                if(bells&&j%3==0)
                {
                    V throat=p+new V(.071f*dir,-.104f,.013f);
                    Limb(6,P(p.x,p.y,p.z,.007f),P(throat.x,throat.y,throat.z,.005f));
                    for(int n=0;n<6;n++)
                    {
                        float a=n*PI/3+wave;
                        V petal=new V(Cos(a),0,Sin(a));
                        Lamina(throat,.064f*petal-V.up*.113f,V.Cross(V.up,petal)*.045f,1.23f,true);
                    }
                }
                else
                {
                    V end=new V(R(.045f,.12f)*dir,-R(.123f,.239f),R(-.08f,.08f))*(1.16f-.52f*t);
                    Lamina(p,end,V.Cross(end,V.back).normalized*R(.027f,.056f),R(.25f,1.02f),false);
                }
            }
        }
        void Lamina(V p,V d,V w,float shade,bool petal)
        {
            for(int i=0;i<6;i++)for(int j=0;j<3;j++)
            {
                float f=i*.2f;
                float width=petal?Sin(PI*Pow(f,1.7f)):Sin(PI*Pow(f,.84f));
                V center=p+d*f+new V(.012f,.032f,-.037f)*(f*(1-f)*4);
                Point(center+w*((j-1)*width),V.back,j*.5f,f,1,shade);
                if(i>0&&j>0)Quad(3);
            }
        }
        public Mesh Finish(string id)
        {
            var mesh=new Mesh{name=id};mesh.SetVertices(pos);mesh.SetNormals(nor);mesh.SetUVs(0,uv);mesh.SetUVs(1,tint);
            mesh.SetTriangles(tris,0);mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh,Dir+id+".asset");return mesh;
        }
    }

    static Q P(float x,float y,float z,float radius)=>new Q(x,y,z,radius);
    static GameObject Guardian(bool mirrored)
    {
        string name=mirrored?"Tamarind_East":"Tamarind_West";
        string path=Dir+name+".prefab";
        GameObject asset=AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if(asset)return asset;
        var material=AssetDatabase.LoadAssetAtPath<Material>(Dir+name+".mat");
        if(!material)
        {
            var shader=AssetDatabase.LoadAssetAtPath<Shader>(Dir+"GiltTimber.shader");
            if(!shader)throw new InvalidOperationException("Missing GiltTimber.shader");
            material=new Material(shader){name=name};
            material.SetTexture("_Woodgrain",Engrave());
            material.SetVector("_Key",new Q(mirrored?-.81f:.79f,.53f,-.43f,0));
            AssetDatabase.CreateAsset(material,Dir+name+".mat");
        }
        rng=new System.Random(mirrored?34841:488303);
        var root=new GameObject(name);
        void Save(Brush brush,string part)
        {
            string key=name+"_"+part;
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(Dir+key+".asset");
            if(!mesh)mesh=brush.Finish(key);
            var g=new GameObject(part);g.transform.SetParent(root.transform,false);
            g.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=g.AddComponent<MeshRenderer>();
            r.sharedMaterial=material;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows=false;
        }
        try
        {
            var b=new Brush(mirrored);
            if(mirrored)
                b.Limb(40,P(0,-.59f,0,1.14f),P(.13f,.54f,.11f,.92f),P(.48f,1.68f,.14f,.68f),
                    P(.34f,2.35f,.04f,.63f),P(-.23f,3.49f,-.1f,.68f),P(.14f,4.67f,.3f,.51f),
                    P(.86f,5.58f,.33f,.43f),P(.91f,6.63f,.54f,.34f),P(.44f,7.66f,.36f,.205f),
                    P(.97f,8.72f,.2f,.13f),P(.61f,9.49f,-.18f,.01f));
            else
                b.Limb(40,P(.1f,-.52f,.05f,1.09f),P(-.23f,.46f,.03f,.87f),P(-.11f,1.59f,-.1f,.68f),
                    P(.37f,2.75f,.11f,.59f),P(.24f,3.71f,.23f,.59f),P(-.54f,4.58f,.49f,.5f),
                    P(-.82f,5.37f,.37f,.44f),P(-.25f,6.68f,.13f,.32f),P(-.41f,7.28f,.07f,.23f),
                    P(.36f,8.14f,-.45f,.16f),P(.37f,9.35f,-.39f,.013f));
            Save(b,"Heartwood");
            b=new Brush(mirrored);
            float lean=mirrored?.43f:0;
            b.Limb(26,P(lean,2.3f,0,.31f),P(lean+.39f,1.48f,-.29f,.35f),
                P(.71f+lean,.76f,-.27f,.39f),P(1.36f,.3f,-.42f,.27f),
                P(1.72f,.17f,-.95f,.16f),P(1.89f,.05f,-1.61f,.096f),P(2.34f,-.2f,-1.83f,.012f));
            b.Limb(17,P(1.2f,.27f,-.3f,.193f),P(1.78f,.16f,-.27f,.14f),
                P(2.07f,.072f,-.39f,.11f),P(2.38f,-.09f,-.21f,.03f));
            b.Limb(24,P(lean,1.7f,.1f,.26f),P(.15f,1.04f,-.48f,.43f),
                P(-.12f,.43f,-1.06f,.37f),P(.14f,.25f,-1.76f,.27f),P(.57f,.06f,-2.03f,.18f),
                P(.83f,.04f,-2.5f,.113f),P(.62f,-.17f,-2.98f,.02f));
            b.Limb(16,P(-.06f,.34f,-1.48f,.21f),P(-.53f,.14f,-1.83f,.16f),P(-.87f,-.03f,-2.3f,.1f),P(-1.47f,-.29f,-2.33f,.02f));
            b.Limb(20,P(0,1.96f,.31f,.26f),P(.59f,.77f,.64f,.42f),P(1.27f,.55f,1.12f,.31f),P(1.66f,.12f,1.53f,.17f),P(2.4f,-.31f,1.56f,.02f));
            for(int k=0;k<4;k++)
            {
                float a=1.34f+k*.76f;
                Q At(float t,float y,float width)=>P(t*Cos(a+t*.17f),y,t*Sin(a+t*.17f),width);
                b.Limb(20,At(.24f,R(1.1f,1.9f),.3f),At(.8f,.68f,.38f),At(1.6f,.23f,.26f),At(2.11f,.1f,.148f),At(2.89f,-.22f,.022f));
            }
            Save(b,"ButtressRoots");
            b=new Brush(mirrored);
            float s=mirrored?.31f:0;
            b.Limb(28,P(0,3.07f+s,.15f,.37f),P(.57f,3.67f+s,.22f,.43f),P(.95f,4.08f+s,.34f,.34f),
                P(1.77f,4.34f+s,.55f,.25f),P(2.29f,4.72f+s,.49f,.179f),P(2.48f,5.24f+s,.25f,.13f),
                P(3.18f,5.68f+s,.14f,.071f),P(3.53f,6.32f+s,-.1f,.009f));
            b.Limb(16,P(1.36f,4.22f+s,.53f,.16f),P(1.87f,4.29f+s,.36f,.14f),P(2.52f,4.32f+s,.14f,.087f),
                P(2.91f,4.57f+s,-.05f,.053f),P(3.45f,4.56f+s,.03f,.009f));
            b.Limb(14,P(1.14f,4.19f+s,.44f,.167f),P(1.43f,4.63f+s,.53f,.12f),
                P(1.39f,5.12f+s,.39f,.067f),P(1.75f,5.41f+s,.11f,.01f));
            b.Limb(19,P(0,2.54f,.1f,.32f),P(-.61f,3.42f,-.2f,.37f),
                P(-.97f,4.17f,-.65f,.24f),P(-.79f,4.85f,-1.06f,.17f),P(-.17f,5.46f,-1.77f,.112f),
                P(.72f,5.47f,-2.23f,.07f),P(1.42f,6.18f,-2.34f,.01f));
            b.Limb(17,P(-.95f,4.19f,-.62f,.18f),P(-1.72f,4.58f,-.9f,.16f),
                P(-2.36f,5.44f,-.88f,.117f),P(-3.41f,5.86f,-1.1f,.01f));
            var tips=new List<V>{new V(3.46f,6.1f+s,-.08f),new V(1.56f,5.26f+s,.27f),
                new V(-3.1f,5.8f,-1.03f),new V(.95f,5.82f,-2.25f),new V(.54f,9.14f,-.3f)};
            for(int i=0;i<8;i++)
            {
                float h=5.18f+i*.385f,a=i*2.4f+.93f;
                float origin=mirrored?(h<7?.76f:.49f):(h<5.85f?-.72f:h<7.42f?-.27f:-.08f);
                V from=new V(origin,h,mirrored?.4f:(h<6?.33f:h<7.4f?.11f:-.13f));
                V ray=new V(Cos(a),0,Sin(a));
                V end=from+ray*R(1.89f,3.7f)+V.up*R(1.17f,2.25f);
                Q Node(float t,float rise,float turn,float width){
                    V p=V.Lerp(from,end,t)+V.up*rise+V.Cross(ray,V.up)*turn;
                    return P(p.x,p.y,p.z,width);
                }
                b.Limb(15,Node(0,0,0,.26f),Node(.36f,.22f,-.12f,.193f),Node(.72f,-.14f,.1f,.14f),
                    Node(.83f,-.13f,.23f,.097f),Node(1,0,0,.009f));
                b.Limb(12,Node(.64f,-.13f,.06f,.102f),Node(.87f,.24f,-.49f,.078f),Node(.93f,.88f,-.92f,.011f));
                tips.Add(end);tips.Add(Node(.93f,.88f,-.92f,.011f));
            }
            Save(b,"CrownBoughs");
            b=new Brush(mirrored);
            foreach(var tip in tips)
                for(int j=0;j<11;j++)b.Frond(tip,j*2.39f+R(-.37f,.37f),R(.66f,1.67f),R(.09f,.73f));
            Save(b,"LayeredLeaves");
            b=new Brush(mirrored);
            for(int j=0;j<10;j++)
            {
                float q=j/10f;
                V tip=new V(1.57f+q*1.75f,4.21f+s+.31f*q,.48f-.58f*q);
                b.Frond(tip,R(-1.47f,1.62f),R(.33f,.81f),R(.31f,.9f));
            }
            Save(b,"CopperSprays");
            b=new Brush(mirrored);
            b.Pendant(new V(.67f,3.75f+s,.22f),mirrored?1.65f:1.79f,mirrored);
            b.Pendant(new V(.94f,4.06f+s,.26f),mirrored?1.02f:1.36f,false);
            b.Pendant(new V(1.21f,4.15f+s,.38f),mirrored?.84f:1.66f,mirrored);
            b.Pendant(new V(1.34f,4.16f+s,.48f),mirrored?1.07f:.68f,false);
            b.Pendant(new V(2.59f,4.36f+s,.11f),mirrored?.61f:1.01f,false);
            Save(b,"Pendants");
            return PrefabUtility.SaveAsPrefabAsset(root,path);
        }
        finally {UnityEngine.Object.DestroyImmediate(root);}
    }

    public static void Build(bool sample)
    {
        var west=Guardian(false);var east=Guardian(true);
        Terrain terrain=Terrain.activeTerrain;
        void Put(string parent,bool right,float x,float z,float size,float yaw)
        {
            var area=GameObject.Find(parent);
            if(!area)throw new InvalidOperationException("Area missing "+parent);
            var holder=area.transform.Find("GiltTrees");
            if(!holder){holder=new GameObject("GiltTrees").transform;holder.SetParent(area.transform,false);}
            string name=right?"East_Copper":"West_Umber";
            if(holder.Find(name))return;
            var obj=(GameObject)PrefabUtility.InstantiatePrefab(right?east:west,holder);
            obj.name=name;
            float y=terrain?terrain.SampleHeight(new V(x,0,z))+terrain.transform.position.y:0;
            obj.transform.SetPositionAndRotation(new V(x,y-.057f,z),Quaternion.Euler(0,yaw,0));
            obj.transform.localScale=V.one*size;
            PrefabUtility.RecordPrefabInstancePropertyModifications(obj);
            PrefabUtility.RecordPrefabInstancePropertyModifications(obj.transform);
        }
        Put("02_Area_A_Opening",false,-4.37f,-.25f,1,1);
        Put("02_Area_A_Opening",true,5.56f,-.12f,1.02f,-9);
        if(sample)return;
        Put("03_Area_B_Goddess",false,-3.93f,15.84f,1.18f,45);
        Put("03_Area_B_Goddess",true,18.85f,19.5f,1.32f,-28);
        Put("04_Area_C1_Culture",false,25.86f,.41f,1.06f,-32);
        Put("04_Area_C1_Culture",true,38.48f,1.2f,1.15f,8);
        Put("05_Area_C2_DrumWorkshop",false,45.91f,.88f,1.13f,11);
        Put("05_Area_C2_DrumWorkshop",true,62.8f,1.87f,1.19f,27);
        Put("06_Area_D_RitualPlaza",false,-7.59f,69.42f,1.43f,88);
        Put("06_Area_D_RitualPlaza",true,19.85f,71.4f,1.54f,-115);
    }
}

