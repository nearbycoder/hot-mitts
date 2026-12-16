// Sky: three colours, a glow around the sun, drifting cloud streaks and a few stars while it is dark.
Shader "Mitts/Sky"
{
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" } Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Mitts.hlsl"
            float4 _SkyCloud, _SkyExtra;   // extra: stars, cloud cover, sun glow, aurora
            struct V { float4 cs : SV_POSITION; float3 d : TEXCOORD0; };
            V vert(float4 p : POSITION) { V o; o.d = p.xyz; o.cs = TransformObjectToHClip(p.xyz); return o; }
            float4 frag(V i) : SV_Target
            {
                float3 d = normalize(i.d); float y = d.y, t = _Season.y;
                float3 c = SkyBase(d);
                float s = saturate(dot(d, _SunAt.xyz)); c += _FogSun.rgb * (pow(s, 5) * .35 + pow(s, 40) * .5) * _SkyExtra.z;
                if (y > .02)
                {
                    float2 uv = d.xz / (y + .22); float a = Noise(uv * .045 + t * float2(.0016, .0007)).r, b = Noise(uv * .13 - t * float2(.002, .001)).r, w = Noise(uv * .31 + t * .003).a;
                    float cl = smoothstep(1 - _SkyExtra.y * .75, 1.32 - _SkyExtra.y * .55, a * .62 + b * .42 + w * .22) * smoothstep(.02, .20, y);
                    c = lerp(c, _SkyCloud.rgb * (.85 + .35 * b), cl * .85);
                    float star = step(.9935, Noise(d.xz / (abs(y) + .4) * 1.15).b) * (.6 + .4 * sin(t * 2 + d.x * 90)); c += star * _SkyExtra.x * (1 - cl) * smoothstep(.1, .4, y);
                    // northern lights: curtains with a bright hem that fade upwards. Whole turns only, or there is a seam in the sky
                    float an = atan2(d.x, d.z) * .1591549, hem = y - .10 - NoiseLod(float2(an * 2 + t * .004, .3 + t * .002)).r * .24, on = smoothstep(.40, .64, NoiseLod(float2(an * 3 - t * .005, .7)).r), ray = .5 + .8 * NoiseLod(float2(an * 13 + t * .006, t * .012)).g;
                    c += smoothstep(0, .045, hem) * exp(-max(0, hem) * 6.0) * on * ray * lerp(float3(.08, .75, .52), float3(.42, .22, .85), saturate(hem * 3.6)) * _SkyExtra.w * (1 - cl * .7) * 1.35;
                }
                else c = SkyBase(float3(d.x, 0, d.z));
                return float4(c, 1);
            }
            ENDHLSL
        }
    }
}
