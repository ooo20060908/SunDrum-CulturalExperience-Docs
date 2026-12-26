Shader "Hidden/SunDrum/Monsoon"
{
 SubShader
 {
  Tags { "RenderPipeline" = "UniversalPipeline" }
  Cull Off ZWrite Off ZTest Always
  HLSLINCLUDE
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
  float4 _OriginRadius, _WaveTint, _Weather; // width, desaturation, rain, wetness
  float _Flood;
  float hash21(float2 p) {
    float3 a=frac(p.xyx*float3(.1031,.11369,.13787));
    a+=dot(a,a.yzx+19.19);
    return frac((a.x+a.y)*a.z);
  }
  float eye(float d) { return LinearEyeDepth(d,_ZBufferParams); }
  float sceneEye(float4 clipPos) {
    return eye(SampleSceneDepth(clipPos.xy/_ScaledScreenParams.xy));
  }
  ENDHLSL
  // Rasterize only the visible fragments of both original hierarchies.
  Pass
  {
   Name "Visible subjects"
   HLSLPROGRAM
   #pragma vertex Project
   #pragma fragment Mask
   float4 Project(float3 p:POSITION):SV_POSITION {return TransformObjectToHClip(p);}
   half Mask(float4 p:SV_POSITION):SV_Target {
    float z=sceneEye(p);
    clip(z+.006+.0006*z-eye(p.z));
    return 1;
   }
   ENDHLSL
  }
  Pass
  {
   Name "Rainforest wave"
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Wave
   #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
   TEXTURE2D_X(_KeepColor);
   float ripple(float2 p, float phase) {
    float2 cell=floor(p);
    float seed=hash21(cell);
    float t=frac(_Time.y*1.46+seed+phase);
    float r=length(frac(p)-.5-.28*(float2(hash21(cell+29),hash21(cell+67))-.5));
    float w=clamp(fwidth(r),.008,.1);
    float ring=1-smoothstep(.009,.023+w,abs(r-.32*t));
    return ring*(1-t)*smoothstep(0,.08,t)*step(.32,seed);
   }
   half4 Wave(Varyings i):SV_Target {
    float2 uv=i.texcoord;
    half4 src=SAMPLE_TEXTURE2D_X(_BlitTexture,sampler_LinearClamp,uv);
    float raw=SampleSceneDepth(uv);
    #if !UNITY_REVERSED_Z
     raw=lerp(UNITY_NEAR_CLIP_VALUE,1,raw);
    #endif
    float3 ws=ComputeWorldSpacePosition(uv,raw,UNITY_MATRIX_I_VP);
    float3 diff=ws-_OriginRadius.xyz;
    float d=length(diff);
    // Broad irregular rim around a thin hot line. Fade the far canopy and sky last.
    float edge=d-_OriginRadius.w+.14*sin(2*diff.y+diff.x)+.11*sin(diff.z*3-diff.x*2+_Time.y*2);
    float spread=_Weather.x;
    float inside=max(_Flood,1-smoothstep(-spread,spread,edge));
    float keep=SAMPLE_TEXTURE2D_X(_KeepColor,sampler_PointClamp,uv).r;
    float3 n=cross(ddy(ws),ddx(ws));
    float up=abs(n.y)*rsqrt(max(dot(n,n),1e-13));
    float ground=smoothstep(.67,.94,up)*(1-smoothstep(2.4,3.3,ws.y))*(1-smoothstep(11,26,eye(raw)));
    float2 bed=ws.xz;
    float wet=ground*_Weather.w;
    float puddle=smoothstep(-.55,.48,sin(bed.x*2.4+sin(bed.y*4))+.66*sin(bed.y*3.5-bed.x*.8));
    float splash=ripple(bed*1.55,0)+.74*ripple(bed*1.87+13.7,.51);
    float sheen=pow(1-saturate(abs(normalize(ws-_WorldSpaceCameraPos).y)),3)*puddle;
    float gray=dot(src.rgb,float3(.252,.653,.095));
    gray=gray*(.83-.32*wet)+.015+.014*_Weather.z+wet*(.21*sheen+.34*splash);
    float3 col=lerp(src.rgb,gray.xxx,inside*_Weather.y);
    float band=abs(edge)/spread;
    float glow=.82*exp2(-band*band*53)+.44*exp2(-band*band*2)+.12*exp2(-band*band*.23);
    col+=_WaveTint.rgb*glow*(1-_Flood);
    return half4(lerp(col,src.rgb,keep),src.a);
   }
   ENDHLSL
  }
  // A volume of slanted drops fixed in world space, wrapped around the camera.
  Pass
  {
   Name "Rain threads"
   Blend SrcAlpha OneMinusSrcAlpha
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex Fall
   #pragma fragment Drop
   struct Thread { float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float opacity:TEXCOORD1; };
   Thread Fall(uint id:SV_VertexID) {
    float seed=floor(id/6.0);
    uint k=id%6;
    float2 corner=float2(k==1||k==2||k==4,k==2||k>=4)*2-1;
    float3 h=float3(hash21(float2(seed,21)),hash21(float2(seed,36)),hash21(float2(seed,6)));
    float t=_Time.y;
    float3 box=float3(25,13,25);
    float3 pos=h*box+float3(-.78,-(8+h.x*3),.32)*t;
    pos=_WorldSpaceCameraPos+(frac((pos-_WorldSpaceCameraPos)/box+.5)-.5)*box;
    float depth=distance(_WorldSpaceCameraPos,pos);
    float lengthScale=.07+h.z*.085;
    pos+=float3(.08,1,-.035)*lengthScale*corner.y;
    pos+=UNITY_MATRIX_V[0].xyz*corner.x*max(.006,depth*.001);
    Thread o;
    o.pos=TransformWorldToHClip(pos);
    o.uv=corner;
    o.opacity=smoothstep(.7,2.4,depth)*(1-smoothstep(8,12,depth))*(.27+.25*h.y)*_Weather.z;
    return o;
   }
   half4 Drop(Thread i):SV_Target {
    clip(sceneEye(i.pos)-eye(i.pos.z));
    return half4(.94,.955,.975,i.opacity*saturate(1-abs(i.uv.x))*(1-i.uv.y*i.uv.y));
   }
   ENDHLSL
  }
 }
}
