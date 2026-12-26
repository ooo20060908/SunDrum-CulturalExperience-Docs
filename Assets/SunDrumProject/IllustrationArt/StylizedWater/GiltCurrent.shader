Shader "SunDrum/Illustration/Gold on Water" {
 Properties {
   [Toggle(_FALLING)]_Fall("Cascade ribbons",Float)=0
   _Ink("Smoky plum",Color)=(.32,.26,.30,1)
   _Shadow("Muted bronze",Color)=(.57,.45,.38,1)
   _Wash("Diluted amber",Color)=(.78,.60,.39,1)
   _Sky("Pale apricot",Color)=(.91,.76,.53,1)
   _Light("Ivory paint",Color)=(1,.935,.817,1)
   _Speed("Current speed",Range(0,3))=.14
   _Scale("Stroke density",Range(.25,2))=1
   _Edge("Bank foam width",Range(.01,.24))=.072
   _Glint("Glint strength",Range(0,1))=.85
   _Alpha("Opacity",Range(0,1))=.91
   _Tide("Ripple rings",Range(0,1))=.8
   [HDR]_Gilt("Gold leaf",Color)=(1,.7,.35,1)
   _Curl("Gold meanders",Range(0,1))=.95
 }
 SubShader {
  Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent-20" "RenderType"="Transparent"}
  Pass {
   Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
   HLSLPROGRAM
   #pragma target 3.0
   #pragma vertex vert
   #pragma fragment frag
   #pragma shader_feature_local _FALLING
   #pragma multi_compile_fog
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
   CBUFFER_START(UnityPerMaterial)
   half4 _Ink,_Shadow,_Wash,_Sky,_Light,_Gilt;
   float _Speed,_Scale,_Edge,_Glint,_Alpha,_Tide,_Fall,_Curl;
   CBUFFER_END
   float _SDMotion,_SDSparkle;
   struct V { float4 p:SV_POSITION; float2 uv:TEXCOORD0; float3 w:TEXCOORD1; float fog:TEXCOORD2; };
   V vert(float3 p:POSITION,float2 uv:TEXCOORD0){
     V v; v.w=TransformObjectToWorld(p);v.p=TransformWorldToHClip(v.w);
     v.uv=uv;v.fog=ComputeFogFactor(v.p.z);return v;
   }
   // Signed fields give the long, tapering edges of a brush rather than a reflected highlight.
   float cut(float x) {
     float d=clamp(.55*fwidth(x),.0003,.10);
     return smoothstep(-d,d,x);
   }
   float ribbon(float x,float width){
     float d=clamp(.55*fwidth(x),.0003,.08);
     return (1.-smoothstep(width-d,width+d,abs(x)))*saturate(width/d);
   }
   half4 frag(V v):SV_Target{
     float u=v.uv.x, s=v.uv.y;
     float t=_Time.y*_SDMotion*_Speed;
     float3 c;
     #ifdef _FALLING
       // The secondary sheet is narrower and gets only one bright streak.
       float x=u+.022*sin(1.6*s-t*.54+4.*u)+.008*sin(3.1*s-t*.9);
       float broad=sin(15.*x*_Scale+.27*sin(s*1.3-t*.71));
       float side=min(u,1.-u);
       c=lerp(_Shadow.rgb,_Wash.rgb,cut(broad+.44));
       c=lerp(c,_Sky.rgb,cut(broad-.7)*.84);
       float tail=.5+.5*sin((s-t)*2.5+10.*u);
       float thread=ribbon(x-.57-.04*sin(s-t*.37),.013+.032*tail);
       float echo=ribbon(x-.17,.008+.018*(1.-tail))*smoothstep(.54,.98,_Scale);
       c=lerp(c,_Light.rgb,_Glint*saturate(thread+echo+cut(s-4.83+.1*sin(u*29.))));
       c=lerp(c,_Ink.rgb,1.-cut(side-.012));
     #else
       float raw=SampleSceneDepth(GetNormalizedScreenSpaceUV(v.p));
       float gap=LinearEyeDepth(raw,_ZBufferParams)+TransformWorldToView(v.w).z;
       float depth=max(0.,gap)*max(.08,abs(GetWorldSpaceNormalizeViewDir(v.w).y));
       float h=s*_Scale;
       float k=h-t;
       float phase=k*2.18+.34*sin(k*.92);
       float arc=sin(phase);
       float bank=abs(2.*u-1.+.17*sin(.91*h+.17*t)+.061*arc);
       float island=sin(2.1*h+.49*arc+u*7.-.36*t)+.43*sin(4.2*u+1.4*h-.17*t);
       // Three unlit fields. The outside bend holds the darkest ground.
       c=lerp(_Wash.rgb,_Shadow.rgb,cut(bank-.52+.089*island));
       c=lerp(c,_Ink.rgb,.75*cut(bank-.80+.062*island));
       float low=1.-cut(bank-.32+.104*island);
       c=lerp(c,_Sky.rgb,.77*low);
       // One broad river of gold, a tapered companion, and occasional short horizontal dashes.
       float bend=.5+.159*arc+.052*sin(phase*.6+1.);
       float pressure=.5+.5*cos(phase*1.81+.3*sin(k));
       float dist=u-bend;
       float mainStroke=ribbon(dist,.012+.048*pressure);
       float companion=ribbon(dist-.084-.025*sin(phase),.009+.006*pressure)
                       *smoothstep(-.08,.51,cos(.74*k+u*.8));
       float dashAxis=sin(3.95*k+u*1.8+.32*sin(4.9*u+k*.83));
       float dash=ribbon(dashAxis,.055)*smoothstep(.32,.92,cos(11.*u-k*.9))*_Tide;
       float spark=lerp(.87,1.,saturate(_SDSparkle));
       float core=saturate(mainStroke+companion*.88)*_Curl;
       c=lerp(c,_Gilt.rgb,core);
       c=lerp(c,_Light.rgb,saturate(core*(.47+.39*pressure)+dash)*_Glint*spark);
       float foam=ribbon(depth-.59*_Edge,.15*_Edge)*smoothstep(-.26,.35,island);
       c=lerp(c,_Gilt.rgb,.70*foam);
     #endif
     return half4(MixFog(c,v.fog),_Alpha);
   }
   ENDHLSL
  }
 }
}
