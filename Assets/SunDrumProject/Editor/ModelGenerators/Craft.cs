using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

// Edit dimensions in metres before regenerating a model. The prefab front is -Z.
// Textile patterns are sampled procedurally from the colour arrangements in 民族织物.png.
public static class Craft
{
    public const float RackWidth=3.12f, RackHeight=2.7f, HideThickness=.025f;
    public const float HollowRadius=.48f, ShellRadius=.67f;
    public static Dictionary<string,Func<GameObject>> Catalog() => new Dictionary<string,Func<GameObject>>
    {
        {"Mask",Mask}, {"HornSkull",Skull}, {"Costume",Costume}, {"Textile",Textile}, {"ShoulderBag",Bag}, {"WovenBasket",Basket},
        {"Ornament",Ornament}, {"BronzeBell",Bell}, {"BambooRice",BambooRice},
        {"StickyRice",StickyRice}, {"TeaLeaves",Tea}, {"BambooCup",Cup},
        {"Egg",Egg}, {"SmallKnife",Knife},
        {"HideDryingRack",Rack}, {"HideRoll",Roll}, {"RawLog",()=>Log(0)},
        {"HollowedLog",()=>Log(1)}, {"DrumShell",()=>Log(2)}, {"WoodMallet",Mallet},
        {"WoodChisel",Chisel}, {"WoodShavings",Shavings}, {"Offcuts",Offcuts}, {"Workbench",Bench}
    };

    const float tau=PI*2;
    static V P(float x=0,float y=0,float z=0)=>new V(x,y,z);
    static V Rad(float u)=>P(Sin(tau*u),0,-Cos(tau*u));
    static Material M(string key,string colour,string style="wood",float sheen=.22f,float metal=0) =>
        SD.Mat("Craft_"+key,colour,style,sheen,metal);
    static Material Rope=>M("Hemp","#E2BD79","fabric");
    static Material Leather=>M("BuffHide","#C67840","leather",.13f);
    static Material Flesh=>M("InnerHide","#E0B67C","leather");
    static Material Bark=>M("Bark","#714332","bark");
    static Material Oak=>M("Wood","#A56232");
    static Material LightWood=>M("Cut","#DD9951");
    static Material Bamboo=>M("Bamboo","#D5A34D");
    static Material Green=>M("Cane","#91882D");
    static Material Brown=>M("Burnished","#552F23");
    static Material Bronze=>M("Bronze","#EDAF49","metal",.44f,.57f);
    static Material Steel=>M("Steel","#A1ABA7","metal",.47f,.64f);
    static Material Rice=>M("Rice","#FFF1C3","plain");
    static Material Blue=>M("Indigo","#302168","fabric");
    static Material Red=>M("Ruby","#AF2440","fabric");
    static Material Ivory=>M("Cotton","#FFF0CB","fabric");
    static Material Ink=>M("Charcoal","#211D33","fabric");
    static Transform Root(string name)=>SD.Node(name+"_Root").transform;
    static Transform Group(Transform parent,string name,V pos=default)=>SD.Node(name,parent,pos).transform;
    static void Turn(Transform t,float x=0,float y=0,float z=0)=>t.localRotation=Quaternion.Euler(x,y,z);

    // Shared rectangular parametric surface. Vertices run from left to right at the front.
    static Transform Grid(Transform parent,string name,Material mat,int nx,int ny,Func<float,float,V> fn,
        bool both=false,bool flip=false,float repeat=1)
    {
        int m=(nx+1)*(ny+1), layers=both?2:1;
        var v=new V[m*layers]; var uv=new Vector2[v.Length];
        var tr=new int[nx*ny*6*layers];
        int k=0;
        for (int s=0;s<layers;s++)
        for (int j=0;j<=ny;j++)
        for (int i=0;i<=nx;i++)
        {
            float u=(float)i/nx,w=(float)j/ny;
            int p=s*m+j*(nx+1)+i;
            v[p]=fn(u,w);uv[p]=new Vector2(u*repeat,w);
            if(i==nx||j==ny)continue;
            int a=p+nx+1,b=p+1,c=a+1;
            if ((s==1)^flip) {int tmp=a;a=b;b=tmp;}
            tr[k++]=p;tr[k++]=a;tr[k++]=b;tr[k++]=b;tr[k++]=a;tr[k++]=c;
        }
        var mesh=new Mesh{name="SM_"+name,vertices=v,uv=uv,triangles=tr};
        mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
        return SD.Part(parent,name,mesh,mat).transform;
    }

    // Radius and elevation pairs, read from the base upwards. Return path makes the interior.
    static Transform Lathe(Transform p,string n,Material m,params float[] c)
    {
        int count=c.Length/2-1;
        return Grid(p,n,m,40,count,(u,v)=>{
            int k=2*RoundToInt(v*count);
            return Rad(u)*c[k]+P(0,c[k+1]);
        });
    }
    static Transform Oval(Transform p,string n,V centre,V radii,Material m,int seg=20)
    {
        var t=Grid(p,n,m,seg,Max(5,seg/2),(u,v)=>{
            float a=(v-.5f)*PI;
            return V.Scale(Rad(u)*Cos(a)+P(0,Sin(a)),radii);
        });
        t.localPosition=centre;return t;
    }
    static Transform Ring(Transform p,string n,V centre,float r,float size,Material m)
    {
        var t=Grid(p,n,m,36,8,(u,v)=>Rad(u)*(r+size*Cos(tau*v))+P(0,size*Sin(tau*v)));
        t.localPosition=centre;return t;
    }
    static Transform Cord(Transform p,string n,Material m,float radius,int steps,Func<float,V> path)
    {
        return Grid(p,n,m,8,steps,(u,v)=>{
            V tangent=(path(Min(v+.002f,1))-path(Max(v-.002f,0))).normalized;
            V right=V.Cross(V.forward,tangent);
            if(right.sqrMagnitude<.001f)right=V.Cross(V.up,tangent);
            right.Normalize();
            return path(v)+radius*(right*Sin(u*tau)+V.Cross(tangent,right)*Cos(u*tau));
        });
    }

    // Dedicated editable textile assets. Preserve existing maps and manually assigned materials.
    static Material Weave(string key)
    {
        var mat=M(key,"#FFFFFF","plain",.12f);
        if(mat.GetTexture("_BaseMap")!=null)return mat;
        string folder="Assets/SunDrumProject/Textures/CulturalObjects";
        string path=folder+"/T_"+key+".png";
        if(!File.Exists(path))
        {
            SD.Dir(folder);
            var tex=new Texture2D(512,512,TextureFormat.RGB24,false);
            Color[] colors=new Color[16];
            string[] hex={"F8E8CB","951831","213644","E5474A","224F89","DC8A23","309963","EC81AD",
                "4AB4BC","63306B","4E1D31","EDB960","F8DC89","B9773C","742F24","381E37"};
            for(int i=0;i<hex.Length;i++)ColorUtility.TryParseHtmlString("#"+hex[i],out colors[i]);
            int[] stripes={1,3,3,3,5,1,0,2,2,0,0,0,7,7,6,6,6,6,5,0,10,10,0,0,0,1,0,0,3,4,8,1};
            int[] diamonds={3,8,6,7,4,5};
            Color[] pixels=new Color[512*512];
            for(int y=0;y<512;y++)
            for(int x=0;x<512;x++)
            {
                float u=x/512f,v=y/512f;int k=0;
                if(key=="Brocade"||key=="Collar")
                {
                    float a=key=="Collar"?u:(u-.5f)*3.1f+.5f;
                    if(a>=0&&a<1)
                    {
                        float h=key=="Collar"?v*4:v*6;
                        float d=Abs(2*a-1)+Abs(2*Repeat(h,1)-1);
                        k=diamonds[(int)h%6];
                        if(d<.49f)k=diamonds[((int)h+2)%6];
                        if(d>.69f&&d<.89f||d>1.07f&&d<1.22f||d<.18f)k=0;
                        if(Abs(1-d)<.095f)k=2;
                        if(a<.06f||a>.94f)k=1;
                    } else k=stripes[(x/5)%32];
                }
                if(key=="Bag"||key=="Band")
                {
                    float edge=Min(u,1-u);
                    if(edge<.13f) k=stripes[(int)(edge*156)];
                    else if(v>.78f)k=stripes[(int)((v-.78f)*124)];
                    else if(Abs(v-.32f)<.004f||Abs(v-.51f)<.005f)k=6;
                    else if(Abs(v-.39f)<.018f||Abs(v-.62f)<.014f||Abs(v-.15f)<.018f)k=1;
                    else if(Abs(u-.5f)<.015f||Abs(u-.25f)<.009f||Abs(u-.75f)<.009f)k=1;
                    if(key=="Band") k=Abs(u-.5f)>.37f?stripes[x/4%32]:0;
                }
                if(key=="Skirt")
                {
                    k=v>.6f||v<.18f?stripes[(y/5)%32]:15;
                    if(y>228&&y<259)k=y%18<5?11:1;
                }
                if(key=="Basket")k=(x/16+y/16)%2==0?13:11;
                Color c=colors[k];
                if(key=="Basket") c*=.60f+.40f*Sin(PI*(((x/16+y/16)%2==0?x:y)%16+.5f)/16f);
                else c*=.92f+.05f*Cos(PI*x)+.065f*Cos(PI*y*.5f+PI*(x%2));
                c.a=1;pixels[y*512+x]=c;
            }
            tex.SetPixels(pixels);tex.Apply(); File.WriteAllBytes(path,tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
        }
        mat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(path));
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static GameObject Textile()
    {
        var p=Root("Textile");
        V Fold(float u,float v)=>P((u-.5f)*1.24f+.035f*Sin(tau*v), .14f+v*1.55f+.031f*Cos(u*tau),
            (.061f+.044f*v)*Sin(u*tau*4+1.1f*v)+.059f*Sin(v*PI)+.015f*Cos(29*u+v));
        Grid(p,"Brocade_Cloth",Weave("Brocade"),80,26,Fold,true);
        var f=Group(p,"Cotton_Fringe");var c=Ivory;var red=Red;
        for(int i=0;i<=52;i++)
        {
            V a=Fold(i/52f,0);
            SD.Beam(f,"Thread_"+i,a,a+P(.016f*Sin(i),-.11f+.01f*Sin(i*4),.016f),.009f,
                i%4==0?red:c,6,.005f);
        }
        return p.gameObject;
    }

    static GameObject Costume()
    {
        var p=Root("Costume");
        Grid(p,"Striped_Skirt",Weave("Skirt"),88,16,(u,v)=>{
            V q=Rad(u)*(.32f-v*.125f+.01f*Cos(20*u*tau));
            return P(q.x,v*.49f+.01f*(1+Sin(u*11*tau)),q.z*.72f);
        },true);
        var shirt=Lathe(p,"Vest",Blue,.22f,.44f,.194f,.58f,.25f,.82f,.275f,.918f,.269f,.963f,.112f,1.02f,.099f,1.01f,.098f,.96f);
        shirt.localScale=P(1,1,.708f);
        var bodice=Lathe(p,"Dark_Bodice",Ink,.218f,.458f,.225f,.49f,.207f,.575f,.245f,.747f,.247f,.76f);
        bodice.localScale=P(1,1,.74f);
        var belt=Lathe(p,"Belt",Red,.231f,.45f,.235f,.48f,.223f,.524f);
        belt.localScale=P(1,1,.76f);
        var trim=Weave("Collar");var lit=M("Azure","#4189CA","fabric");
        Grid(p,"Chest_Embroidery",trim,18,10,(u,v)=>P((u-.5f)*.233f,.567f+.226f*v,
            -.159f-.037f*v+.018f*Pow((u-.5f)*2,2)),true);
        foreach(int s in new[]{-1,1})
        {
            string side=s<0?"Left":"Right";
            var arm=Group(p,side+"_Sleeve",P(s*.224f,.921f));
            Turn(arm,0,0,-s*124);
            Lathe(arm,"Full_Sleeve",lit,.079f,-.03f,.122f,.1f,.111f,.208f,.119f,.286f,.094f,.333f,.078f,.48f,.074f,.565f,.069f,.57f,.069f,.525f);
            Lathe(arm,"Shoulder",Blue,.055f,-.087f,.124f,-.033f,.132f,.067f,.124f,.119f);
            Lathe(arm,"Edging",Red,.131f,.082f,.13f,.116f);
            Ring(arm,"Trim",P(0,.091f),.131f,.006f,Rope);
            Grid(arm,"Embroidered_Cuff",trim,36,6,(u,v)=>Rad(u)*(.099f-.016f*v)+P(0,.338f+v*.225f),true,false,6);
            Ring(arm,"Wrist_Trim",P(0,.563f),.083f,.008f,Red);
            Grid(p,side+"_Collar",trim,8,24,(u,v)=>{
                float x=.094f+.042f*Sin(v*PI)+(u-.5f)*.072f;
                return P(s*x,.737f+v*.278f,-.173f+.09f*v*v+.018f*u);
            },true);
        }
        var hat=Group(p,"Pointed_Headdress",P(0,1.046f));
        Lathe(hat,"Ivory_Hood",Ivory,.148f,.013f,.164f,0,.158f,.065f,.119f,.183f,.024f,.326f,0,.341f);
        Lathe(hat,"Embroidered_Brim",Red,.166f,.005f,.166f,.032f,.158f,.076f);
        Ring(hat,"Band",P(0,.05f),.164f,.006f,Ivory);
        Ring(hat,"Piping",P(0,.104f),.147f,.005f,Red);
        return p.gameObject;
    }

    static GameObject Bag()
    {
        var p=Root("ShoulderBag");
        SD.Box(p,"Soft_Bag",P(0,.222f),P(.61f,.44f,.169f),Ivory,.057f);
        Grid(p,"Woven_Panel",Weave("Bag"),32,20,(u,v)=>P(.592f*(u-.5f),.014f+.423f*v,
            -.09f-.029f*Sin(PI*v)*Sin(PI*u)-.004f*Sin(31*u)),true);
        Grid(p,"Cotton_Strap",Weave("Band"),12,80,(u,v)=>{
            float a=v*PI;
            return P(-.265f*Cos(a),.391f+.706f*Sin(a),.114f*(u-.5f)+.039f*Sin(2*a));
        },true);
        foreach(int s in new[]{-1,1})
            SD.Beam(p,s<0?"Left_Binding":"Right_Binding",P(s*.296f,.024f,-.086f),P(s*.296f,.442f,-.09f),.012f,Red);
        return p.gameObject;
    }

    static GameObject Basket()
    {
        var p=Root("WovenBasket");
        var mat=Weave("Basket");
        Grid(p,"Woven_Reeds",mat,64,14,(u,v)=>Rad(u)*(.194f+.113f*v+.012f*Sin(v*PI))+P(0,.019f+.416f*v),true,false,1.5f);
        Lathe(p,"Base",Bamboo,0,0,.191f,0,.201f,.018f,.201f,.032f,0,.033f);
        for(int j=0;j<3;j++)Ring(p,"Rim_"+j,P(0,.423f+j*.012f),.308f,.009f,j==1?Brown:Bamboo);
        for(int i=0;i<16;i++)
        {
            float u=i/16f;
            Cord(p,"Reed_"+i,Bamboo,.006f,10,t=>Rad(u)*(.194f+.113f*t+.012f*Sin(t*PI))+P(0,.019f+.417f*t));
        }
        Cord(p,"Bamboo_Handle",Bamboo,.018f,40,v=>P(.306f*Cos(PI*v),.423f+.36f*Sin(PI*v)));
        return p.gameObject;
    }

    static GameObject Ornament()
    {
        var p=Root("Ornament");
        // Round embroidered appliqué on the lower right of 民族织物.png
        Oval(p,"Backing",P(0,.28f),P(.28f,.28f,.039f),Blue);
        var a=Group(p,"Threadwork",P(0,.28f,-.032f));Turn(a,-90);
        var colors=new[]{Ivory,Bronze,Red,M("Turquoise","#54BFAC","fabric")};
        for(int i=0;i<4;i++) Ring(a,"Binding_"+i,P(0,.003f),.084f+i*.055f,.014f,i%2==0?Red:Bronze);
        for(int i=0;i<24;i++)Oval(a,"Bead_"+i,Rad(i/24f)*.22f+P(0,.013f),P(.023f,.02f,.024f),colors[i%4],10);
        Oval(a,"Medallion",P(0,.021f),P(.059f,.036f,.059f),Bronze);
        return p.gameObject;
    }

    static GameObject Bell()
    {
        var p=Root("BronzeBell");
        Lathe(p,"Cast_Bronze",Bronze,.166f,.048f,.19f,.043f,.191f,.061f,.152f,.108f,.118f,.311f,
            .1f,.353f,.056f,.38f,0,.388f,0,.368f,.071f,.346f,.099f,.312f,.129f,.111f,.166f,.048f);
        Ring(p,"Lip",P(0,.081f),.17f,.009f,Bronze);
        var loop=Ring(p,"Suspension",P(0,.438f),.067f,.017f,Bronze);Turn(loop,-90);
        SD.Beam(p,"Clapper_Pin",P(0,.076f),P(0,.365f),.009f,Brown);
        Oval(p,"Clapper",P(0,.05f),P(.044f,.05f,.044f),Brown);
        return p.gameObject;
    }

    static void Grains(Transform p,V centre,V radius,int count)
    {
        var shape=new SD.Shape();
        // A single mesh for the grains, separate from the bamboo vessel and rice mass.
        var rng=new System.Random(251);
        for(int i=0;i<count;i++)
        {
            float t=i*2.399963f;
            float r=Sqrt((i+.5f)/count);
            V a=centre+V.Scale(P(Cos(t)*r,Sqrt(1-r*r),Sin(t)*r),radius);
            Quaternion q=Quaternion.Euler(0,(float)rng.NextDouble()*180,0);
            for(int row=0;row<=4;row++)
            for(int side=0;side<=6;side++)
            {
                float lat=PI*(row/4f-.5f);
                V z=Rad(side/6f)*Cos(lat)+P(0,Sin(lat));
                int k=shape.V(a+q*V.Scale(z,P(.016f,.009f,.008f)),side/6f,row/4f);
                if(side*row!=0)shape.Q(k-8,k-1,k,k-7);
            }
        }
        SD.Part(p,"Rice_Grains",shape.Done("Rice_Grains"),Rice);
    }
    static GameObject BambooRice()
    {
        var p=Root("BambooRice");
        // Lengthwise open bamboo tube, two real cross-sections and pith.
        V Shell(float u,float v,float r)
        {
            float a=(v-.5f)*PI*1.14f;
            return P(.66f*(u-.5f),.164f-r*Cos(a),-r*Sin(a));
        }
        Grid(p,"Outer_Skin",Green,10,26,(u,v)=>Shell(u,v,.157f));
        Grid(p,"Pith",Bamboo,10,26,(u,v)=>Shell(u,v,.138f),false,true);
        foreach(int s in new[]{0,1})
        {
            Grid(p,"Rim_"+s,Bamboo,1,26,(u,v)=>Shell(s,v,.138f+u*.019f),true);
            Grid(p,"Node_"+s,Bamboo,4,26,(u,v)=>Shell(.065f+.87f*s+.021f*(u-.5f),v,.157f+.009f*Sin(PI*u)));
            Grid(p,"Lip_"+s,Bamboo,10,1,(u,v)=>Shell(u,s,.138f+v*.019f),true);
        }
        V a=P(0,.145f),r=P(.319f,.128f,.13f);
        Oval(p,"Rice",a,r,Rice,30);
        Grains(p,a,r,212);
        return p.gameObject;
    }
    static GameObject StickyRice()
    {
        var p=Root("StickyRice");
        Lathe(p,"Shallow_Bowl",Brown,0,0,.129f,0,.132f,.017f,.203f,.048f,.238f,.099f,.24f,.11f,.222f,.11f,.212f,.092f,.16f,.05f,0,.046f);
        Ring(p,"Rim",P(0,.105f),.23f,.011f,Bamboo);
        V a=P(0,.103f),r=P(.204f,.105f,.204f);
        Oval(p,"Rice",a,r,Rice,34);
        Grains(p,a,r,264);
        return p.gameObject;
    }
    static GameObject Cup()
    {
        var p=Root("BambooCup");
        Lathe(p,"Bamboo_Outer",Green,0,0,.128f,0,.132f,.006f,.133f,.028f,.124f,.045f,.117f,.228f,.122f,.47f,.12f,.477f,.105f,.478f);
        Lathe(p,"Hollow",Bamboo,.121f,.476f,.117f,.482f,.104f,.482f,.102f,.475f,.098f,.045f,0,.044f);
        Ring(p,"Knuckle",P(0,.042f),.127f,.007f,Bamboo);
        for(int i=0;i<3;i++)Ring(p,"Hemp_Tie_"+i,P(0,.354f+.014f*i),.122f,.007f,Rope);
        return p.gameObject;
    }
    static GameObject Tea()
    {
        var p=Root("TeaLeaves");
        Lathe(p,"Bamboo_Tray",Weave("Basket"),0,0,.19f,0,.243f,.032f,.26f,.074f,.241f,.075f,.203f,.025f,0,.024f);
        Ring(p,"Braided_Rim",P(0,.074f),.25f,.012f,Bamboo);
        var green=new[]{M("TeaDark","#314D1D","plain"),M("TeaLight","#9DA02A","plain"),M("TeaLeaf","#557727","plain")};
        var rng=new System.Random(41);
        for(int c=0;c<3;c++)
        {
            var g=new SD.Shape();
            for(int i=0;i<94;i++)
            {
                float a=(float)rng.NextDouble()*tau;
                float d=Sqrt((float)rng.NextDouble());
                V centre=P(.187f*d*Sin(a),.048f+.074f*(1-d*d)*(float)rng.NextDouble(),.187f*d*Cos(a));
                Quaternion rot=Quaternion.Euler(-22f+40f*(float)rng.NextDouble(),360f*(float)rng.NextDouble(),0);
                for(int face=0;face<2;face++)
                for(int j=0;j<7;j++)
                for(int k=0;k<3;k++)
                {
                    float t=j/6f;
                    int f=g.V(centre+rot*P((k-1)*.014f*Sin(t*PI),.016f*Sin(PI*t)+Abs(k-1)*.006f,.094f*(t-.5f)),k/2f,t);
                    if(j*k==0)continue;
                    if(face==0)g.Q(f-4,f-1,f,f-3);else g.Q(f-4,f-3,f,f-1);
                }
            }
            SD.Part(p,"Dry_Tea_"+c,g.Done("Tea"),green[c]);
        }
        return p.gameObject;
    }
    static GameObject Egg()
    {
        var p=Root("Egg");
        Grid(p,"Eggshell",M("Eggshell","#FFE1AC","leather"),32,24,(u,v)=>
            Rad(u)*(.099f*Sin(v*PI)*(1.13f-.28f*v))+P(0,.14f*(1-Cos(v*PI))));
        return p.gameObject;
    }
    static GameObject Knife()
    {
        var p=Root("SmallKnife");
        // Wooden sheath for the story prop.
        var h=Group(p,"Handle",P(-.296f,.066f));Turn(h,0,0,-90);
        Lathe(h,"Grip",Brown,0,0,.049f,.008f,.053f,.025f,.043f,.046f,.039f,.162f,.051f,.19f,.052f,.208f,0,.208f);
        Lathe(h,"Sheath",Oak,.06f,.202f,.061f,.236f,.056f,.41f,.046f,.552f,.02f,.589f,0,.6f).localScale=P(1,1,.61f);
        Ring(h,"Binding",P(0,.197f),.053f,.009f,Bronze);
        for(int i=0;i<4;i++)Ring(h,"Cord_"+i,P(0,.252f+.011f*i),.061f,.005f,Rope).localScale=P(1,1,.62f);
        return p.gameObject;
    }

    static GameObject Rack()
    {
        var p=Root("HideDryingRack");
        float span=RackWidth*.5f, h=RackHeight, low=.29f,high=h-.17f;
        var braces=Group(p,"Rack_Reinforcement");
        foreach(int s in new[]{-1,1})
        {
            V b=P(s*span,0,0);
            SD.Beam(p,s<0?"Rack_LeftSupport":"Rack_RightSupport",b,b+P(0,h),.094f,Bark,16,.073f);
            SD.Beam(braces,"Foot_"+s,b+P(0,.085f,-.69f),b+P(0,.085f,.69f),.085f,Oak);
            for(int j=0;j<2;j++)
                SD.Beam(braces,"Brace_"+s+"_"+j,b+P(0,.11f,(j-.5f)*1.19f),b+P(0,.967f),.048f,Oak);
        }
        foreach(float y in new[]{low,high})
        {
            SD.Beam(p,y==low?"Rack_BottomBeam":"Rack_TopBeam",P(-span-.128f,y,.066f),P(span+.128f,y,.066f),.074f,Oak,16,.067f);
            foreach(int s in new[]{-1,1})
            {
                var join=Group(braces,(y==low?"Lower_":"Upper_")+s,P(span*s,y,.026f));Turn(join,0,0,42);
                for(int k=-2;k<=2;k++)
                    Ring(join,"Lashing_"+(k+2),P(0,k*.019f),.142f,.011f,Rope).localScale=P(1,1,.93f);
            }
        }
        // Smooth perimeter sampled through tension points. Generic hide dimensions, not a reconstruction.
        Vector2[] knots={
            new Vector2(0,-.79f),new Vector2(-.24f,-.76f),new Vector2(-.55f,-.65f),new Vector2(-.82f,-.69f),
            new Vector2(-.92f,-.83f),new Vector2(-.98f,-.78f),new Vector2(-.88f,-.52f),new Vector2(-.76f,-.28f),
            new Vector2(-.74f,.02f),new Vector2(-.788f,.33f),new Vector2(-.93f,.61f),new Vector2(-.96f,.77f),
            new Vector2(-.846f,.836f),new Vector2(-.69f,.64f),new Vector2(-.44f,.576f),new Vector2(-.283f,.673f),
            new Vector2(-.184f,.854f),new Vector2(0,.876f),new Vector2(.161f,.82f),new Vector2(.287f,.671f),
            new Vector2(.493f,.617f),new Vector2(.731f,.693f),new Vector2(.89f,.824f),new Vector2(.965f,.747f),
            new Vector2(.856f,.493f),new Vector2(.749f,.244f),new Vector2(.715f,-.04f),new Vector2(.771f,-.298f),
            new Vector2(.904f,-.555f),new Vector2(.961f,-.749f),new Vector2(.862f,-.821f),new Vector2(.683f,-.677f),
            new Vector2(.462f,-.637f),new Vector2(.233f,-.727f)};
        int count=knots.Length;
        V HidePoint(float u,float v)
        {
            float a=u*count;int i=FloorToInt(a);float t=a-i;
            Vector2 l=knots[(i-1+count)%count],b=knots[i%count],c=knots[(i+1)%count],r=knots[(i+2)%count];
            Vector2 q=.5f*(2*b+(c-l)*t+(2*l-5*b+4*c-r)*t*t+(3*b-l-3*c+r)*t*t*t);
            float x=q.x*span*.882f*v, y=q.y*(high-low)*.5f*v;
            float z=.077f*(1-v*v)+.021f*Sin(5*x+y*3)+.017f*Sin(11*x-4*y)*v+.024f*Cos(tau*u*18)*Pow(v,5);
            return P(x,y,z);
        }
        var hide=Group(p,"Hide",P(0,(low+high)*.5f,-.023f));
        Grid(hide,"Grain",Leather,count*5,16,HidePoint);
        Grid(hide,"Flesh",Flesh,count*5,16,(u,v)=>HidePoint(u,v)+P(0,0,HideThickness),false,true);
        Grid(hide,"Cut_Edge",Flesh,count*5,1,(u,v)=>HidePoint(u,1)+P(0,0,HideThickness*v),true);
        var ropes=Group(p,"Ropes");
        int idx=0;
        for(int k=0;k<count;k++)
        {
            if(k==3||k==6||k==10||k==13||k==16||k==18||k==21||k==24||k==28||k==31)continue;
            V a=hide.localPosition+HidePoint((float)k/count,.967f);
            bool side=k>=5&&k<=11||k>=23&&k<=29;
            V b=side?P(Sign(a.x)*span,a.y,0):P(a.x,a.y>hide.localPosition.y?high:low,.066f);
            string n=(++idx).ToString("00");
            SD.Beam(ropes,"Tie_"+n,a-P(0,0,.025f),b,.011f,Rope,8);
            SD.Beam(ropes,"Return_"+n,a+P(0,0,HideThickness+.013f),b+P(.022f,.016f,.02f),.009f,Rope,8);
            Oval(ropes,"Knot_"+n,a-P(0,0,.013f),P(.027f,.023f,.024f),Rope,10);
            Turn(Ring(ropes,"Wrap_"+n,b,side?.092f:.078f,.011f,Rope),0,0,side?0:90);
        }
        return p.gameObject;
    }
    static GameObject Roll()
    {
        var p=Root("HideRoll");
        var a=Group(p,"Rolled_Hide",P(-.661f,.258f));Turn(a,0,0,-90);
        V Spiral(float t,float v,float r)=>Rad(t*6f)*(.065f+t*.175f+.005f*Sin(t*tau*4+v*4)+r)+P(0,1.32f*v+.018f*Sin(t*77+v));
        Grid(a,"Leather",Leather,160,14,(u,v)=>Spiral(u,v,0));
        Grid(a,"Inner",Flesh,160,14,(u,v)=>Spiral(u,v,-.027f),false,true);
        foreach(int j in new[]{0,1})
        {
            Grid(a,"Edge_"+j,Flesh,160,1,(u,v)=>Spiral(u,j,-v*.027f),true);
            Grid(a,"Tail_"+j,Flesh,1,14,(u,v)=>Spiral(j,v,-u*.027f),true);
            Ring(a,"Tie_"+j,P(0,.292f+j*.742f),.235f,.017f,Rope);
        }
        return p.gameObject;
    }

    // 0 is whole timber, 1 rough hollow log and 2 the turned double-ended drum blank.
    static GameObject Log(int stage)
    {
        bool whole=stage==0, smooth=stage==2;
        var p=Root(whole?"RawLog":smooth?"DrumShell":"HollowedLog");
        float height=whole?2.35f:smooth?1.16f:1.34f;
        float radius=whole?.5f:smooth?ShellRadius:.665f;
        float aperture=whole?0:smooth?radius-.123f:Min(radius-.12f,HollowRadius);
        var t=Group(p,"Timber");
        if(whole){t.localPosition=P(-1.175f,.513f);Turn(t,0,0,-90);}
        float Profile(float u,float v)
        {
            float a=u*tau;
            if(smooth)return radius-.067f*Pow(2*v-1,2);
            return radius+.019f*Sin(3*a+v)+.011f*Sin(11*a-v*2)+.012f*Sin(23*a-.6f*v)+.023f*(.5f-v);
        }
        float Bore(float u,float v)=>aperture+(smooth?.048f*Sin(v*PI):.009f*Sin(u*tau*12f+v*4)+.011f*Sin(4*u*tau-v));
        float End(float u,float v)=>height*v+(smooth?0:v*(.008f*Sin(u*tau*7)+.007f*Sin(u*tau*9)));
        V Outer(float u,float v)=>Rad(u)*Profile(u,v)+P(0,End(u,v));
        V Inner(float u,float v)=>Rad(u)*Bore(u,v)+P(0,End(u,v));
        var surface=Grid(t,smooth?"Turned_Shell":"Rough_Bark",smooth?Oak:Bark,96,18,Outer);
        // Align timber grain with the axis of the log.
        var mesh=surface.GetComponent<MeshFilter>().sharedMesh;
        var uv=mesh.uv;for(int k=0;k<uv.Length;k++)uv[k]=new Vector2(uv[k].y,uv[k].x);
        mesh.uv=uv;mesh.RecalculateTangents();
        if(!whole)Grid(t,"Hollow_Interior",smooth?LightWood:Brown,96,18,Inner,false,true);
        foreach(int j in new[]{0,1})
        {
            V Face(float u,float v)
            {
                var a=Outer(u,j);var b=whole?P(0,j*height):Inner(u,j);
                return V.Lerp(a,b,v);
            }
            Grid(t,j==0?"Base_Cut":"Top_Cut",LightWood,96,6,Face,false,j==0);
            for(int k=1;k<(whole?8:3);k++)
            {
                float v0=k/(whole?8f:3f);
                Grid(t,"Growth_Ring_"+j+"_"+k,Oak,96,1,(u,v)=>
                    Face(u,v0+.018f*v+.009f*Sin(tau*3*u+k))+P(0,j==0?-.0015f:.0015f),false,j==0);
            }
            if(smooth)Ring(t,"Rounded_Lip_"+j,P(0,.022f+j*(height-.044f)),radius-.065f,.012f,LightWood);
        }
        if(!smooth)
        {
            var bark=Group(t,"Bark_Details");var dark=Brown;
            for(int k=0;k<26;k++)
            {
                float a=k/26f;float start=.054f+.17f*(.5f+.5f*Sin(123*k));
                float len=.66f+.095f*Cos(17*k);
                Grid(bark,"Bark_Ridge_"+k,dark,4,12,(u,v)=>{
                    float x=a+.007f*(u-.5f)*Sin(PI*v)+.003f*Sin(7*v+k);
                    return Outer(x,start+len*v)+Rad(x)*(.004f+.008f*Sin(u*PI));
                });
            }
        }
        else
        {
            var pins=Group(t,"Peg_Marks");
            for(int i=0;i<16;i++)
            foreach(int j in new[]{0,1})
            {
                float f=i/16f;
                V z=Outer(f,.09f+.82f*j);
                SD.Beam(pins,"Bore_Mark_"+j+"_"+i,z-Rad(f)*.011f,z+Rad(f)*.001f,.021f,Brown,12);
            }
        }
        return p.gameObject;
    }
    static GameObject Mallet()
    {
        var p=Root("WoodMallet");
        var shaft=Group(p,"Shaft",P(-.35f,.105f));Turn(shaft,0,0,-90);
        Lathe(shaft,"Handle",Oak,0,0,.041f,.006f,.047f,.024f,.039f,.109f,.027f,.39f,.033f,.641f,.035f,.674f,0,.676f);
        var head=Group(p,"Head",P(.265f,.106f,-.155f));Turn(head,90);
        Lathe(head,"Mallet_Head",LightWood,0,0,.083f,0,.092f,.01f,.106f,.142f,.093f,.299f,.082f,.31f,0,.31f);
        for(int j=0;j<2;j++)Ring(head,"Bound_End_"+j,P(0,.044f+j*.222f),.097f,.007f,Brown);
        return p.gameObject;
    }
    static GameObject Chisel()
    {
        var p=Root("WoodChisel");
        var shaft=Group(p,"Handle",P(-.31f,.049f));Turn(shaft,0,0,-90);
        Lathe(shaft,"Wooden_Grip",LightWood,0,0,.04f,.003f,.046f,.026f,.044f,.106f,.036f,.23f,.032f,.269f,0,.276f);
        Lathe(shaft,"Ferrule",Steel,.035f,.24f,.038f,.243f,.038f,.274f,.03f,.279f,.013f,.28f);
        SD.Box(shaft,"Shank",P(0,.444f),P(.021f,.352f,.053f),Steel,.004f);
        return p.gameObject;
    }
    static GameObject Shavings()
    {
        var p=Root("WoodShavings");
        var rng=new System.Random(47);
        float R()=>(float)rng.NextDouble();
        for(int i=0;i<30;i++)
        {
            float a=tau*R(),r=Sqrt(R());
            float len=1.2f+R();
            var shaving=Grid(p,"Curl_"+i,i%4==0?Oak:LightWood,3,30,(u,v)=>
            {
                var point=Rad(v*len)*(.013f+.035f*v)+P(0,v*.053f+.032f*u);
                return point;
            },true);
            shaving.localPosition=P(.48f*r*Cos(a),.042f+.032f*(1-r),.26f*r*Sin(a));
            Turn(shaving,90,360f*R());
        }
        return p.gameObject;
    }
    static GameObject Offcuts()
    {
        var p=Root("Offcuts");
        int n=0;
        for(int k=0;k<3;k++)
        for(int j=0;j<3-k;j++)
        {
            float y=.076f+.131f*k;
            V z=P(.074f*Sin(n*11),y,(j-(2-k)*.5f)*.183f);
            float l=.71f+.089f*Sin(17*n);
            SD.Beam(p,"Strip_"+(++n),z-P(l),z+P(l),.083f,k==0?Bark:Oak,9,.076f);
        }
        return p.gameObject;
    }
    static GameObject Bench()
    {
        var p=Root("Workbench");
        var frame=Group(p,"Frame");
        foreach(int s in new[]{-1,1})
        {
            V a=P(.624f*s);
            foreach(int j in new[]{-1,1})
                SD.Beam(frame,"Trestle_"+s+"_"+j,a+P(0,0,.314f*j),a+P(0,.638f,.187f*j),.067f,Bark,12,.056f);
            SD.Box(frame,"Crossbar_"+s,a+P(0,.603f),P(.148f,.144f,.789f),Oak);
            SD.Box(frame,"Brace_"+s,a+P(0,.219f),P(.09f,.101f,.643f),Oak);
        }
        SD.Beam(frame,"Stretcher",P(-.81f,.275f),P(.81f,.275f),.056f,Brown);
        var top=Group(p,"Work_Surface");
        for(int k=0;k<4;k++)
        {
            float z=.214f*(k-1.5f);
            SD.Box(top,"Plank_"+k,P(.009f*Sin(k),.7125f,z),P(1.845f,.075f,.21f),k==2?LightWood:Oak,.009f);
            foreach(int j in new[]{-1,1})
                SD.Beam(top,"Peg_"+j+"_"+k,P(.624f*j,.726f,z),P(.624f*j,.751f,z),.014f,Brown);
        }
        return p.gameObject;
    }

    // Silhouette studies after 面具、羊头、部分万神柱.png. The hidden back and
    // fine engraving remain approximate. No additional ritual symbols are inferred.
    static GameObject Mask()
    {
        var p=Root("Mask");
        var lacquer=M("Crimson","#AE2524","wood",.32f);
        var shadow=M("MaskInset","#260F14","plain");
        var gold=M("Gilt","#E0A34E","metal",.33f,.4f);
        var plume=M("Plume","#174963","fabric");
        var clay=M("CrownRed","#87231A");
        float Size(float v)=>.108f+.129f*Sin(v*PI*.65f);
        float Z(float x,float v)=>-.105f-.052f*Sin(v*PI)+.099f*x*x;
        Grid(p,"Red_Mask",lacquer,36,24,(u,v)=>{
            float x=u*2-1;
            return P(x*Size(v),v*.547f+.018f+.027f*x*x,Z(x,v));
        },true);
        Grid(p,"Smile_Inset",shadow,18,4,(u,v)=>{
            float x=u*2-1,y=.171f+.045f*x*x+.051f*(1-x*x)*v;
            return P(.105f*x,y,Z(x*.62f,y/.55f)-.009f);
        },true);
        var nose=Lathe(p,"Nose",lacquer,0,.238f,.04f,.26f,.033f,.302f,.016f,.408f,0,.433f);
        nose.localPosition=P(0,0,-.162f);nose.localScale=P(1,1,1.49f);
        foreach(int side in new[]{-1,1})
        {
            string suffix=side<0?"L":"R";
            V Eye(float t,float f)
            {
                float x=.043f+.131f*t, y=.317f+.078f*t+Sin(PI*t)*.042f*f;
                return P(side*x,y,Z(x/Size(y/.55f),y/.55f)-.012f);
            }
            Grid(p,"Eye_"+suffix,shadow,16,5,(u,v)=>Eye(u,2*v-1),true);
            Cord(p,"Brow_"+suffix,lacquer,.016f,20,t=>Eye(t,1)+P(0,.013f,-.011f));
            Oval(p,"Ear_"+suffix,P(.229f*side,.392f,.001f),P(.044f,.074f,.046f),lacquer);
            var crest=Group(p,"Side_Crest_"+suffix,P(side*.255f,.461f,-.016f));
            for(int k=0;k<5;k++)
            {
                float x=(k-2)*.038f;
                Turn(Oval(crest,"Feather_"+k,P(x,-.052f+.019f*Abs(k-2),-.012f),P(.025f,.108f,.018f),plume),0,0,18*(k-2));
            }
            Turn(Oval(crest,"Finial",P(side*.021f,.112f),P(.039f,.112f,.024f),gold),0,0,-14*side);
            Oval(crest,"Disc",P(),P(.07f,.069f,.036f),gold);
            Oval(crest,"Inset",P(0,0,-.035f),P(.041f,.042f,.014f),clay);
        }
        var cap=Lathe(p,"Crown",clay,.199f,.489f,.228f,.522f,.213f,.581f,.185f,.604f,.175f,.697f,.087f,.761f,.046f,.815f,0,.856f);
        cap.localScale=P(1,1,.699f);
        for(int k=0;k<3;k++)
            Ring(p,"Braid_"+k,P(0,.502f+.033f*k),.224f,.012f,gold).localScale=P(1,1,.744f);
        for(int k=-3;k<=3;k++)
        {
            float x=k*.052f;
            Turn(Oval(p,"Crown_Leaf_"+(3+k),P(x,.673f-.027f*Abs(k),-.137f+.021f*Abs(k)),P(.027f,.107f,.019f),gold),0,0,-k*16);
        }
        Oval(p,"Crest_Tip",P(0,.81f,-.027f),P(.044f,.085f,.036f),gold);
        return p.gameObject;
    }
    static GameObject Skull()
    {
        var p=Root("HornSkull");
        var bone=M("Bone","#E9BF82","stone");
        var dark=M("Horn","#302322","wood");
        var middle=M("HornBase","#624732","wood");
        var shadow=M("Socket","#38251C","plain");
        var cranium=Lathe(p,"Cranium",bone,.046f,.089f,.071f,.107f,.075f,.191f,.092f,.242f,.164f,.339f,.181f,.428f,.133f,.501f,.07f,.535f,0,.541f);
        cranium.localScale=P(1,1,.76f);
        Oval(p,"Nasal_Cavity",P(0,.12f,-.057f),P(.044f,.104f,.026f),shadow);
        foreach(int s in new[]{-1,1})
        {
            string side=s<0?"Left":"Right";
            var horn=Group(p,side+"_Horn");
            V Trace(float t)=>P(s*(.128f+.423f*Sin(1.92f*t)),.422f+.346f*t*t,.024f-.105f*Pow(t,3));
            V Curve(float u,float v)
            {
                V tangent=(Trace(v+.001f)-Trace(v-.001f)).normalized;
                float r=.072f*Pow(1-v,.67f)*(1+.04f*Sin(tau*v*19));
                return Trace(v)+r*(V.forward*Sin(u*tau)+V.Cross(tangent,V.forward)*Cos(u*tau));
            }
            Grid(horn,"Horn_Base",middle,24,18,(u,v)=>Curve(u,v*.17f));
            Grid(horn,"Horn",dark,24,72,(u,v)=>Curve(u,.17f+.83f*v));
            var eye=Oval(p,side+"_Socket",P(s*.126f,.334f,-.078f),P(.056f,.058f,.032f),shadow);Turn(eye,0,-25*s,-s*22);
            Cord(p,side+"_Orbital_Ridge",bone,.021f,22,t=>P(s*(.118f+.061f*Cos(t*PI*1.23f)),.337f+.062f*Sin(t*PI*1.23f),-.091f));
            Cord(p,side+"_Jaw",bone,.023f,22,t=>P(s*(.051f+.127f*t*t),.024f+.334f*t,-.009f-.021f*Sin(PI*t)));
            Cord(p,side+"_Nasal_Ridge",bone,.016f,22,t=>P(s*(.028f+.014f*t),.037f+.339f*t,-.07f-.052f*t));
        }
        return p.gameObject;
    }
}
