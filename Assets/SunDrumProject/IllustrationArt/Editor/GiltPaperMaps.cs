using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using static System.Math;

// sRGB light papers for multiplicative base maps. All edge strokes wrap.
// Painter coordinates and seeded noise use pixels, with (0,0) at bottom left.
public static class GiltPaperMaps
{
    const string Art="Assets/SunDrumProject/IllustrationArt";
    const string Folder=Art+"/InkMaps";
    const int N=1024;
    static readonly string[] Names={"Timber","Stone","Parchment","Dust"};
    public static void Build()
    {
        if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder(Art,"InkMaps");
        for(int i=0;i<Names.Length;i++)
        {
            string path=Folder+"/"+Names[i]+".png";
            if(File.Exists(path)&&AssetDatabase.LoadAssetAtPath<Texture2D>(path))continue;
            var tex=new Texture2D(N,N,TextureFormat.RGB24,false,false);
            try
            {
                tex.LoadRawTextureData(Paint(i));
                tex.Apply(false,false);
                File.WriteAllBytes(path,tex.EncodeToPNG());
            }
            finally { UnityEngine.Object.DestroyImmediate(tex); }
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var input=(TextureImporter)AssetImporter.GetAtPath(path);
            input.textureType=TextureImporterType.Default;
            input.sRGBTexture=true;input.mipmapEnabled=true;
            input.wrapMode=TextureWrapMode.Repeat;
            input.textureCompression=TextureImporterCompression.Uncompressed;
            input.anisoLevel=4;input.filterMode=FilterMode.Trilinear;
            input.SaveAndReimport();
        }
    }

    static byte[] Paint(int index)=>new Paper(349033+index*47).Finish(index);
    sealed class Paper
    {
        const double Tau=PI*2;
        readonly float[] value=new float[N*N];
        readonly System.Random rand;
        public Paper(int seed){rand=new System.Random(seed);}
        double R(double a,double b)=>a+rand.NextDouble()*(b-a);
        static double S(double t)=>t*t*(3-2*t);
        static double Sat(double t)=>Max(0,Min(1,t));
        static double Wrap(double d)=>d-N*Round(d/N);
        static byte B(double c)=>(byte)Max(0,Min(255,Round(c)));
        // Smooth periodic value noise with integer cell counts in each direction.
        void Cloud(int nx,int ny,double height)
        {
            double[] lattice=new double[(nx+1)*(ny+1)];
            for(int j=0;j<=ny;j++)for(int i=0;i<=nx;i++)
                lattice[j*(nx+1)+i]=(i==nx||j==ny)?lattice[(j%ny)*(nx+1)+i%nx]:R(-1,1);
            double[] f=new double[N];
            int[] a=new int[N];
            for(int x=0;x<N;x++)
            {
                double p=(double)x*nx/N;a[x]=(int)p;f[x]=S(p-a[x]);
            }
            for(int y=0;y<N;y++)
            {
                double p=(double)y*ny/N,d=S(p-(int)p);
                int start=(int)p*(nx+1);
                for(int x=0;x<N;x++)
                {
                    int k=start+a[x],m=k+nx+1;
                    double v=lattice[k]+(lattice[k+1]-lattice[k])*f[x];
                    double w=lattice[m]+(lattice[m+1]-lattice[m])*f[x];
                    value[y*N+x]+=(float)(height*(v+d*(w-v)));
                }
            }
        }
        void Row(double x,int y,double w,double tone,double alpha)
        {
            int start=(y&(N-1))*N;
            for(int j=(int)(x-w-1);j<=x+w+1;j++)
            {
                int k=start+(j&(N-1));
                double strength=Sat(w+.5-Abs(j-x))*alpha;
                value[k]+=(float)((tone-value[k])*strength);
            }
        }
        void Spot(double x,double y,double w,double h,double tone,double alpha)
        {
            for(int j=(int)Floor(y-h-.5);j<=y+h+.5;j++)
            {
                double d=Abs(j-y)/(h+.5);
                if(d>=1)continue;
                Row(x,j,w*Sqrt(1-d*d),tone,alpha*Sat((1-d)*(h+.5)));
            }
        }
        void Stroke(double x,double y,double dx,double dy,double width,double tone,double opacity,double bow=0)
        {
            double len=Sqrt(dx*dx+dy*dy);
            int count=1+(int)Ceiling(len*1.33);
            for(int j=0;j<=count;j++)
            {
                double f=(double)j/count,p=4*f*(1-f);
                double t=bow*p/(len+.0001),w=width*(.32+.68*p);
                Spot(x+dx*f-dy*t,y+dy*f+dx*t,w,w,tone,opacity);
            }
        }

        void Timber()
        {
            double[,] knots={{159,202,22,53},{719,162,27,76},{381,497,17,47},
                {537,812,36,92},{867,630,26,58},{37,741,20,53},{268,945,14,32}};
            double Base(double x,double y)
            {
                double xx=x*Tau/N,yy=y*Tau/N;
                return x+18*Sin(yy+xx)+6*Sin(3*yy+2*xx)+1.4*Sin(7*yy-xx)+.65*Sin(21*yy+xx);
            }
            double Sweep(double x,double y,double anchor)
            {
                double u=Base(x,y);
                for(int k=0;k<knots.GetLength(0);k++)
                {
                    double w=knots[k,2],v=Wrap(y-knots[k,1])/knots[k,3];
                    if(Abs(v)>2.8)continue;
                    double d=Wrap(u-knots[k,0]-.19*w*v);
                    // Fix which side the grain passes before bending. A moving sign
                    // would make a stroke snap across the knot at an inflection.
                    double reference=Wrap(Base(anchor,knots[k,1])-knots[k,0]);
                    double falloff=(1-S(Sat((Abs(v)-.75)/1.95)))*(1-S(Sat((Abs(reference)/w-1.55)/2.37)));
                    if(falloff<=0)continue;
                    double radius=1.32*w*Exp(-v*v*.69);
                    u+=falloff*((reference<0?-1:1)*Sqrt(reference*reference+radius*radius)-d);
                }
                return u;
            }
            for(double x=0;x<N;x+=R(22,59))
            {
                int y0=rand.Next(N);
                for(int s=0;s<N;)
                {
                    int len=Min(N-s,rand.Next(155,648));
                    double shift=R(-9,9),drift=R(-11,11),w=R(.64,1.97);
                    int lines=rand.Next(1,5);
                    for(int j=0;j<len;j++)
                    {
                        double t=(double)j/len,bell=Sin(t*PI),p=Pow(bell,.61);
                        int y=y0+s+j;
                        double u=x+shift+drift*t;
                        double center=Sweep(u,y,x+shift);
                        Row(center+8*p,y,9*p,192,.31*p);
                        Row(center-3*p,y,3.1*p,255,.92*p);
                        Row(center,y,w*p,86,.81*p);
                        for(int m=1;m<lines;m++)
                        {
                            double z=t*(1.12+.1*m)-.14*m;
                            if(z<=0||z>=1)continue;
                            double q=Sin(z*PI);
                            Row(Sweep(u+m*(3+3*q)+9*z*z,y,x+shift+m*5),y,.82*q,124,.74*q);
                        }
                    }
                    s+=len;
                }
            }
            for(int k=0;k<knots.GetLength(0);k++)
            {
                double x=knots[k,0],y=knots[k,1],w=knots[k,2],h=knots[k,3];
                for(int ring=0;ring<6;ring++)
                {
                    double radius=1.02-.18*ring;
                    for(int j=0;j<680;j++)
                    {
                        double a=j*Tau/680,b=radius*Cos(a);
                        if((ring==2&&a<1.23+.15*k)||(ring==4&&a>4.7-.32*k))continue;
                        double u=x+w*(radius*Sin(a)*(.93-.29*b)+.2*b+.074*Sin(4*b));
                        double r=ring==0?1.39:ring==1?1.89:.91;
                        Spot(u,y+h*b,r*(.89+.23*Cos(3*a)),r,ring==1?255:ring==0?93:148,.71);
                    }
                }
                Spot(x,y,.11*w,.12*h,102,.89);
            }
        }

        void Fracture(double x,double y,double angle,int count,double length,double width,bool fork)
        {
            for(int j=0;j<count;j++)
            {
                angle+=R(-.68,.68);
                double dist=length*R(.32,1.36),dx=dist*Cos(angle),dy=dist*Sin(angle);
                double w=width*(1-.79*j/count);
                Stroke(x+1.19,y+1.64,dx,dy,w*1.7,255,.88);
                Stroke(x,y,dx,dy,w,76,.8);
                if(fork&&j>0&&R(0,1)<.28)
                    Fracture(x,y,angle+(j%2==0?1:-1)*1.05,rand.Next(2,6),length*.59,w*.74,false);
                x+=dx;y+=dy;
            }
        }
        void Chip(double x,double y,double size,bool dust)
        {
            int n=rand.Next(4,8);
            double tilt=R(0,Tau),aspect=R(.34,.93),startX=0,startY=0,px=0,py=0;
            for(int j=0;j<=n;j++)
            {
                double t=Tau*j/n,r=size*R(.75,1.25);
                double dx=r*Cos(t),dy=r*Sin(t)*aspect;
                double ax=x+dx*Cos(tilt)-dy*Sin(tilt),ay=y+dy*Cos(tilt)+dx*Sin(tilt);
                if(j==0){startX=ax;startY=ay;}
                else
                {
                    if(j==n){ax=startX;ay=startY;}
                    double wx=ax-px,wy=ay-py;
                    if(j!=2||dust) Stroke(px,py,wx,wy,R(.51,1.17),wx>0?255:125,R(.39,.82));
                    if(j==3&&!dust)Stroke(px*.83+x*.17,py*.83+y*.17,wx*.67,wy*.67,.72,164,.59);
                }
                px=ax;py=ay;
            }
        }
        void Stone()
        {
            for(int i=0;i<9;i++)Fracture(R(0,N),R(0,N),R(0,Tau),rand.Next(5,11),R(14,35),R(.91,1.69),true);
            for(int i=0;i<34;i++)
            {
                double x=R(0,N),y=R(0,N);
                Chip(x,y,R(7,27),false);
                for(int j=0;j<5;j++)Chip(x+R(-42,42),y+R(-38,38),R(1.8,6),false);
            }
        }
        void Sand()
        {
            for(int i=0;i<120;i++)
            {
                double x=R(0,N),y=R(0,N),slope=R(-.35,.35);
                for(int j=0;j<rand.Next(3,9);j++)
                {
                    double dx=R(-50,42),len=R(5,44);
                    Stroke(x+dx,y+slope*dx+R(-19,19),len,slope*len,R(.51,2.67),j%2==0?255:126,R(.36,.78),R(-2,2));
                }
                if(i%2==0)Chip(x,y,R(3,13),true);
            }
        }
        public byte[] Finish(int index)
        {
            bool timber=index==0,stone=index==1,fiber=index==2,dust=index==3;
            Cloud(timber?20:4,timber?3:5,1.0);
            Cloud(timber?53:10,timber?7:12,.55);
            Cloud(32,29,.31);Cloud(64,71,.19);Cloud(165,156,.087);
            for(int i=0;i<value.Length;i++)
            {
                double f=value[i],v;
                if(timber)v=241+13*f;
                else if(stone)v=237+6*f+7*Floor(1.7*f);
                else if(fiber)v=245+4*f;
                else v=227+22*f+9*S(Sat((f+.24)*8))-10*Exp(-Abs(f+.18)*62)-14*S(Sat((-.45-f)*5));
                value[i]=(float)v;
            }
            if(timber)Timber();
            if(stone)Stone();
            if(dust)Sand();
            if(fiber)for(int i=0;i<16400;i++)
            {
                double a=R(0,Tau),len=R(3.7,22);
                Stroke(R(0,N),R(0,N),len*Cos(a),len*Sin(a)*.58,R(.28,.73),i%2==0?255:210,.34,R(-.85,.85));
            }
            int dots=dust?16900:stone?5100:1550;
            for(int j=0;j<dots;j++)
            {
                double r=R(.49,dust?2.14:1.58);
                Spot(R(0,N),R(0,N),r,r*R(.36,1),j%2==0?255:fiber?218:dust?75:130,R(.21,.84));
            }
            byte[] rgb=new byte[N*N*3];
            for(int i=0;i<N*N;i++)
            {
                double v=value[i]+R(-1,1)*(dust?6:fiber?2.7:3.2);
                double warmth=fiber?5.6:dust?6.8:stone?1.48:3.3;
                rgb[3*i]=B(v+warmth);rgb[3*i+1]=B(v);rgb[3*i+2]=B(v-1.26*warmth);
            }
            return rgb;
        }
    }
}

