Shader "SunDrum/River" {
 Properties {
  _Color("Pool", Color)=(.05,.28,.25,.86)
  _Foam("Reflected sky",Color)=(.75,.93,.84,1)
  _Grain("Ripples",2D)="gray" {}
 }
 SubShader {
 Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent"}
 Pass {
 Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_fog
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct v2f {float4 p:SV_POSITION;float3 world:TEXCOORD0;half fog:TEXCOORD1;float2 uv:TEXCOORD2;};
 CBUFFER_START(UnityPerMaterial)
 half4 _Color,_Foam;
 CBUFFER_END
 TEXTURE2D(_Grain);SAMPLER(sampler_Grain);
 v2f vert(float4 pos:POSITION,float2 uv:TEXCOORD0) {
  v2f o;o.world=TransformObjectToWorld(pos.xyz);o.p=TransformWorldToHClip(o.world);o.fog=ComputeFogFactor(o.p.z);o.uv=uv;return o;
 }
 half4 frag(v2f i):SV_Target{
  float2 p=i.world.xz;
  float a=SAMPLE_TEXTURE2D(_Grain,sampler_Grain,p*float2(.12,.42)).x;
  float b=SAMPLE_TEXTURE2D(_Grain,sampler_Grain,p.yx*float2(.51,.085)).x;
  float3 dir=normalize(GetCameraPositionWS()-i.world);
  half f=pow(1-saturate(dir.y+.21*(a-b)),3);
  half edge=smoothstep(.75,.96,abs(i.uv.x*2-1)+.18*(a-.6));
  half3 col=lerp(_Color.rgb*float3(.62,.78,.68),_Foam.rgb,.25*f+.03*b+.33*edge);
  col+=_Foam.rgb*pow(saturate(a*b*1.19),11)*1.55 + .16*f*a;
  return half4(MixFog(col,i.fog),_Color.a);
 }
 ENDHLSL
 }
 }
}

