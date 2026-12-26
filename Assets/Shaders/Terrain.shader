Shader "Fishing/Terrain"
{
    // Sand to grass by height with a noisy border, so the edge never follows the triangles.
    Properties
    {
        [NoScaleOffset] _SandTex ("Sand", 2D) = "white" {}
        [NoScaleOffset] _GrassTex ("Grass", 2D) = "white" {}
        [NoScaleOffset] _NoiseTex ("Noise", 2D) = "gray" {}
        _SandTint ("Sand Tint", Color) = (1.25, 1.15, 1, 1)
        _GrassTint ("Grass Tint", Color) = (0.95, 1.35, 0.75, 1)
        _GrassFrom ("Grass Height", Float) = 1.9
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _SandTint, _GrassTint;
            float _GrassFrom;
        CBUFFER_END
        ENDHLSL
        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_SandTex); SAMPLER(sampler_SandTex);
            TEXTURE2D(_GrassTex); SAMPLER(sampler_GrassTex);
            TEXTURE2D(_NoiseTex); SAMPLER(sampler_NoiseTex);

            struct A { float4 v : POSITION; float3 n : NORMAL; };
            struct V { float4 pos : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float fog : TEXCOORD2; };
            V vert (A i)
            {
                V o;
                o.ws = TransformObjectToWorld(i.v.xyz);
                o.pos = TransformWorldToHClip(o.ws);
                o.n = TransformObjectToWorldNormal(i.n);
                o.fog = ComputeFogFactor(o.pos.z);
                return o;
            }
            half4 frag (V i) : SV_Target
            {
                float3 n = normalize(i.n);
                float2 uv = i.ws.xz;
                float wide = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, uv * 0.017).r;
                float fine = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, uv * 0.13).g;
                float g = smoothstep(-0.35, 0.35, i.ws.y - _GrassFrom - (wide - 0.5) * 1.8 - (fine - 0.5) * 0.9);
                // two scales hide the tiling
                float3 sand = SAMPLE_TEXTURE2D(_SandTex, sampler_SandTex, uv * 0.45).rgb * lerp(0.82, 1.12, wide) * _SandTint.rgb;
                float3 grass = SAMPLE_TEXTURE2D(_GrassTex, sampler_GrassTex, uv * 0.40).rgb * lerp(0.72, 1.18, wide) * _GrassTint.rgb;
                float3 c = lerp(sand, grass, g);
                c *= lerp(0.52, 1, smoothstep(0.02, 0.45, i.ws.y));       // damp sand at the waterline

                InputData d = (InputData)0;
                d.positionWS = i.ws;
                d.normalWS = n;
                d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.ws);
                d.shadowCoord = TransformWorldToShadowCoord(i.ws);
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.pos);
                d.bakedGI = SampleSH(n);
                d.shadowMask = 1;
                SurfaceData s = (SurfaceData)0;
                s.albedo = c;
                s.smoothness = 0.12;
                s.occlusion = 1;
                s.alpha = 1;
                half4 col = UniversalFragmentPBR(d, s);
                col.rgb = MixFog(col.rgb, i.fog);
                return half4(col.rgb, 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On
            ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 vert (float4 v : POSITION) : SV_POSITION { return TransformObjectToHClip(v.xyz); }
            half4 frag (float4 p : SV_POSITION) : SV_Target { return p.z; }
            ENDHLSL
        }
    }
}
