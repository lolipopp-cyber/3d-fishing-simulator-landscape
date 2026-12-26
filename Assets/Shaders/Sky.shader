Shader "Fishing/Sky"
{
    Properties { [NoScaleOffset] _CloudTex ("Clouds", 2D) = "black" {} }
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
            #include "SkyCommon.hlsl"

            struct V { float4 pos : SV_POSITION; float3 d : TEXCOORD0; };
            V vert (float4 v : POSITION) { V o; o.pos = TransformObjectToHClip(v.xyz); o.d = v.xyz; return o; }

            float3 Stars (float3 d)
            {
                float3 p = d * 58, cell = floor(p), s = 0;
                float3 h = SkyHash(cell), h2 = SkyHash(cell + 41.7);
                float3 c = normalize(cell + 0.25 + 0.5 * h);
                float r = length(d - c) * 58;
                float bright = pow(h2.x, 9) * 2.6 + 0.10;
                float tw = 0.78 + 0.22 * sin(_CloudTime * (1.4 + h2.y * 2.6) + h2.z * 40);
                s = lerp(float3(0.70, 0.80, 1.0), float3(1.0, 0.88, 0.72), h2.y) * bright * tw * exp(-r * r * 260);
                return s * step(0.35, h2.z);
            }

            half4 frag (V i) : SV_Target
            {
                float3 d = normalize(i.d);
                float3 c = SkyGradient(d);
                // sun: limb-darkened disc
                float mu = dot(d, _SunDirW.xyz);
                float sun = smoothstep(0.99958, 0.99972, mu);
                c += _SkyGlow.rgb * sun * 9 * saturate(_SunDirW.y * 14 + 0.7);
                if (_StarAmt > 0.01)
                {
                    float m = dot(d, _MoonDirW.xyz);
                    float disc = smoothstep(0.99940, 0.99952, m);
                    float3 up = float3(0, 1, 0), t = normalize(cross(up, _MoonDirW.xyz)), b = cross(_MoonDirW.xyz, t);
                    float2 mp = float2(dot(d, t), dot(d, b)) * 28;
                    float maria = SAMPLE_TEXTURE2D_LOD(_CloudTex, sampler_CloudTex, mp * 0.22 + 0.31, 2).r;
                    float band = exp(-pow(dot(d, normalize(float3(0.5, 0.35, -0.6))) * 3.2, 2));     // faint galactic band
                    float dust = SAMPLE_TEXTURE2D_LOD(_CloudTex, sampler_CloudTex, d.xz * 0.6 + d.y * 0.3, 1).r;
                    c += (Stars(d) * 2.2 + band * dust * float3(0.020, 0.024, 0.040)) * _StarAmt * smoothstep(0.0, 0.22, d.y) * (1 - disc);
                    c += (disc * lerp(0.55, 1.15, maria) * float3(1.0, 0.96, 0.86) * 1.5 + pow(saturate(m), 380) * 0.18 * float3(0.60, 0.72, 1.0)) * _StarAmt;
                }
                float4 k = SkyClouds(d, 0);
                c = lerp(c, k.rgb, k.a);
                // dithering hides 8-bit banding in the smooth gradient
                float n = frac(52.9829189 * frac(dot(i.pos.xy, float2(0.06711056, 0.00583715))));
                return half4(max(c + (n - 0.5) / 255.0, 0), 1);
            }
            ENDHLSL
        }
    }
}
