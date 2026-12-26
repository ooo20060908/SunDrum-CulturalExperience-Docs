Shader "SunDrum/Story illustration"
{
 Properties
 {
  _MainTex ("Illustration",2D)="white" {}
  _Color ("Tint",Color)=(1,1,1,1)
  _Disc ("Circular crop", Float)=0
 }
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+100" "RenderType"="Transparent" }
  Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
  HLSLINCLUDE
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
  TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
  CBUFFER_START(UnityPerMaterial)
   half4 _Color;
   float _Disc;
  CBUFFER_END
  struct V { float4 pos:SV_POSITION;float2 uv:TEXCOORD0;half4 tint:COLOR; };
  V Project(float4 p:POSITION,float2 uv:TEXCOORD0,half4 tint:COLOR) {
   V o;o.pos=TransformObjectToHClip(p.xyz);o.uv=uv;o.tint=tint;return o;
  }
  half4 Ink(V i):SV_Target {
   half4 c=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv)*_Color*i.tint;
   if(_Disc>0)c.a*=1-smoothstep(.489,.498,distance(i.uv,.5));
   return c;
  }
  half4 Paper(V i):SV_Target {
    float raw=SampleSceneDepth(i.pos.xy/_ScaledScreenParams.xy);
    clip(LinearEyeDepth(raw,_ZBufferParams)-LinearEyeDepth(i.pos.z,_ZBufferParams)+.002);
    return Ink(i);
  }
  ENDHLSL
  Pass
  {
   Name "Drum Illustration"
   Tags {"LightMode"="UniversalForward"}
   HLSLPROGRAM
   #pragma vertex Project
   #pragma fragment Ink
   ENDHLSL
  }
  Pass
  {
   Name "Floating story"
   Tags {"LightMode"="StoryArt"}
   ZTest Always
   HLSLPROGRAM
   #pragma vertex Project
   #pragma fragment Paper
   ENDHLSL
  }
 }
}
