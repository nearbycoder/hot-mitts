// The rim of the valley: crags and far pines in one mesh. Snow and grass lie on them by the thaw map, just as on the land they stand in.
Shader "Mitts/Rock"
{
    Properties { }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+5" }
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" } AlphaToMask On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Mitts.hlsl"
            struct In { float4 p : POSITION; float3 n : NORMAL; float4 c : COLOR; };     // c.a: 0 rock, 1 a pine
            struct V { float4 cs : SV_POSITION; float3 n : TEXCOORD0; float3 ws : TEXCOORD1; float4 c : COLOR; };
            V vert(In i) { V o; o.ws = TransformObjectToWorld(i.p.xyz); o.n = TransformObjectToWorldNormal(i.n); o.c = float4(Unpaint(i.c.rgb), i.c.a); o.cs = TransformWorldToHClip(o.ws); return o; }
            float4 frag(V i) : SV_Target
            {
                float shown = Dissolved(min(Shown(i.ws, 2.7), smoothstep(2, 6, length(_WorldSpaceCameraPos - i.ws))), i.cs);     // a camera that backs into the rocks looks through them
                float3 n = normalize(i.n), p = i.ws; float tree = i.c.a; Melt m = MeltAt(p.xz);
                // the stone is mottled, and lies in slanting beds
                float4 big = Noise(float2(p.x + p.z * .6, p.y * 1.3) * .021), fine = Noise(float2(p.x - p.z, p.y * 1.4) * .13); float bed = Noise(float2(.37, (p.y + (p.x - p.z) * .16) * .052 + big.r * .05)).r;
                float3 c = i.c.rgb * lerp(.80 + .22 * big.a + .20 * fine.r + .34 * (bed - .5), 1, tree * .8);
                // grass on the shoulders, once the meadows below are green
                float lawn = smoothstep(.60, .74, n.y + (fine.r - .5) * .22) * (1 - tree) * smoothstep(.30, .52, m.bloom + (fine.a - .5) * .3); c = lerp(c, lerp(float3(.11, .25, .045), float3(.27, .41, .07), big.r * .8 + fine.r * .4), lawn);
                float snow = smoothstep(.50, .62, n.y * lerp(.86, 1.12, tree) + (fine.r - .5) * .34 + (big.a - .5) * .12 - m.thaw * lerp(1.15, .95, tree)); c = lerp(c, float3(.84, .90, 1), snow);
                float shade; float3 sun = SunLight(p, n, .30, shade); sun = lerp(sun, dot(sun, float3(.3, .59, .11)) * float3(.86, .98, 1.18), .5 * (1 - tree) * (1 - lawn));     // stone stays bluish in warm light, like the mountains behind it
                float3 v = normalize(_WorldSpaceCameraPos - p);
                c *= SkyLight(n) + sun + HeatLight(p, n, .45); c += pow(1 - saturate(dot(n, v)), 3.5) * _SkyUp.rgb * .16;
                return float4(Fogged(c, p), shown);
            }
            ENDHLSL
        }
    }
}
