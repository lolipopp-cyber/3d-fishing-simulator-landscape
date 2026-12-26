Shader "Fishing/Wake"
{
    // Foam ribbon: vertex alpha gives the shape, noise breaks it into streaks as it fades.
    Properties { [NoScaleOffset] _NoiseTex ("Noise", 2D) = "gray" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+3" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_NoiseTex); SAMPLER(sampler_NoiseTex);
            struct A { float4 v : POSITION; float2 uv : TEXCOORD0; float4 c : COLOR; };
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 c : COLOR; float fog : TEXCOORD1; };
            V vert (A i)
            {
                V o;
                o.pos = TransformObjectToHClip(i.v.xyz);
                o.uv = i.uv;
                o.c = i.c;
                o.fog = ComputeFogFactor(o.pos.z);
                return o;
            }
            half4 frag (V i) : SV_Target
            {
                float n = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, i.uv).g * 0.6 + SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, i.uv * 3.1 + 0.37).g * 0.4;
                float a = smoothstep(1 - i.c.a * 1.05, 1.25 - i.c.a * 0.55, n + 0.12) * saturate(i.c.a * 2.2);
                return half4(MixFog(i.c.rgb, i.fog), a * 0.9);
            }
            ENDHLSL
        }
    }
}
