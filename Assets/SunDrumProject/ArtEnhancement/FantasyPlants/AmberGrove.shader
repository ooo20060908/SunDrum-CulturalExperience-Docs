Shader "SunDrum/Amber Grove" {
 Properties {
  [MainColor] _BaseColor("Tint",Color)=(1,1,1,1)
  [MainTexture] _BaseMap("Albedo or palette",2D)="white"{}
  _HeartColor("Petal base or stem",Color)=(.9,.25,.03,1)
  [HDR] _EmissionColor("Emission",Color)=(1,.5,.09,1)
  _EmissionStrength("Emission intensity",Range(0,6))=1
  _EmissionMap("Glow mask",2D)="black"{}
  _Pulse("Breath variation",Range(0,.45))=.12
  _Rate("Breath speed",Range(0,3))=1.12
  _Wind("Wind (metres)",Range(0,.12))=.025
  _Cutoff("Leaf cutoff",Range(0,1))=.35
  [HideInInspector] _Mode("Surface",Float)=0
  [HideInInspector] _YMap("Height mapping",Vector)=(1,0,0,0)
 }
 SubShader {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
  Cull Off
  HLSLINCLUDE
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
  TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
  TEXTURE2D(_EmissionMap); SAMPLER(sampler_EmissionMap);
  float _SDGlow, _SDBreeze, _SDMotion;
  CBUFFER_START(UnityPerMaterial)
   float4 _BaseColor, _HeartColor, _EmissionColor, _YMap;
   float _EmissionStrength, _Pulse, _Rate, _Wind, _Cutoff, _Mode;
  CBUFFER_END
  struct Attr { float4 pos: POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
  struct Data { float4 pos:SV_POSITION; float3 world:TEXCOORD0; float3 n:TEXCOORD1;
      float2 uv:TEXCOORD2; float4 info:TEXCOORD3; };
  Data vert(Attr a) {
   UNITY_SETUP_INSTANCE_ID(a);
   Data o;
   float3 w=TransformObjectToWorld(a.pos.xyz);
   float3 pivot=TransformObjectToWorld(float3(0,0,0));
   float h=saturate(a.pos.y*_YMap.x+_YMap.y);
   float t=_Time.y*_SDMotion;
   float phase=dot(w.xz,float2(.97,1.31));
   float weight=(_Mode==10.0?1-h:h);
   float move=_SDBreeze*_Wind*weight*(.71*sin(phase+t*1.18)+.29*sin(t*.89+.47*w.y+2.1*phase));
   w.xz+=float2(move,move*.41);
   o.world=w;
   o.pos=TransformWorldToHClip(w);
   o.n=TransformObjectToWorldNormal(a.normal);
   o.uv=a.uv;
   o.info=float4(h,1+_Pulse*sin(t*_Rate+dot(pivot.xz,float2(1.51,2.92))),ComputeFogFactor(o.pos.z),length(GetCameraPositionWS()-w));
   return o;
  }
  half4 mapValue(Data i) {
   half4 b=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv);
   if(_Mode==3 || _Mode==9 || _Mode==8) clip(b.a-_Cutoff);
   return b;
  }
  ENDHLSL
  Pass {
   Name "PaintedFlowers"
   Tags { "LightMode"="UniversalForward" }
   HLSLPROGRAM
   #pragma target 3.0
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #pragma multi_compile_fog
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
   #pragma multi_compile_fragment _ _SHADOWS_SOFT
   half4 frag(Data i, FRONT_FACE_TYPE facing:FRONT_FACE_SEMANTIC):SV_Target {
    half4 p=mapValue(i);
    float3 n=normalize(i.n)*IS_FRONT_VFACE(facing,1.0,-1.0);
    float3 view=SafeNormalize(GetCameraPositionWS()-i.world);
    float h=i.info.x, e=0;
    half3 baseColor=_BaseColor.rgb;
    if(_Mode==1) {
     // Along each actual petal: orange throat, brush strokes and a golden edge.
     float v=i.uv.y, x=abs(i.uv.x*2-1);
     float edge=smoothstep(.80,1.,max(v,x));
     float veins=.06*cos(i.uv.x*24+v*1.3)*v;
     baseColor=lerp(_HeartColor.rgb,baseColor,saturate(v*1.12+veins))*(1-.23*x);
     e=.028+.2*v+.53*edge+.08*pow(saturate(1-x),8);baseColor*=.81+.13*v+.06*cos(18*i.uv.x);
    }
    if(_Mode==2){float y=saturate(i.uv.y);float facets=.5+.5*cos(i.uv.x*56.55);e=.12+.91*y*y+.18*facets*smoothstep(.38,.95,y);baseColor=lerp(_HeartColor.rgb*.54,baseColor*(.71+.26*facets),y);}
    if(_Mode==3 || _Mode==8) {
     if(_Mode==8 && i.uv.x<.3333) baseColor=lerp(_HeartColor.rgb,float3(.17,.26,.046),h)*(.48+1.8*p.r);
     else baseColor*=p.rgb*1.72*(.62+.58*h);
    }
    if(_Mode==4) {
     float3 mask=SAMPLE_TEXTURE2D(_EmissionMap,sampler_EmissionMap,i.uv).rgb;
     float hot=max(mask.x,max(mask.y,mask.z));
     float white=max(p.r,max(p.g,p.b));
     float cap=smoothstep(.38,.72,h);
     baseColor=lerp(_HeartColor.rgb,baseColor,saturate(.78*cap+.42*hot))*(.65+.6*white);
     e=.66*hot+.26*cap;
    }
    if(_Mode==5 || _Mode==10) {
      baseColor*=.57+1.15*sqrt(max(0.0,dot(p.rgb,half3(.3,.5,.2))));
      baseColor=lerp(_HeartColor.rgb,baseColor,.49+.51*h);
    }
    if(_Mode==6){
     float2 tile=i.world.xz*.66+i.world.y*.23;
     half3 moss=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,tile).rgb;
     baseColor=lerp(_HeartColor.rgb,baseColor*(.43+2.65*moss),smoothstep(.05,.62,n.y+.21*(h-.5)));
    }
    if(_Mode==7){
     baseColor=lerp(_HeartColor.rgb,baseColor,h)*(.7+p.g);
     e=smoothstep(.61,.97,h)*.67;
    }
    if(_Mode==9) {
     float leaf=step(max(p.r,p.b),p.g);
     baseColor=lerp(lerp(_HeartColor.rgb,baseColor,saturate(max(p.r,p.b))),p.rgb*1.18,leaf);
     e=.59*(1-leaf)*max(p.r,max(p.b,p.g));
    }
    Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
    float nd=dot(n,sun.direction);
    float sunlit=smoothstep(-.14,.15,nd)*sun.shadowAttenuation;
    float rim=pow(1-saturate(dot(view,n)),3)*(.19+.81*sunlit);
    float3 shade=lerp(float3(.37,.49,.46),float3(.64,.73,.56),n.y*.5+.5);
    float3 lit=baseColor*(shade+sun.color*(.11+.53*sunlit))+
      rim*float3(.22,.106,.016);
    lit+=_EmissionColor.rgb*e*_EmissionStrength*_SDGlow*i.info.y;
    return half4(MixFog(lit,i.info.z),1);
   }
   ENDHLSL
  }
  Pass {
   Name "DepthOnly"
   Tags { "LightMode"="DepthOnly" }
   ZWrite On ColorMask R
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment depth
   #pragma multi_compile_instancing
   half4 depth(Data i):SV_Target { mapValue(i);return 0; }
   ENDHLSL
  }
  Pass {
   Name "ShadowCaster"
   Tags { "LightMode"="ShadowCaster" }
   ZWrite On ColorMask 0
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment depth
   #pragma multi_compile_instancing
   half4 depth(Data i):SV_Target { mapValue(i);return 0; }
   ENDHLSL
  }
 }
}
