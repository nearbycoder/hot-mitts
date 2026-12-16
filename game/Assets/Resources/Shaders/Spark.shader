// Soft round, star or puff shaped bits of light and smoke for effects. Vertex colour; uv2.x picks the shape.
Shader "Mitts/Spark"
{
    Properties { _Shape ("0 dot, 1 star, 2 cloud, 3 ring, 4 flake, 5 streak, 6 bang, 7 drop, 8 splinter of light", Float) = 0 _Add ("Adds light", Float) = 1 _Cover ("Covers what is behind, so that light shows on snow", Float) = 0 _Pull ("Metres in front of its place, so that ice does not swallow it", Float) = 0 [Enum(UnityEngine.Rendering.BlendMode)] _Dst ("Dst", Float) = 1 _Lit ("Takes light", Float) = 0 }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" } Blend One [_Dst] ZWrite Off Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Mitts.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Shape, _Add, _Dst, _Lit, _Cover, _Pull;
            CBUFFER_END
            struct In { float4 p : POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; };
            struct V { float4 cs : SV_POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; float3 ws : TEXCOORD1; };
            V vert(In i)
            {
                V o; o.ws = TransformObjectToWorld(i.p.xyz); o.cs = TransformWorldToHClip(o.ws); o.c = i.c; o.uv = i.uv * 2 - 1;
                if (_Pull > 0) { float3 d = _WorldSpaceCameraPos - o.ws; float far = length(d); float4 q = TransformWorldToHClip(o.ws + d / max(far, .01) * min(_Pull, far * .6)); o.cs.z = q.z / q.w * o.cs.w; }
                return o;
            }
            static const float3 Ink = float3(.020, .030, .14);
            // A drawn bang: a jagged star with a hot core and a dark rim. While it ages (alpha runs from 1 to 0) it opens from the middle.
            float4 Bang(float2 p, float4 c)
            {
                float age = 1 - c.a, r = length(p), n = 11, turn = atan2(p.y, p.x) * .1591549 * n, k = floor(turn + .5), t = abs(turn - k) * 6.2831853 / n, s = 3.14159265 / n, tip = .70 + .30 * frac(sin((k < 0 ? k + n : k) * 12.9898 + 4) * 43758.5453);
                float dent = .43, edge = tip * dent * sin(s) / (tip * sin(t) + dent * sin(s - t)), d = r / edge, w = fwidth(d) + .02, hole = smoothstep(.22, 1, age) * 1.02;
                float3 mid = pow(max(c.rgb, .001), .45), hot = lerp(mid, 1.15, .75); float m = (d - hole) / max(1 - hole, .05);
                float3 col = lerp(hot * 1.5, mid * 1.25, smoothstep(.34 - w, .34 + w, m)); col = lerp(col, c.rgb * 1.15, smoothstep(.60 - w, .60 + w, m)); col = lerp(col, Ink, smoothstep(.83 - w, .83 + w, m));
                float a = smoothstep(1 + w, 1 - w, d) * smoothstep(hole - w, hole + w, d + .001) * smoothstep(0, .12, c.a); return float4(col * a, a);
            }
            float4 frag(V i) : SV_Target
            {
                float2 p = i.uv; float r = length(p), a; if (_Shape > 5.5 && _Shape < 6.5) return Bang(p, i.c);
                if (_Shape > 7.5) { float d = abs(p.x) + abs(p.y), w = fwidth(d) + .03; float3 s = lerp(pow(max(i.c.rgb, .001), .45) * 1.35, i.c.rgb * 1.15, smoothstep(.30 - w, .30 + w, d)); s = lerp(s, Ink, smoothstep(.74 - w, .74 + w, d)); a = smoothstep(1, 1 - w * 2, d) * smoothstep(0, .3, i.c.a); return float4(s * a, a); }
                if (_Shape > 6.5) { float w = fwidth(r) + .03, up = p.y * .5 + .5; float3 s = lerp(i.c.rgb * .55, i.c.rgb, up) * lerp(1, SkyLight(float3(0, 1, 0)) + _MainLightColor.rgb * .55, _Lit); s = lerp(s, 1.15, smoothstep(.36, .30, length(p - float2(-.28, .34)))); a = smoothstep(1, 1 - w * 2, r) * i.c.a; return float4(Fogged(s, i.ws) * a, a); }
                if (_Shape < .5) { a = saturate(1 - r); a = a * a * (3 - 2 * a); a += pow(saturate(1 - r * 2.2), 2) * .8; }
                else if (_Shape < 1.5) { float2 q = abs(p); a = saturate(.06 / (q.x * q.y * 8 + .05) - .35) * saturate(1 - r) + saturate(1 - r * 3); }
                else if (_Shape < 2.5) { float n = Noise(i.uv * .16 + i.c.rg * 3 + i.c.a * .12).r; a = smoothstep(1, .25, r + (n - .5) * .9); }
                else if (_Shape < 3.5) { a = smoothstep(.16, 0, abs(r - .8)) + smoothstep(.8, .2, abs(r - .5)) * .12; }
                else if (_Shape < 4.5) { a = smoothstep(1, .55, r); }
                else { a = saturate(1 - abs(p.x)) * saturate(1 - abs(p.y)); a = a * a; }
                float3 c = i.c.rgb; if (_Lit > 0) c *= lerp(1, SkyLight(float3(0, 1, 0)) + _MainLightColor.rgb * .55 + HeatLight(i.ws, float3(0, 1, 0), 1), _Lit);
                a *= i.c.a; if (_Add < .5) c = Fogged(c, i.ws);
                return float4(c * a, _Add > .5 ? saturate(a) * _Cover : a);
            }
            ENDHLSL
        }
    }
}
