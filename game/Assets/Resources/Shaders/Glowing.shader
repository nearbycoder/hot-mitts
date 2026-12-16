// Balls, rings and columns of light: shockwaves, pocket suns, warm circles, the toot.
Shader "Mitts/Glowing"
{
    Properties { _Color ("Colour", Color) = (1,.6,.2,1) _Core ("Core colour", Color) = (1,1,1,1) _Kind ("0 shell, 1 sun, 2 ground ring, 3 column, 4 flame, 5 stitched ring, 6 soft shade", Float) = 0 _Power ("Edge power", Float) = 2 _Phase ("Phase", Float) = 0 }
    SubShader
    {
        Tags { "Queue"="Transparent+5" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" } Blend One OneMinusSrcAlpha ZWrite Off Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Mitts.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Color, _Core; float _Kind, _Power, _Phase;
            CBUFFER_END
            struct In { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; };
            struct V { float4 cs : SV_POSITION; float3 n : TEXCOORD0; float3 ws : TEXCOORD1; float3 os : TEXCOORD2; float2 uv : TEXCOORD3; };
            V vert(In i)
            {
                V o; float3 p = i.p.xyz; float t = _Season.y;
                if (_Kind > .5 && _Kind < 1.5) p *= 1 + .05 * sin(t * 9 + p.y * 8) + .04 * sin(t * 13 + p.x * 11);
                if (_Kind > 3.5 && _Kind < 4.5) { float k = saturate(i.uv.y); p.xz += float2(sin(t * 7 + p.y * 5 + _Phase), cos(t * 6.1 + p.y * 4 + _Phase)) * .16 * k * k; p.y *= 1 + .12 * sin(t * 11 + _Phase); }
                o.os = p; o.ws = TransformObjectToWorld(p); o.n = TransformObjectToWorldNormal(i.n); o.uv = i.uv; o.cs = TransformWorldToHClip(o.ws); return o;
            }
            float4 frag(V i) : SV_Target
            {
                float3 v = normalize(_WorldSpaceCameraPos - i.ws), n = normalize(i.n); float f = saturate(1 - abs(dot(n, v))), t = _Season.y; float4 c = _Color; float a;
                // a shell of light thins out right before the lens and while the lens goes through it: no pale wall with an edge across the picture
                if (_Kind < .5) { float gap = distance(_WorldSpaceCameraPos, UNITY_MATRIX_M._m03_m13_m23) - length(UNITY_MATRIX_M._m00_m10_m20); a = pow(f, _Power) * c.a * lerp(smoothstep(2, 8, distance(_WorldSpaceCameraPos, i.ws)), 1, smoothstep(.6, 2.4, gap)); return float4(lerp(c.rgb, _Core.rgb, a * .5) * a, a * .25); }
                if (_Kind < 1.5) { float g = Noise(i.os.xy * .35 + t * .12).r + Noise(i.os.yz * .5 - t * .17).g * .7; float3 s = lerp(_Core.rgb, c.rgb, saturate(f * 1.3 + g * .35)); return float4(s * (1.15 + g * .6), c.a) * c.a; }
                if (_Kind < 2.5) { float r = length(i.uv * 2 - 1), w = .06 + .02 * sin(t * 3 + atan2(i.uv.y - .5, i.uv.x - .5) * 6); a = (smoothstep(w, 0, abs(r - .93)) + smoothstep(.2, 1, r) * step(r, .93) * .16) * c.a; return float4(c.rgb * a, a * .2); }
                if (_Kind > 5.5) { float r = length(i.uv * 2 - 1); a = saturate(1 - r); a = a * a * (3 - 2 * a) * c.a; return float4(0, 0, 0, a); }
                if (_Kind > 4.5) { float2 q = i.uv * 2 - 1; float r = length(q), ang = atan2(q.y, q.x) / 6.2831853 * 46 + t * .05, dash = smoothstep(.22, .30, abs(frac(ang) - .5) < .30 ? .5 : 0); a = (smoothstep(.0050, .0026, abs(r - .985)) * dash * 1.2 + smoothstep(.90, .985, r) * step(r, .985) * .05) * c.a; return float4(c.rgb * a, a * .6); }
                if (_Kind < 3.5) { float k = saturate(1 - i.uv.y); a = k * k * c.a * (.45 + .55 * pow(1 - f, _Power)); return float4(c.rgb * a, a * .1); }
                // flame: noise that climbs eats away the edges and the tip
                float y = saturate(i.uv.y); float2 q = float2(atan2(i.n.z, i.n.x) * .16 + _Phase, i.ws.y * .28 - t * .62); float ns = Noise(q).r * .62 + Noise(q * 2.1 + float2(.3, -t * .35)).r * .46; float rim = 1 - f; float body = rim * 1.15 + ns * .85 - y * 1.12 - .42; a = smoothstep(0, .16, body) * c.a;
                float3 fl = lerp(c.rgb * float3(1, .55, .5), c.rgb * float3(1.1, 1.5, 1.3), smoothstep(.05, .42, body)); fl = lerp(fl, _Core.rgb, smoothstep(.38, .80, body)); return float4(fl * a, a * .82);
            }
            ENDHLSL
        }
    }
}
