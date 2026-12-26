Shader "SunDrum/Illustration/Carved Brush" {
 SubShader {
  Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-86" "RenderType"="Transparent" }
  Pass {
   Tags { "LightMode"="SRPDefaultUnlit" }
   ZTest LEqual ZWrite Off Cull Off Offset 0,-1
   Blend SrcAlpha OneMinusSrcAlpha
   HLSLPROGRAM
   #pragma target 3.0
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile_fog
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
  #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
   struct A { float3 p:POSITION; half4 ink:COLOR; float2 uv:TEXCOORD0; };
   struct V { float4 p:SV_POSITION; half4 ink:COLOR; float2 uv:TEXCOORD0; float fog:TEXCOORD1; };
   V Vert(A a){
    V o;
    float3 w=TransformObjectToWorld(a.p);
    o.p=TransformWorldToHClip(w);
    o.ink=a.ink;
    #ifndef UNITY_COLORSPACE_GAMMA
     o.ink.rgb=SRGBToLinear(o.ink.rgb);
    #endif
    o.ink.a*=1.-smoothstep(a.uv.y*.61,a.uv.y,distance(_WorldSpaceCameraPos,w));
    o.uv=a.uv;
    o.fog=ComputeFogFactor(o.p.z);
    return o;
   }
   half4 Frag(V i):SV_Target{
    float aa=clamp(fwidth(i.uv.x),.035,4.);
    float opacity=saturate((.78-abs(i.uv.x))/aa+.5)*saturate(1.94/aa);
    return half4(MixFog(i.ink.rgb,i.fog),i.ink.a*opacity);
   }
   ENDHLSL
  }
 }
}
