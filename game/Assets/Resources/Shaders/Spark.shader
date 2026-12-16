// Soft round, star or puff shaped bits of light and smoke for effects. Vertex colour; uv2.x picks the shape.
Shader "Mitts/Spark"
{
    Properties { _Shape ("0 dot, 1 star, 2 cloud, 3 ring, 4 flake, 5 streak", Float) = 0 _Add ("Adds light", Float) = 1 [Enum(UnityEngine.Rendering.BlendMode)] _Dst ("Dst", Float) = 1 _Lit ("Takes light", Float) = 0 }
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
                float _Shape, _Add, _Dst, _Lit;
            CBUFFER_END
            struct In { float4 p : POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; };
            struct V { float4 cs : SV_POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; float3 ws : TEXCOORD1; };
            V vert(In i) { V o; o.ws = TransformObjectToWorld(i.p.xyz); o.cs = TransformWorldToHClip(o.ws); o.c = i.c; o.uv = i.uv * 2 - 1; return o; }
            float4 frag(V i) : SV_Target
            {
                float2 p = i.uv; float r = length(p), a;
                if (_Shape < .5) { a = saturate(1 - r); a = a * a * (3 - 2 * a); a += pow(saturate(1 - r * 2.2), 2) * .8; }
                else if (_Shape < 1.5) { float2 q = abs(p); a = saturate(.06 / (q.x * q.y * 8 + .05) - .35) * saturate(1 - r) + saturate(1 - r * 3); }
                else if (_Shape < 2.5) { float n = Noise(i.uv * .16 + i.c.rg * 3 + i.c.a * .12).r; a = smoothstep(1, .25, r + (n - .5) * .9); }
                else if (_Shape < 3.5) { a = smoothstep(.16, 0, abs(r - .8)) + smoothstep(.8, .2, abs(r - .5)) * .12; }
                else if (_Shape < 4.5) { a = smoothstep(1, .55, r); }
                else { a = saturate(1 - abs(p.x)) * saturate(1 - abs(p.y)); a = a * a; }
                float3 c = i.c.rgb; if (_Lit > 0) c *= lerp(1, SkyLight(float3(0, 1, 0)) + _MainLightColor.rgb * .55 + HeatLight(i.ws, float3(0, 1, 0), 1), _Lit);
                a *= i.c.a; if (_Add < .5) c = Fogged(c, i.ws);
                return float4(c * a, _Add > .5 ? 0 : a);
            }
            ENDHLSL
        }
    }
}
