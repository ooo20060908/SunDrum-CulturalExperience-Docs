Shader "SunDrum/Illustration/Paper Contours" {
 Properties{
  _Ink("Walnut ink",Color)=(.135,.054,.05,.91)
  _Width("Brush at 1080p",Range(.5,3.5))=2
  _Reach("Faint by (metres)",Range(8,80))=44
 }
 SubShader {
  Tags {"RenderPipeline"="UniversalPipeline"}
  Pass {
   Cull Off ZTest Always ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.5
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
   CBUFFER_START(UnityPerMaterial)
    float4 _Ink;
    float _Width,_Reach;
   CBUFFER_END
   struct V{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
   V vert(uint id:SV_VertexID){V o;o.pos=GetFullScreenTriangleVertexPosition(id);o.uv=GetFullScreenTriangleTexCoord(id);return o;}
   float depth(float2 uv){return LinearEyeDepth(SampleSceneDepth(uv),_ZBufferParams);}
   float4 delta(float2 uv,float2 d,float z){
    float2 x=float2(d.x,0),y=float2(0,d.y);
    return (float4(depth(uv+x),depth(uv-x),depth(uv+y),depth(uv-y))-z)/max(z,2.);
   }
   float stroke(float4 v,float t){
    // Opposing slopes cancel on floors and ramps. Depth boundaries remain on the near surface.
    float2 tip=max(v.xz,v.yw);
    float2 contrast=tip-abs(min(v.xz,v.yw))*.94;
    float2 marks=smoothstep(.006*t,.032*t,contrast);
    float tiny=max(min(v.x,v.y),min(v.z,v.w));
    return saturate(max(marks.x,marks.y)+.24*min(marks.x,marks.y))*(1.-.91*smoothstep(.024,.14,tiny));
   }
   half4 frag(V i):SV_Target{
    float2 p=i.uv;
    float raw=SampleSceneDepth(p);
    float z=LinearEyeDepth(raw,_ZBufferParams);
    if(z>_Reach)return 0;
    float2 px=rcp(_ScaledScreenParams.xy);
    float unit=clamp(_ScaledScreenParams.y/1080.,.45,2.4);
    float4 core=delta(p,px,z);
    float4 wing=delta(p,px*clamp(round(_Width*unit),2.,4.),z);
    float ink=stroke(core,1.);
    float shoulder=stroke(wing,1.86);
    if(ink+shoulder<.001)return 0;
    #if !UNITY_REVERSED_Z
     raw=lerp(UNITY_NEAR_CLIP_VALUE,1.,raw);
    #endif
    float3 w=ComputeWorldSpacePosition(p,raw,UNITY_MATRIX_I_VP);
    float2 paper= w.xy + w.z*float2(.62,-.47);
    float grain=.52+.24*sin(dot(paper,float2(7.1,11.4)))+.20*sin(dot(paper,float2(18.9,-17.)));
    float fade=1.-smoothstep(11.,_Reach,z);
    float pressure=(_Width-1.)*unit*(.84+.42*grain)*lerp(1.,.56,smoothstep(4.,17.,z));
    float edge=max(ink,shoulder*saturate(pressure));
    float crowd=dot(step(.045,wing),float4(1,1,1,1));
    float density=1.-.89*smoothstep(1.22,3.08,crowd);density*=1.-.23*smoothstep(15.,26.,z)*smoothstep(3.8,8.,w.y);
    float a=edge*fade*density*(.91+.09*grain)*saturate(.65+unit*.35);
    return half4(_Ink.rgb,_Ink.a*a);
   }
   ENDHLSL
  }
 }
}
