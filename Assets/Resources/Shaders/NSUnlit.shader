// Flat colour for signs, glows, particles, UI-in-world. Vertex colour × tint × atlas × emission. Blend modes from script.
Shader "NightShift/Unlit"
{
    Properties
    {
        _BaseColor ("Tint", Color) = (1,1,1,1)
        _MainTex ("Atlas", 2D) = "white" {}
        _Emit ("Emission", Float) = 1
        _Cut ("Cutaway", Float) = 0
        [Enum(UnityEngine.Rendering.BlendMode)] _Src ("Src", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _Dst ("Dst", Float) = 0
        _ZW ("ZWrite", Float) = 1
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "NSCommon.hlsl"
        CBUFFER_START(UnityPerMaterial)
        float4 _BaseColor; float4 _MainTex_ST; float _Emit, _Cut, _Src, _Dst, _ZW, _Cull;
        CBUFFER_END
        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
        struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct V { float4 positionCS : SV_POSITION; float3 wp : TEXCOORD0; float4 col : COLOR; float2 uv : TEXCOORD1; float3 n : TEXCOORD2; };
        V vert(A v)
        {
            UNITY_SETUP_INSTANCE_ID(v); V o;
            o.wp = TransformObjectToWorld(v.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.wp);
            o.col = v.color; o.uv = v.uv * _MainTex_ST.xy + _MainTex_ST.zw; o.n = TransformObjectToWorldNormal(v.normalOS);
            return o;
        }
        ENDHLSL
        Pass
        {
            Name "Unlit"
            Tags { "LightMode" = "UniversalForward" }
            Blend [_Src] [_Dst] ZWrite [_ZW] Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            half4 frag(V i) : SV_Target
            {
                if (_Cut > .5) NSCut(i.wp, i.positionCS.xy);
                float4 t = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv) * i.col * _BaseColor;
                if (_ZW > .5 && t.a < .5) discard;
                return half4(t.rgb * _Emit, t.a);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment df
            #pragma multi_compile_instancing
            half df(V i) : SV_Target { if (_Cut > .5) NSCut(i.wp, i.positionCS.xy); if (SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a * i.col.a < .5) discard; return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment nf
            #pragma multi_compile_instancing
            half4 nf(V i) : SV_Target { if (_Cut > .5) NSCut(i.wp, i.positionCS.xy); if (SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a * i.col.a < .5) discard; return half4(normalize(i.n), 0); }
            ENDHLSL
        }
    }
}
