Shader "SunDrum/Silhouette embers"
{
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+160" }
  Pass
  {
   Cull Off ZWrite Off ZTest LEqual
   Blend SrcAlpha OneMinusSrcAlpha
   HLSLPROGRAM
   #pragma vertex Particle
   #pragma fragment Spark
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   CBUFFER_START(UnityPerMaterial)
   float4 _Portal; // xyz sphere centre, w convergence
   float _Opacity;
   CBUFFER_END
   struct V {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;};
   V Particle(float3 portrait:POSITION,float2 corner:TEXCOORD0,float4 offset:TEXCOORD1,float4 ink:COLOR) {
    V o;
    float seed=offset.w;
    float t=_Time.y*(.85+seed*.75)+seed*96;
    float3 flutter=float3(sin(t),cos(t*1.3),sin(t*.7));
    float3 silhouette=TransformObjectToWorld(portrait)+flutter*(.004+pow(seed,10)*.038);
    float ease=smoothstep(0,1,saturate(_Portal.w*1.25-seed*.25));
    float3 orb=_Portal.xyz+offset.xyz+.007*flutter;
    float3 p=lerp(silhouette,orb,ease)+flutter*(ease*(1-ease)*.26);
    float size=lerp(.0068,.013,ease)*(.8+.48*seed);
    p+=(UNITY_MATRIX_V[0].xyz*corner.x+UNITY_MATRIX_V[1].xyz*corner.y)*size;
    o.pos=TransformWorldToHClip(p);
    o.uv=corner;
    o.color=float4(lerp(ink.rgb,float3(1.88,1.32,.83),ease),_Opacity*(.87+.12*sin(t*3)));
    return o;
   }
   half4 Spark(V i):SV_Target {
    half a=saturate(1-dot(i.uv,i.uv));
    return half4(i.color.rgb,i.color.a*a);
   }
   ENDHLSL
  }
 }
}
