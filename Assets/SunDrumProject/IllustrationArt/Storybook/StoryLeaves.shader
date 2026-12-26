Shader "SunDrum/Storybook/Pressed Leaf"
{
 Properties
 {
  _Drawing("Dark contour",Color)=(.137,.074,.059,1)
  _Ridge("Sun stripe",Color)=(.982,.824,.551,1)
  _Haze("Distant leaf planes",Color)=(.613,.403,.345,1)
  _Softening("Contour falloff (metres)",Range(10,50))=31
  _Wind("Tip travel",Range(0,.06))=.016
 }
 SubShader {
  Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+12"}
  Cull Off ZWrite On
  HLSLINCLUDE
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
  #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
  #include "StoryAir.hlsl"
  CBUFFER_START(UnityPerMaterial)
  float4 _Drawing,_Ridge,_Haze;
  float _Softening,_Wind;
  CBUFFER_END
  float _SDBreeze,_SDMotion;
  struct A { float3 pos:POSITION;float4 shape:TEXCOORD0;half4 color:COLOR; };
  struct V { float4 clip:SV_POSITION;float4 shape:TEXCOORD0;float2 distanceFog:TEXCOORD1;half3 paint:COLOR;float3 world:TEXCOORD2; };
  V Vert(A v) {
   V o;
   float3 w=TransformObjectToWorld(v.pos);
   float phase=v.shape.w*6.2832+.83*_Time.y*_SDMotion;
   float slide=_Wind*_SDBreeze*v.shape.z*v.shape.y*v.shape.y;
   w.xz+=slide*float2(sin(phase),.46*cos(phase));
   o.world=w;o.clip=TransformWorldToHClip(w);
   o.distanceFog=float2(distance(w,GetCameraPositionWS()),ComputeFogFactor(o.clip.z));
   o.shape=v.shape;
   o.paint=v.color.rgb;
   #if !defined(UNITY_COLORSPACE_GAMMA)
    o.paint=SRGBToLinear(o.paint);
   #endif
   return o;
  }
  half4 Frag(V i):SV_Target {
   float x=i.shape.x,y=i.shape.y,leaf=i.shape.z,seed=i.shape.w;
   float r=i.distanceFog.x;
   float visit=1.-smoothstep(9.,_Softening,r);
   float distant=smoothstep(15.,43.,r);
   float edge=1.-abs(x);
   float gap=max(.0001,fwidth(edge));
   float pressure=.87+.13*sin(11.*y+seed*4.);
   float pen=(.9+.8*visit)*pressure*clamp(_ScaledScreenParams.y/1080.,.8,1.6);
   float nib=saturate(pen+.46-edge/gap)*(1.-smoothstep(.22,.62,gap));
   float atten=visit*(.82+.18*leaf);
   float margin=.38+.22*seed+.04*sin(7.*x);
   float fold=.5+.5*sign(x);
   float block=lerp(smoothstep(margin-.016,margin+.016,y),fold,leaf);
   float rise=lerp(.91,1.,smoothstep(2.,7.,r));
   half3 col=i.paint*rise*lerp(.79,1.,block);
   // A narrow broken central rib, not a glossy reflection.
   float aa=max(.001,fwidth(x));
   float cut=saturate(.45+(.013-abs(x))/aa)*(1.-smoothstep(.1,.47,aa));
   float side=saturate(.52+(.009-abs(x-.045))/aa)*(1.-smoothstep(.065,.28,aa));
   float taper=1.-smoothstep(.59,.91,y);
   float ridge=side*leaf*taper*.48+(.08*step(.74,y)+.11)*nib*leaf;
   col=lerp(col,_Ridge.rgb,ridge*atten);
   col=lerp(col,_Drawing.rgb,max(cut*leaf*taper*.83,nib*.93)*atten);
   col=sdTreeAir(col,i.world,r,seed);
   return half4(MixFog(col,i.distanceFog.y),1);
  }
  half4 Depth(V i):SV_Target{return 0;}
  ENDHLSL
  Pass {
   Name "Cut silhouette"
   Tags {"LightMode"="UniversalForwardOnly"}
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile_fog
   ENDHLSL
  }
  Pass {
   Name "DepthOnly"
   Tags {"LightMode"="DepthOnly"}
   ColorMask 0
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex Vert
   #pragma fragment Depth
   ENDHLSL
  }
  // Match the camera depth prepass to the same cutout and wind as the foreground.
  Pass {
   Name "DepthNormals"
   Tags {"LightMode"="DepthNormals"}
   ColorMask 0
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex Vert
   #pragma fragment Depth
   ENDHLSL
  }
 }
}
