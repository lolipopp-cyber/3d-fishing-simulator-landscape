Shader "Fishing/Water"
{
    Properties
    {
        [Normal] _NormalTex ("Normal", 2D) = "bump" {}
        [NoScaleOffset] _CloudTex ("Clouds", 2D) = "black" {}
        _Shallow ("Shallow", Color) = (0.10, 0.42, 0.42, 1)
        _Deep ("Deep", Color) = (0.006, 0.055, 0.095, 1)
        _Clarity ("Absorption per metre", Float) = 0.30
        _Distort ("Distortion", Float) = 0.045
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-50" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            ZWrite On
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _NormalTex_ST;
                half4 _Shallow, _Deep;
                float _Clarity, _Distort;
            CBUFFER_END
            TEXTURE2D(_NormalTex); SAMPLER(sampler_NormalTex);
            #include "SkyCommon.hlsl"
            float4 _WaveA[4];      // xy direction * frequency, z amplitude, w speed
            float _WaterTime, _ReflectionOn, _WaterLight;
            float4 _WaterCentre;

            struct A { float4 v : POSITION; };
            struct V { float4 pos : SV_POSITION; float3 ws : TEXCOORD0; float4 sp : TEXCOORD1; float fog : TEXCOORD2; float3 n : TEXCOORD3; };

            V vert (A i)
            {
                V o;
                float3 ws = TransformObjectToWorld(i.v.xyz);
                float2 g = 0;
                float fade = saturate(1.2 - distance(ws.xz, _WaterCentre.xz) / 140) * (1 + 1.1 * saturate((ws.z - 90) / 90));
                for (int k = 0; k < 4; k++)
                {
                    float p = dot(ws.xz, _WaveA[k].xy) + _WaterTime * _WaveA[k].w;
                    ws.y += sin(p) * _WaveA[k].z * fade;
                    g += cos(p) * _WaveA[k].z * _WaveA[k].xy * fade;
                }
                o.ws = ws;
                o.n = normalize(float3(-g.x, 1, -g.y));
                o.pos = TransformWorldToHClip(ws);
                o.sp = ComputeScreenPos(o.pos);
                o.fog = ComputeFogFactor(o.pos.z);
                return o;
            }

            half4 frag (V i) : SV_Target
            {
                float dist = distance(_WorldSpaceCameraPos, i.ws);
                float2 uv = i.ws.xz;
                float3 n1 = UnpackNormal(SAMPLE_TEXTURE2D(_NormalTex, sampler_NormalTex, uv * 0.115 + _WaterTime * float2(0.014, 0.010)));
                float3 n2 = UnpackNormal(SAMPLE_TEXTURE2D(_NormalTex, sampler_NormalTex, uv.yx * 0.043 - _WaterTime * float2(0.008, 0.006)));
                float3 n3 = UnpackNormal(SAMPLE_TEXTURE2D(_NormalTex, sampler_NormalTex, uv * 0.009 + _WaterTime * float2(0.002, 0.0014)));
                float nearW = saturate(1 - dist / 45), midW = saturate(1 - dist / 220);
                float2 nx = n1.xy * 0.42 * nearW + n2.xy * 0.42 * midW + n3.xy * 0.34;
                float3 N = normalize(i.n + float3(nx.x, 0, nx.y));
                float3 Vd = normalize(_WorldSpaceCameraPos - i.ws);

                float2 suv = i.sp.xy / i.sp.w;
                float eye = i.sp.w;
                float2 ruv = suv + N.xz * _Distort * saturate(8 / dist + 0.15);
                float d0 = LinearEyeDepth(SampleSceneDepth(suv), _ZBufferParams) - eye;
                float d1 = LinearEyeDepth(SampleSceneDepth(ruv), _ZBufferParams) - eye;
                if (d1 < 0) { ruv = suv; d1 = d0; }       // never pull foreground pixels under water
                float3 bed = SampleSceneColor(ruv);

                float light = _WaterLight;
                float3 absorb = exp(-max(d1, 0) * _Clarity * float3(1.9, 0.85, 0.70));
                float3 body = lerp(_Shallow.rgb, _Deep.rgb, 1 - exp(-max(d1, 0) * 0.30)) * light;
                float3 col = lerp(body, bed, absorb);

                float fres = 0.02 + 0.98 * pow(1 - saturate(dot(N, Vd)), 5);
                fres = lerp(fres, min(fres, 0.72), saturate(dist / 60));
                float3 R = reflect(-Vd, N);
                R.y = max(R.y, 0.02);
                R = normalize(R);
                float3 refl = SkyColor(R, 1.5);
                if (_ReflectionOn > 0.5 && dist < 160)
                {
                    // short march through the depth buffer; misses fall back to the sky
                    float stepLen = 0.35 + dist * 0.035;
                    float3 p = i.ws + float3(0, 0.03, 0);
                    float2 hit = 0.5;
                    float found = 0;
                    for (int k = 0; k < 14; k++)
                    {
                        p += R * stepLen;
                        float4 sp = ComputeScreenPos(TransformWorldToHClip(p));
                        float2 q = sp.xy / max(sp.w, 0.001);
                        if (sp.w < 0.1 || any(q < 0) || any(q > 1)) break;
                        float behind = sp.w - LinearEyeDepth(SAMPLE_TEXTURE2D_X_LOD(_CameraDepthTexture, sampler_PointClamp, q, 0).r, _ZBufferParams);
                        if (behind > 0 && behind < stepLen * 2.2 + 0.4)
                        {
                            float2 e = min(q, 1 - q);
                            hit = q;
                            found = saturate(min(e.x, e.y) * 14) * 0.92;
                            break;
                        }
                        stepLen *= 1.28;
                    }
                    refl = lerp(refl, SAMPLE_TEXTURE2D_X_LOD(_CameraOpaqueTexture, sampler_LinearClamp, hit, 0).rgb, found);
                }
                col = lerp(col, refl, saturate(fres));

                Light sun = GetMainLight();
                float3 H = normalize(sun.direction + Vd);
                float nh = saturate(dot(N, H));
                float glint = pow(nh, 420) * 5 + pow(nh, 60) * 0.10;
                col += sun.color * glint * saturate(sun.direction.y * 6);
                col += _Shallow.rgb * light * saturate(i.ws.y * 2.2) * 0.10;     // back-lit crests

                float fn = n1.x + n2.y + 0.5 * sin(_WaterTime * 1.3 + uv.x * 0.7 + uv.y * 0.9);
                float foam = saturate(1 - d0 / (0.42 + 0.22 * fn)) * step(0, d0);
                foam = smoothstep(0.25, 0.9, foam + n1.y * 0.45 * step(0.01, foam)) * 0.75;
                col = lerp(col, float3(0.92, 0.96, 0.97) * light, foam);
                col = MixFog(col, i.fog);
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
