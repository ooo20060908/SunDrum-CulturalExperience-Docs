Shader "SunDrum/Pendant Ink"
{
 Properties
 {
  _Ink("Umber contour",Color)=(.23,.143,.118,1)
  _Thread("Gold thread",Color)=(.93,.72,.41,1)
  _Glaze("Paper tint",Color)=(1,1,1,1)
  _Gain("Ink density",Range(0,1))=.78
 }
 SubShader
 {
  Tags{ "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
  Pass
  {
   Cull Off
   HLSLPROGRAM
   #pragma target 3.0
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_fog
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   CBUFFER_START(UnityPerMaterial)
   half4 _Ink,_Thread,_Glaze;
   half _Gain;
   CBUFFER_END
   struct Attr { float4 p:POSITION; float2 uv:TEXCOORD0; half4 c:COLOR; };
   struct Out { float4 p:SV_POSITION; float2 uv:TEXCOORD0; half4 c:COLOR; float2 depthInfo:TEXCOORD1; };
   Out vert(Attr i)
   {
    Out o;float3 ws=TransformObjectToWorld(i.p.xyz);o.p=TransformWorldToHClip(ws);o.uv=i.uv;o.c=i.c;
    o.depthInfo=float2(ComputeFogFactor(o.p.z),distance(ws,GetCameraPositionWS()));return o;
   }
   half4 frag(Out i):SV_Target
   {
    float range=i.depthInfo.y;
    float x=i.uv.x, y=i.uv.y, ax=abs(x);
    float fw=max(.003,fwidth(x));
    float edge=saturate(.5+(ax-.944)/fw)*saturate(.14/fw);
    float rib=x-.026*sin(8.*y);
    float vein=saturate(.5+(.025-abs(rib))/fw)*saturate(.065/fw)*(1.-saturate(y));
    float vis=(1.-smoothstep(.14,.65,fw))*(1.-smoothstep(9.,25.,range));
    half3 color=i.c.rgb*_Glaze.rgb;
    // Flower petals use y=1.1, leaf cards use [0,1], threads use (0.35,1).
    if(y>1.05)
    {
     half t=smoothstep(.43,.53,i.c.g);
     color=lerp(color,_Thread.rgb,.68)-_Thread.rgb*(.13-.09*t);
     edge*=.87;
    }else{
     color*=.91+.09*smoothstep(.32,.4,y+.07*x);
    }
    color=lerp(color,_Ink.rgb,_Gain*vis*edge*(.67+.27*step(x,0.)));
    color=lerp(color,_Thread.rgb,vis*(vein*.48+.08*edge*step(0.,x)));
    color*=lerp(.92,1.,smoothstep(1.5,7.,range));
    #if defined(FOG_LINEAR) || defined(FOG_EXP) || defined(FOG_EXP2)
     color=lerp(color,unity_FogColor.rgb,.11*smoothstep(17.,37.,range));
    #endif
    return half4(MixFog(color,i.depthInfo.x),1);
   }
   ENDHLSL
  }
  Pass
  {
   Name "DepthOnly"
   Tags{"LightMode"="DepthOnly"}
   ZWrite On ColorMask 0 Cull Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   float4 vert(float4 pos:POSITION):SV_POSITION {return TransformObjectToHClip(pos.xyz);}
   half4 frag():SV_Target {return 0;}
   ENDHLSL
  }
  // Match the camera depth prepass to the same cutout and wind as the foreground.
  Pass
  {
   Name "DepthNormals"
   Tags{"LightMode"="DepthNormals"}
   ZWrite On ColorMask 0 Cull Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   float4 vert(float4 pos:POSITION):SV_POSITION {return TransformObjectToHClip(pos.xyz);}
   half4 frag():SV_Target {return 0;}
   ENDHLSL
  }
 }
}
