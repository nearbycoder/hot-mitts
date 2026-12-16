// Stream and pond: a sheet of ice that breaks up into water as the valley thaws.
Shader "Mitts/Water"
{
    SubShader
    {
        Tags { "Queue"="Geometry+20" "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" } Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Mitts.hlsl"
            struct In { float4 p : POSITION; float2 uv : TEXCOORD0; };      // uv: along the stream, across it (0..1)
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float2 uv : TEXCOORD1; };
            V vert(In i) { V o; o.ws = TransformObjectToWorld(i.p.xyz); o.uv = i.uv; o.cs = TransformWorldToHClip(o.ws); return o; }
            float4 frag(V i) : SV_Target
            {
                float t = _Season.y; float2 xz = i.ws.xz; Melt m = MeltAt(xz); float flow = smoothstep(.25, .8, m.thaw); float2 run = float2(i.uv.x * .25 - t * .10, i.uv.y * .35);
                float4 a = Noise(run), b = Noise(run * 2.3 + float2(-t * .07, .4)); float3 v = normalize(_WorldSpaceCameraPos - i.ws);
                float3 n = normalize(float3((a.r - .5) * .55 + (b.r - .5) * .35, 1, (a.a - .5) * .55 + (b.a - .5) * .35)); float nv = saturate(dot(n, v)), shade; float3 sun = SunLight(i.ws, float3(0, 1, 0), .3, shade);
                float3 w = lerp(float3(.03, .20, .26), float3(.10, .46, .48), b.r * .7) * (_SkyUp.rgb + sun * .8); w = lerp(w, _SkyUp.rgb * 1.15 + _SkySide.rgb * .25, pow(1 - nv, 3) * .75 + .08);
                float3 h = normalize(v + _MainLightPosition.xyz); w += pow(saturate(dot(n, h)), 120) * _MainLightColor.rgb * shade * 2.2; float bank = smoothstep(.38, .5, abs(i.uv.y - .5) + (a.r - .5) * .12); w = lerp(w, float3(.85, .95, 1) * (_SkyUp.rgb + sun), bank * .55 + step(.80, b.g) * .12);
                float4 s = Noise(xz * .12); float3 ice = lerp(float3(.34, .60, .80), float3(.80, .92, 1), s.r * .6 + s.g * .7) * (_SkyUp.rgb + sun); float side = abs(i.uv.y - .5); ice = lerp(ice, float3(.90, .94, 1) * (_SkyUp.rgb + sun), smoothstep(.45, .65, Noise(xz * .05).r + (s.r - .5) * .4 + smoothstep(.20, .42, side) * .55));     // snow has blown over it, most of all along the banks
                ice += HeatLight(i.ws, float3(0, 1, 0), .5) * float3(.8, .7, .6);
                float k = smoothstep(flow - .12, flow + .12, s.a * .75 + .12); return float4(Fogged(lerp(w, ice, flow <= 0 ? 1 : k * (1 - smoothstep(.85, 1, flow))), i.ws), 1);
            }
            ENDHLSL
        }
    }
}
