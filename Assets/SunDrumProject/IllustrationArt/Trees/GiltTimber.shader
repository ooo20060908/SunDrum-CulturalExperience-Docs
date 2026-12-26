Shader "SunDrum/Gilt Timber"
{
 Properties
 {
  [NoScaleOffset] _Woodgrain ("Flow | ink, glint, wash",2D)="black"{}
  _Ink ("Sepia line",Color)=(.141,.098,.071,1)
  _Dusk ("Violet shadow",Color)=(.302,.227,.24,1)
  _Wood ("Umber",Color)=(.298,.194,.141,1)
  _Copper ("Copper",Color)=(.445,.286,.188,1)
  _Rim ("Amber",Color)=(.785,.584,.333,1)
  _Leaf ("Ochre",Color)=(.676,.412,.209,1)
  _LightLeaf ("Apricot",Color)=(.855,.642,.357,1)
  _Density ("Ink strength", Range(0,1.4))=1.12
  _Glaze ("Gold dry brush", Range(0,1))=.47
  _Key ("Light direction",Vector)=(.75,.7,-.4,0)
 }
 SubShader
 {
  Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque"}
  Pass
  {
   Cull Off
   HLSLPROGRAM
   #pragma target 3.0
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_fog
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   CBUFFER_START(UnityPerMaterial)
    half4 _Ink,_Dusk,_Wood,_Copper,_Rim,_Leaf,_LightLeaf;
    float4 _Key;
    half _Density,_Glaze;
   CBUFFER_END
   TEXTURE2D(_Woodgrain);
   SAMPLER(sampler_Woodgrain);
   struct Attributes { float4 p:POSITION; float3 n:NORMAL; float2 uv:TEXCOORD0; float2 tint:TEXCOORD1; };
   struct Varyings { float4 p:SV_POSITION; float3 ws:TEXCOORD0; float3 n:TEXCOORD1; float4 tex:TEXCOORD2; float2 depthInfo:TEXCOORD3; };
   Varyings vert(Attributes a)
   {
     Varyings o;
     o.ws=TransformObjectToWorld(a.p.xyz); o.p=TransformWorldToHClip(o.ws);
     o.n=TransformObjectToWorldNormal(a.n); o.tex=float4(a.uv,a.tint);
     o.depthInfo=float2(ComputeFogFactor(o.p.z),distance(o.ws,GetCameraPositionWS()));return o;
   }
   half4 frag(Varyings i):SV_Target
   {
     float range=i.depthInfo.y;
     half fade=1-smoothstep(9.,26.,range);
     half farWash=smoothstep(17.,37.,range);
     float x=i.tex.x, y=i.tex.y;
     half3 color;
     if(i.tex.z>.5)
     {
       float ax=x-.5;
       float stemOffset=ax-.015*sin(9.*y+4.*i.tex.w);
       float aa=max(.002,fwidth(ax));
       float vis=fade*(1.-smoothstep(.09,.41,aa));
       float rib=saturate(.5+(.012-abs(stemOffset))/aa)*saturate(.05/aa);
       float rim=saturate(.5+(abs(ax)-.475)/aa)*saturate(.07/aa);
       float tone=i.tex.w+.085*y+.064*step(0.,stemOffset);
       color=lerp(_Copper.rgb,_Leaf.rgb,.27+.73*smoothstep(.27,.38,tone));
       color=lerp(color,_LightLeaf.rgb,.72*smoothstep(.73,.8,tone));
       if(i.tex.w>1.1)
       {
         // Small hanging corollas stay in the ochre family at both ends.
         color=lerp(_Rim.rgb,_LightLeaf.rgb,.4+.26*smoothstep(.52,.58,y));
       }
       color=lerp(color,_Ink.rgb,.94*vis*rim);
       color=lerp(color,_Rim.rgb,vis*(.18*rim*step(0.,ax)+.21*rib*(1.-y)));
       color=lerp(color,_Leaf.rgb,.17*farWash);
     }
     else
     {
       half3 mask=SAMPLE_TEXTURE2D(_Woodgrain,sampler_Woodgrain,i.tex.xy).rgb;
       float3 n=SafeNormalize(i.n);
       float key=dot(n,SafeNormalize(_Key.xyz));
       // Cambium follows the wood UVs, including knots on the buttress roots.
       float lay=mask.b-.5;
       float curve=sin(6.283*x+1.3*sin(y*2.+i.tex.w));float tone=.24*key+.77*curve+.22*lay+.085*(i.tex.w-.5);
       half3 shade=lerp(_Dusk.rgb,_Ink.rgb,.37);
       color=lerp(shade,_Wood.rgb,smoothstep(-.29,-.22,tone));
       color=lerp(color,_Copper.rgb,smoothstep(.49,.56,tone));
       color*=.986+.045*lay;
       float facing=abs(dot(n,GetWorldSpaceNormalizeViewDir(i.ws)));
       float edge=(1.-smoothstep(.026,.104,facing))*smoothstep(.04,.54,key);
       float broken=mask.g*smoothstep(.25,.62,mask.b);
       color=lerp(color,_Rim.rgb,fade*saturate(_Glaze*(broken+.46*edge)));
       color=lerp(color,_Ink.rgb,fade*saturate(smoothstep(.085,.76,mask.r)*_Density));
       color=lerp(color,_Wood.rgb,.19*farWash);
     }
     color*=lerp(.925,1.,smoothstep(1.5,7.,range));
     #if defined(FOG_LINEAR) || defined(FOG_EXP) || defined(FOG_EXP2)
      color=lerp(color,unity_FogColor.rgb,.11*farWash);
     #endif
     return half4(MixFog(color,i.depthInfo.x),1);
   }
   ENDHLSL
  }
  Pass
  {
   Name "DepthOnly"
   Tags{"LightMode"="DepthOnly"}
   ZWrite On ColorMask 0 Cull Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   float4 vert(float4 pos:POSITION):SV_POSITION { return TransformObjectToHClip(pos.xyz); }
   half4 frag():SV_Target {return 0;}
   ENDHLSL
  }
  // Match the camera depth prepass to the same cutout and wind as the foreground.
  Pass
  {
   Name "DepthNormals"
   Tags{"LightMode"="DepthNormals"}
   ZWrite On ColorMask 0 Cull Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   float4 vert(float4 pos:POSITION):SV_POSITION { return TransformObjectToHClip(pos.xyz); }
   half4 frag():SV_Target {return 0;}
   ENDHLSL
  }
 }
}



