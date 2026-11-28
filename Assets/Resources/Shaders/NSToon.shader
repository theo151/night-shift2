// The world shader. Flat vertex colours (alpha < 1 = emissive), a banded sun with tinted shadow, hard pixel shadows,
// quantised neon point lights that pool on wet ground, and the cutaway. Outlines and fog are added by NightShift/Pixel.
Shader "NightShift/Toon"
{
    Properties
    {
        _BaseColor ("Tint", Color) = (1,1,1,1)
        _MainTex ("Atlas", 2D) = "white" {}
        _Emit ("Emission", Float) = 1
        _Cut ("Cutaway", Float) = 0
        _Spec ("Wet sheen", Float) = 1
        _XCol ("X-ray", Color) = (1,.3,.6,1)
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "NSCommon.hlsl"
        CBUFFER_START(UnityPerMaterial)
        float4 _BaseColor; float4 _MainTex_ST; float4 _XCol; float _Emit, _Cut, _Spec, _Cull;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "Toon"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS : SV_POSITION; float3 wp : TEXCOORD0; float3 n : TEXCOORD1; float4 col : COLOR; float2 uv : TEXCOORD2; };
            V vert(A v)
            {
                UNITY_SETUP_INSTANCE_ID(v); V o;
                o.wp = TransformObjectToWorld(v.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.wp);
                o.n = TransformObjectToWorldNormal(v.normalOS); o.col = v.color; o.uv = v.uv * _MainTex_ST.xy + _MainTex_ST.zw;
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                if (_Cut > .5) NSCut(i.wp, i.positionCS.xy);
                float3 n = normalize(i.n);
                // animated billboards: frames sit side by side in the atlas band 256..376; each sign runs its own phase
                float2 uv = i.uv;
                if (uv.y > 256. / 512. && uv.y < 376. / 512.)
                {
                    float ph = frac(sin(dot(floor(i.wp.xz / 6), float2(12.9898, 78.233))) * 43758.5453);
                    uv.x += fmod(floor(_NS_Time * 3 + ph * 4), 4) * (48. / 512.);
                }
                float4 tx = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
                float3 alb = i.col.rgb * _BaseColor.rgb * tx.rgb;
                float emit = (1 - i.col.a * tx.a) * 7 * _Emit;
                Light L = GetMainLight(TransformWorldToShadowCoord(i.wp));
                float ndl = dot(n, L.direction);
                float sun = ndl > .18 ? 1 : ndl > -.05 ? .55 : 0;
                sun *= L.shadowAttenuation > .5 ? 1 : 0;
                float3 amb = lerp(_NS_GroundAmb, _NS_SkyAmb, n.y * .5 + .5);
                float3 c = alb * (amb + L.color * sun) + alb * _NS_ShadowTint * (1 - sun) * .35;
                // rim from the sky on edges facing away from the camera (one pixel band, sold by the outline pass)
                float up = saturate(n.y);
                float wet = _NS_Wet * _Spec * smoothstep(.7, .95, up);
                c *= 1 - wet * .35;
                #if defined(_ADDITIONAL_LIGHTS) || defined(_CLUSTER_LIGHT_LOOP)
                InputData inputData = (InputData)0; inputData.positionWS = i.wp; inputData.normalWS = n;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                uint pixelLightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(pixelLightCount)
                    Light l = GetAdditionalLight(lightIndex, i.wp, half4(1,1,1,1));
                    float a = l.distanceAttenuation * saturate(dot(n, l.direction) * .6 + .4);
                    float b = a > .5 ? 1 : a > .2 ? .6 : a > .07 ? .28 : 0;
                    c += alb * l.color * b * 1.2;
                    // wet ground mirrors the neon as a hard-edged sheen
                    c += l.color * (a > .12 ? .5 : 0) * wet;
                LIGHT_LOOP_END
                #endif
                // a few neon tubes flicker like they're dying
                float cell = frac(sin(dot(floor(i.wp.xz / 4) + floor(i.wp.y / 4) * 7, float2(41.3, 289.1))) * 15731.7);
                if (cell < .08) emit *= frac(sin(floor(_NS_Time * 11 + cell * 50) * 91.7) * 4375.5) > .3 ? 1 : .08;
                c += alb * emit;
                return half4(c, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0 Cull Back
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex sv
            #pragma fragment sf
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 sv(A v) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(v);
                float3 p = TransformObjectToWorld(v.positionOS.xyz), n = TransformObjectToWorldNormal(v.normalOS);
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(p, n, _LightDirection)));
            }
            half4 sf() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex dv
            #pragma fragment df
            #pragma multi_compile_instancing
            struct A { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS : SV_POSITION; float3 wp : TEXCOORD0; };
            V dv(A v) { UNITY_SETUP_INSTANCE_ID(v); V o; o.wp = TransformObjectToWorld(v.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.wp); return o; }
            half df(V i) : SV_Target { if (_Cut > .5) NSCut(i.wp, i.positionCS.xy); return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex nv
            #pragma fragment nf
            #pragma multi_compile_instancing
            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS : SV_POSITION; float3 n : TEXCOORD0; float3 wp : TEXCOORD1; };
            V nv(A v) { UNITY_SETUP_INSTANCE_ID(v); V o; o.wp = TransformObjectToWorld(v.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.wp); o.n = TransformObjectToWorldNormal(v.normalOS); return o; }
            half4 nf(V i) : SV_Target { if (_Cut > .5) NSCut(i.wp, i.positionCS.xy); return half4(NormalizeNormalPerPixel(i.n), 0); }
            ENDHLSL
        }
    }
}
