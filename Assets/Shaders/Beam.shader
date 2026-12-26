Shader "Fishing/Beam"
{
    Properties { _Color ("Color", Color) = (1, 0.85, 0.6, 1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+10" "RenderType"="Transparent" }
        Pass
        {
            Blend One One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
            CBUFFER_END
            struct A { float4 v : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; };
            struct V { float4 pos : SV_POSITION; float a : TEXCOORD0; float3 ws : TEXCOORD1; float3 n : TEXCOORD2; };
            V vert (A i)
            {
                V o;
                o.ws = TransformObjectToWorld(i.v.xyz);
                o.pos = TransformWorldToHClip(o.ws);
                o.n = TransformObjectToWorldNormal(i.n);
                o.a = i.uv.y;
                return o;
            }
            half4 frag (V i) : SV_Target
            {
                float3 vd = normalize(_WorldSpaceCameraPos - i.ws);
                float rim = pow(abs(dot(normalize(i.n), vd)), 2.0);     // soft edges
                return half4(_Color.rgb * pow(saturate(1 - i.a), 2.2) * rim, 0);
            }
            ENDHLSL
        }
    }
}
