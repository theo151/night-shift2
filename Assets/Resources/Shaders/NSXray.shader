// Toon plus an x-ray pass: wherever the car is hidden behind a wall it shows through as a dithered silhouette in its accent colour.
Shader "NightShift/Xray"
{
    Properties
    {
        _BaseColor ("Tint", Color) = (1,1,1,1)
        _MainTex ("Atlas", 2D) = "white" {}
        _Emit ("Emission", Float) = 1
        _Cut ("Cutaway", Float) = 0
        _Spec ("Wet sheen", Float) = 0
        _XCol ("X-ray", Color) = (1,.3,.6,1)
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+450" }
        UsePass "NightShift/Toon/TOON"
        UsePass "NightShift/Toon/SHADOWCASTER"
        UsePass "NightShift/Toon/DEPTHONLY"
        UsePass "NightShift/Toon/DEPTHNORMALS"
        Pass
        {
            Name "Xray"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            ZTest Greater ZWrite Off Cull Back
            HLSLPROGRAM
            #pragma vertex xv
            #pragma fragment xf
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "NSCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor; float4 _MainTex_ST; float4 _XCol; float _Emit, _Cut, _Spec, _Cull;
            CBUFFER_END
            struct A { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 xv(A v) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(v); return TransformObjectToHClip(v.positionOS.xyz); }
            half4 xf(float4 p : SV_POSITION) : SV_Target
            {
                float2 q = floor(p.xy);
                if (fmod(q.x + q.y, 2.) > .5) discard;
                return half4(_XCol.rgb * 1.6, 1);
            }
            ENDHLSL
        }
    }
}
