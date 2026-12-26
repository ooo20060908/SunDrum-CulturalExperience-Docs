using System;
using System.Collections.Generic;
using UnityEngine;
using V = UnityEngine.Vector3;

// Model space in metres. The front of both objects points along -Z.
public static class HouseStatue
{
    // Adjust the number of support bays independently of the total span.
    // Rebuild into a new variant after changing these values.
    public const float HouseWidth = 11.4f, HouseDepth = 7f, FloorHeight = 2.14f;
    public const int FrontPostCount = 6, DepthPostCount = 4;
    public const float StatueHeight = 5.6f;
    const float W = HouseWidth/2, D = HouseDepth/2, F = FloorHeight;
    static V P(float x,float y,float z) => new V(x,y,z);
    static Transform Group(Transform parent,string id) => SD.Node(id,parent).transform;

    // Boards, shakes and carved surfaces are built as separate editable sections.
    sealed class Form
    {
        public List<V> p = new List<V>();
        public List<int> t = new List<int>();
        public List<Vector2> uv = new List<Vector2>();
        int Point(V a,float u,float v){ p.Add(a); uv.Add(new Vector2(u,v));return p.Count-1; }
        void Tri(int a,int b,int c,V n){
            V cross = V.Cross(p[b]-p[a],p[c]-p[a]);
            if(cross.sqrMagnitude < 1e-15f) return;
            if(V.Dot(cross,n)<0) { int j=b;b=c;c=j; }
            t.Add(a);t.Add(b);t.Add(c);
        }
        public void Q(V a,V b,V c,V d,V n,float scale=1f){
            float u=V.Distance(a,b)*scale,v=V.Distance(d,a)*scale;
            int i=Point(a,0,0);Point(b,u,0);
            if(d==a){Point(c,u*.5f,V.Distance(a,c));Tri(i,i+1,i+2,n);return;}
            Point(c,u,v);Point(d,0,v);
            Tri(i,i+1,i+2,n); Tri(i,i+2,i+3,n);
        }
        public void Slab(V a,V b,V c,V d,V shift){
            V n=-shift.normalized;
            V[] r={a,b,c,d}; V mid=(a+b+c+d)*.25f;
            Q(a,b,c,d,n);Q(a+shift,b+shift,c+shift,d+shift,-n);
            for(int i=0;i<4;i++){
                V x=r[i],y=r[(i+1)%4];
                Q(x,y,y+shift,x+shift,(x+y)*.5f-mid);
            }
        }
        public void Patch(int nx,int ny,Func<float,float,V> surface,Func<V,V> normal,float u=1,float v=1){
            int start=p.Count,w=nx+1;
            for(int j=0;j<=ny;j++)for(int i=0;i<=nx;i++){
                float a=(float)i/nx,b=(float)j/ny;
                Point(surface(a,b),a*u,b*v);
                if(i==0||j==0)continue;
                int k=start+j*w+i;
                V n=normal((p[k-w-1]+p[k]+p[k-1]+p[k-w])*.25f);
                Tri(k-w-1,k-w,k,n);Tri(k-w-1,k,k-1,n);
            }
        }
        public GameObject Add(Transform parent,string id,Material m){
            Mesh mesh=new Mesh(){name=id};
            if(p.Count>65534) mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(p);mesh.SetTriangles(t,0);mesh.SetUVs(0,uv);mesh.RecalculateNormals();
            mesh.RecalculateTangents();mesh.RecalculateBounds();
            return SD.Part(parent,id,mesh,m);
        }
    }
    static GameObject Rod(Transform g,string id,V a,V b,float r,Material m) => SD.Beam(g,id,a,b,r,m,10,r*.965f);
    static GameObject B(Transform g,string id,V pos,V size,Material m) => SD.Box(g,id,pos,size,m,Mathf.Min(.016f,.16f*Mathf.Min(size.x,Mathf.Min(size.y,size.z))));

    sealed class Cabin
    {
        readonly System.Random rand=new System.Random(419);
        readonly Material dark=SD.Mat("House_HearthBrown","#623A24");
        readonly Material post=SD.Mat("House_OldTimber","#996344");
        readonly Material rail=SD.Mat("House_PeeledBamboo","#DEB87D");
        readonly Material pole=SD.Mat("House_Bamboo","#B5854F");
        readonly Material interior=SD.Mat("House_DeepShade","#392118");
        readonly Material stone=SD.Mat("House_Footings","#897A62","stone");
        readonly Material[] plank={SD.Mat("House_Cedar","#BF8752"),SD.Mat("House_Honey","#CB945F"),SD.Mat("House_Walnut","#A66C41")};
        readonly Material[] shake={SD.Mat("House_ShinglesAsh","#62544B"),SD.Mat("House_ShinglesUmber","#514038"),SD.Mat("House_ShinglesSilver","#796A56"),SD.Mat("House_ShinglesOlive","#696345")};
        float R(float range)=>(float)(rand.NextDouble()*2-1)*range;

        public void Make(Transform root){
            Transform feet=Group(root,"Foundation"), supports=Group(root,"SupportColumns"),beams=Group(root,"Beams");
            Transform floor=Group(root,"Floor"),walls=Group(root,"Walls"),doors=Group(root,"Doors"),windows=Group(root,"Windows");
            Transform stairs=Group(root,"Stairs"),rails=Group(root,"Railings"),roof=Group(root,"Roof"),props=Group(root,"Decorations");
            float aw=(W-.14f)*2/(FrontPostCount-1),ad=(D-.12f)*2/(DepthPostCount-1);
            float stairX=-W+.14f+aw*(Mathf.Floor((FrontPostCount-2)*.5f)+.5f);
            float doorWidth=Mathf.Min(1.5f,aw-.45f);
            for(int i=0;i<FrontPostCount;i++){
                float x=-W+.14f+aw*i;
                B(beams,"FloorJoist_"+(i+1),P(x,F-.2f,0),P(.2f,.19f,D*2+.38f),post);
                for(int j=0;j<DepthPostCount;j++){
                    string tag=$"{i+1:00}_{j+1:00}";
                    float z=-D+.12f+ad*j;
                    B(feet,"StonePad_"+tag,P(x,.075f,z),P(.57f,.26f,.53f),stone).transform.localRotation=Quaternion.Euler(0,R(7),0);
                    B(supports,"TimberPost_"+tag,P(x,(F+2.54f)/2,z),P(.24f+R(.017f),F+2.24f,.248f),post);
                    if(j==0 || j==DepthPostCount-1){
                        float sign=j==0?-1:1;
                        B(beams,"Peg_"+tag,P(x,F-.16f,z+sign*.13f),P(.13f,.12f,.15f),dark);
                        Rod(beams,"EaveBrace_"+tag,P(x,F+1.59f,z),P(x,F+2.071f,z+sign*.95f),.069f,post);
                        if(i!=0) Rod(beams,"KneeBrace_"+tag,P(x,.97f,z),P(x-.76f,F-.28f,z),.066f,dark);
                    }
                }
            }
            for(int j=0;j<DepthPostCount;j++){
                float z=-D+.12f+ad*j;
                B(beams,"TieBeam_"+(j+1),P(0,F-.32f,z),P(2*W+.36f,.21f,.23f),dark);
                B(beams,"Lintel_"+(j+1),P(0,F+2.28f,z),P(2*W+.63f,.19f,.2f),post);
            }
            // Deck, veranda and side returns
            int n=Mathf.RoundToInt(D*2/.27f);
            for(int i=0;i<n;i++) B(floor,$"FloorBoard_{i+1:00}",P(0,F-.06f,-D+D*(2*i+1)/n),P(2*W+.31f,.12f,D*2/n-.009f),plank[rand.Next(3)]);
            float front=-D+1.47f,back=D-.25f,top=F+2.28f;
            void Panel(string name,float start,float stop,float h1,float h2,float fixedAxis,bool alongX){
                if(stop-start<.01f || h2-h1<.01f)return;
                V A(float t,float h,float d)=>alongX?P(t,h,fixedAxis+d):P(fixedAxis+d,h,t);
                int count=Mathf.CeilToInt((stop-start)/.252f);
                Form[] boards={new Form(),new Form(),new Form()};
                for(int i=0;i<count;i++){
                    float a=Mathf.Lerp(start,stop,(float)i/count),b=Mathf.Lerp(start,stop,(i+1f)/count)-.004f;
                    float offset=R(.009f);
                    boards[rand.Next(3)].Slab(A(a,h1,offset),A(a,h2,offset),A(b,h2,offset),A(b,h1,offset),A(a,h1,.087f)-A(a,h1,0));
                }
                Transform g=Group(walls,name);
                for(int i=0;i<3;i++) if(boards[i].p.Count!=0)boards[i].Add(g,"BoardSet_"+(i+1),plank[i]);
                foreach(int s in new[]{0,1})B(g,s==0?"Sill":"Header",A((start+stop)/2,s==0?h1:h2,.047f),alongX?P(stop-start,.105f,.17f):P(.17f,.105f,stop-start),post);
            }
            Panel("Rear", -W,W,F,top,back,true);
            Panel("West",-D+1.47f,back,F,top,-W+.14f,false);
            Panel("East",-D+1.47f,back,F,top,W-.24f,false);
            for(int s=-1;s<=1;s+=2){
                float start=s<0?-W:stairX+doorWidth/2, stop=s<0?stairX-doorWidth/2:W;
                float cx=(start+stop)*.5f, fw=(stop-start)*.215f;
                string wing=s<0?"Left":"Right";
                Panel(wing+"_Wall_A",start,cx-fw,F,top,front,true);
                Panel(wing+"_Wall_B",cx+fw,stop,F,top,front,true);
                Panel(wing+"_Lower",cx-fw,cx+fw,F,F+.88f,front,true);
                Panel(wing+"_Upper",cx-fw,cx+fw,F+1.88f,top,front,true);
                Transform window=Group(windows,wing+"_Window");
                for(int k=-1;k<=1;k++)B(window,"Jamb_"+(k+2),P(cx+k*fw,F+1.4f,front),P(.087f,1.14f,.15f),dark);
                for(int k=1;k<10;k++) Rod(window,"BambooSlat_"+k,P(cx-fw+2*fw*k/10,F+.88f,front+.05f),P(cx-fw+2*fw*k/10,F+1.87f,front+.05f),.021f,pole);
                B(window,"RaisedShutter",P(cx,F+1.93f,front-.38f),P(2*fw+.1f,.07f,.79f),post).transform.localRotation=Quaternion.Euler(-14,0,0);
                for(int k=-1;k<=1;k+=2)Rod(window,k<0?"LeftStrut":"RightStrut",P(cx+k*fw,F+1.17f,front),P(cx+k*fw,F+1.85f,front-.68f),.028f,rail);
                // Veranda side rails
                float x=s*(W-.1f);
                for(int j=0;j<2;j++)Rod(rails,wing+"_SideRail_"+(j+1),P(x,F+.13f+j*.87f,-D),P(x,F+.13f+j*.87f,front),.047f,rail);
                for(int j=0;j<2;j++)Rod(rails,wing+"_Diagonal_"+(j+1),P(x,F+.13f+j*.87f,-D+.12f),P(x,F+1-j*.87f,front),.034f,pole);
                float x1=s<0?-W:stairX+aw*.5f,x2=s<0?stairX-aw*.5f:W;
                Transform fence=Group(rails,wing+"_Veranda");
                float hh=s<0?.98f:.77f;
                for(int k=0;k<2;k++)B(fence,k==0?"LowerRail":"Handrail",P((x1+x2)*.5f,F+.08f+k*hh,-D+.06f),P(x2-x1,.097f,.117f),pole);
                int sticks=Mathf.RoundToInt((x2-x1)/(s<0?.074f:.18f));
                Form balusters=new Form();
                for(int k=0;k<sticks;k++){
                    float a=x1+(x2-x1)*k/sticks,b=a+(s<0?.067f:.062f),h=F+.08f;
                    balusters.Slab(P(a,h,-D+.044f),P(a,h+hh,-D+.044f),P(b,h+hh,-D+.044f),P(b,h,-D+.044f),P(0,0,.055f));
                }
                balusters.Add(fence,"SplitBamboo",rail);
                B(fence,"Binding",P((x1+x2)*.5f,F+.08f+hh*.55f,-D+.023f),P(x2-x1,.053f,.048f),post);
            }
            // Central hinged door
            for(int sign=-1;sign<=1;sign+=2){
                float x=stairX+sign*doorWidth/2;
                B(doors,sign<0?"LeftPost":"RightPost",P(x,F+1.12f,front),P(.14f,2.24f,.22f),dark);
                Transform leaf=SD.Node(sign<0?"DoorLeft":"DoorRight",doors,P(x,F,front)).transform;
                leaf.localRotation=Quaternion.Euler(0,sign*(sign<0?4:38),0);
                for(int i=0;i<4;i++) B(leaf,"VerticalSlab_"+(i+1),P(-sign*doorWidth*(i+.5f)/8,1.04f,0),P(doorWidth/8-.009f,2.08f,.087f),plank[(i+2)%3]);
                for(int i=0;i<2;i++)B(leaf,"Cleat_"+(i+1),P(-sign*doorWidth/4,.23f+1.52f*i,-.055f),P(doorWidth/2,.098f,.055f),dark);
            }
            B(doors,"TopLintel",P(stairX,F+2.18f,front),P(doorWidth+.2f,.28f,.19f),dark);
            // Front ladder stairway
            float run=F*1.19f,sw=doorWidth*.45f;
            int steps=Mathf.RoundToInt(F/.197f);
            for(int i=1;i<=steps;i++){
                float k=(float)i/steps;
                B(stairs,$"Tread_{i:00}",P(stairX,F*k-.039f,-D-run*(1-k)-.14f),P(sw*2+.04f,.078f,run/steps+.05f),plank[i%3]);
            }
            for(int s=-1;s<=1;s+=2){
                float x=stairX+s*sw;
                string side=s<0?"Left":"Right";
                Rod(stairs,side+"_Stringer",P(x,.04f,-D-run-.1f),P(x,F+.016f,-D-.016f),.096f,post);
                Rod(stairs,side+"_Handrail",P(x,.81f,-D-run-.1f),P(x,F+.78f,-D),.049f,pole);
                for(int j=0;j<3;j++){
                    float z=-D-run*(1-j*.5f)-.05f,h=F*j*.5f;
                    Rod(stairs,side+"_Upright_"+(j+1),P(x,h,z),P(x,h+.84f,z),.044f,post);
                }
            }
            MakeRoof(roof);
            Transform logs=Group(props,"SeasoningWood");
            for(int i=0;i<4;i++)for(int j=0;j<6-i;j++){
                float x=stairX-aw+(j-(5-i)*.5f)*.247f,y=.144f+i*.218f;
                Rod(logs,$"Firewood_{i+1}_{j+1}",P(x,y,-D+.05f+R(.087f)),P(x+R(.05f),y,-D+1.77f+R(.22f)),.126f,i%2==0?dark:post);
            }
        }
        void MakeRoof(Transform parent){
            float lower=F+2.15f, shoulder=F+3.1f, upper=F+3.42f, ridge=F+4.48f;
            Transform low=Group(parent,"LowerApron");
            Transform high=Group(parent,"HippedCanopy");
            Transform vent=Group(parent,"VentilationGap");
            Transform dormer=Group(parent,"PeakGable");
            float cw=W-.99f,cd=D-1.07f;
            // Each shingle is an irregular, overlapping slab. Geometry is batched
            // within a single slope and timber shade, never across roof tiers.
            void Cover(Transform roof,string name,Func<float,float,V> surface,Func<float,float> width,int rows){
                Transform field=Group(roof,name);
                Form[] tile={new Form(),new Form(),new Form(),new Form()};
                Form backing=new Form();
                for(int row=0;row<rows;row++){
                    float a=(float)row/rows,b=(row+1f)/rows;
                    float w=width(a),ww=width(b);
                    // Follow the slight lift of the eave corners. One flat
                    // underlay across the span would pierce the lower courses.
                    for(int span=0;span<10;span++){
                        float u0=span*.1f,u1=(span+1)*.1f;
                        backing.Slab(surface(u0,a),surface(u1,a),surface(u1,b),surface(u0,b),V.down*.058f);
                    }
                    int cols=Mathf.Max(2,Mathf.RoundToInt((w+ww)/.242f));
                    float offset=(row%2)*.5f;
                    for(int i=0;i<cols+(row%2);i++){
                        float x0=Mathf.Max(0,(i-offset)/cols),x1=Mathf.Min(1,(i+1-offset)/cols);
                        float highY=.066f+R(.009f);
                        float start=Mathf.Max((row-.12f)/rows,0);
                        V p=surface(x0,start)+V.up*highY,q=surface(x1,start)+V.up*(highY+R(.008f));
                        V s=surface(x0,b)+V.up*.036f,t=surface(x1,b)+V.up*.036f;
                        p+=(s-p)*R(.11f);
                        q+=(t-q)*R(.11f);
                        int pick=rand.Next(9);
                        tile[pick<3?0:pick<6?1:pick<8?2:3].Slab(p,s,t,q,V.down*.038f);
                    }
                }
                backing.Add(field,"Underlay",interior);
                for(int j=0;j<4;j++) if(tile[j].p.Count>0)tile[j].Add(field,"SplitShakes_"+(j+1),shake[j]);
            }
            void Tier(Transform roof,float x0,float z0,float x1,float z1,float y0,float y1,int rows){
                for(int k=0;k<4;k++){
                    int s=k<2?-1:1;
                    bool fb=(k%2)==0;
                    string tag=new[]{"Front","West","Rear","East"}[k];
                    float Width(float v)=>Mathf.Lerp(fb?x0:z0,fb?x1:z1,v);
                    V Facet(float u,float v){
                        float h=2*u-1;
                        float a=h*Width(v),r=s*Mathf.Lerp(fb?z0:x0,fb?z1:x1,v);
                        float y=Mathf.Lerp(y0,y1,v)-.107f*Mathf.Sin(v*Mathf.PI)+.124f*(1-v)*Mathf.Pow(h,4);
                        return fb?P(a,y,r):P(r,y,a);
                    }
                    Cover(roof,tag,Facet,Width,rows);
                    Transform frame=Group(roof,tag+"_Structure");
                    Rod(frame,"EaveTimber",Facet(.02f,0)-V.up*.148f,Facet(.98f,0)-V.up*.148f,.086f,post);
                    for(int i=0;i<4;i++){
                        V a=Facet(i*.25f,0)-V.up*.062f,b=Facet((i+1)*.25f,0)-V.up*.062f;
                        Rod(frame,"BambooFascia_"+(i+1),a,b,.048f,pole);
                    }
                    int count=Mathf.CeilToInt(Width(0)*2/.75f);
                    for(int i=1;i<count;i++) {
                        float u=(float)i/count;
                        V a=Facet(u,0)-V.up*.11f,b=Facet(u,1)-V.up*.149f;
                        Rod(frame,$"Rafter_{i:00}",a+(a-b)*.049f,b,.069f,post);
                    }
                    if(fb)for(int i=0;i<2;i++){
                        for(int j=0;j<4;j++){
                            V a=Facet(i,.25f*j)+V.up*.069f,b=Facet(i,.25f*(j+1))+V.up*.069f;
                            Rod(frame,$"HipCap_{i+1}_{j+1}",a,b,.072f,shake[1]);
                        }
                    }
                }
            }
            Tier(low,W+1.38f,D+1.08f,cw,cd,lower,shoulder,11);
            Tier(high,cw+.57f,cd+.67f,1.76f,.04f,upper,ridge,14);
            B(vent,"Loft",P(0,(shoulder+upper)*.5f-.067f,0),P(2*cw-.44f,upper-shoulder+.23f,2*cd-.39f),interior);
            for(int k=-1;k<=1;k+=2){
                string edge=k<0?"Front":"Rear";
                for(int i=0;i<=9;i++){
                    float x=Mathf.Lerp(-cw+.15f,cw-.15f,i/9f);
                    Rod(vent,edge+"_Spacer_"+(i+1),P(x,shoulder-.13f,k*cd),P(x,upper+.113f,k*cd),.076f,post);
                }
                B(vent,edge+"_Tie",P(0,shoulder+.08f,k*cd),P(cw*2+.18f,.11f,.15f),dark);
                // A short pitched ridge roof, open below the peak.
                float peak=F+5.37f;
                V Gable(float u,float v)=>P(k*(1-v)*1.99f,Mathf.Lerp(ridge-.5f,peak,v),Mathf.Lerp(-1.89f,1.89f,u));
                Cover(dormer,k<0?"LeftSlope":"RightSlope",Gable,_=>1.89f,10);
                Form triangle=new Form();
                triangle.Slab(P(-1.91f,ridge-.58f,k*1.61f),P(-.014f,peak-.052f,k*1.61f),
                    P(.014f,peak-.052f,k*1.61f),P(1.91f,ridge-.58f,k*1.61f),P(0,0,-k*.142f));
                triangle.Add(dormer,edge+"_Recess",interior);
                for(int side=-1;side<=1;side+=2){
                    Rod(dormer,edge+"_Bargeboard_"+(side<0?"Left":"Right"),P(side*1.97f,ridge-.56f,k*1.86f),P(0,peak-.048f,k*1.86f),.099f,rail);
                }
            }
            Rod(dormer,"RoundedRidge",P(0,F+5.45f,-1.98f),P(0,F+5.45f,1.98f),.096f,shake[1]);
        }
    }
    public static GameObject House(){
        GameObject house=SD.Node("StiltHouse_Root");
        new Cabin().Make(house.transform);
        return house;
    }
    // Monument from the supplied frontal view. Coordinate stations follow the
    // chin, lips, nostrils, eye creases, brows and the hairline in that order.
    // The reverse, the neck and the thickness of the mantle are reconstructions.
    sealed class Carving
    {
        readonly Material stone=SD.Mat("Goddess_Limestone","#E9E4D9","stone",.17f);
        readonly Material pale=SD.Mat("Goddess_FreshCut","#F4EFE6","stone",.22f);
        readonly Material grey=SD.Mat("Goddess_Mantle","#B5B6B0","stone",.14f);
        readonly Material flake=SD.Mat("Goddess_Facet","#C9CBC3","stone",.16f);
        readonly Material groove=SD.Mat("Goddess_CarvedLine","#7B7872","stone",.12f);
        readonly Material recess=SD.Mat("Goddess_Incision","#433F3D","stone",.1f);
        readonly Material rock=SD.Mat("Goddess_Foundation","#9D9F91","stone",.14f);

        static float Bell(float t)=>Mathf.Exp(-t*t);
        static float Peak(float x,float y,float cx,float cy,float rx,float ry) => Bell((x-cx)/rx)*Bell((y-cy)/ry);
        // y, half width, facial depth
        readonly V[] faceProfile={
            P(.648f,.03f,.07f),P(.680f,.243f,.456f),P(.786f,.484f,.621f),
            P(.912f,.615f,.681f),P(1.13f,.736f,.726f),P(1.39f,.79f,.802f),
            P(1.62f,.844f,.85f),P(1.94f,.95f,.896f),P(2.15f,1.027f,.895f),
            P(2.48f,1.013f,.884f),P(2.77f,.951f,.902f),P(3.01f,.899f,.87f),
            P(3.21f,.815f,.809f),P(3.38f,.641f,.666f),P(3.485f,.339f,.491f),
            P(3.53f,.011f,.048f)
        };
        V Profile(float y){
            int i=1;
            while(i<faceProfile.Length-1 && faceProfile[i].x<y)i++;
            V a=faceProfile[i-1],b=faceProfile[i];
            return V.Lerp(a,b,Mathf.InverseLerp(a.x,b.x,y));
        }
        static float Centre(float y)=>-.362f-.162f*Bell((y-.88f)/.71f)+.175f*Bell((y-3.57f)/.38f);
        static float EyeY(float x)=>2.386f+.139f*(Mathf.Abs(x)-.43f);
        static float MouthY(float x)=>1.305f+.032f*Mathf.Pow(x/.44f,2);
        static float Relief(float x,float y){
            float a=Mathf.Abs(x);
            float h=.077f*Peak(a,y,.558f,2.031f,.331f,.252f);
            h-=.077f*Peak(a,y,.635f,1.588f,.217f,.343f);
            h+=.093f*Peak(x,y,0,.976f,.397f,.235f);
            h+=.069f*Peak(x,y,0,1.389f,.467f,.244f);
            h-=.027f*Peak(x,y,0,1.491f,.041f,.088f);
            // Orbital sockets and projecting brow ridges
            h-=.119f*Peak(a,y,.443f,EyeY(a),.355f,.147f);
            h+=.135f*Peak(a,y,.425f,2.599f+.086f*Bell((a-.498f)/.28f),.362f,.098f);
            h+=.052f*Peak(a,y,.152f,2.505f,.088f,.165f);
            // Nasal ridge, tip and alae are continuous with the cheeks.
            h+=.251f*Peak(x,y,0,2.067f,.119f,.454f)+.235f*Peak(x,y,0,1.79f,.115f,.145f);
            h+=.152f*Peak(a,y,.141f,1.755f,.078f,.102f);
            h-=.05f*Peak(a,y,.128f,1.683f,.051f,.039f);
            h-=.041f*Peak(x,y,0,1.634f,.163f,.035f);
            // Deliberate small changes of plane instead of perfect symmetry.
            return h+.003f*Mathf.Sin(x*23+y*13)*Mathf.Sin(y*18-x*12);
        }
        static float Section(float x,V q){
            float u=Mathf.Clamp01(Mathf.Abs(x)/q.y);
            return q.z*Mathf.Pow(Mathf.Max(0,1-Mathf.Pow(u,2.52f)),.49f);
        }
        float Front(float x,float y){
            V q=Profile(y);
            return Centre(y)-Section(x,q)-Relief(x,y);
        }
        void Incision(Transform parent,string name,Material mat,Func<float,Vector2> curve,Func<float,float> width,Func<float,float> height,float baseLevel=.004f){
            Form strip=new Form();
            strip.Patch(30,6,(u,v)=>{
                Vector2 c=curve(u);
                float x=c.x,y=c.y+(2*v-1)*width(u);
                return P(x,y,Front(x,y)-baseLevel-height(u)*Mathf.Sin(v*Mathf.PI));
            },_=>V.back,1.25f,.21f);
            strip.Add(parent,name,mat);
        }
        void MakeFace(Transform parent){
            Form portrait=new Form();
            portrait.Patch(140,115,(u,v)=>{
                float theta=Mathf.PI*(2*u-1),y=Mathf.Lerp(.648f,3.53f,v);
                V q=Profile(y);
                float x=q.y*Mathf.Sin(theta);
                if(v==0 || v==1) return P(0,y,Centre(y));
                float z=Mathf.Cos(theta)>0?Front(x,y):Centre(y)-q.z*Mathf.Cos(theta)-Relief(x,y)*Bell(Mathf.Cos(theta)*9);
                return P(x,y,z);
            },p=>P(p.x,0,p.z-Centre(p.y)),4.65f,2.95f);
            portrait.Add(parent,"Portrait",stone);
            Transform eyes=Group(parent,"Eyes");
            for(int k=-1;k<=1;k+=2){
                string side=k<0?"Left":"Right";
                float Arc(float t)=>Mathf.Sin(t*Mathf.PI);
                Vector2 Lid(float t,float dy){
                    float x=.16f+.578f*t;
                    return new Vector2(k*x,EyeY(x)+dy*Arc(t));
                }
                Incision(eyes,side+"_EyeCrease",recess,t=>Lid(t,.017f),t=>.029f*Arc(t)+.002f,t=>.002f);
                Incision(eyes,side+"_UpperLid",pale,t=>Lid(t,.086f),t=>.049f*Arc(t),t=>.062f*Arc(t));
                Incision(eyes,side+"_LowerLid",stone,t=>Lid(t,-.047f),t=>.039f*Arc(t),t=>.04f*Arc(t));
                Incision(eyes,side+"_LowerFold",groove,t=>Lid(t,-.096f),t=>.009f*Arc(t),t=>0);
                Incision(eyes,side+"_Brow",groove,t=>new Vector2(k*(.082f+.696f*t),2.499f+.116f*t+.106f*Arc(t)),t=>.023f*Arc(t)+.003f,t=>.012f*Arc(t));
                Incision(parent,side+"_Nostril",recess,t=>new Vector2(k*(.073f+.119f*t),1.679f+.024f*Arc(t)),t=>.019f*Arc(t),t=>.002f,.011f);
            }
            Transform mouth=Group(parent,"Mouth");
            float Half(float t)=>Mathf.Pow(Mathf.Clamp01(Mathf.Sin(t*Mathf.PI)),.76f);
            Vector2 Lip(float t,float off){
                float x=.879f*(t-.5f);
                return new Vector2(x,MouthY(x)+off*Half(t));
            }
            Incision(mouth,"MouthLine",recess,t=>Lip(t,0),t=>.013f*Half(t)+.002f,t=>.003f);
            Incision(mouth,"UpperLip",stone,t=>Lip(t,.053f-.022f*Bell((t-.5f)/.063f)),t=>.044f*Half(t),t=>.056f*Half(t));
            Incision(mouth,"LowerLip",pale,t=>Lip(t,-.084f),t=>.077f*Half(t),t=>.098f*Half(t));
            Incision(mouth,"LowerCut",groove,t=>Lip(t,-.164f),t=>.012f*Half(t),t=>.004f);
        }
        // Faceted headdress. Rings are lofted along the height of the stone,
        // with an angular central plane and two low projecting shoulders.
        static V[] Ring(float y,float x,float front,float rear){
            return new[]{
                P(-x*.30f,y,front),P(x*.30f,y,front),P(x*.62f,y,front+.112f*x),
                P(x*.95f,y,front+.32f*x),P(x,y,.37f*(front+rear)),P(x*.79f,y,rear*.89f),
                P(x*.37f,y,rear),P(-x*.37f,y,rear),P(-x*.79f,y,rear*.89f),
                P(-x,y,.37f*(front+rear)),P(-x*.95f,y,front+.32f*x),P(-x*.62f,y,front+.112f*x)};
        }
        static void Loft(Transform parent,string id,Material mat,params V[][] rings){
            Form form=new Form();
            for(int j=0;j<rings.Length-1;j++){
                V[] a=rings[j],b=rings[j+1];
                for(int i=0;i<a.Length;i++){
                    int n=(i+1)%a.Length;
                    V outward=V.Cross(V.up,a[n]-a[i]);
                    form.Q(a[i],a[n],b[n],b[i],outward);
                }
            }
            for(int side=0;side<2;side++){
                V[] a=rings[side*(rings.Length-1)];
                V ctr=P(0,a[0].y,(a[0].z+a[6].z)*.5f);
                for(int i=0;i<a.Length;i++)form.Q(ctr,a[i],a[(i+1)%a.Length],ctr,side==0?V.down:V.up);
            }
            form.Add(parent,id,mat);
        }
        public void Make(Transform root){
            Transform foot=Group(root,"Statue_Pedestal"),head=Group(root,"Statue_MainBody"),cap=Group(root,"Statue_HeadDecoration"),adorn=Group(root,"Statue_Accessories");
            Loft(foot,"LowerStone",rock,Ring(-.09f,2.69f,-1.03f,1.69f),Ring(.11f,2.674f,-1.032f,1.67f),Ring(.42f,2.485f,-.923f,1.59f),Ring(.53f,2.419f,-.873f,1.52f));
            Loft(foot,"Neck",flake,Ring(.015f,.717f,-1.048f,.341f),Ring(.41f,.651f,-1.021f,.328f),Ring(.94f,.653f,-.942f,.337f),Ring(1.23f,.701f,-.821f,.345f));
            Loft(cap,"Mantle",grey,Ring(.48f,2.367f,-.841f,1.50f),Ring(1.099f,2.316f,-.766f,1.44f),Ring(1.764f,1.95f,-.678f,1.324f),Ring(2.88f,1.504f,-.644f,1.206f),Ring(3.42f,1.297f,-.758f,1.109f),Ring(4.407f,.907f,-.474f,.924f),Ring(5.378f,.273f,.026f,.592f),Ring(5.56f,.118f,.194f,.421f),Ring(5.6f,.056f,.291f,.352f));
            Loft(cap,"CrownPlane",flake,Ring(3.331f,.518f,-.809f,.46f),Ring(3.462f,.46f,-.804f,.496f),Ring(4.421f,.303f,-.52f,.53f),Ring(5.397f,.093f,.013f,.438f),Ring(5.582f,.022f,.23f,.341f));
            for(int s=-1;s<=1;s+=2){
                string id=s<0?"Left":"Right";
                Transform side=Group(cap,id+"_Fold");
                Form fold=new Form();
                fold.Slab(P(s*.38f,3.45f,-.787f),P(s*.91f,3.89f,-.488f),P(s*2.36f,1.15f,.034f),P(s*1.38f,1.684f,-.604f),P(0,0,.32f));
                fold.Add(side,"OuterPlane",flake);
                Form seam=new Form();
                seam.Slab(P(s*.434f,3.47f,-.794f),P(s*.612f,3.49f,-.755f),P(s*1.855f,1.791f,-.346f),P(s*1.49f,1.991f,-.568f),P(0,0,.192f));
                seam.Add(side,"LeadingEdge",grey);
                Transform ear=Group(adorn,id+"_Ear");
                Rod(ear,"PendantStem",P(s*1.017f,2.165f,-.466f),P(s*1.101f,1.586f,-.792f),.115f,stone);
                Rod(ear,"Suspension",P(s*1.093f,1.655f,-.785f),P(s*1.151f,1.36f,-.748f),.084f,grey);
                V pivot=P(s*1.161f,1.329f,-.548f);
                SD.Beam(ear,"StoneDisc",pivot,pivot+V.back*.315f,.195f,stone,20,.174f);
                SD.Beam(ear,"Recess",pivot+V.back*.299f,pivot+V.back*.33f,.144f,groove,20,.136f);
                SD.Beam(ear,"RoundBoss",pivot+V.back*.325f,pivot+V.back*.39f,.115f,flake,20,.089f);
            }
            MakeFace(head);
        }
    }
    public static GameObject Statue(){
        GameObject root=SD.Node("GoddessStatue_Root");
        Transform model=Group(root.transform,"CarvedStone");
        model.localScale=V.one*(StatueHeight/5.6f);
        new Carving().Make(model);
        return root;
    }
}
