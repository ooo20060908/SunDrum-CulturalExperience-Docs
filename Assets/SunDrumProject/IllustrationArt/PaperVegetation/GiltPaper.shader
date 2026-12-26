Shader "SunDrum/Gilt Paper Garden"
{
 Properties
 {
  _Root ("Root wash",Color)=(.32,.21,.17,1)
  _Face ("Midtone",Color)=(.65,.36,.21,1)
  _Rim ("Edge paint",Color)=(.95,.8,.6,1)
  _Ink ("Contour",Color)=(.16,.08,.07,1)
  _Line ("Line width",Range(0,2))=1
  _Wind ("Wind travel",Range(0,.16))=.05
  _Light ("Petal glow",Range(0,1))=0
 }
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
  Cull Off
  HLSLINCLUDE
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
  CBUFFER_START(UnityPerMaterial)
   float4 _Root,_Face,_Rim,_Ink;
   float _Wind,_Line,_Light;
  CBUFFER_END
  float _SDGlow, _SDBreeze, _SDMotion;
  struct InV {float3 p:POSITION;float2 uv:TEXCOORD0;float2 traits:TEXCOORD1;UNITY_VERTEX_INPUT_INSTANCE_ID};
  struct OutV {float4 p:SV_POSITION;float4 info:TEXCOORD0;float2 depthInfo:TEXCOORD1;};
  OutV vert(InV v) {
   UNITY_SETUP_INSTANCE_ID(v);
   OutV o;
   float3 w=TransformObjectToWorld(v.p);
   float t=_Time.y*_SDMotion;
   float r=dot(w.xz,float2(1.25,.73));
   float sway=sin(t*1.26+r)*.76+sin(t*2.11-r*.6+w.y*1.3)*.24;
   w.xz+=_Wind*_SDBreeze*max(v.p.y,0)*float2(sway,.42*cos(t+r));
   o.p=TransformWorldToHClip(w);
   o.depthInfo=float2(ComputeFogFactor(o.p.z),distance(w,GetCameraPositionWS()));
   o.info=float4(v.uv,v.traits);
   return o;
  }
  float mark(float d,float width,float aa) {
   return saturate(.5+(width*_Line-abs(d))/aa)*saturate(width*5/aa);
  }
  half4 frag(OutV i):SV_Target {
   float x=i.info.x,y=i.info.y,k=i.info.z,v=i.info.w;
   float range=i.depthInfo.y;
   float ax=abs(x),aw=max(fwidth(x),.0001),ah=max(fwidth(y),.0001);
   float edge=1.-ax;
   float tooth=.019*sin(21.*y+v*33.)+.007*sin(y*49.);
   float paper=(1.-smoothstep(.18,.65,aw))*(1.-smoothstep(9.,25.,range));
   float rib=mark(x-.64*tooth,.017,aw)*(1.-smoothstep(.69,.95,y));
   float rim=mark(edge-.064-tooth,.015,aw)*smoothstep(.17,.62,y);
   float border=mark(edge,.022,aw);
   float warmSide=smoothstep(-.06,.07,x-tooth);
   float gold=.12*rim;
   float ink=border*(.94-.14*warmSide);
   float3 c;
   if(k<.5) {
    // A separate cut on each half and interrupted veins, anchored in the paper UVs.
    float fold=y+.16*v+.13*warmSide-.105*ax+1.7*tooth;
    c=lerp(_Root.rgb,_Face.rgb,.16+.77*smoothstep(.44,.49,fold)+.07*y);
    c=lerp(c,_Rim.rgb,.2*smoothstep(.97,1.03,fold));
    float s=y-.163*ax+.071*ax*ax-.14*ax*y+.053*warmSide+.21*v+.36*tooth;
    float vein=mark(frac(s*3.8)-.5,.026,(ah+.16*aw)*3.8)*saturate(1.2-ax*1.27)*smoothstep(.08,.3,y);
    ink+=.8*rib+.51*vein;
    ink+=.47*mark(x+.044-tooth,.013,aw)*(1.-y);
   } else if(k<1.5) {
    // A single petal wash, with broken tips instead of a rounded glossy centre.
    c=lerp(_Root.rgb,_Face.rgb,.58+.42*smoothstep(.34,.4,y+.076*ax+tooth));
    c=lerp(c,_Rim.rgb,.14*smoothstep(.79,.85,y+tooth));
    ink=.48*ink+.19*mark(ax-.39+.14*y+tooth,.018,aw)*(1.-y)+.08*rib;
    gold=.61*gold+.26*mark(1.-y,.019,ah);
   } else if(k<2.5) {
    c=lerp(_Root.rgb,_Face.rgb,.21+.76*smoothstep(.34,.41,y+.1*v+.065*x));
    ink+=.61*rib;
   } else {
    c=lerp(_Root.rgb,_Face.rgb,.71+.25*smoothstep(.54,.61,y));
    ink*=.19;gold=0;
   }
   c=lerp(c,_Rim.rgb,saturate(gold)*paper);
   c=lerp(c,_Ink.rgb,saturate(ink)*paper);
   c+=_Light*_SDGlow*_Rim.rgb*(.047+.068*y)*(1.-saturate(ink));
   c*=lerp(.88,1.,smoothstep(1.5,6.,range));
   float farWash=smoothstep(17.,37.,range);
   c=lerp(c,_Face.rgb,.17*farWash);
   #if defined(FOG_LINEAR) || defined(FOG_EXP) || defined(FOG_EXP2)
    c=lerp(c,unity_FogColor.rgb,.11*farWash);
   #endif
   return half4(MixFog(c,i.depthInfo.x),1);
  }
  half4 depthOnly(OutV i):SV_Target {return 0;}
  ENDHLSL
  Pass {
   Name "Brush"
   Tags {"LightMode"="UniversalForwardOnly"}
   HLSLPROGRAM
   #pragma target 3.0
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_fog
   #pragma multi_compile_instancing
   ENDHLSL
  }
  Pass {
   Name "Silhouette"
   Tags {"LightMode"="DepthOnly"}
   ColorMask 0
   HLSLPROGRAM
   #pragma target 3.0
   #pragma vertex vert
   #pragma fragment depthOnly
   #pragma multi_compile_instancing
   ENDHLSL
  }
  // Match the camera depth prepass to the same cutout and wind as the foreground.
  Pass {
   Name "Normal silhouette"
   Tags {"LightMode"="DepthNormals"}
   ColorMask 0
   HLSLPROGRAM
   #pragma target 3.0
   #pragma vertex vert
   #pragma fragment depthOnly
   #pragma multi_compile_instancing
   ENDHLSL
  }
 }
}



