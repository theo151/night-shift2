// The pixel pass, run on the low-res frame before it is upscaled with point sampling:
//  · 1-px outlines on silhouettes (darkened, hue-kept) and 1-px highlights on convex creases (from depth + normals)
//  · banded, dithered depth fog and low street mist
//  · neon glow from HDR emissive pixels, quantised so it stays pixel-crisp
//  · grade, soft roll-off and an ordered-dither posterise (keeps gradients pixel-art without banding mush)
//  · screen-space pixel rain and the hit flash
Shader "NightShift/Pixel"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off ZTest Always Blend Off Cull Off
        Pass
        {
            Name "Pixel"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareNormalsTexture.hlsl"
            #include "NSCommon.hlsl"

            float4 _NS_FogCol, _NS_Fog, _NS_Grade, _NS_Lift, _NS_Flash, _NS_Ol;
            float _NS_Rain, _NS_Levels, _NS_Glow;

            float Eye(int2 p)
            {
                float r = LoadSceneDepth(p);
                #if UNITY_REVERSED_Z
                    r = 1 - r;
                #endif
                return lerp(_ProjectionParams.y, _ProjectionParams.z, r);
            }
            float h11(float x) { return frac(sin(x * 91.17) * 43758.5453); }

            half4 Frag(Varyings input) : SV_Target
            {
                int2 p = (int2)input.positionCS.xy;
                int2 mx = (int2)_BlitTexture_TexelSize.zw - 1;
                float2 uv = input.texcoord;
                float3 c = LOAD_TEXTURE2D_X(_BlitTexture, p).rgb;
                float raw = LoadSceneDepth(p);
                float e = Eye(p);
                float3 n = LoadSceneNormals(p);

                // ---- outlines
                static const int2 o4[4] = { int2(1, 0), int2(-1, 0), int2(0, 1), int2(0, -1) };
                float dEdge = 0, nEdge = 0;
                [unroll] for (int k = 0; k < 4; k++)
                {
                    int2 q = clamp(p + o4[k], 0, mx);
                    float dd = Eye(q) - e;
                    dEdge = max(dEdge, dd);
                    float3 nn = LoadSceneNormals(q);
                    if (dot(n - nn, float3(1, 1, 1)) > .02 && dd > -.08) nEdge = max(nEdge, 1 - dot(n, nn));
                }
                float lum0 = dot(c, float3(.3, .59, .11));
                if (dEdge > _NS_Ol.z) c = lerp(c, c * .22 + _NS_ShadowTint * .03, _NS_Ol.x);
                else if (nEdge > .25) c *= 1 + _NS_Ol.y * (lum0 < 1 ? 1 : .3);

                // ---- glow from emissive (HDR) neighbours
                float3 g = 0;
                static const int2 gt[12] = { int2(2,0), int2(-2,0), int2(0,2), int2(0,-2), int2(1,1), int2(-1,1), int2(1,-1), int2(-1,-1), int2(4,0), int2(-4,0), int2(0,4), int2(0,-4) };
                [unroll] for (int j = 0; j < 12; j++)
                {
                    float3 s = LOAD_TEXTURE2D_X(_BlitTexture, clamp(p + gt[j], 0, mx)).rgb;
                    g += max(0, s - 1.2) * (j < 8 ? .08 : .03);
                }
                c += floor(g * _NS_Glow * 6 + .35) / 6;

                // ---- fog: distance bands and low mist
                float3 wp = ComputeWorldSpacePosition(uv, raw, UNITY_MATRIX_I_VP);
                float f = saturate((e - _NS_Fog.x) / max(_NS_Fog.y, .01));
                float hf = saturate((_NS_Fog.z - wp.y) / max(_NS_Fog.w, .01)) * .65;
                f = max(f, hf) * _NS_FogCol.a;
                f = floor(f * 6 + .5) / 6;   // banded, no screen-door
                c = lerp(c, _NS_FogCol.rgb, f);

                // ---- rain: thin slanted streaks, one column in three
                if (_NS_Rain > 0)
                {
                    float H = _BlitTexture_TexelSize.w;
                    float py = uv.y * H, px = uv.x * _BlitTexture_TexelSize.z + py * .3;
                    float col = floor(px / 3), h = h11(col);
                    if (fmod(px, 3) < 1 && h < _NS_Rain * .6)
                    {
                        float head = H + 20 - frac(_NS_Time * (1.1 + h) + h * 17.3) * (H + 60);
                        float t = py - head;
                        if (t > 0 && t < 5 + h * 4) c = lerp(c, _NS_FogCol.rgb * 2.2 + .12, .45);
                    }
                }

                // ---- grade, roll-off, posterise
                float l = dot(c, float3(.3, .59, .11));
                c = lerp(l.xxx, c, _NS_Grade.a) * _NS_Grade.rgb + _NS_Lift.rgb * saturate(1 - l * 6) * .5;
                c = c / (1 + .16 * c) * 1.16;
                float2 vq = uv * 2 - 1; float vig = saturate(dot(vq, vq) * .5 - .25);
                c *= 1 - vig * .3;
                c = lerp(c, _NS_Flash.rgb, _NS_Flash.a);
                float3 s = LinearToSRGB(saturate(c));
                s = lerp(s, s * s * (3 - 2 * s), .3);           // a touch of S-curve contrast
                s = floor(s * _NS_Levels + .5) / _NS_Levels;
                return half4(SRGBToLinear(s), 1);
            }
            ENDHLSL
        }
    }
}
