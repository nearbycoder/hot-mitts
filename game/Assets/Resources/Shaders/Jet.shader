// The jet of a geyser: a trunk of foam that shoots up and a crown that falls over. The mesh is a plain grid (around, along the water); the shape is made here.
Shader "Mitts/Jet"
{
    Properties { _High ("Metres up to the crown", Float) = 0 _Wide ("How thick", Float) = 1 _Crown ("How far the crown is open", Range(0,1)) = 1 _Seed ("Seed", Float) = 0 }
    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" "RenderPipeline"="UniversalPipeline" } Cull Off AlphaToMask On
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Mitts.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _High, _Wide, _Crown, _Seed;
            CBUFFER_END
            struct In { float4 p : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 cs : SV_POSITION; float3 n : TEXCOORD0; float3 ws : TEXCOORD1; float4 k : TEXCOORD2; };    // k: around, metres along the water, way through the crown, foam
            V vert(In i)
            {
                V o; float a = i.uv.x * 6.2831853, t = _Season.y + _Seed, s = saturate(i.uv.y / .55), c = saturate((i.uv.y - .55) / .45), y = s * _High; float2 d = float2(cos(a), sin(a));
                float lump = NoiseLod(float2(i.uv.x, y * .05 - t * 1.1)).r - .5, lobe = NoiseLod(float2(i.uv.x * 2 + _Seed, t * .23)).r;
                float r = lerp(1.45, .92, smoothstep(0, .16, s)) + .45 * smoothstep(.7, 1, s); r *= _Wide * (1 + lump * 1.1 + .09 * sin(y * 1.7 - t * 21));
                float far = _Crown * (2.2 + 4.2 * lobe), bow = c * (2 - c);
                float3 p = float3(d.x * (r + far * bow), y + _Crown * ((1.2 + 1.9 * lobe) * sin(min(c * 2.6, 3.14)) - 3.6 * c * c), d.y * (r + far * bow));
                o.n = TransformObjectToWorldNormal(normalize(lerp(float3(d.x, .15, d.y), float3(d.x * .7, 1 - c * .8, d.y * .7), smoothstep(0, .3, c) * _Crown))); o.k = float4(i.uv.x, y + c * 5.5, c * _Crown, lump);
                o.ws = TransformObjectToWorld(p); o.cs = TransformWorldToHClip(o.ws); return o;
            }
            float4 frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                float t = _Season.y + _Seed, c = i.k.z; float n1 = Noise(float2(i.k.x * 2, i.k.y * .055 - t * 1.25)).r, n2 = Noise(float2(i.k.x * 4 + .37, i.k.y * .12 - t * 2.1)).r, drip = Noise(float2(i.k.x * 5, i.k.y * .05 - t * .55)).r;
                // the crown tears into fingers the further it falls
                float hold = 1.05 - c * 1.35 + (drip - .5) * 1.7 * smoothstep(0, .35, c), cover = saturate(hold / max(fwidth(hold), .001) + .5); clip(cover - .02);
                float3 n = normalize(i.n), v = normalize(_WorldSpaceCameraPos - i.ws); float nv = abs(dot(n, v)), shade; float3 sun = SunLight(i.ws, n, .5, shade);
                float foam = smoothstep(.34, .60, n1 * .6 + n2 * .4 + i.k.w * .25 + (nv - .62) * .55 + c * .06);
                float3 deep = lerp(float3(.03, .36, .74), float3(.16, .68, .96), smoothstep(.2, .5, n2 + nv * .25)), col = lerp(deep, float3(.95, 1, 1), foam); if (!front) col = lerp(col, deep, .45);
                float3 light = SkyLight(n) * .75 + sun * .65 + .34; return float4(Fogged(col * light, i.ws), cover);
            }
            ENDHLSL
        }
    }
}
