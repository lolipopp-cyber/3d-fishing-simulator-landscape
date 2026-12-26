Shader "Fishing/Sky"
{
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            half4 _SkyTop, _SkyHorizon, _SkyGlow, _CloudCol;
            float4 _SunDirW, _MoonDirW;
            float _StarAmt, _WaterTime;

            struct V { float4 pos : SV_POSITION; float3 d : TEXCOORD0; };
            V vert (float4 v : POSITION) { V o; o.pos = TransformObjectToHClip(v.xyz); o.d = v.xyz; return o; }

            float h2 (float2 p) { p = frac(p * float2(123.34, 345.45)); p += dot(p, p + 34.345); return frac(p.x * p.y); }
            float vn (float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(h2(i), h2(i + float2(1, 0)), f.x), lerp(h2(i + float2(0, 1)), h2(i + 1), f.x), f.y);
            }
            float fbm (float2 p) { float a = 0.5, s = 0; for (int k = 0; k < 5; k++) { s += a * vn(p); p = p * 2.03 + 17.1; a *= 0.5; } return s; }

            half4 frag (V i) : SV_Target
            {
                float3 d = normalize(i.d);
                float up = saturate(d.y);
                float3 c = lerp(_SkyHorizon.rgb, _SkyTop.rgb, pow(up, 0.5));
                float s = saturate(dot(d, _SunDirW.xyz));
                c += _SkyGlow.rgb * (pow(s, 6) * 0.45 + pow(s, 48) * 0.5) * (1 - 0.6 * up);
                float sunUp = saturate(_SunDirW.y * 12 + 0.6);
                c += _SkyGlow.rgb * smoothstep(0.99935, 0.99965, s) * 7 * sunUp;

                // stars and a cratered moon
                float2 sp = float2(atan2(d.x, d.z) * 60, asin(clamp(d.y, -1, 1)) * 80);
                float2 cell = floor(sp); float r = h2(cell);
                float2 o = frac(sp) - 0.5 - (float2(h2(cell + 3.1), h2(cell + 7.7)) - 0.5) * 0.6;
                float star = step(0.90, r) * (1 - smoothstep(0.0, 0.10, length(o))) * (0.5 + 0.5 * sin(_WaterTime * (1 + r * 3) + r * 90));
                float m = saturate(dot(d, _MoonDirW.xyz));
                float disc = smoothstep(0.99955, 0.99970, m);
                c += star * _StarAmt * saturate(d.y * 5) * (1 - disc);
                float cr = 0.72 + 0.28 * vn(d.xy * 160);
                c += (disc * cr * float3(1.0, 0.97, 0.88) * 1.6 + pow(m, 220) * 0.22 * float3(0.6, 0.7, 1)) * _StarAmt;

                if (d.y > 0.01)
                {
                    float2 cp = d.xz / (d.y + 0.16) * 1.15 + _WaterTime * float2(0.0045, 0.0018);
                    float f = fbm(cp * 1.3), f2 = fbm(cp * 1.3 + _SunDirW.xz * 0.16);
                    float cov = smoothstep(0.48, 0.78, f) * smoothstep(0.02, 0.22, d.y);
                    float lit = saturate(0.62 + (f - f2) * 3.2);
                    float3 cc = _CloudCol.rgb * lerp(0.62, 1.12, lit) + _SkyGlow.rgb * pow(s, 5) * 0.35;
                    c = lerp(c, cc, cov * 0.85);
                }
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
