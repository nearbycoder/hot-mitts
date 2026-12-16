// Grass and flowers. They are always there, but have no height until the ground below them is in bloom.
Shader "Mitts/Flora"
{
    Properties { }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+5" }
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" } Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Mitts.hlsl"
            float4 _FloraFar;   // distance where plants are gone, 1 / fade length
            struct In { float4 p : POSITION; float4 c : COLOR; float4 root : TEXCOORD0; };   // root: x, z, when it opens, stiffness
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 c : COLOR; float2 lit : TEXCOORD1; };
            V vert(In i)
            {
                V o; float3 p = i.p.xyz; float2 root = i.root.xy; Melt m = MeltAt(root); float rootY = p.y - i.c.a * 2;    // alpha: height above the root / 2
                float far = saturate((_FloraFar.x - distance(root, _WorldSpaceCameraPos.xz)) * _FloraFar.y) * lerp(1, smoothstep(.5, 1.6, distance(float3(root.x, rootY + .4, root.y), _WorldSpaceCameraPos)), _Hero.w);      // and none right before the lens
                float g = smoothstep(i.root.z * .7, i.root.z * .7 + .28, m.bloom) * far * (1 - smoothstep(.35, .6, m.path));
                float pop = g * (1 + .35 * sin(saturate(g) * 3.14159));
                float tall = i.c.a * 2; p = float3(lerp(root.x, p.x, g), rootY + tall * pop, lerp(root.y, p.z, g));
                float t = _Season.y, bend = tall * tall * (1.2 - i.root.w);
                float gust = NoiseLod(root * .012 - _Wind.xy * t * .035).r; float2 push = _Wind.xy * (_Wind.z * (gust * 1.6 - .25) + .10 * sin(t * 2.1 + root.x * 1.7 + root.y)) * .9;
                float2 away = root - _Hero.xz; float near = saturate(1 - length(away) / 1.5) * saturate(1.6 - abs(_Hero.y - rootY)); push += normalize(away + .001) * near * 2.4;
                p.xz += push * bend; p.y -= dot(push, push) * bend * .35;
                o.ws = p; o.c = Unpaint(i.c.rgb); o.lit = float2(saturate(.35 + tall * 1.5), gust); o.cs = g < .01 ? float4(0, 0, -10, 1) : TransformWorldToHClip(p); return o;
            }
            float4 frag(V i) : SV_Target
            {
                float shade; float3 n = float3(0, 1, 0); float3 sun = SunLight(i.ws, n, .3, shade); float3 v = normalize(i.ws - _WorldSpaceCameraPos);
                float through = pow(saturate(dot(v, _MainLightPosition.xyz)), 4) * .8;
                float3 c = i.c * i.lit.x * (SkyLight(n) + sun * (1 + through) + HeatLight(i.ws, n, .8)) * (.92 + i.lit.y * .18);
                return float4(Fogged(c, i.ws), 1);
            }
            ENDHLSL
        }
    }
}
