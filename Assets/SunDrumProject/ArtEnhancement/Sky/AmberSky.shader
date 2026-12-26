Shader "SunDrum/Sky • Honey clouds" {
 Properties {
  _Horizon("Horizon",Color)=(1,.54,.24,1)
  _Zenith("Zenith",Color)=(.90,.32,.21,1)
  _Light("Lit Clouds",Color)=(1,.91,.62,1)
  _Shade("Cloud Underside",Color)=(.88,.42,.29,1)
  _SunRadius("Sun Radius",Range(.007,.13))=.052
  _Halo("Scattering",Range(0,2))=.8
  _Coverage("Cloud Coverage",Range(.1,.85))=.48
  _CloudScale("Cloud Scale",Range(.25,5))=1.75
  _Exposure("Sky Exposure",Range(.2,3))=1.34
 }
 SubShader {
 Tags {"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline"}
 Cull Off ZWrite Off
 Pass {
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 CBUFFER_START(UnityPerMaterial)
 float4 _Horizon,_Zenith,_Light,_Shade;
 float _SunRadius,_Halo,_Exposure,_Coverage,_CloudScale;
 CBUFFER_END
 struct V {float4 pos:SV_POSITION;float3 dir:TEXCOORD0;};
 V vert(float3 p:POSITION){V o;o.pos=TransformObjectToHClip(p);o.dir=p;return o;}
 float hash(float2 p){
  float3 q=frac(p.xyx*.1031);q+=dot(q,q.yzx+33.33);return frac((q.x+q.y)*q.z);
 }
 float cloudNoise(float2 p){
   float2 a=floor(p),b=frac(p);b=b*b*(3.-2.*b);
   return lerp(lerp(hash(a),hash(a+float2(1,0)),b.x),lerp(hash(a+float2(0,1)),hash(a+1),b.x),b.y);
 }
 float cloud(float2 uv){
  float n=0,w=.54;
  [unroll]for(int j=0;j<5;j++){
   n+=w*cloudNoise(uv);w*=.5;uv=mul(float2x2(1.78,1.1,-1.1,1.78),uv)+5.6;
  }
  return n;
 }
 half4 frag(V i):SV_Target{
  float3 d=normalize(i.dir);
  float3 sun=GetMainLight().direction;
  float y=saturate(d.y);
  float r=length(d-sun);
  float3 gold=float3(1,.67,.23);
  float3 sky=lerp(_Horizon.rgb,_Zenith.rgb,smoothstep(.08,1,y));
  sky+=gold*(.23+.73*exp(-2.9*r))+float3(1,.76,.4)*exp(-6*abs(y-.17))*.48;
  float2 p=d.xz*_CloudScale/(y+.13);
  float n=cloud(p);
  float a=smoothstep(.02,.18,y)*smoothstep(.98-_Coverage,1.012-_Coverage,n);
  float shade=cloud(p+.16*sun.xz+float2(-.04,.17));
  float t=smoothstep(-.04,.09,n-shade);
  float rim=1-smoothstep(1.02-_Coverage,1.058-_Coverage,n);
  float3 clouds=lerp(_Shade.rgb+sky*.36,1.36*_Light.rgb,t*.78+rim*.22);
  clouds+=rim*gold*.63;
  sky=lerp(sky,clouds,a*.92*smoothstep(.09,.4,r));
  sky+=_Halo*(gold*exp(-5*r)+float3(1,.79,.39)*1.42*exp(-14*r));
  sky+=float3(4.9,4.35,2.8)*(1-smoothstep(_SunRadius-.0015,_SunRadius+.0015,r));
  return half4(sky*_Exposure,1);
 }
 ENDHLSL
 }
 }
}
