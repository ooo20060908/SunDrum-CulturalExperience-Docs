Shader "SunDrum/Illustration/Copper Forest" {
 Properties {
  [MainColor] _BaseColor("Brush / middle",Color)=(.5,.29,.18,1)
  _Shade("Paper shadow",Color)=(.17,.09,.08,1)
  _Sun("Broken light",Color)=(.87,.63,.24,1)
  _Nib("Etched edge",Color)=(.99,.79,.41,.6)
  [MainTexture] _BaseMap("Cutout and value only",2D)="white"{}
  _LineMap("Natural strokes",2D)="white"{}
  _EmissionMap("Spore mask",2D)="black"{}
  _EmissionStrength("Breath",Range(0,2))=.2
  _Wind("Tip travel",Range(0,.18))=.03
  _Cutoff("Cutout",Range(0,1))=.48
  _Drawing("Line strength",Range(0,1))=.67
  _Variation("Light variation",Range(0,1))=.7
  [HideInInspector] _Mode("Atlas convention",Float)=0
  [HideInInspector] _YMap("Height",Vector)=(1,0,0,0)
 }
 SubShader {
  Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest" "DisableBatching"="True"}
  Cull Off
  HLSLINCLUDE
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
  #include "Storybook/StoryAir.hlsl"
  TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);
  TEXTURE2D(_EmissionMap);SAMPLER(sampler_EmissionMap);
  TEXTURE2D(_LineMap);SAMPLER(sampler_LineMap);
  float _SDBreeze, _SDMotion, _SDGlow;
  CBUFFER_START(UnityPerMaterial)
  float4 _BaseColor,_Shade,_Sun,_Nib,_YMap,_BaseMap_ST;
  float _Mode,_Cutoff,_Wind,_EmissionStrength,_Drawing,_Variation;
  CBUFFER_END
  struct Attr {float4 pos:POSITION;float3 n:NORMAL;float2 uv:TEXCOORD0;float4 tint:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID};
  struct V{float4 pos:SV_POSITION;float3 world:TEXCOORD0;float3 n:TEXCOORD1;float2 uv:TEXCOORD2;float4 info:TEXCOORD3;float3 obj:TEXCOORD4;};
  float hash(float2 v){float3 h=frac(float3(v.xyx)*float3(.1031,.103,.0973)); h+=dot(h,h.yzx+33.33);return frac((h.x+h.y)*h.z);}
  float wash(float2 p){float2 f=frac(p);p=floor(p);f=f*f*(3-2*f);
    return lerp(lerp(hash(p),hash(p+float2(1,0)),f.x),lerp(hash(p+float2(0,1)),hash(p+1),f.x),f.y);}
  V vert(Attr a){
   UNITY_SETUP_INSTANCE_ID(a);
   V o;float3 w=TransformObjectToWorld(a.pos.xyz);
   float3 pivot=TransformObjectToWorld(float3(0,0,0));
   float h=saturate(a.pos.y*_YMap.x+_YMap.y);
   float weight=(_Mode==10?1-h:h);
   if(_Mode==12)weight*=.32+.56*a.tint.r;
   float t=_SDMotion*_Time.y;
   float phase=dot(w.xz,float2(.97,1.31));
   float wind=_SDBreeze*_Wind*weight*(.73*sin(phase+t*.96)+.27*sin(.44*w.y+2.1*phase+t*1.43));
   w.xz+=float2(wind,wind*.41);
   o.obj=a.pos.xyz;o.world=w;o.pos=TransformWorldToHClip(w);
   o.uv=TRANSFORM_TEX(a.uv,_BaseMap);
   o.n=TransformObjectToWorldNormal(a.n);
   o.info=float4(h,hash(pivot.xz),ComputeFogFactor(o.pos.z),distance(w,GetCameraPositionWS()));
   return o;
  }
  half4 atlas(V i){
   half4 p=SAMPLE_TEXTURE2D_BIAS(_BaseMap,sampler_BaseMap,i.uv,(_Mode==12?1.68:(_Mode==11?.61:0.)));
   if(_Mode==12.){half a=SAMPLE_TEXTURE2D_BIAS(_BaseMap,sampler_BaseMap,i.uv,3.28).a;p.a=saturate(.78*p.a+1.02*a);}if(_Cutoff>.001)clip(p.a-_Cutoff);
   return p;
  }
  // A narrow, filtered transition keeps painted cuts intact on small cards.
  float band(float x,float y){
   float w=clamp(fwidth(x)*.48,.014,.067);
   return smoothstep(y-w,y+w,x);
  }
  float3 pigment(float f){
   float3 body=lerp(_Shade.rgb,_BaseColor.rgb,band(f,.36));
   return lerp(body,_Sun.rgb,band(f,.71)*.84);
  }
  float nibStroke(float d,float r,float aa){
   return saturate(.5+(r-abs(d))/aa)*saturate(3.*r/aa);
  }
  ENDHLSL
  Pass {
   Name "Illustration"
   Tags {"LightMode"="UniversalForward"}
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #pragma multi_compile_fog
   half4 frag(V i):SV_Target{
    half4 p=atlas(i);
    float range=i.info.w;
    float2 q=i.world.xz+i.world.y*float2(.39,-.32);
    float clump=wash(q*.59);
    float dry=wash(q*1.61+clump);
    float id=i.info.y;
    float h=i.info.x;
    float group=((clump-.5)*.46+(id-.5)*.39+(dry-.46)*.118)*_Variation;
    float vis=(1.-smoothstep(8.,23.,range))*_Drawing;
    float3 col;
    float ink=0,glint=0;
    float3 dark=sdPigment(float3(.178,.084,.079));
    if(_Mode==14){
     // A broken plane of sunlit stone. Its silhouette follows the boulder, not mesh normals.
     float3 u=i.obj;
     float2 at=float2(u.x-.43*u.z,u.y+.21*u.z);
     float vein=wash(at*1.22+id*9.);
     float shelf=at.y+.24*at.x+.16*abs(at.x-.18)+.29*(vein-.5);
     float f=.27+shelf*.39+.22*(id-.5)+.19*(clump-.47)+.085*i.n.y;
     col=lerp(_Shade.rgb,_BaseColor.rgb,band(f,.335));
     col=lerp(col,_Sun.rgb,.82*band(f,.565));
     float crack=at.x+.29*at.y+.27*abs(at.y-.31)+.49*vein-.11-.36*id;
     ink=.74*nibStroke(crack,.006,max(.001,fwidth(crack)))*smoothstep(.36,.56,dry)*(1.-smoothstep(.45,.94,at.y));
     ink+=.36*nibStroke(f-.335,.0026,max(.001,fwidth(f)))*smoothstep(.4,.74,vein);
     glint=.32*nibStroke(f-.57,.004,max(.001,fwidth(f)))*smoothstep(.53,.85,clump);
    }else if(_Mode==5||_Mode==13||_Mode==10){
     float3 u=i.obj;
     float timber=SAMPLE_TEXTURE2D(_LineMap,sampler_LineMap,i.uv).r;
     float cut=.53*u.x-.29*u.z+.055*sin(2.1*u.y+id*13.)+.093*(dry-.54);
     float f=.437+.16*group+.15*cut+.075*i.n.x+.09*(timber-.65);
     col=lerp(_Shade.rgb,_BaseColor.rgb,band(f,.39));
     col=lerp(col,_Sun.rgb,.71*band(f,.545));
     float stripe=cut*4.8+.21*wash(float2(u.x*2.,u.y*.45));
     ink=.77*nibStroke(frac(stripe)-.47,.025,max(fwidth(stripe),.001))*(.4+.6*dry);
     ink+=.45*(1.-smoothstep(.15,.46,timber));
     glint=.34*nibStroke(frac(stripe*.51)-.36,.023,max(fwidth(stripe),.001))*smoothstep(.45,.68,clump);
    }else if(_Mode==1||_Mode==2){
     float y=saturate(i.uv.y),x=abs(i.uv.x*2.-1.);
     col=lerp(_Shade.rgb,_BaseColor.rgb,.31+.69*band(y+.05*x,.34));
     col=lerp(col,_Sun.rgb,.49*band(y,.82));
     ink=.42*band(x,.944);
     col+=_Sun.rgb*.034*_SDGlow*_EmissionStrength;
    }else if(_Mode==4){
     col=pigment(h*.6+.18+group);
    }else{
     float f=.208+.41*h+group;
     if(_Mode==12){
      // One pigment per group of leaves. Suppress photographed flecks inside the alpha silhouette.
      float halfLeaf=wash(float2(q.x*.32,i.world.y*.52+i.world.z*.22));
      f=.328+group*.46+.18*halfLeaf-.021*min(i.world.y,7.);
      f+=.312*step(.72,id);
     }
     if(_Mode==15||_Mode==0)f=.22+.36*h+group+.1*step(.48,i.uv.x);
     if(_Mode==11||_Mode==9)f=.28+.208*h+.58*group;
     if(_Mode==6)f=.35+.19*abs(i.n.y)+group;
     col=lerp(_Shade.rgb,_BaseColor.rgb,band(f,.361));
     col=lerp(col,_Sun.rgb,.83*band(f,.64));
     if(_Cutoff>.001){
      float fw=max(.0001,fwidth(p.a));
      float nib=saturate(1.-(p.a-_Cutoff)/max(.047,fw*1.13));
      ink=.91*nib*(1-smoothstep(.44,1.05,fw));
     }
     if(_Mode==15||_Mode==0||_Mode==3){
      float y=i.uv.y,x=frac(i.uv.x)*2.-1.;
      float stem=x-.045*sin(y*5.+id*2.);
      float rib=y*3.7-abs(stem)*(.49+.33*y)+.095*step(0.,x);
      float veins=nibStroke(frac(rib)-.5,.016,max(fwidth(rib),.001))*saturate(1.-1.44*abs(stem));
      ink+=.82*nibStroke(stem,.014,max(fwidth(stem),.001))+.56*veins;
      glint=.29*nibStroke(stem-.042,.012,max(fwidth(stem),.001))*(1.-y);
     }
    }
    if(_Mode==12){float key=smoothstep(.62,.67,id)*smoothstep(3.,5.7,i.world.y);float t=wash(q*.38+id*6.);float3 glow=lerp(sdPigment(float3(.79,.315,.151)),sdPigment(float3(.99,.57,.238)),band(t+.04*dry,.528));col=lerp(col,glow,key*.93);ink*=.32;} col=lerp(col,dark,saturate(ink*vis));
    col=lerp(col,_Nib.rgb,saturate(glint*vis*_Nib.a));
    col*=lerp(.85,1.,smoothstep(1.4,5.2,range));
    col=sdTreeAir(col,i.world,range,id);
    return half4(MixFog(col,i.info.z),1);

   }
   ENDHLSL
  }
  Pass{
   Name "DepthOnly"
   Tags {"LightMode"="DepthOnly"}
   ColorMask 0
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment depth
   #pragma multi_compile_instancing
   half4 depth(V i):SV_Target{atlas(i);return 0;}
   ENDHLSL
  }
  // Match the camera depth prepass to the same cutout and wind as the foreground.
  Pass{
   Name "DepthNormals"
   Tags {"LightMode"="DepthNormals"}
   ColorMask RGB
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment depth
   #pragma multi_compile_instancing
   half4 depth(V i):SV_Target{atlas(i);return half4(SafeNormalize(i.n),0);}
   ENDHLSL
  }
 }
}


