using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static SD;

// Curved laminae, split tips, ribbed pinnate fronds and woody lianas.
public static class Canopy {
 public static GameObject Plant(int species) {
  var g=Node(new[]{"WildBanana","Palm","ForestVine","ButtressRoots","BirdsNest"}[species]);var tr=g.transform;
  var rng=new System.Random(731+species);float R(float a,float b)=>Lerp(a,b,(float)rng.NextDouble());
  var bark=Mat("Jungle_Sapwood","#605039","bark"); var vein=Mat("Jungle_Ribs","#a7b746","wood");
  Material[] greens={Mat("Jungle_Deep","#235e39","plain"),Mat("Jungle_Frond","#538930","plain"),Mat("Jungle_Emerald","#308044","plain"),Mat("Jungle_New","#92b832","plain")};
  var leaf=new Shape[4];for(int j=0;j<4;j++){leaf[j]=new Shape();greens[j].SetFloat("_Cull",0);}
  var ribs=new Shape();var stalks=new Shape();
  void Tube(Shape sh,Vector3 a,Vector3 b,float ra,float rb){
   var f=(b-a).normalized;var u=Vector3.Cross(f,Abs(f.y)>.93f?Vector3.right:Vector3.up).normalized;
   var v=Vector3.Cross(f,u);
   for(int i=0;i<=7;i++){
    float t=i*PI*2/7;var d=u*Cos(t)+v*Sin(t);
    sh.V(a+d*ra,a.y,i*.14286f);int k=sh.V(b+d*rb,b.y,i*.14286f);
    if(i>0)sh.Q(k-3,k-1,k,k-2);
   }
  }
  Vector3 up=Vector3.up;
  if(species==2){
   for(int j=0;j<6;j++){
    float l=R(1.65f,4.3f),x=R(-1,1),z=R(-.35f,.35f);
    Vector3 p=new Vector3(x,0,z);
    for(int i=1;i<=26;i++){
     float t=(float)i/26;var q=new Vector3(x+.14f*Sin(6*t+j),-t*l,z+.13f*Cos(t*9+j));Tube(stalks,p,q,.017f,.017f);
     var side=Quaternion.AngleAxis(i*136+j*31,up)*Vector3.right;
     var w=Vector3.Cross(side,up)*R(.035f,.085f);var end=p+side*R(.1f,.25f)-up*.18f;
     var c=Vector3.Lerp(p,end,.32f)+up*.04f;
     leaf[rng.Next(4)].Face(p,c+w,end,c-w);p=q;
    }
   }
  }else if(species==3){
   for(int j=0;j<8;j++){
    var dir=Quaternion.AngleAxis(j*45+R(-17,17),up)*Vector3.right;var side=Vector3.Cross(dir,up);
    var last=dir*.23f+up*R(.7f,1.7f);
    float reach=R(1.3f,2.6f);
    for(int i=1;i<=12;i++){
     float t=(float)i/12;var q=dir*(.28f+reach*t*t)+side*Sin(t*6)*.18f+up*(Pow(1-t,3)*1.4f-.06f);
     Tube(stalks,last,q,.265f-.019f*(i-1),.265f-.019f*i);last=q;
    }
   }
  }else{
   bool palm=species==1,small=species==4;
   float h=palm?6.15f:small?.04f:.65f;
   Vector3 top=new Vector3(0,h,0);
   if(palm){
    Vector3 p=Vector3.down*.25f;
    for(int i=1;i<=29;i++){
     float f=(float)i/29;top=new Vector3(Sin(f*3)*.47f,f*h,-f*.34f);
     Tube(stalks,p,top,.225f-.096f*f,.202f-.096f*f);p=top;
    }
   }else if(!small) Tube(stalks,Vector3.down*.12f,top,.135f,.091f);
   int count=palm?15:small?19:12;
   for(int k=0;k<count;k++){
    float level=k/(count-1f),length=R(.84f,1.2f)*(palm?3.45f:small?1f:2.1f);
    float width=R(.85f,1.1f)*(palm?.68f:small?.125f:.32f);
    var outD=Quaternion.AngleAxis(k*137.5f+R(-10,10),up)*Vector3.right;var side=Vector3.Cross(up,outD);
    float reach=length*Lerp(1,.26f,level), arc=length*Lerp(.68f,1.2f,level);
    var origin=top-up*(1-level)*(small?.02f:.32f);
    Vector3 P(float t)=>origin+outD*reach*t+up*(t*arc-t*t*length*Lerp(palm?1.12f:.68f,.23f,level))+side*(.065f*Sin(5*t));
    int strips=palm?34:22;
    var s=leaf[(k>count-3)?3:k%3];
    for(int j=1;j<=strips;j++){
     float a=(j-1f)/strips,b=(float)j/strips;
     float rad=(palm?.052f:small?.009f:.024f);
     Tube(ribs,P(a),P(b),rad*(1.07f-a),rad*(1.07f-b));
     if(a<(palm?.12f:small?.02f:.17f))continue;
     for(int sign=-1;sign<=1;sign+=2){
      Vector3 Edge(float t){
       float w=width*Pow(Max(0,Sin(PI*InverseLerp(palm?.09f:small?0:.16f,1,t))),.59f);
       return P(t)+(side*sign+outD*(palm?.56f:.25f)+up*(palm?-.76f:-.23f+.12f*Sin(t*14+k)))*w;
      }
      float split=palm?.27f:(j%6==0&&!small?.32f:0);
      Vector3 ea=Edge(a+split/strips),eb=Edge(b);
      var ca=Vector3.Lerp(P(a),ea,.49f)+up*(.18f*width*Sin(PI*a));var cb=Vector3.Lerp(P(b),eb,.49f)+up*(.18f*width*Sin(PI*b));
      if(sign>0){s.Face(P(a),P(b),cb,ca);s.Face(ca,cb,eb,ea);}
      else{s.Face(P(b),P(a),ca,cb);s.Face(cb,ca,ea,eb);}
     }
    }
   }
  }
  if(stalks.v.Count>0)Part(tr,"Fibres",stalks.Done("Fibres"),bark);
  if(ribs.v.Count>0)Part(tr,"Midribs",ribs.Done("Midribs"),vein);
  for(int i=0;i<4;i++)if(leaf[i].v.Count>0)Part(tr,"Fronds_0"+(i+1),leaf[i].Done("Leaf"),greens[i]);
  var list=g.GetComponentsInChildren<Renderer>();var lod=g.AddComponent<LODGroup>();lod.SetLODs(new[]{new LOD(species==1?.098f:.053f,list)});lod.RecalculateBounds();return g;
 }
}
