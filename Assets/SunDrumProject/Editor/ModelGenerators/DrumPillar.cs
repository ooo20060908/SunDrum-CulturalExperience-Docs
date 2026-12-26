// Reference studies: 太阳鼓形态, 万神柱细节图, 面具、羊头、部分万神柱.
// Dimensions are estimates in metres. Neither model assigns meanings to the ornaments.
using UnityEngine;
using UnityEditor;
using System;
using System.IO;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static SD;

public static class DrumPillar
{
    public const float DrumDiameter=1.40f, DrumLength=1.80f, StandHeight=1.50f;
    public const int KeysPerEnd=16;
    public const float PillarHeight=8.1f;
    const float TAU=2*PI;
    static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
    static Vector3 Disc(float a,float r,float z)=>V(Cos(a)*r,Sin(a)*r,z);
    static Vector3 Polar(float a,float y,float r)=>V(Sin(a)*r,y,-Cos(a)*r);
    static Transform Group(Transform parent,string name,Vector3 point=default)=>Node(name,parent,point).transform;

    // Each carved or painted layer can be hidden or replaced separately.
    class Form
    {
        readonly List<Vector3> p=new List<Vector3>();
        readonly List<Vector2> uv=new List<Vector2>();
        readonly List<int> tri=new List<int>();
        public void Skin(int nx,int ny,Func<float,float,Vector3> f,bool flip=false,Func<float,float,Vector2> map=null)
        {
            int start=p.Count;
            for(int j=0;j<=ny;j++)for(int i=0;i<=nx;i++){
                float u=(float)i/nx, v=(float)j/ny;
                p.Add(f(u,v)); uv.Add(map==null?new Vector2(u,v):map(u,v));
                if(i*j==0)continue;
                int d=start+i+j*(nx+1), c=d-1, b=d-nx-1, a=b-1;
                if(flip){int k=b;b=c;c=k;}
                tri.Add(a);tri.Add(b);tri.Add(c);tri.Add(b);tri.Add(d);tri.Add(c);
            }
        }
        public void Pebble(Vector3 center,Vector3 radius,float tilt=0,int n=16)
        {
            var rot=Quaternion.Euler(0,0,tilt);
            Skin(n,n/2,(u,v)=>{
                float a=TAU*u, b=PI*(v-.5f);
                return center+rot*V(radius.x*Sin(a)*Cos(b),radius.y*Sin(b),-radius.z*Cos(a)*Cos(b));
            },true);
        }
        public void Carve(params Vector2[] sections){
            for(int i=1;i<sections.Length;i++){
                Vector2 lo=sections[i-1], hi=sections[i];
                Skin(40,1,(u,v)=>{
                    float a=TAU*(u-.5f);
                    var q=Vector2.LerpUnclamped(lo,hi,v);
                    return Polar(a,q.x,q.y*(1+.008f*Sin(9*a)+.005f*Cos(15*a)));
                },true,(u,v)=>new Vector2(u*2, Lerp(lo.x,hi.x,v)*.72f));
            }
        }
        // Parallel transport along the center of a moulding or painted ridge.
        public void Line(float r,params Vector3[] q)=>Tube(r,q,true);
        public void Tube(float r,Vector3[] q,bool fade=false,int n=7)
        {
            var x=new Vector3[q.Length];var y=new Vector3[q.Length];
            Vector3 prev=Vector3.up;
            for(int i=0;i<q.Length;i++){
                var t=(q[Min(i+1,q.Length-1)]-q[Max(0,i-1)]).normalized;
                if(Abs(Vector3.Dot(prev,t))>.985f)prev=Abs(t.x)<.95f?Vector3.right:Vector3.forward;
                var k=Vector3.Cross(t,prev).normalized;
                prev=Vector3.Cross(k,t).normalized;
                float size=fade?r*(.05f+.95f*Pow(Sin(PI*.99999f*i/(q.Length-1)),.33f)):r;
                x[i]=prev*size;y[i]=k*size;
            }
            Skin(n,q.Length-1,(u,v)=>{
                int j=RoundToInt(v*(q.Length-1));
                return q[j]+Cos(u*TAU)*x[j]+Sin(u*TAU)*y[j];
            });
        }
        public void Loop(float r,Func<float,Vector3> f,int n=48)
        {
            var line=new Vector3[n+1];
            for(int i=0;i<=n;i++)line[i]=f(TAU*i/n);
            Tube(r,line);
        }
        public void Save(Transform parent,string id,Material mat,Vector3 pos=default)
        {
            if(p.Count==0)return;
            Mesh m=new Mesh{name="SM_"+id};
            if(p.Count>65000)m.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(p);m.SetUVs(0,uv);m.SetTriangles(tri,0);m.RecalculateNormals();
            m.RecalculateTangents();m.RecalculateBounds();
            Part(parent,id,m,mat,pos);
        }
    }
    static Material Membrane()
    {
        var mat=Mat("DrumHide","#ffffff","plain",.23f);
        if(mat.GetTexture("_BaseMap")!=null)return mat;
        const string file="Assets/SunDrumProject/Textures/CoreModels/T_DrumHide.png";
        if(!File.Exists(file)){
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            const int n=512;
            var tex=new Texture2D(n,n,TextureFormat.RGB24,false);
            var pixels=new Color32[n*n];
            Color old=new Color(.52f,.337f,.205f), fresh=new Color(.961f,.875f,.729f);
            for(int j=0;j<n;j++)for(int i=0;i<n;i++){
                float x=(i+.5f)*2/n-1,y=(j+.5f)*2/n-1,d=Sqrt(x*x+y*y),a=Atan2(y,x);
                float w=PerlinNoise(4*x+6,4*y+7), dry=PerlinNoise(20*x+19,20*y+18);
                float grain=PerlinNoise(190*x+145,190*y+193);
                float wear=PerlinNoise(x*10+81,y*11+36);
                float stain=Exp(-13*((x+.04f)*(x+.04f)+(y-.045f)*(y-.045f)));
                float wet=Clamp01((d-.80f+.06f*(dry-.5f))*5);
                float veins=Pow(1-Abs(2*wear-1),14)*.09f;
                float folds=Cos(a*70+dry*4)*.065f+Cos(a*235)*.037f;
                float t=.78f+.37f*(w-.5f)+.27f*(dry-.5f)+.28f*(grain-.5f)-veins;
                t-=wet*(.35f+folds)-.21f*Exp(-Pow((d-.89f)*30,2))*(.7f+dry);
                var color=Color.Lerp(old,fresh,t);
                pixels[i+j*n]=Color.Lerp(color,new Color(.65f,.43f,.29f),stain*(.19f+.24f*dry));
            }
            tex.SetPixels32(pixels);tex.Apply();
            File.WriteAllBytes(file,tex.EncodeToPNG());UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(file,ImportAssetOptions.ForceSynchronousImport);
        }
        mat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(file));
        EditorUtility.SetDirty(mat);
        return mat;
    }

    public static GameObject Drum()
    {
        var root=Node("SunDrum_Root");
        Transform t=root.transform;
        var body=Group(t,"Drum_Body",V(0,StandHeight,0));
        var edge=Group(t,"Drum_Edge",body.localPosition);
        var deco=Group(t,"Drum_Decoration",body.localPosition);
        var keys=Group(t,"Drum_ExternalComponents",body.localPosition);
        var rack=Group(t,"Drum_Support");
        var oak=Mat("DrumTimber","#bb8455");
        var cross=Mat("DrumStand","#623a29");
        var post=Mat("DrumRails","#825138");
        var peg=Mat("TuningWedge","#945d3b");
        var lip=Mat("DrumBinding","#683e28","leather");
        var fold=Mat("DrumWrap","#c3966a","leather");
        var hide=Membrane();
        var ink=Mat("DrumInk","#432e27","plain",.15f);
        var plate=Mat("DrumBronze","#bd935e","metal",.46f,.68f);
        var patina=Mat("DrumPatina","#5a5141","metal",.33f,.55f);
        const float L=DrumLength*.5f, R=DrumDiameter*.5f;
        float Rad(float z)=>R-.012f+.073f*(1-Pow(z/L,2));
        Vector3 Wall(float a,float z,float lift=0)=>Disc(a,Rad(z)+lift,z);
        Form shell=new Form();
        shell.Skin(80,24,(u,v)=>Wall(TAU*u,L*(v*2-1)),false,(u,v)=>new Vector2(v,u*2));
        shell.Skin(64,4,(u,v)=>Wall(TAU*u,L*(v*2-1),-.062f),true);
        shell.Save(body,"HewnShell",oak);
        Form paint=new Form();
        for(int sign=-1;sign<=1;sign+=2){
            int s=sign; string end=s<0?"Front":"Rear";
            Form membrane=new Form();
            membrane.Skin(96,24,(u,v)=>{
                float a=TAU*u;
                float tension=.008f*Pow(v,10)*(Cos(13*a)+.42f*Cos(45*a));
                return Disc(a,R*v,s*(L+.013f+.018f*(1-v*v)+tension));
            },s>0,(u,v)=>new Vector2(.5f+.5f*v*Cos(u*TAU),.5f+.5f*v*Sin(u*TAU)));
            membrane.Save(t,s<0?"Drum_Membrane_Front":"Drum_Back",hide,body.localPosition);
            Form wrap=new Form(), binding=new Form(), cord=new Form();
            wrap.Skin(128,6,(u,v)=>{
                float a=TAU*u,z=s*(L+.009f-v*(.154f+.012f*Cos(29*a)+.004f*Cos(57*a)));
                return Wall(a,z,.014f+.005f*Sin(31*a+v)+.006f*Cos(8*a));
            },s>0,(u,v)=>new Vector2(u*6,v*.3f));
            wrap.Save(edge,"FoldedHide_"+end,fold);
            binding.Loop(.018f,a=>Disc(a,R+.006f+.005f*Cos(16*a),s*(L+.014f+.008f*Cos(13*a))),96);
            binding.Loop(.011f,a=>Wall(a,s*(L-.136f+.011f*Cos(29*a)),.021f),104);
            cord.Loop(.006f,a=>Wall(a,s*(L-.111f+.006f*Cos(29*a)),.023f),104);
            for(int i=0;i<80;i++){
                float a=TAU*i/80;
                cord.Line(.006f,Wall(a,s*(L-.085f)),Wall(a,s*(L-.115f),.03f),Wall(a+.008f,s*(L-.141f),.033f),Wall(a+.011f,s*(L-.162f)));
            }
            binding.Save(edge,"RimBinding_"+end,lip);
            cord.Save(edge,"Stitching_"+end,ink);
            // Flat tapered wooden wedges run through both folded cuffs.
            var row=Group(keys,"Wedges_"+end);
            for(int i=0;i<KeysPerEnd;i++){
                var key=new Form();
                float a=TAU*(i+.32f)/KeysPerEnd+.011f*Cos(13*i+s);
                float length=R*(.648f+.044f*Sin(45*i+s));
                float[] heights={-.037f,-.017f,length-.014f,length};
                float[] widths={.037f,.046f,.027f,.020f};
                for(int j=1;j<heights.Length;j++)
                    key.Skin(8,1,(u,v)=>{
                        float b=TAU*u+PI/8;
                        float w=Lerp(widths[j-1],widths[j],v);
                        float h=Lerp(heights[j-1],heights[j],v);
                        return V(h,w*Cos(b),w*Sin(b)*.84f+h*s*.06f);
                    },false,(u,v)=>new Vector2(Lerp(heights[j-1],heights[j],v),u*.18f));
                key.Skin(8,1,(u,v)=>V(length,.02f*v*Cos(TAU*u+PI/8),.0168f*v*Sin(TAU*u+PI/8)+length*s*.06f),true);
                string id="Key_"+end+"_"+(i+1).ToString("00");
                key.Save(row,id,i%3==1?post:peg,Disc(a,R,s*(L-.057f)));
                row.GetChild(i).localRotation=Quaternion.Euler(0,0,a*Rad2Deg);
            }
            // Recessed square meanders seen beside the membrane.
            foreach(float offset in new[]{.165f,.371f})
                paint.Loop(.006f,a=>Wall(a,s*L*(1-offset/.90f),.0035f),96);
            for(int i=0;i<24;i++){
                float a=TAU*i/24;
                Vector3 Meander(float x,float y)=>Wall(a+.225f*x,s*L*(.79f-.172f*y),.003f);
                paint.Tube(.017f,new[]{Meander(0,0),Meander(1,0),Meander(1,1),Meander(.04f,1),Meander(.04f,.42f),Meander(.6f,.42f)},false,5);
            }
            // Metal ring handle, mirrored on the opposite side.
            var handle=Group(deco,s<0?"Handle_Left":"Handle_Right",V(s*Rad(0),0,0));
            handle.localRotation=Quaternion.Euler(0,-90*s,0);
            Form disc=new Form(), chase=new Form(), latch=new Form();
            disc.Pebble(Vector3.zero,V(.128f,.128f,.024f),0,32);
            disc.Pebble(V(0,0,-.039f),V(.033f,.032f,.036f));
            disc.Save(handle,"BronzeEscutcheon_"+end,plate);
            chase.Loop(.007f,a=>Disc(a,.122f,-.008f));
            chase.Loop(.005f,a=>Disc(a,.085f,-.017f));
            for(int k=0;k<28;k++)chase.Pebble(Disc(TAU*k/28,.102f,-.016f),Vector3.one*.0065f,0,6);
            chase.Save(handle,"Inlay_"+end,patina);
            latch.Loop(.011f,a=>Disc(a,.076f,-.058f)+V(0,-.072f,0),32);
            latch.Save(handle,"LooseRing_"+end,plate);
        }
        for(int k=0;k<8;k++){
            float a=k*PI/4;
            for(int e=-1;e<=1;e+=2){
                var pts=new Vector3[20];
                for(int j=0;j<20;j++)pts[j]=Wall(a+PI/4*j/19f,e*(1-Abs(j/9.5f-1))*L*.57f,.003f);
                paint.Tube(.0065f,pts,false,5);
            }
            float b=a+PI/8;
            // Crossed, divided lozenges on the centre band.
            for(int j=0;j<8;j++){
                float c=TAU*j/8;
                paint.Line(.024f,Wall(b,0,.002f),Wall(b+.091f*Cos(c),.083f*Sin(c),.002f),Wall(b+.175f*Cos(c),.16f*Sin(c),.002f));
            }
        }
        paint.Save(deco,"BarrelPaint",ink);

        // Short cross-trestles inboard of the two ranks of projecting wedges.
        float ratio=DrumDiameter/1.40f;
        void Timber(string id,Vector3 a,Vector3 b,float w,float h,Material m){
            var beam=Box(rack,id,(a+b)*.5f,V(w,h,Vector3.Distance(a,b)),m,.009f);
            beam.transform.localRotation=Quaternion.FromToRotation(Vector3.forward,b-a);
        }
        for(int side=-1;side<=1;side+=2){
            string lr=side<0?"Left":"Right";
            float x=side*.84f*ratio;
            Timber("SideRail_"+lr,V(x,StandHeight-.30f,-L*.78f),V(x,StandHeight-.30f,L*.78f),.126f,.081f,post);
            Timber("LowerRail_"+lr,V(x,.31f,-L*.78f),V(x,.31f,L*.78f),.068f,.086f,cross);
            for(int e=-1;e<=1;e+=2){
                string id=lr+(e<0?"_Front":"_Back");float z=e*L*.69f;
                float half=.534f*ratio;
                Timber("Trestle_"+id,V(-side*half,.07f,z+.076f*side),V(x*1.11f,StandHeight-.18f,z+.076f*side),.135f,.138f,cross);
                Timber("Upright_"+id,V(x,.018f,z),V(x,StandHeight-.332f,z),.082f,.073f,post);
                Box(rack,"Tenon_"+id,V(x,.308f,z),V(.096f,.146f,.097f),cross);
                var rivet=new Form();rivet.Pebble(Vector3.zero,V(.013f,.019f,.019f),0,10);
                rivet.Save(rack,"Peg_"+id,patina,V(x+side*.046f,.308f,z));
            }
            float zEnd=side*L*.69f;
            Timber("Foot_"+lr,V(-.94f*ratio,.048f,zEnd),V(.94f*ratio,.048f,zEnd),.31f,.096f,cross);
        }
        Group(t,"Drum_FX_Anchor",V(0,StandHeight,-L-.05f));
        Group(t,"Drum_Silhouette_Anchor",V(0,StandHeight,-L-.06f));
        Group(t,"Drum_Ring_Anchor",V(0,StandHeight,-L-.07f));
        return root;
    }

    static Vector2 Band(float y,float r)=>new Vector2(y,r);
    public static GameObject Pillar()
    {
        var root=Node("TotemPillar_Root");
        Transform t=root.transform;
        var baseRing=Group(t,"Pillar_Base");
        var lower=Group(t,"Pillar_MainBody");
        var diamonds=Group(t,"Pillar_Section_01",V(0,3.32f,0));
        var lowerFace=Group(t,"Pillar_Section_02",V(0,4.60f,0));
        var upperFace=Group(t,"Pillar_Section_03",V(0,6.21f,0));
        var top=Group(t,"Pillar_Top",V(0,7.43f,0));
        var yellow=Mat("PillarOchre","#d8a446","stone",.17f);
        var worn=Mat("PillarGold","#e4be70","stone",.18f);
        var dark=Mat("PillarBlack","#2f2626","stone",.12f);
        var white=Mat("PillarWhite","#f9ebc9","stone",.23f);
        var red=Mat("PillarLacquer","#a33629","stone",.28f);
        var pink=Mat("PillarTongue","#dd8270","stone");
        var pale=Mat("PillarCoolWhite","#c3dfd4","stone");
        Form Base=new Form(), trunk=new Form(), dim=new Form(), light=new Form(), studs=new Form();
        Base.Carve(Band(0,0),Band(0,.73f),Band(.035f,.78f),Band(.15f,.78f),Band(.20f,.715f),
            Band(.235f,.655f),Band(.32f,.625f),Band(.36f,.58f),Band(.41f,.58f));
        Base.Save(baseRing,"FootPlinth",worn);
        trunk.Carve(Band(.35f,.54f),Band(.41f,.56f),Band(.56f,.55f),Band(1.26f,.53f),
            Band(1.32f,.565f),Band(1.63f,.57f),Band(1.69f,.525f),Band(2.59f,.516f),
            Band(2.68f,.545f),Band(3.27f,.526f),Band(3.34f,.50f));
        trunk.Save(lower,"Shaft",yellow);
        dim.Loop(.028f,a=>Polar(a,.38f,.58f));
        dim.Loop(.017f,a=>Polar(a,1.29f,.553f));
        dim.Loop(.022f,a=>Polar(a,1.665f,.55f));
        dim.Loop(.019f,a=>Polar(a,3.29f,.53f));
        for(int j=0;j<16;j++){
            float a=TAU*j/16;
            studs.Pebble(Polar(a,1.472f,.565f),Vector3.one*.082f,0,10);
        }
        // The reverse of the shaft is unrecorded. Continue the visible relief around the post.
        for(int i=0;i<4;i++){
            float a=i*PI/2;
            Vector3 P(float x,float y,float r=.537f)=>Polar(a+x,y,r);
            Vector3[] spiral=new Vector3[36];
            for(int j=0;j<36;j++){
                float f=j/35f,b=f*TAU*1.32f;
                spiral[j]=P((.025f+.65f*f)*Cos(b),.764f+(.023f+.345f*f)*Sin(b),.545f);
            }
            dim.Tube(.037f,spiral);
            studs.Pebble(P(0,.765f,.558f),Vector3.one*.085f);
            for(int s=-1;s<=1;s+=2){
                dim.Line(.028f,P(s*.06f,1.19f),P(s*.18f,1.08f),P(s*.44f,1.15f),P(s*.57f,1.18f),P(s*.77f,1.06f));
                light.Line(.06f,P(0,2.38f),P(.19f*s,2.34f),P(.4f*s,2.43f),P(.56f*s,2.45f),P(.76f*s,2.41f));
                for(int j=0;j<3;j++){
                    float y=1.824f+j*.18f;
                    Vector3 Tile(float u,float v)=>P(s*(.21f+.322f*u),y+.066f*u+v*.098f,.527f+.061f*Sin(PI*u)*Sin(PI*v));
                    light.Skin(6,3,Tile,s>0);
                    dim.Line(.012f,Tile(.10f,.5f),Tile(.5f,.5f),Tile(.90f,.5f));
                }
                dim.Line(.066f,P(0,2.46f),P(s*.14f,2.675f,.55f),P(s*.41f,3.04f,.555f),P(s*.53f,3.29f));
                for(int k=0;k<4;k++)studs.Pebble(P(s*(.131f+.095f*k),2.70f+.141f*k,.61f),Vector3.one*.033f,0,8);
                light.Line(.028f,P(.78f*s,2.71f),P(.56f*s,2.74f,.55f),P(.69f*s,3.1f,.55f),P(.78f*s,3.24f));
            }
            dim.Line(.04f,P(-.14f,3.22f),P(-.12f,3.06f),P(0,2.91f),P(.12f,3.06f),P(.14f,3.22f));
            for(int k=0;k<5;k++)studs.Pebble(P(0,1.78f+.15f*k),Vector3.one*.053f,0,8);
        }
        dim.Save(lower,"ShaftDarkCarving",dark);
        light.Save(lower,"ShaftIvoryCarving",white);
        studs.Save(lower,"ShaftStuds",pale);

        Form collar=new Form(), facets=new Form(), outlines=new Form(), borders=new Form();
        collar.Carve(Band(-.04f,.47f),Band(0,.50f),Band(1.07f,.505f),Band(1.30f,.49f));
        collar.Save(diamonds,"CollarCore",yellow);
        for(int row=0;row<3;row++){
            float y=.17f+.33f*row;
            for(int j=0;j<8;j++){
                float a=TAU*j/8;
                Vector3 Tip(float u,float v)=>Polar(a+u*.389f,y+v*.173f,.486f+(1-Max(Abs(u),Abs(v)))*.139f);
                var pts=new[]{Tip(-1,-1),Tip(-1,1),Tip(1,1),Tip(1,-1),Tip(-1,-1)};
                for(int k=0;k<4;k++)facets.Skin(1,1,(u,v)=>Vector3.Lerp(Vector3.Lerp(pts[k],pts[k+1],u),Tip(0,0),v));
                outlines.Tube(.019f,new[]{Tip(-.74f,.71f),Tip(-.05f,.71f),Tip(.74f,.71f),Tip(.37f,-.03f),Tip(0,-.77f),Tip(-.37f,-.03f),Tip(-.74f,.71f)});
                borders.Line(.021f,Tip(-1,-1),Tip(-1,0),Tip(-1,1));
            }
        }
        facets.Save(diamonds,"DiamondCut",worn);
        outlines.Save(diamonds,"InsetTriangles",dark);
        borders.Save(diamonds,"WhiteSeams",white);

        // Lower face, lip, teeth, protruding tongue and paired pale folds.
        Form jaw=new Form(), mouth=new Form(), lip=new Form(), tongue=new Form(), teeth=new Form(), curls=new Form();
        jaw.Carve(Band(-.34f,.49f),Band(-.16f,.535f),Band(.21f,.55f),Band(.37f,.568f),Band(.55f,.597f),
            Band(1.11f,.582f),Band(1.50f,.601f),Band(1.605f,.573f),Band(1.64f,.48f));
        jaw.Save(lowerFace,"CarvedHead_Lower",yellow);
        mouth.Pebble(V(0,.33f,-.492f),V(.577f,.308f,.188f));
        lip.Line(.083f,V(-.57f,.475f,-.2f),V(-.45f,.615f,-.39f),V(-.23f,.69f,-.543f),V(0,.709f,-.565f),V(.23f,.69f,-.543f),V(.45f,.615f,-.39f),V(.57f,.475f,-.2f));
        lip.Line(.06f,V(-.49f,.235f,-.33f),V(-.34f,.137f,-.529f),V(0,.113f,-.638f),V(.34f,.137f,-.529f),V(.49f,.235f,-.33f));
        tongue.Pebble(V(0,.189f,-.711f),V(.316f,.126f,.151f),0,24);
        tongue.Save(lowerFace,"Tongue",pink);
        mouth.Line(.084f,V(-.56f,.365f,-.34f),V(-.37f,.36f,-.56f),V(0,.364f,-.709f),V(.37f,.36f,-.56f),V(.56f,.365f,-.34f));
        for(int s=-1;s<=1;s+=2){
            teeth.Pebble(V(s*.335f,.191f,-.593f),V(.105f,.071f,.098f),s*37);
            var tooth=Box(lowerFace,s<0?"LeftIncisor":"RightIncisor",V(s*.175f,.522f,-.672f),V(.178f,.174f,.194f),white,.04f);
            tooth.transform.localRotation=Quaternion.Euler(-12,-s*15,s*7);
            curls.Pebble(V(s*.255f,-.075f,-.438f),V(.307f,.21f,.176f),s*26);
            mouth.Line(.028f,V(s*.055f,-.185f,-.559f),V(s*.24f,-.128f,-.606f),V(s*.424f,-.04f,-.555f),V(s*.471f,.065f,-.47f));
        }
        teeth.Save(lowerFace,"LowerTeeth",white);
        curls.Save(lowerFace,"PairedFolds",pale);
        lip.Save(lowerFace,"VermilionLips",red);
        mouth.Save(lowerFace,"CarvedMouth",dark);

        Form upper=new Form(), lips=new Form(), cavity=new Form();
        upper.Carve(Band(-.05f,.46f),Band(.03f,.50f),Band(.12f,.566f),Band(.35f,.60f),Band(.54f,.546f),
            Band(.678f,.528f),Band(.761f,.582f),Band(1.018f,.449f),Band(1.21f,.241f),Band(1.258f,.095f),Band(1.26f,0));
        upper.Save(upperFace,"CarvedHead_Upper",worn);
        cavity.Pebble(V(0,.305f,-.587f),V(.294f,.121f,.075f));
        lips.Loop(.044f,a=>V(.285f*Cos(a),.315f+.118f*Sin(a)+.018f*Cos(2*a),-.656f+.087f*Pow(Cos(a),2)),32);
        for(int i=-2;i<=2;i++){
            var tooth=Box(upperFace,"Tooth_"+(i+3),V(i*.095f,.305f+.007f*i*i,-.636f+.011f*i*i),V(.087f,.118f,.076f),white,.017f);
            tooth.transform.localRotation=Quaternion.Euler(0,-i*12,i*2);
        }
        lips.Save(upperFace,"Lips",red);
        cavity.Save(upperFace,"Mouth",dark);

        foreach(bool high in new[]{false,true}){
            Transform mask=high?upperFace:lowerFace;
            float y=high?.638f:1.069f;
            Form brows=new Form(), eyes=new Form(), face=new Form(), eyelid=new Form();
            for(int s=-1;s<=1;s+=2){
                float slope=high?5:29;
                brows.Pebble(V(s*.294f,y,-.481f),V(.217f,.163f,.136f),s*slope);
                eyes.Pebble(V(s*.286f,y,-.558f),V(.143f,.102f,.097f),s*slope);
                brows.Pebble(V(s*.282f,y,-.635f),V(.077f,.08f,.048f));
                eyes.Pebble(V(s*.258f,y+.032f,-.68f),Vector3.one*.027f,0,10);
                brows.Line(.074f,V(0,y+.067f,-.645f),V(s*.115f,y+.135f,-.642f),V(s*.3f,y+.221f,-.548f),V(s*.462f,y+.244f,-.401f),V(s*.558f,y+.187f,-.273f));
                if(!high){
                    eyes.Line(.075f,V(s*.069f,.958f,-.574f),V(s*.154f,.85f,-.572f),V(s*.315f,.845f,-.505f),V(s*.486f,.912f,-.346f),V(s*.578f,1.141f,-.169f));
                    eyelid.Line(.032f,V(s*.107f,1.003f,-.596f),V(s*.202f,1.067f,-.646f),V(s*.317f,1.145f,-.63f),V(s*.434f,1.165f,-.434f));
                    var scroll=new Vector3[25];
                    for(int j=0;j<25;j++){
                        float r=j/24f,b=r*TAU*1.3f;
                        scroll[j]=Polar(s*(.584f+.221f*r*Cos(b)),.826f+.088f*r*Sin(b),.607f);
                    }
                    brows.Tube(.019f,scroll);
                }
            }
            face.Pebble(V(0,y-.081f,-.57f),V(.103f,.195f,.117f),0,16);
            face.Pebble(V(0,y-.148f,-.649f),V(.131f,.063f,.061f));
            brows.Pebble(V(0,y-.178f,-.694f),V(.079f,.026f,.016f),0,12);
            if(!high){
                brows.Pebble(V(0,1.431f,-.593f),V(.096f,.138f,.027f),8);
                eyes.Pebble(V(-.026f,1.44f,-.611f),V(.065f,.115f,.023f),13);
            }else eyes.Pebble(V(0,.872f,-.53f),Vector3.one*.052f);
            brows.Save(mask,"BrowsAndEyes",dark);
            face.Save(mask,"Nose",high?worn:yellow);
            eyes.Save(mask,"EyeWhites",white);
            eyelid.Save(mask,"Eyelid",red);
        }

        Form stripes=new Form(), highlight=new Form();
        for(int j=0;j<12;j++){
            float a=TAU*(j+.5f)/12;
            Vector3 Flute(float d,float y,float r)=>Polar(a+d,y,r);
            for(int s=-1;s<=1;s+=2)
                highlight.Line(.018f,Flute(.04f*s,1.23f,.199f),Flute(.088f*s,1.126f,.343f),Flute(.106f*s,1.016f,.46f),Flute(.099f*s,.929f,.507f),Flute(.023f*s,.871f,.534f));
            stripes.Line(.043f,Flute(0,1.239f,.186f),Flute(0,1.124f,.331f),Flute(0,1.017f,.441f),Flute(0,.93f,.491f),Flute(0,.878f,.531f));
        }
        stripes.Save(upperFace,"CrownFluting",dark);
        highlight.Save(upperFace,"CrownTrim",white);
        Form finial=new Form(), center=new Form(), shade=new Form();
        for(int j=0;j<8;j++){
            float a=TAU*(j+.5f)/8;
            shade.Pebble(Disc(a,.29f,0)+V(0,.322f,0),V(.114f,.073f,.074f),a*Rad2Deg-21);
        }
        finial.Pebble(V(0,.329f,0),V(.292f,.292f,.097f),0,24);
        center.Pebble(V(0,.329f,-.058f),V(.21f,.21f,.086f),0,24);
        finial.Save(top,"CrestRim",yellow);
        shade.Save(top,"CrestEdges",dark);
        center.Save(top,"CrestMedallion",red);
        for(int i=0;i<t.childCount;i++){
            var section=t.GetChild(i);
            section.localScale=Vector3.one*(PillarHeight/8.1f);
            section.localPosition*=PillarHeight/8.1f;
        }
        return root;
    }
}
