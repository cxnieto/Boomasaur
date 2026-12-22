#ifndef BOOM_LIGHT
#define BOOM_LIGHT
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

float3 _BoomBlast; float _BoomRing, _BoomAsh;

float Cell(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
float Noise(float2 p)
{
    float2 i = floor(p), f = frac(p);
    f = f * f * (3 - 2 * f);
    return lerp(lerp(Cell(i), Cell(i + float2(1, 0)), f.x), lerp(Cell(i + float2(0, 1)), Cell(i + 1), f.x), f.y);
}

// everything the shock wave has passed over is ash, with embers on its edge
half3 Ash(half3 c, float3 ws, out half3 ember)
{
    float d = _BoomAsh > 0.01 ? _BoomAsh - length(ws.xz - _BoomBlast.xz) : -1000;
    float2 q = ws.xz + ws.y * 0.7;
    float vein = abs(Noise(q * 1.1) * 0.65 + Noise(q * 2.7 + 9) * 0.35 - 0.5);
    float grain = smoothstep(0.03, 0.0, vein) * smoothstep(0.35, 0.75, Noise(q * 0.45 + 31));
    ember = half3(3.2, 0.9, 0.18) * exp(-abs(d) * 0.9) + half3(2.4, 0.5, 0.08) * grain * step(0, d);
    return lerp(c, half3(0.085, 0.068, 0.072), smoothstep(0, 2.5, d));
}

// soft wrapped light, warm terminator and a cool rim: reads as sculpted skin, not plastic
half3 Shade(half3 albedo, float3 ws, half3 n, half gloss, half glow, float fog)
{
    half3 v = normalize(_WorldSpaceCameraPos - ws);
    Light l = GetMainLight(TransformWorldToShadowCoord(ws));
    half d = dot(n, l.direction), shade = l.shadowAttenuation;
    half wrap = saturate((d + 0.35) / 1.35);
    half3 warm = lerp(half3(1.0, 0.72, 0.58), 1, smoothstep(0.0, 0.55, wrap));
    half3 c = albedo * l.color * wrap * warm * lerp(0.35, 1, shade);
    c += albedo * SampleSH(n);
    half3 h = normalize(l.direction + v);
    c += l.color * pow(saturate(dot(n, h)), 8 + gloss * 60) * gloss * 0.5 * shade * saturate(d);
    half rim = pow(1 - saturate(dot(n, v)), 3);
    c += rim * (0.10 + 0.25 * saturate(n.y)) * (l.color * 0.4 + half3(0.25, 0.32, 0.45)) * (0.4 + albedo);
    #if defined(_SCREEN_SPACE_OCCLUSION)
    #endif
    return MixFog(c + albedo * glow, fog);
}
#endif
