Shader "SunDrum/Storybook/Paper ray" {
 Properties{ _Color("Amber wash",Color)=(1,.75,.41,.08) }
 SubShader {
 Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent+10" "RenderType"="Transparent"}
 Pass {
 Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct V{float4 p:SV_POSITION;float2 uv:TEXCOORD0;float d:TEXCOORD1;};
 CBUFFER_START(UnityPerMaterial)
 half4 _Color;
 CBUFFER_END
 V vert(float4 v:POSITION,float2 uv:TEXCOORD0){
  V o;o.p=TransformObjectToHClip(v.xyz);o.uv=uv;o.d=distance(GetCameraPositionWS(),TransformObjectToWorld(v.xyz));return o;
 }
 half4 frag(V i):SV_Target{
  float taper=1.-abs(i.uv.y*2.-1.);
  float edge=1.-smoothstep(.22,.25,abs(i.uv.x-.5-.025*i.uv.y));
  float fade=smoothstep(.0,.44,taper)*smoothstep(3.,11.,i.d)*(1.-smoothstep(28.,49.,i.d));
  return half4(_Color.rgb,_Color.a*edge*fade);
 }
 ENDHLSL
 }
 }
}
