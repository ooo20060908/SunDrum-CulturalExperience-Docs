Shader "SunDrum/Amber Run"{
 Properties{
 [Toggle(_CASCADE)]_IsFall("Waterfall",Float)=0
 _Deep("Channel",Color)=(.11,.39,.38,1)
 _Shallow("Shore",Color)=(.35,.62,.53,1)
 [HDR]_Foam("Foam",Color)=(.92,.94,.77,1)
 [HDR]_Gold("Sky Band",Color)=(1,.7,.28,1)
 _Speed("Flow m/s",Range(0,5))=.32
 _Scale("Wave Frequency",Range(.2,4))=1.23
 _Depth("Shore Depth",Range(.05,1.5))=.45
 _Reflection("Sky Reflection",Range(0,1))=.65
 _Sparkle("Glimmer",Range(0,4))=1.45
 _Alpha("Opacity",Range(0,1))=.82
 _FoamWidth("Edge Foam",Range(.01,1))=.11
 }
 SubShader{
 Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent-20" "RenderType"="Transparent"}
 Pass{
 Cull Off Blend SrcAlpha OneMinusSrcAlpha ZWrite Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma shader_feature_local _CASCADE
 #pragma multi_compile_fog
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
 #pragma multi_compile_fragment _ _SHADOWS_SOFT
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
 CBUFFER_START(UnityPerMaterial)
 half4 _Deep,_Shallow,_Gold,_Foam;
 float _Speed,_Scale,_Depth,_Reflection,_Sparkle,_Alpha,_FoamWidth;
 CBUFFER_END
 float _SDMotion,_SDSparkle;
 struct V{float4 p:SV_POSITION;float2 uv:TEXCOORD0;float3 world:TEXCOORD1;float fog:TEXCOORD2;};
 V vert(float3 p:POSITION,float2 uv:TEXCOORD0){
  V o;o.world=TransformObjectToWorld(p);o.p=TransformWorldToHClip(o.world);o.uv=uv;o.fog=ComputeFogFactor(o.p.z);return o;
 }
 float hash(float2 p){float3 q=frac(p.xyx*.1031);q+=dot(q,q.yzx+33.33);return frac((q.x+q.y)*q.z);}
 float n(float2 p){
  float2 a=floor(p),b=frac(p);b=b*b*(3-2*b);
  return lerp(lerp(hash(a),hash(a+float2(1,0)),b.x),lerp(hash(a+float2(0,1)),hash(a+1),b.x),b.y);
 }
 half4 frag(V i):SV_Target{
  float t=_Time.y*_SDMotion*_Speed;
  float2 q=float2(i.uv.x,i.uv.y-t);
  #ifdef _CASCADE
    float broad=n(q*float2(9,1.45)*_Scale);
    float streak=n(q*float2(32,1.1)*_Scale+float2(broad,.3*t));
    float glint=n(q*float2(48,2.9));
    float strip=smoothstep(.39,.48,streak)+.55*smoothstep(.71,.8,glint);
    float3 c=lerp(_Deep.rgb,_Shallow.rgb,saturate(.44+broad*.65));
    c=lerp(c,_Foam.rgb,saturate(.47*strip+.33*broad+smoothstep(4.2,5,i.uv.y)));
    c+=.63*_Gold.rgb*smoothstep(.72,.78,.6*streak+.4*glint)*_Sparkle*_SDSparkle;
    float alpha=_Alpha*lerp(.49,1,saturate(broad+strip*.35))*smoothstep(0,.1,1-abs(q.x*2-1));
  #else
    Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
    float3 view=GetWorldSpaceNormalizeViewDir(i.world);
    float dist=LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(i.p)),_ZBufferParams)-i.p.w;
    float deep=max(0,dist)*max(.1,abs(view.y));
    float2 p=(float2(q.x*2.6,q.y*.69)+float2(i.world.x*.76,-i.world.z*.28-t*.28))*_Scale;
    float swell=n(p+float2(0,t*.5));
    float wave=n(p*float2(2.2,6.4)+swell*2);
    float rip=n(p*float2(4.5,16)-float2(.5*t,-4*t)+wave);
    float m=wave*.63+rip*.37;
    float3 norm=normalize(float3((swell-.5)*.28,1,(m-.5)*.48));
    float3 refl=reflect(-view,norm);
    half3 env=GlossyEnvironmentReflection(refl,i.world,.19,1);
    float fresnel=pow(1-saturate(dot(view,norm)),3);
    float align=dot(normalize(refl.xz+1e-4),normalize(sun.direction.xz+1e-4));
    float band=pow(saturate(align),22);
    float3 bed=lerp(_Shallow.rgb,_Deep.rgb,smoothstep(0,_Depth,deep))*(.74+.43*swell);
    float3 sky=lerp(env*.69+_Gold.rgb*.15,_Gold.rgb*(.72+.55*m),.25+.65*band);
    float3 c=lerp(bed,sky,saturate(_Reflection*(.15+.89*fresnel+.36*band)));
    float luster=lerp(.68,1,sun.shadowAttenuation);
    c*=luster;
    float brush=smoothstep(.58,.63,m)*smoothstep(.36,.75,swell);
    c+=_Gold.rgb*.31*brush+_Foam.rgb*.095*smoothstep(.74,.81,rip);
    float sweep=smoothstep(.735-.083*band,.795-.079*band,m);
    c+=_Gold.rgb*_Sparkle*_SDSparkle*luster*(sweep*(.43+2.42*band)+smoothstep(.81,.86,rip)*brush*1.5);
    float f=deep/_FoamWidth;
    float foam=1-smoothstep(.07,.16,abs(f-(.26+.42*wave+.16*sin(t*5))));
    c=lerp(c,_Foam.rgb,saturate(foam*(.32+.56*rip)+.24*(1-smoothstep(0,.34,f))));
    float alpha=_Alpha*lerp(.52,1,saturate(deep/_Depth+fresnel*.5+foam+sweep));
  #endif
  return half4(MixFog(c,i.fog),alpha);
 }
 ENDHLSL
 }
 }
}
