#ifndef FISHING_SKY_INCLUDED
#define FISHING_SKY_INCLUDED
// Shared by the skybox and the water, so reflections always match the sky above.
TEXTURE2D(_CloudTex); SAMPLER(sampler_CloudTex);
float4 _SkyTop, _SkyHorizon, _SkyGlow, _CloudCol, _CloudShade;
float4 _SunDirW, _MoonDirW;
float _StarAmt, _CloudCover, _CloudTime;

float3 SkyHash(float3 p)
{
    p = frac(p * float3(0.1031, 0.1030, 0.0973));
    p += dot(p, p.yxz + 33.33);
    return frac((p.xxy + p.yxx) * p.zyx);
}

// Rayleigh-like gradient plus a forward-scattering glow around the sun
float3 SkyGradient(float3 d)
{
    float up = max(d.y, 0);
    float3 c = lerp(_SkyHorizon.rgb, _SkyTop.rgb, 1 - exp(-up * 4.2));
    c = lerp(c, _SkyTop.rgb * 0.82, smoothstep(0.35, 1.0, up) * 0.55);
    float mu = dot(d, _SunDirW.xyz);
    float mie = 0.055 / pow(max(1.36 - 1.2 * mu, 0.02), 1.5);
    float low = exp(-up * 3.0);
    float2 sunFlat = normalize(_SunDirW.xz + 1e-4), dirFlat = normalize(d.xz + 1e-4);
    float side = saturate(dot(sunFlat, dirFlat) * 0.5 + 0.5);
    c += _SkyGlow.rgb * mie;
    c = lerp(c, c * 0.55 + _SkyGlow.rgb * 0.62, low * side * side * _SkyGlow.a);
    return c;
}

// xyz: light, w: coverage. blur widens the mip for rough reflections
float4 SkyClouds(float3 d, float blur)
{
    float2 uv = d.xz / (max(d.y, 0) + 0.11);
    float2 wind = _CloudTime * float2(0.0011, 0.0005);
    float2 a = uv * 0.15 + wind, b = uv * 0.43 + wind * 1.7;
    float2 toSun = _SunDirW.xz * 0.016;
    float shape = SAMPLE_TEXTURE2D_BIAS(_CloudTex, sampler_CloudTex, a, blur).r;
    float detail = SAMPLE_TEXTURE2D_BIAS(_CloudTex, sampler_CloudTex, b, blur).g;
    float ahead = SAMPLE_TEXTURE2D_BIAS(_CloudTex, sampler_CloudTex, a + toSun, blur + 1).r;
    float dens = shape - (1 - detail) * 0.22;
    float edge = 1 - _CloudCover;
    float cov = smoothstep(edge, edge + 0.20, dens);
    float thick = smoothstep(edge + 0.08, edge + 0.55, dens);
    float lit = saturate(0.62 + (shape - ahead) * 4.0 + detail * 0.30 - thick * 0.62);
    float cirrus = SAMPLE_TEXTURE2D_BIAS(_CloudTex, sampler_CloudTex, uv * float2(0.035, 0.11) + wind * 0.6, blur).b;
    cirrus = smoothstep(0.62, 1.05, cirrus) * 0.34;
    float mu = saturate(dot(d, _SunDirW.xyz));
    float3 c = lerp(_CloudShade.rgb, _CloudCol.rgb, lit);
    c += _SkyGlow.rgb * (pow(mu, 8) * 0.55 * (1 - thick) + pow(mu, 64) * 0.6);
    float fade = smoothstep(0.012, 0.16, d.y);
    float w = saturate(cov + cirrus * (1 - cov)) * fade;
    return float4(lerp(_CloudCol.rgb, c, saturate(cov * 2)), w * 0.94);
}

float3 SkyColor(float3 d, float blur)
{
    float3 c = SkyGradient(d);
    float4 k = SkyClouds(d, blur);
    return lerp(c, k.rgb, k.a);
}
#endif
