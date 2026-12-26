#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
#ifndef SUN_DRUM_STORY_AIR
#define SUN_DRUM_STORY_AIR
// Pigments sampled from the four scene drawings. Values in this include are sRGB.
float3 sdPigment(float3 s){
 #ifdef UNITY_COLORSPACE_GAMMA
 return s;
 #else
 return SRGBToLinear(s);
 #endif
}
float3 sdHorizon(float3 d){
 float az=atan2(d.x,d.z);
 float y=d.y;
 float3 honey=sdPigment(float3(1,.844,.58));
 float3 sky=lerp(honey,sdPigment(float3(.968,.55,.316)),smoothstep(.06,.37,y));
 float t=y-.187-.023*sin(az*13.)-.011*sin(az*34.+.7);
 float bank=.018+.013*sin(az*51.)+.009*sin(az*29.);
 float stripe=1.-smoothstep(bank,bank+.0025,abs(t));
 float tail=1.-smoothstep(.002,.004,abs(t+.027));
 return lerp(sky,honey, max(stripe*.91,tail*.5)*smoothstep(.1,.19,y));
}
// Keep the near grove opaque. At distance the leaf clusters, trunks and ridges
// converge into the same cut-paper value groups, with gaps of apricot sky.
float3 sdTreeAir(float3 rgb,float3 pos,float range,float id){
 float3 viewDir=SafeNormalize(pos-GetCameraPositionWS());
 float grove=smoothstep(32.,51.,pos.z);float show=smoothstep(13.,37.,range);
 float3 tintA=sdPigment(float3(.45,.255,.248));
 float3 tintB=sdPigment(float3(.77,.49,.385));
 float3 wash=lerp(tintA,tintB,smoothstep(23.,46.,range+4.*id));
 rgb=lerp(rgb,wash,show*lerp(.54,.33,grove));
 float ridge=pos.y+.68*sin(pos.x*.75)+.6*sin(pos.z*.8)+id*.5;
 float layer=smoothstep(23.,41.,range)*smoothstep(5.1,10.5,ridge);
 float3 distancePaint=lerp(sdPigment(float3(.79,.52,.42)),sdPigment(float3(.902,.66,.491)),smoothstep(35.,47.,range));
 rgb=lerp(rgb,distancePaint,.56*layer*(1.-grove*.85));
 // The silhouette itself remains the original forest. Reduce its contrast overhead.
 float opening=smoothstep(17.,31.,range)*smoothstep(.125,.282,viewDir.y)*(1.-grove*.95);
 return lerp(rgb,sdHorizon(viewDir),opening);
}
#endif
