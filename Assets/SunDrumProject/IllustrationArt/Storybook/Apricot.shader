Shader "SunDrum/Storybook/Apricot Sky"{
 SubShader{
 Tags{"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline"}
 Pass{
 Cull Off ZWrite Off
 HLSLPROGRAM
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "StoryAir.hlsl"
 #pragma vertex vert
 #pragma fragment frag
 struct V{float4 p:SV_POSITION;float3 d:TEXCOORD0;};
 V vert(float3 p:POSITION){V o;o.p=TransformObjectToHClip(p);o.d=p;return o;}
 half4 frag(V i):SV_Target{return half4(sdHorizon(normalize(i.d)),1);}
 ENDHLSL
 }
 }
}
