Shader "SunDrum/AmberParticle"
{
    Properties
    {
        [MainTexture] _BaseMap ("Particle Mask", 2D) = "white" {}
        [HDR][MainColor] _BaseColor ("Tint", Color) = (1,1,1,1)
        _Energy ("Emission", Range(0,10)) = 1
        _Opacity ("Opacity", Range(0,1)) = 1
        _Core ("Luminous Core", Range(.04,.6)) = .16
        _Halo ("Scattered Light", Range(0,1)) = .2
        _Near ("Near Fade (m)", Float) = 1
        _Far ("Far Fade (m)", Float) = 50
        _SoftDistance ("Intersection Fade (m)", Range(0,2)) = .5
        [Enum(UnityEngine.Rendering.BlendMode)]_DstBlend ("Destination Blend", Float) = 1
        [IntRange]_Style ("Style (see Environment FX notes)", Range(0,6)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent+30" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off
            ZWrite Off
            Blend One [_DstBlend]
            ColorMask RGB
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            float _SDSparkle;
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST, _BaseColor;
                float _Energy, _Opacity, _Core, _Halo, _Near, _Far, _DstBlend, _Style, _SoftDistance;
            CBUFFER_END

            struct InV { float4 p:POSITION; float2 uv:TEXCOORD0; half4 tint:COLOR; };
            struct OutV { float4 p:SV_POSITION; float2 uv:TEXCOORD0; half4 tint:COLOR; };
            OutV Vert (InV v)
            {
                OutV o;
                float3 world = TransformObjectToWorld(v.p.xyz);
                o.p = TransformWorldToHClip(world);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.tint = v.tint * _BaseColor;
                float d = length(world - _WorldSpaceCameraPos.xyz);
                o.tint.a *= smoothstep(.1, max(.15,_Near), d) * (1 - smoothstep(_Far * .53, _Far, d)) * _Opacity;
                return o;
            }
            half4 Frag (OutV i): SV_Target
            {
                float2 p = i.uv * 2 - 1;
                float rr = dot(p,p);
                half4 mask = SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv);
                half3 col = i.tint.rgb;
                half a = i.tint.a;
                if (_Style < 1.5 && _SoftDistance>.0001 && unity_OrthoParams.w<.5)
                {
                    float depth = SampleSceneDepth(GetNormalizedScreenSpaceUV(i.p));
                    float wall = LinearEyeDepth(depth, _ZBufferParams);
                    float particle = LinearEyeDepth(i.p.z, _ZBufferParams);
                    a *= saturate((wall-particle) / max(_SoftDistance,.001));
                }
                if (_Style < .5) // Warm core, darker apricot halo
                {
                    float core = exp2(-rr / max(.001, _Core*_Core));
                    float corona = exp2(-5.2 * rr) * (1-smoothstep(.44,1.0,rr));
                    col = lerp(col, float3(1,1,1), .31 * core);
                    a *= core + _Halo * corona * (.42 + .58 * mask.a);
                }
                else if (_Style < 1.5) // Local vapour, wisps at the edges
                {
                    float cloud = sin(p.x*9.1 + 2.9*p.y) * sin(p.y*6.1 - p.x*3.4);
                    float streak = sin(17*p.y+2.9*sin(6*p.x));
                    float density = saturate(1.0-rr*1.15 + .12*cloud + .066*streak);
                    a *= density*density * (.55 + .45*mask.a) * (1-smoothstep(.62,1,rr));
                }
                else if (_Style < 2.5) // Airborne and waterborne POLYGON leaf
                {
                    col *= mask.rgb * (.78 + .22 * i.uv.y);
                    a *= mask.a;
                }
                else if (_Style < 3.5) // Slender petal, rolled on one side
                {
                    float2 q=float2((p.x-.23*p.y*p.y+.09)*1.52,p.y*1.12);
                    float r=length(q*float2(1-.36*p.y,1));
                    float edge=max(.024,fwidth(r));
                    a *= 1-smoothstep(1-edge,1+edge,r);
                    col *= lerp(float3(1,.44,.27),float3(1,1.12,1.21),i.uv.y);
                    col += .25*exp2(-45.0*(q.x-.17)*(q.x-.17))*float3(1,.72,.14);
                }
                else if (_Style < 4.5) // Water glints lie horizontally
                {
                    float shine = exp2(-4*p.x*p.x - 48*p.y*p.y);
                    a *= _SDSparkle * saturate(mask.a * .95 + shine) * (1-smoothstep(.48,1,rr));
                }
                else if (_Style < 5.5) // Diffuse, interrupted foam rings
                {
                    float arc = sin(12*p.x+2*sin(5*p.y))*sin(9*p.y-2*p.x);
                    float radial = abs(.71 - sqrt(rr) + .102*arc);
                    a *= (1-smoothstep(.025,.15,radial)) * saturate(.55 + .93*arc);
                }
                else // Water droplets
                {
                    a *= saturate(mask.a + .32 * exp2(-5*rr)) * (1-smoothstep(.42,1,rr));
                    col *= .8 + .6*saturate(p.y+.36);
                }
                return half4(col*_Energy*a,saturate(a));
            }
            ENDHLSL
        }
    }
}
