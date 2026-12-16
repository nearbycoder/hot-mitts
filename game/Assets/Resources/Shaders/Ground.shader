// The valley floor: snow, wet earth, grass and the paved square, mixed by the thaw map.
Shader "Mitts/Ground"
{
    Properties { }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+10" }
        HLSLINCLUDE
        #include "Mitts.hlsl"
        struct In { float4 p : POSITION; float3 n : NORMAL; float4 c : COLOR; };
        // Snow lies on top: thick where it is cold, gone where it is warm
        float SnowDepth(float2 xz, Melt m) { float n = NoiseLod(xz * .035).r; float s = saturate(1 - m.thaw * 1.6 + (n - .5) * .5) * saturate(1 - m.trail * 1.1); return s; }
        float3 Raised(float3 p, float rock) { Melt m = MeltAt(p.xz); p.y += SnowDepth(p.xz, m) * .30 * (1 - rock * .6) * (1 - m.path * .35); return p; }
        ENDHLSL
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ MITTS_LITE
            struct V { float4 cs : SV_POSITION; float3 n : TEXCOORD0; float3 ws : TEXCOORD1; float4 c : COLOR; };
            V vert(In i) { V o; o.ws = Raised(TransformObjectToWorld(i.p.xyz), i.c.r); o.n = i.n; o.c = i.c; o.cs = TransformWorldToHClip(o.ws); return o; }

            TEXTURE2D(_DriftMap); SAMPLER(sampler_DriftMap);    // wind-blown snow. rg: how steep, b: how high. Tiles.

            // Turns a place by some 37 degrees, and a slope back again. Every size of a pattern lies at an angle of its own, so that they never add up to a grid
            float2 Turned(float2 p) { return float2(p.x * .7986 - p.y * .6018, p.x * .6018 + p.y * .7986); }
            float2 Back(float2 s) { return float2(s.x * .7986 + s.y * .6018, s.y * .7986 - s.x * .6018); }

            float Hash(float2 p) { p = frac(p * float2(.1031, .1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x); }

            // rings of flagstones around the hearth. returns height of the stone, its random number, and the gap
            float3 Paving(float2 p)
            {
                const float W = .82; float r = length(p), ring = floor(r / W), in_ = frac(r / W); float count = max(5, floor((ring + .5) * 4.4));
                float a = (atan2(p.y, p.x) / 6.2831853 + .5 + Hash(float2(ring, 3)) * .37) * count; float id = floor(a), x = frac(a);
                float w = 6.2831853 * (ring + .5) * W / count; float e = min(min(x, 1 - x) * w, min(in_, 1 - in_) * W) - .018 * Hash(float2(id, ring + 7)); float soft = fwidth(r) * .9;
                return float3(smoothstep(.022 - soft, .045 + soft, e), Hash(float2(id, ring)), smoothstep(.12, .03, e));
            }

            float4 frag(V i) : SV_Target
            {
                float2 xz = i.ws.xz; Melt m = MeltAt(xz); float2 xt = Turned(xz); float4 big = Noise(xz * .021), mid = Noise(xt * .11), fine = Noise(Turned(xt) * .47);
                float dist = length(_WorldSpaceCameraPos - i.ws), away = smoothstep(24, 80, dist), off = smoothstep(16, 60, dist); fine = lerp(fine, .5, away * .85);     // from far away small patterns would show as a grid of stamps: only the large ones stay
            #ifdef MITTS_LITE
                float3 drift = SAMPLE_TEXTURE2D(_DriftMap, sampler_DriftMap, xt * .037).rgb; float2 lie = Back(drift.rg - .5) * lerp(3.2, 1.8, away); float high = drift.b;     // one size of drifts has to do for phones
            #else
                float3 drift = SAMPLE_TEXTURE2D(_DriftMap, sampler_DriftMap, xt * .0217).rgb; float2 lie = Back(drift.rg - .5) * lerp(2.9, 1.9, away); float high = drift.b;
                drift = SAMPLE_TEXTURE2D(_DriftMap, sampler_DriftMap, Turned(xt) * .083).rgb; lie += Back(Back(drift.rg - .5)) * 1.5 * (1 - away); high = lerp(high, drift.b, .28);
            #endif
                float hill = smoothstep(118, 150, length(xz)); lie *= 1 - .55 * hill; high = lerp(high, .5, .35 * hill);       // the hills are seen from far away and from above: calmer there, or the drifts hang on them like curtains
                float3 v = normalize(_WorldSpaceCameraPos - i.ws); float rock = i.c.r, water = i.c.g;
                float snow = SnowDepth(xz, m); float edge = snow + (fine.r - .5) * .35 + (mid.a - .5) * .25 + (big.r - .5) * .30 * away; snow = smoothstep(.22, .40, edge);
                float blade = Noise(xz * float2(1.7, 1.1)).r * .6;
            #ifdef MITTS_LITE
                blade += .125;
            #else
                blade += Noise(xt * 3.3).b * .25;
            #endif
                blade = lerp(blade, .30 + high * .25, off); float bloom = smoothstep(.30, .52, m.bloom + (mid.r - .5) * .45 + (blade - .42) * .7) * (1 - rock);
                float3 n = normalize(i.n); float2 slope = 0;
                // what lies below the snow
                float3 earth = lerp(float3(.155, .092, .052), float3(.245, .155, .090), mid.r) * (.70 + .35 * fine.r + .30 * fine.b);
                float3 grass = lerp(float3(.078, .228, .055), float3(.195, .372, .085), saturate(big.r * .9 + mid.r * .35)); grass = lerp(grass, float3(.285, .415, .12), smoothstep(.55, .9, big.a) * .6) * (.58 + .42 * fine.r + blade * .42);
                float3 c = lerp(earth, grass, bloom);
                float3 stone = lerp(float3(.20, .20, .27), float3(.36, .34, .40), fine.r * .7 + mid.a * .5); c = lerp(c, stone, smoothstep(.35, .6, rock + (fine.r - .5) * .4));
                float path = smoothstep(.42, .58, m.path + (fine.r - .5) * .22); float gloss = 0;
                if (path > 0)
                {
                    float3 s = length(xz) < 21 ? Paving(xz) : float3(smoothstep(.25, .55, Noise(xz * .30).r + .18), fine.b, 0);
                    float3 flag = lerp(float3(.33, .27, .26), float3(.56, .47, .41), s.y) * (.74 + .42 * fine.r); flag = lerp(flag, float3(.50, .33, .24), step(.80, s.y) * .55); flag = lerp(flag, float3(.30, .31, .36), step(s.y, .16) * .6); flag *= 1 - s.z * .22;
                    float3 gap = lerp(float3(.085, .062, .058), float3(.055, .105, .030), m.bloom * smoothstep(.35, .6, mid.r)); float3 pave = lerp(gap, flag, s.x);
                    c = lerp(c, pave, path); gloss = .22 * s.x * path; float2 d = float2(ddx(s.x - s.z), ddy(s.x - s.z)); slope = ((fine.rg - .5) * .10 - clamp(d, -.6, .6) * .55 * float2(1, -1)) * path;
                }
                float wet = saturate(m.thaw * 1.4 - m.bloom * 1.2 + m.trail * .8 + _Season.w * .35) * (1 - snow); c *= 1 - wet * .34; gloss = max(gloss, wet * .55);
                // snow: the wind has piled it into drifts with blue hollows. By day it is a little less white, or the light would wash all of that away
                n = normalize(n + float3(lerp(slope.x, -lie.x, snow), 0, lerp(slope.y, -lie.y, snow)));
                float day = Daylight(); float3 white = lerp(lerp(float3(.70, .80, .96), float3(.93, .96, 1), saturate(mid.r * .5 + high * .8)), lerp(float3(.37, .52, .80), float3(.57, .70, .91), smoothstep(.20, .72, high + (mid.r - .5) * .25)), day); c = lerp(c, white, snow);
                // the edge of melting snow is slushy
                float rim = snow * (1 - snow) * 4; c = lerp(c, float3(.42, .56, .70), rim * .5);
                float shade; float3 sun = SunLight(i.ws, n, lerp(.18, .02, snow), shade); float3 heat = HeatLight(i.ws, n, .35);
                float3 o = c * (SkyLight(n) + sun + heat);
                float3 h = normalize(v + _MainLightPosition.xyz); o += pow(saturate(dot(n, h)), 40) * gloss * sun * .8; o += pow(1 - saturate(dot(n, v)), 4) * _SkyUp.rgb * (gloss * .7 + snow * .12);
            #ifndef MITTS_LITE
                // glitter: grains about as big as a dot of the screen, near and far. Each one flashes at an angle of its own
                float far = log2(max(dist, 2) * .5), size = exp2(floor(far)); float g = NoiseLod(xt * (.25 / size)).b; o += smoothstep(.92, .97, g) * smoothstep(.70, 1, sin(g * 800 + dot(v, float3(31, 17, 23)))) * snow * (1 - abs(frac(far) * 2 - 1)) * (sun + _SkyUp.rgb * .3) * 7;
            #endif
                return float4(Fogged(o, i.ws), 1);
            }
            ENDHLSL
        }
    }
}
