// The ice. Whole heaps are one mesh; blocks that tumble and chips are drawn as instances.
Shader "Mitts/Ice"
{
    Properties
    {
        _Chip ("Is a chip", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Mitts.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float _Chip;
        CBUFFER_END
        float4 _IceTop[4], _IceDeep[4], _IceGlow[4];     // one colour set per kind of ice
        UNITY_INSTANCING_BUFFER_START(Inst)
            UNITY_DEFINE_INSTANCED_PROP(float4, _Each)  // kind / 3, damage, random, flash
        UNITY_INSTANCING_BUFFER_END(Inst)
        struct In { float4 p : POSITION; float4 n : NORMAL; float4 c : COLOR; float4 e : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
        ENDHLSL
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" } AlphaToMask On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ MITTS_LITE
            struct V { float4 cs : SV_POSITION; float4 n : TEXCOORD0;     // n.w: how much lamplight from a frozen window comes out here
                float3 ws : TEXCOORD1; float4 c : COLOR; nointerpolation float4 e : TEXCOORD2; };
            V vert(In i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i);
                o.ws = TransformObjectToWorld(i.p.xyz); o.n = float4(TransformObjectToWorldNormal(i.n.xyz), i.n.w); o.c = i.c; o.e = i.e;
            #ifdef UNITY_INSTANCING_ENABLED
                o.e = UNITY_ACCESS_INSTANCED_PROP(Inst, _Each); o.c = float4(saturate(i.p.y + .5), i.c.g, 0, 1); o.n.w = 0;
            #endif
                o.cs = TransformWorldToHClip(o.ws); return o;
            }
            float4 frag(V i) : SV_Target
            {
                float shown = Dissolved(min(Shown(i.ws, 2.7), Lens(i.ws, 1.0, 3.4)), i.cs);
                float3 n = normalize(i.n.xyz), v = normalize(_WorldSpaceCameraPos - i.ws); float nv = saturate(dot(n, v));
                int kind = (int)(i.e.x * 3 + .5); float damage = i.e.y, rnd = frac(i.e.z * 7.97), tone = floor(i.e.z * 7.97) / 3.5 - 1, open = i.c.a;     // tone: every heap leans a little towards mint or lilac
                // flat faces: pick the plane they lie in
                float3 a = abs(n); float2 uv = a.y > a.x && a.y > a.z ? i.ws.xz : a.x > a.z ? i.ws.zy : i.ws.xy; uv += rnd * 7.3;
                float3 side = a.y > a.x && a.y > a.z ? float3(v.x, v.z, v.y) : a.x > a.z ? float3(v.z, v.y, v.x) : float3(v.x, v.y, v.z);
                float2 slide = side.xy / (abs(side.z) + .35);
                // looking into the block: the same pattern at two depths
                float4 skin = Noise(uv * .23), deep = Noise(uv * .17 - slide * .10 + .31);
                float veins = deep.g * .65 + deep.a * .55; float fres = pow(1 - nv, 3);
                float shade; float3 sun = SunLight(i.ws, n, .25, shade); sun = lerp(sun, dot(sun, float3(.3, .59, .11)) * float3(.80, 1.0, 1.14), .7);   // ice stays cool, even in warm light
                // painted into the corners: how high in the block (r), tint of the facet (g), whether it is a thin bevel (b)
                float3 lean = lerp(1, tone < 0 ? float3(.80, 1.03, .93) : float3(1.16, .91, 1.03), abs(tone) * (1 - _Chip)), top = _IceTop[kind].rgb * lean, low = _IceDeep[kind].rgb * lean * lean; float high = i.c.r, facet = lerp(.80, 1.12, i.c.g), bevel = i.c.b;
                float3 light = SkyLight(n) * lerp(.42, 1, open) + sun; float3 inside = lerp(_SkySide.rgb, _SkyUp.rgb, high) * lerp(.5, 1, open) + _MainLightColor.rgb * .20 * open;
                // the body is clear and dark, with light that gathers towards the top and in the veins
                float core = saturate(high * .55 + veins * .50 + (n.y * .5 + .5) * .30 - .04); float3 c = lerp(low * .80, lerp(low, top, .62), core) * lerp(light, inside, .5) * facet * 1.25;
                float back = pow(saturate(dot(-v, _MainLightPosition.xyz) * .5 + .5), 4); c += top * _MainLightColor.rgb * back * (.20 + high * .30) * open;
                // frosty skin, bright at the rim and on the bevels
                float frost = saturate(fres * 1.1 + bevel * .62 + smoothstep(.55, .9, skin.r) * .22); c = lerp(c, top * light * 1.15, frost * .62);
                float3 mirror = SkyBase(normalize(reflect(-v, n) + float3(0, .25, 0))); c += mirror * (fres * .55 + .07) * (.35 + .65 * open);
                float3 h = normalize(v + _MainLightPosition.xyz); float sp = pow(saturate(dot(n, h)), 60); c += (sp * 1.6 + bevel * .16) * shade * _MainLightColor.rgb;
                // glitter
            #ifndef MITTS_LITE
                float g = Noise(uv * 2.7 + slide * .35).b; c += step(.972, g) * (fres + .25) * open * (_SkyUp.rgb + sun) * 1.8;
            #endif
                // warm light soaks in
                float3 heat = HeatLight(i.ws, n, .9); c += heat * lerp(top, float3(1, .72, .42), .55) * (.42 + veins * .55 + bevel * .25);
                c += _IceGlow[kind].rgb * (.25 + veins) * (.4 + .6 * open);
                // a cap of snow on the upper faces
                float cap = smoothstep(.60, .74, n.y + skin.r * .34 - .13) * saturate(open * 3.2 - 1.35) * saturate(1.15 - _Season.x * .9) * (1 - _Chip);
                c = lerp(c, float3(.90, .94, 1) * (SkyLight(n) * 1.15 + sun + heat), cap * .95);
                // glowing cracks where it has been hit
                if (damage > .001)
                {
                    float line1 = Noise(uv * .42 + .13).g, line2 = Noise(uv * .95 + .5).g;
                    float crack = saturate(max(line1, line2 * .8) * 1.5 - (1.35 - damage * 1.15)); crack = smoothstep(0, .35, crack);
                    c = lerp(c, float3(.10, .16, .30) * light, crack * .5) + crack * lerp(float3(2.6, .62, .08), float3(3.2, 1.7, .5), damage) * (.5 + damage);
                    c += float3(.5, .16, .03) * damage * .35;
                }
                if (_Chip > .5) c += i.e.w * float3(1.3, 1.15, .95); else if (i.e.w > .001) c = lerp(c, lerp(float3(1.25, .24, .04), float3(1.60, .48, .12), saturate(high * .7 + bevel * .5 + veins * .3)), saturate(i.e.w));   // a hit flashes hot, so that it shows on white ice too

                // a lamp is still burning behind this ice: amber, strongest in the veins, and it gets through the fog better than anything else
                float lamp = i.n.w * (.9 + .1 * sin(_Season.y * 1.3 + i.ws.x * .21 + i.ws.z * .17)) * (1 - _Season.x * .45); float3 amber = lerp(float3(.95, .26, .04), float3(1.75, .95, .26), lamp * lamp); lamp = saturate(lamp * (.62 + veins * .75 + bevel * .25)) * (1 - cap * .6);
                c = lerp(c, amber * (.42 + veins * .95 + high * .25) * facet, lamp * .85); return float4(lerp(Fogged(c, i.ws), amber * (.5 + veins * .6), lamp * .42), shown);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            struct V { float4 cs : SV_POSITION; };
            V vert(In i) { V o; UNITY_SETUP_INSTANCE_ID(i); o.cs = ShadowClip(TransformObjectToWorld(i.p.xyz), TransformObjectToWorldNormal(i.n.xyz)); return o; }
            half4 frag(V i) : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
