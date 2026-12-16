// The bank of cloud the Sun sleeps in: soft all over, warm where he shines on it, and its foot is lost in the mist, so that nobody sees where it ends.
Shader "Mitts/Bank"
{
    Properties
    {
        _Tint ("Tint", Color) = (1,1,1,1)
        _Warm ("The light he gives", Color) = (1,.5,.2,1)
        _Him ("Where he is, and how far his light goes", Vector) = (0,0,0,90)
        _Fog ("How much of the top fades into the fog", Range(0,1)) = .5
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+12" }
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Mitts.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Tint, _Warm, _Him; float _Fog;
            CBUFFER_END
            struct In { float4 p : POSITION; float3 n : NORMAL; float4 c : COLOR; };     // c.r: open to the sky, or in a fold; c.g: 1 at the top, 0 at 26 m below it
            struct V { float4 cs : SV_POSITION; float3 n : TEXCOORD0; float3 ws : TEXCOORD1; float2 c : TEXCOORD2; };
            V vert(In i) { V o; o.ws = TransformObjectToWorld(i.p.xyz); o.n = TransformObjectToWorldNormal(i.n); o.c = i.c.rg; o.cs = TransformWorldToHClip(o.ws); return o; }
            float4 frag(V i) : SV_Target
            {
                float3 n = normalize(i.n), v = normalize(_WorldSpaceCameraPos - i.ws), to = _Him.xyz - i.ws; float far = length(to); to /= far;
                float puffy = Noise(i.ws.xy * .021 + i.ws.z * .013).r; float3 base = _Tint.rgb * lerp(float3(.70, .77, .96), 1, saturate(i.c.x * (.80 + .35 * puffy))) * lerp(.80, 1, i.c.y);
                float sun = saturate((dot(n, _MainLightPosition.xyz) + .75) / 1.75); float3 c = base * (SkyLight(n) * .95 + _SkyUp.rgb * .32 + _MainLightColor.rgb * sun * lerp(.62, .30, Daylight()));
                // he lies in it like a lamp in a pillow
                float near = saturate(1 - far / _Him.w); c += _Warm.rgb * (near * (pow(saturate(dot(n, to) * .5 + .5), 2) * 1.3 + pow(1 - saturate(dot(n, v)), 3) * .7)) * (.45 + .55 * i.c.x);
                float thick = saturate((_FogParams.x - .007) * 90);       // in a blizzard only the tops look out of the mist, for the hills before them are lost in it as well
                return float4(lerp(c, Fogged(c, i.ws), lerp(1, _Fog, smoothstep(lerp(.05, .56, thick), lerp(.55, .98, thick), i.c.y))), 1);
            }
            ENDHLSL
        }
    }
}
