// Shared by every shader of the game: the thaw map, warm lights, sky light and fog.
#ifndef MITTS_INCLUDED
#define MITTS_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

#define HEATS 6

TEXTURE2D(_MeltMap); SAMPLER(sampler_MeltMap);      // r: thawed for good, g: warm trail, b: in bloom, a: paved path
TEXTURE2D(_NoiseMap); SAMPLER(sampler_NoiseMap);    // r: soft noise, g: crack lines, b: grain, a: blotches. Tiles.
float4 _MeltRect;       // min x, min z, 1 / size, size of a texel
float4 _Season;         // thaw 0..1, seconds, falling snow 0..1, wet 0..1
float4 _SkyUp, _SkySide, _SkyDown;      // light from above, from the sides, from the ground
float4 _FogNear, _FogSun, _FogParams;   // colour away from the sun, colour towards it, (density, height falloff, start, most)
float4 _FogFar;         // colour of far land seen from above, and how much of it
float4 _Heat[HEATS], _HeatColor[HEATS]; // position and reach, colour
float4 _Hero;           // where Coalby is; w: how strongly things in front of him dissolve
float4 _Wind;           // direction xz, strength, gust
float4 _SkyZenith, _SkyMiddle, _SkyHorizon;     // colours of the sky from top to bottom
float4 _SunAt;          // the way to the Sun himself: the glow in the sky and in the fog is around him

struct Melt { float thaw, trail, bloom, path; };

// Beyond the edge of the map the valley is mirrored up the slope: hills above frozen ice stay white, hills above a meadow turn green, and the snow keeps to the tops
Melt MeltAt(float2 xz)
{
    float r = length(xz), far = step(124, r), up = smoothstep(134, 176, r); xz += float2(xz.y, -xz.x) * (far * (r - 124) * (158 - r) * .00011); float4 m = SAMPLE_TEXTURE2D_LOD(_MeltMap, sampler_MeltMap, (xz * lerp(1, 15376 / max(r * r, 1), far) - _MeltRect.xy) * _MeltRect.z, 0);
    Melt o; o.thaw = m.r * (1 - up * .62); o.trail = m.g * (1 - far); o.bloom = m.b * (1 - up * .35); o.path = m.a * (1 - smoothstep(168, 176, r)); return o;
}

float4 Noise(float2 uv) { return SAMPLE_TEXTURE2D(_NoiseMap, sampler_NoiseMap, uv); }
float4 NoiseLod(float2 uv) { return SAMPLE_TEXTURE2D_LOD(_NoiseMap, sampler_NoiseMap, uv, 0); }

float3 Unpaint(float3 c) { return c * (c * (c * .305306011 + .682171111) + .012522878); }    // sRGB to linear

float3 SkyLight(float3 n) { float u = n.y; return u > 0 ? lerp(_SkySide.rgb, _SkyUp.rgb, u) : lerp(_SkySide.rgb, _SkyDown.rgb, -u); }

// 0 in the blizzard and at night, 1 in broad daylight: snow is less white by day, or that light would wash out everything the wind has drawn into it
float Daylight() { return smoothstep(.75, 1.25, dot(_MainLightColor.rgb, .3333)); }
float3 SnowWhite() { return lerp(float3(.86, .92, 1), float3(.47, .66, 1.08), Daylight()); }

// Light from fires: wraps around edges so that round things look soft
float3 HeatLight(float3 p, float3 n, float wrap)
{
    float3 sum = 0;
    [unroll] for (int i = 0; i < HEATS; i++)
    {
        float3 d = _Heat[i].xyz - p; float r = _Heat[i].w, q = dot(d, d);
        float f = saturate(1 - q / max(r * r, .0001)); f *= f;
        sum += _HeatColor[i].rgb * (f * saturate((dot(n, d) / sqrt(q + .0001) + wrap) / (1 + wrap)));
    }
    return sum;
}

// The sky without clouds. Far things fade into it.
float3 SkyBase(float3 d)
{
    float y = d.y; float3 c = y < .28 ? lerp(_SkyHorizon.rgb, _SkyMiddle.rgb, smoothstep(0, .28, y)) : lerp(_SkyMiddle.rgb, _SkyZenith.rgb, smoothstep(.28, .85, y));
    float s = saturate(dot(d, _SunAt.xyz)); float haze = saturate(_FogParams.x * 40) * smoothstep(.42, -.02, y); return lerp(c, lerp(_FogNear.rgb, _FogSun.rgb, s * s * s), haze * .85);
}

// The morning that rolls over the valley: golden at its edge, still dark beyond
float4 _Dawn, _DawnGlow;    // (middle x, z, radius, darkness beyond), (colour of the edge, its width; 0: no front)
float3 Dawned(float3 c, float3 p)
{
    if (_DawnGlow.w <= 0) return c;
    float w = _DawnGlow.w, d = length(p.xz - _Dawn.xy) - _Dawn.z + max(p.y, 0) * .35 + (NoiseLod(p.xz * .013).r - .5) * w * 1.6, lum = dot(c, float3(.30, .55, .15)), edge = exp(-d * d / (w * w * .32));
    return lerp(c, float3(.15, .21, .64) * (lum * 1.1), smoothstep(-w * .35, w * .55, d) * _Dawn.w) + _DawnGlow.rgb * edge * (.05 + lum);
}

float3 Fogged(float3 c, float3 p)
{
    float3 v = p - _WorldSpaceCameraPos; float dist = length(v); float3 dir = v / max(dist, .001);
    float h = saturate(exp(-max(p.y, 0) * _FogParams.y));
    float f = (1 - exp(-max(0, dist - _FogParams.z) * _FogParams.x * lerp(.45, 1, h) - max(0, dist - 190) * max(0, _FogFar.a - .5) * .010)) * lerp(_FogParams.w, 1, saturate((dist - 90) * .012));
    float s = saturate(dot(dir, _SunAt.xyz)); s = s * s * s;
    float3 far = lerp(SkyBase(dir), _FogFar.rgb, _FogFar.a * smoothstep(.04 + _FogFar.a * .26, -.10, dir.y));     // seen from above, the land and the feet of the mountains fade to blue, not to the warm edge of the sky
    return Dawned(lerp(c, lerp(lerp(_FogNear.rgb, _FogSun.rgb, s), far, saturate((dist - 45) * .011)), f), p);
}

// Sun light with a soft toy-like ramp
float3 SunLight(float3 p, float3 n, float wrap, out float shade)
{
#if defined(_MAIN_LIGHT_SHADOWS) || defined(_MAIN_LIGHT_SHADOWS_CASCADE)
    Light l = GetMainLight(TransformWorldToShadowCoord(p));
    float s = lerp(l.shadowAttenuation, 1, GetMainLightShadowFade(p));
#else
    Light l = GetMainLight(); float s = 1;
#endif
    float d = saturate((dot(n, l.direction) + wrap) / (1 + wrap));
    shade = d * s; return l.color * shade;
}

// What stands between the camera and Coalby dissolves without blending, in three steps: how much of it stays (Shown, Lens), and which dots that are (Dissolved).
float _Samples;         // dots the card takes per pixel: they share the work, so that hardly any pattern is left

// 8x8 ordered pattern that stays where it is on the screen
float Pattern(float2 px)
{
    uint2 p = uint2(px) & 7, q = p ^ p.yx; q.y = p.y; uint v = ((q.x & 1) << 5) | ((q.y & 1) << 4) | ((q.x & 2) << 2) | ((q.y & 2) << 1) | ((q.x & 4) >> 1) | ((q.y & 4) >> 2);
    return (v + .5) / 64;
}

// What stays of it right before the lens: one of four dots is a thin glass without any pattern; with fewer dots nothing stays
float Least() { return _Samples > 3 ? .25 : 0; }

// Things right before the lens, between so many metres
float Lens(float3 p, float near, float far) { float3 d = p - _WorldSpaceCameraPos; return 1 - (1 - Least()) * _Hero.w * (1 - smoothstep(near, far, length(d))); }

// The same, and nothing at all stays
float Gone(float3 p, float near, float far) { return 1 - _Hero.w * (1 - smoothstep(near, far, length(p - _WorldSpaceCameraPos))); }

// Things that cover Coalby: an oval around the line of sight, so many metres to each side at his place, with a soft rim
float Shown(float3 p, float room)
{
    float3 cam = _WorldSpaceCameraPos, axis = _Hero.xyz - cam; float len = length(axis); axis /= max(len, .001);
    float3 d = p - cam; float along = dot(d, axis), wide = max(.5, room * along / max(len, .001)), off = length(d - axis * along) / wide;
    return 1 - _Hero.w * (1 - smoothstep(.58, 1, off)) * saturate((len - .75 - along) * 1.6);
}

// Cuts holes for the part that has to go. The result is the alpha of the pixel: AlphaToMask spreads it over the samples.
float Dissolved(float shown, float4 cs) { float n = max(_Samples, 1), a = floor(min(shown, 1) * n + Pattern(cs.xy)) / n; clip(a - .01); return a; }

struct ShadowIn { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
float3 _LightDirection;
float4 ShadowClip(float3 p, float3 n)
{
    float4 c = TransformWorldToHClip(ApplyShadowBias(p, n, _LightDirection));
#if UNITY_REVERSED_Z
    c.z = min(c.z, UNITY_NEAR_CLIP_VALUE);
#else
    c.z = max(c.z, UNITY_NEAR_CLIP_VALUE);
#endif
    return c;
}
#endif
