Shader "SunDrum/Illustration/Meadow leaf"
{
    Properties
    {
        _Bend ("Breeze (m)", Range(0,0.06)) = 0.016
        _SoftStart ("Detail falloff (m)", Float) = 14
        _SoftEnd ("Last visible grass (m)", Float) = 34
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque" }
        Cull Off
        ZWrite On
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float _Bend, _SoftStart, _SoftEnd;
        CBUFFER_END
        float _SDMotion, _SDBreeze;
        struct AppData {
            float4 vertex : POSITION;
            half4 tint : COLOR;
            float4 foot : TEXCOORD0; // xyz shared by the blade, w = bend weight
        };
        struct Paint {
            float4 clip : SV_POSITION;
            half3 tint : TEXCOORD0;
            half fog : TEXCOORD1;
        };
        Paint Vert(AppData v) {
            Paint o;
            float3 foot = TransformObjectToWorld(v.foot.xyz);
            float3 w = TransformObjectToWorld(v.vertex.xyz);
            float distanceFromEye = distance(foot, GetCameraPositionWS());
            float detail = 1.0 - smoothstep(_SoftStart, _SoftEnd, distanceFromEye);
            float phase = dot(foot.xz, float2(1.1,0.64)) + _Time.y * _SDMotion * 1.22;
            float drift = (sin(phase)+0.3*sin(phase*1.7))*_Bend*_SDBreeze;
            w.xz += float2(drift,0.36*drift) * v.foot.w;
            // Collapse individual silhouettes into the painted underlayer, never rotate towards the camera.
            o.clip = TransformWorldToHClip(lerp(foot,w,detail));
            o.tint = v.tint.rgb;
            #ifndef UNITY_COLORSPACE_GAMMA
                o.tint = SRGBToLinear(o.tint);
            #endif
            o.fog = ComputeFogFactor(o.clip.z);
            return o;
        }
        half4 Frag(Paint i) : SV_Target {
            return half4(MixFog(i.tint,i.fog),1);
        }
        ENDHLSL
        Pass
        {
            Name "Grass"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            ENDHLSL
        }
  // Match the camera depth prepass to the same cutout and wind as the foreground.
  Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            ENDHLSL
        }
    }
}

