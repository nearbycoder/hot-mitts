// Everything with painted corners: Coalby, helpers, houses, trees, machines.
Shader "Mitts/Toy"
{
    Properties
    {
        _Tint ("Tint", Color) = (1,1,1,1)
        _Glow ("Glow strength", Float) = 2.2
        _Gloss ("Gloss", Range(0,1)) = .25
        _Snow ("Takes snow", Range(0,1)) = 1
        _Frost ("Frozen", Range(0,1)) = 0
        _Flash ("Flash", Color) = (0,0,0,0)
        _Fade ("Dissolves before the hero (1), only before the lens (.5), never (0)", Range(0,1)) = 1
        _Stay ("How much of it is there, as a whole", Range(0,1)) = 1
        _Sway ("Sways in the wind", Float) = 0
        _Fog ("Fades into the fog", Range(0,1)) = 1
        _Most ("Bright parts bend towards this brightness; 0: they may shine as they like", Float) = 0
        _Gilt ("Gold cloth, where the corners shine: its own light, rim, glint", Vector) = (0,0,0,0)
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Mitts.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _Tint, _Flash, _Gilt; float _Glow, _Gloss, _Snow, _Frost, _Fade, _Sway, _Cull, _Fog, _Stay, _Most;
        CBUFFER_END
        UNITY_INSTANCING_BUFFER_START(Inst)
            UNITY_DEFINE_INSTANCED_PROP(float4, _Each)      // rgb tint, a: glow added
        UNITY_INSTANCING_BUFFER_END(Inst)
        float3 Swayed(float3 p, float3 origin)
        {
            float k = max(0, p.y - origin.y); k = k * k * _Sway * .012;
            float t = _Season.y * 1.3 + origin.x * .13 + origin.z * .17;
            p.xz += _Wind.xy * _Wind.z * k * (.6 + .4 * sin(t) + .25 * sin(t * 2.7 + p.y));
            return p;
        }
        ENDHLSL
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" } Cull [_Cull] AlphaToMask On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            struct In { float4 p : POSITION; float3 n : NORMAL; float4 c : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; float3 n : TEXCOORD0; float3 ws : TEXCOORD1; float4 c : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            V vert(In i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i, o);
                o.ws = TransformObjectToWorld(i.p.xyz); if (_Sway > 0) o.ws = Swayed(o.ws, TransformObjectToWorld(float3(0, 0, 0)));
                o.n = TransformObjectToWorldNormal(i.n); o.c = float4(Unpaint(i.c.rgb), i.c.a); o.cs = TransformWorldToHClip(o.ws); return o;
            }
            float4 frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                // branches go completely when they are right before the lens, everything else leaves a thin glass
                float shown = _Fade > 0 ? Dissolved(min(_Fade > .75 ? min(Shown(i.ws, 1.8), _Sway > 0 ? Gone(i.ws, 1.1, 2.3) : Lens(i.ws, .6, 2.2)) : Lens(i.ws, 1.3, 2.4), lerp(Least(), 1, _Stay)), i.cs) : 1;
                float4 each = float4(1, 1, 1, 0);
            #ifdef UNITY_INSTANCING_ENABLED
                each = UNITY_ACCESS_INSTANCED_PROP(Inst, _Each);
            #endif
                float3 n = normalize(i.n); n = front ? n : -n; float3 v = normalize(_WorldSpaceCameraPos - i.ws);
                float3 base = i.c.rgb * _Tint.rgb * each.rgb; float glow = i.c.a;
                // snow lies on what faces the sky, until the place thaws
                float cover = 0;
                if (_Snow > 0) { Melt m = MeltAt(i.ws.xz); float g = Noise(i.ws.xz * .21 + i.ws.y * .07).r; cover = smoothstep(.45, .62, n.y * .8 + g * .45 - m.thaw * 1.3) * _Snow; base = lerp(base, SnowWhite(), cover); glow *= 1 - cover; }
                float nv = saturate(dot(n, v)), shade; float3 sun = SunLight(i.ws, n, .35, shade);
                float3 light = SkyLight(n) + sun + HeatLight(i.ws, n, .45), gold = 0;
                // gold stays gold in blue light: it takes the brightness but not the blue, has some light of its own and a warm rim, and every few seconds a glint runs over it
                if (_Gilt.x > 0) { float3 p = TransformWorldToObject(i.ws); float run = abs(dot(p, float3(.42, .25, .62)) + p.x * p.x * .25 + 1.4 - frac(_Season.y * .19) * 9); light = lerp(light, lerp(light, dot(light, float3(.35, .45, .20)) * float3(1.28, .98, .62), .72) + _Gilt.x, glow); gold = glow * (pow(1 - nv, 2.5) * float3(1, .42, .06) * _Gilt.y + pow(saturate(dot(n, normalize(v + float3(0, 1.1, 0)))), 22) * float3(1, .72, .30) * .42 + (smoothstep(.060, .015, run) + smoothstep(.20, .03, run) * .22) * float3(1, .78, .40) * _Gilt.z); glow = 0; }
                float3 c = base * light + gold;
                float3 h = normalize(v + _MainLightPosition.xyz); float sp = pow(saturate(dot(n, h)), lerp(12, 90, _Gloss)) * _Gloss * shade;
                c += sp * _MainLightColor.rgb * .9 + pow(1 - nv, 3.5) * _SkyUp.rgb * (.22 + .5 * _Gloss) * (1 - cover * .6);
                // frozen: pale, glassy and blue at the edges
                if (_Frost > 0) { float g = Noise(i.ws.xy * .6 + i.ws.z * .4).g; float3 ice = lerp(float3(.30, .62, .86), float3(.86, .97, 1), pow(1 - nv, 2)) * (SkyLight(n) + sun * .8) + g * .25; c = lerp(c, lerp(c * float3(.55, .8, 1.05), ice, .65), _Frost); glow *= 1 - _Frost; }
                c = lerp(c, base * (_Glow + each.a * 3), saturate(glow)) + each.a * base;
                if (_Most > 0) c *= _Most / (_Most + c);      // clouds in full light keep their shape instead of glowing like lamps
                c = lerp(c, _Flash.rgb, _Flash.a);
                return float4(lerp(c, Fogged(c, i.ws), _Fog), shown);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ColorMask 0 Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            struct V { float4 cs : SV_POSITION; };
            V vert(ShadowIn i) { V o; UNITY_SETUP_INSTANCE_ID(i); float3 ws = TransformObjectToWorld(i.positionOS.xyz); if (_Sway > 0) ws = Swayed(ws, TransformObjectToWorld(float3(0, 0, 0))); o.cs = ShadowClip(ws, TransformObjectToWorldNormal(i.normalOS)); return o; }
            half4 frag(V i) : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
