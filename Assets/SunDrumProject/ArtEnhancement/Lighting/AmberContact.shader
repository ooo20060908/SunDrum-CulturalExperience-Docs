Shader "SunDrum/Contact shade"{
 Properties{ _Color("Penumbra",Color)=(.145,.065,.095,.58) }
 SubShader{
 Tags{"Queue"="Transparent-30" "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent"}
 Pass{
 Blend SrcAlpha OneMinusSrcAlpha Cull Off ZWrite Off Offset -1,-1
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_fog
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 CBUFFER_START(UnityPerMaterial)
 float4 _Color;
 CBUFFER_END
 struct V{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float fog:TEXCOORD1;};
 V vert(float3 p:POSITION,float2 uv:TEXCOORD0){
 V o;o.pos=TransformObjectToHClip(p);o.uv=uv;o.fog=ComputeFogFactor(o.pos.z);return o;
 }
 half4 frag(V i):SV_Target{
 float2 q=abs(i.uv*2-1);float d=length(pow(q,1.55));
 float f=1-smoothstep(.12,.95,d);
 return half4(MixFog(_Color.rgb,i.fog),_Color.a*f);
 }
 ENDHLSL
 }
 }
}
