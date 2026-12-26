Shader "SunDrum/LightShaft" {
 Properties { [HDR]_Color("Daylight",Color)=(1,.81,.39,.06) }
 SubShader {
 Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent+10" "RenderType"="Transparent"}
 Pass {
 Blend SrcAlpha One ZWrite Off Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct v2f {float4 p:SV_POSITION;float2 uv:TEXCOORD0;float d:TEXCOORD1;};
 CBUFFER_START(UnityPerMaterial)
 half4 _Color;
 CBUFFER_END
 v2f vert(float4 pos:POSITION,float2 uv:TEXCOORD0) {
  v2f o;o.p=TransformObjectToHClip(pos.xyz);o.uv=uv;o.d=distance(GetCameraPositionWS(),TransformObjectToWorld(pos.xyz));return o;
 }
 half4 frag(v2f i):SV_Target{
  float k=saturate(1-abs(i.uv.x*2-1)); float f=saturate(1-abs(i.uv.y*2-1));
  return half4(_Color.rgb,_Color.a*k*k*f*(2-f)*saturate((50-i.d)/18)*saturate((i.d-1)/4));
 }
 ENDHLSL
 }
 }
}
