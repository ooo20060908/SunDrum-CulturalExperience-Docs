Shader "SunDrum/Amber Contours" {
 Properties{
  _Ink("Contour ink",Color)=(.235,.094,.108,.55)
  _Width("Nib width at 1080p",Range(.5,2.5))=1.07
  _Reach("Fade distance",Range(8,60))=27
  _Contact("Contact shade",Range(0,1))=.32
 }
 SubShader{
  Tags {"RenderPipeline"="UniversalPipeline"}
  Pass{
   Cull Off ZTest Always ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.5
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
   CBUFFER_START(UnityPerMaterial)
   float4 _Ink;
   float _Width,_Reach,_Contact;
   CBUFFER_END
   struct V{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
   V vert(uint index:SV_VertexID){V o;o.pos=GetFullScreenTriangleVertexPosition(index);o.uv=GetFullScreenTriangleTexCoord(index);return o;}
   float depthAt(float2 uv){return LinearEyeDepth(SampleSceneDepth(uv),_ZBufferParams);}
   half4 frag(V i):SV_Target {
    float2 p=i.uv;
    float z=depthAt(p);
    if(z>_Reach)return half4(0,0,0,0);
    float2 d=max(1,_Width*_ScaledScreenParams.y/1080.)/_ScaledScreenParams.xy;
    float4 v=float4(depthAt(p+float2(d.x,0)),depthAt(p-float2(d.x,0)),depthAt(p+float2(0,d.y)),depthAt(p-float2(0,d.y)));
    float4 q=(v-z)/max(z,.1);
    float4 edge=smoothstep(.005,.024,q);
    float ink=saturate(dot(edge,float4(.64,.49,.65,.47)));
    float fade=(1-smoothstep(6,_Reach,z))*(.78+.22*smoothstep(2,7,z));
    float4 crevice=saturate(-q*135)*(1-smoothstep(.02,.075,-q));
    float occlusion=max(min(1,crevice.x+crevice.y),min(1,crevice.z+crevice.w));
    return half4(_Ink.rgb,fade*max(ink*_Ink.a,occlusion*_Contact));
   }
   ENDHLSL
  }
 }
}
