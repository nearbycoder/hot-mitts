using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HotMitts
{
    /// <summary>Sky, light, fog and weather colours. They follow the thaw: from a blue blizzard dusk to a summer morning.</summary>
    public class Look : MonoBehaviour
    {
        public struct Mood { public Color Zenith, Middle, Horizon, Cloud, Sun, Up, Side, Down, Fog, FogSun; public float SunPower, Density, Falloff, Start, MostFog, Stars, Cover, SunGlow, Aurora, Height, Turn, Snow, Wet, Exposure, Bloom; }
        static Color H(string s) => More.Hex(s).linear;
        static readonly Color DarkRim = H("55306f"), DarkFog = H("3b2f6e"), DarkGlow = H("6b3f86"), Ink = More.Hex("0b1030"), Rime = More.Hex("bfe2ff"), Chilled = More.Hex("bcd8ff");
        public static readonly (float at, Mood mood)[] Moods =
        {
            (0f, new Mood { Zenith = H("10163f"), Middle = H("2b4384"), Horizon = H("7697cf"), Cloud = H("4b5f9c"), Sun = H("c4d6ff"), SunPower = 1.45f, Up = H("8ea8e2"), Side = H("566cb2"), Down = H("4d5a92"), Fog = H("6a88c8"), FogSun = H("a9c0ec"), Density = .026f, Falloff = .012f, Start = 11, MostFog = .985f, Stars = .9f, Cover = .42f, SunGlow = .30f, Aurora = .75f, Height = 33, Turn = 212, Snow = 1f, Wet = 0, Exposure = .22f, Bloom = 1.0f }),
            (.15f, new Mood { Zenith = H("25235f"), Middle = H("5a52a0"), Horizon = H("c08fc4"), Cloud = H("7c6bb0"), Sun = H("ffc6c0"), SunPower = 1.25f, Up = H("7a83d2"), Side = H("5c559f"), Down = H("54497f"), Fog = H("7c74bb"), FogSun = H("e6a9c4"), Density = .0175f, Falloff = .014f, Start = 14, MostFog = .97f, Stars = .7f, Cover = .46f, SunGlow = .55f, Aurora = .40f, Height = 26, Turn = 205, Snow = .75f, Wet = 0, Exposure = .30f, Bloom = .95f }),
            (.35f, new Mood { Zenith = H("33509c"), Middle = H("8093cf"), Horizon = H("ffc9a3"), Cloud = H("d9b4c8"), Sun = H("ffd0a0"), SunPower = 1.85f, Up = H("8fa8df"), Side = H("77739f"), Down = H("705f70"), Fog = H("a7a5cd"), FogSun = H("ffcda6"), Density = .0105f, Falloff = .016f, Start = 20, MostFog = .93f, Stars = .15f, Cover = .40f, SunGlow = .85f, Aurora = .06f, Height = 27, Turn = 195, Snow = .40f, Wet = .25f, Exposure = .22f, Bloom = .85f }),
            (.55f, new Mood { Zenith = H("3d74b5"), Middle = H("88b4d8"), Horizon = H("e9e2cc"), Cloud = H("e8e4ea"), Sun = H("ffe2b4"), SunPower = 2.2f, Up = H("97bce0"), Side = H("7f93a0"), Down = H("75765f"), Fog = H("b3cbd9"), FogSun = H("fbe5c0"), Density = .0078f, Falloff = .018f, Start = 26, MostFog = .86f, Stars = 0, Cover = .56f, SunGlow = .8f, Aurora = 0, Height = 36, Turn = 185, Snow = 0, Wet = 1, Exposure = .16f, Bloom = .75f }),
            (.78f, new Mood { Zenith = H("2f7fd0"), Middle = H("7fbfe8"), Horizon = H("f6ebcf"), Cloud = H("fff6ee"), Sun = H("ffe6b0"), SunPower = 2.55f, Up = H("9ccbee"), Side = H("8a9fa0"), Down = H("87895c"), Fog = H("bcdbe6"), FogSun = H("ffedc4"), Density = .0052f, Falloff = .020f, Start = 34, MostFog = .78f, Stars = 0, Cover = .34f, SunGlow = 1.0f, Aurora = 0, Height = 42, Turn = 178, Snow = 0, Wet = .2f, Exposure = .13f, Bloom = .75f }),
            (1f, new Mood { Zenith = H("2a86e0"), Middle = H("7ccbf2"), Horizon = H("fff0c8"), Cloud = H("ffffff"), Sun = H("ffe7a6"), SunPower = 2.9f, Up = H("a5d8f6"), Side = H("97a99c"), Down = H("98964f"), Fog = H("c9e8ec"), FogSun = H("fff1c0"), Density = .0036f, Falloff = .022f, Start = 45, MostFog = .70f, Stars = 0, Cover = .26f, SunGlow = 1.2f, Aurora = 0, Height = 46, Turn = 172, Snow = 0, Wet = 0, Exposure = .10f, Bloom = .80f }),
        };
        /// <summary>The hour before the Sun gets up: all the ice is gone, and everybody waits.</summary>
        static readonly Mood Early = new Mood { Zenith = H("1b2a6b"), Middle = H("5a5db0"), Horizon = H("ff9f86"), Cloud = H("8a78b8"), Sun = H("b4b8ff"), SunPower = .80f, Up = H("6472c6"), Side = H("564f92"), Down = H("4a4472"), Fog = H("666bb4"), FogSun = H("f39a96"), Density = .0062f, Falloff = .020f, Start = 26, MostFog = .86f, Stars = .6f, Cover = .30f, SunGlow = .9f, Aurora = .12f, Height = 30, Turn = 180, Snow = 0, Wet = .1f, Exposure = .22f, Bloom = .95f };
        /// <summary>Hush: 0..1 of that hour. Dawn: a front of light with its middle (x, y), its radius and how dark it still is beyond; Glow: the colour of its edge and how wide that is.</summary>
        public float Hush; public Vector4 Dawn, Glow;
        /// <summary>Scenes look further than Coalby can: 1 takes the fog away.</summary>
        public float Clear;
        /// <summary>0..1: the camera looks down on the valley, from the stalk or a dandelion. The air is thinner and bluer up there, so that the whole valley can be seen.</summary>
        public float High;
        static Mood Mix(Mood a, Mood b, float t)
        {
            var m = new Mood(); Color C(Color x, Color y) => Color.Lerp(x, y, t); float F(float x, float y) => Mathf.Lerp(x, y, t);
            m.Zenith = C(a.Zenith, b.Zenith); m.Middle = C(a.Middle, b.Middle); m.Horizon = C(a.Horizon, b.Horizon); m.Cloud = C(a.Cloud, b.Cloud); m.Sun = C(a.Sun, b.Sun); m.Up = C(a.Up, b.Up); m.Side = C(a.Side, b.Side); m.Down = C(a.Down, b.Down); m.Fog = C(a.Fog, b.Fog); m.FogSun = C(a.FogSun, b.FogSun);
            m.SunPower = F(a.SunPower, b.SunPower); m.Density = F(a.Density, b.Density); m.Falloff = F(a.Falloff, b.Falloff); m.Start = F(a.Start, b.Start); m.MostFog = F(a.MostFog, b.MostFog); m.Stars = F(a.Stars, b.Stars); m.Cover = F(a.Cover, b.Cover); m.SunGlow = F(a.SunGlow, b.SunGlow); m.Aurora = F(a.Aurora, b.Aurora); m.Height = F(a.Height, b.Height); m.Turn = F(a.Turn, b.Turn); m.Snow = F(a.Snow, b.Snow); m.Wet = F(a.Wet, b.Wet); m.Exposure = F(a.Exposure, b.Exposure); m.Bloom = F(a.Bloom, b.Bloom); return m;
        }
        public static Mood At(float thaw) { for (int i = 1; i < Moods.Length; i++) if (thaw <= Moods[i].at) return Mix(Moods[i - 1].mood, Moods[i].mood, Mathf.InverseLerp(Moods[i - 1].at, Moods[i].at, thaw)); return Moods[^1].mood; }

        public Light Sun; public Mood Now; public float Thaw, Night, Frost, Warm, Flash, Season; Volume volume; Bloom bloom; ColorAdjustments colour; Vignette edge; ShadowsVolumeOverride shade; Tonemapping tone; float time;
        readonly Vector4[] heat = new Vector4[6], heatColor = new Vector4[6]; readonly float[] heatLeft = new float[6]; readonly Vector4[] heatBase = new Vector4[6];
        static Vector4 L(string top, float w = 1) => More.Hex(top).linear.V(w);

        public void Build()
        {
            Shader.SetGlobalTexture("_NoiseMap", Art.Noise()); Shader.SetGlobalTexture("_DriftMap", Art.Drift()); RenderSettings.skybox = Art.New("Sky"); RenderSettings.fog = false; RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = Color.black; RenderSettings.reflectionIntensity = 0; RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            var go = new GameObject("sun"); go.transform.SetParent(transform, false); Sun = go.AddComponent<Light>(); Sun.type = LightType.Directional; Sun.shadows = LightShadows.Soft; Sun.shadowStrength = .88f; RenderSettings.sun = Sun;
            Shader.SetGlobalVectorArray("_IceTop", new[] { L("cdf0ff"), L("8fdcff"), L("86a4ff"), L("bda0ff") }); Shader.SetGlobalVectorArray("_IceDeep", new[] { L("66b4ea"), L("2a80d8"), L("2f3bb8"), L("4d289c") }); Shader.SetGlobalVectorArray("_IceGlow", new[] { L("060d18"), L("04203c"), L("0c1450"), L("2a0d58") });
            var v = new GameObject("grading"); v.transform.SetParent(transform, false); volume = v.AddComponent<Volume>(); volume.isGlobal = true; volume.priority = 10; var p = ScriptableObject.CreateInstance<VolumeProfile>(); volume.sharedProfile = p;
            bloom = p.Add<Bloom>(); bloom.intensity.Override(.8f); bloom.threshold.Override(1.05f); bloom.scatter.Override(.68f); bloom.highQualityFiltering.Override(false); bloom.maxIterations.Override(5);
            tone = p.Add<Tonemapping>(); tone.mode.Override(TonemappingMode.Neutral); colour = p.Add<ColorAdjustments>(); colour.saturation.Override(14); colour.contrast.Override(9); colour.postExposure.Override(.1f); edge = p.Add<Vignette>(); edge.intensity.Override(.22f); edge.smoothness.Override(.55f); edge.color.Override(More.Hex("0b1030"));
            shade = p.Add<ShadowsVolumeOverride>(); Suit(Valley.Level.Full); Set(0, 0);
        }

        /// <summary>Less work for phones and browsers: shadows end sooner, and on phones ice and snow go without glitter.</summary>
        public void Suit(Valley.Level level) { if (level == Valley.Level.Full) Shadows(70, 3); else if (level == Valley.Level.Middle) Shadows(45, 2); else Shadows(34, 1); if (level == Valley.Level.Low) Shader.EnableKeyword("MITTS_LITE"); else Shader.DisableKeyword("MITTS_LITE"); }
        public void Shadows(float far, int cascades) { shade.maxShadowDistance.Override(far); shade.cascadeCount.Override(cascades); shade.cascadeSplit0.Override(cascades == 2 ? .22f : .13f); shade.cascadeSplit1.Override(.38f); shade.cascadeSplit2.Override(.6f); }
        public void Post(bool on) => volume.enabled = on;

        /// <summary>A warm light. Slots 0 and 1 belong to the hearth and to Coalby's belly; the others are for short flashes.</summary>
        public void Heat(int slot, Vector3 p, float reach, Color c, float power) { heat[slot] = new Vector4(p.x, p.y, p.z, reach); heatBase[slot] = (c * power).V(0); heatLeft[slot] = -1; }
        public void Flare(Vector3 p, float reach, Color c, float power, float seconds = .45f) { int best = 2; for (int i = 2; i < 6; i++) if (heatLeft[i] < heatLeft[best]) best = i; heat[best] = new Vector4(p.x, p.y, p.z, reach); heatBase[best] = (c * power).V(1 / seconds); heatLeft[best] = 1; }

        public void Set(float thaw, float dt)
        {
            Thaw = thaw; time += dt; Now = At(thaw); var m = Now;
            if (Night > 0) { var n = Moods[0].mood; n.Horizon = DarkRim; n.Fog = DarkFog; n.FogSun = DarkGlow; n.Aurora = 1; n.Density = .016f; n.Snow = .6f; n.Exposure = .3f; n.Turn = m.Turn; m = Mix(m, n, Night); Now = m; }
            if (Hush > 0) { m = Mix(m, Early, Hush); Now = m; } High = Valley.Now && Valley.Now.Eye ? Ease.Smooth(8, 27, Valley.Now.Eye.T.position.y) : 0; float thin = Mathf.Max(Clear, High * .66f); if (thin > 0) { m.Density *= 1 - thin; m.MostFog *= 1 - thin * .6f; } m.FogSun = Color.Lerp(m.FogSun, m.Fog, High * .75f); m.Exposure -= High * .09f * Mathf.Clamp01(thaw * 2); Shader.SetGlobalVector("_Dawn", Dawn); Shader.SetGlobalVector("_DawnGlow", Glow);
            var dir = Quaternion.Euler(m.Height, m.Turn, 0); Sun.transform.rotation = dir; Sun.color = m.Sun; Sun.intensity = m.SunPower * (1 + Flash * 2);
            Shader.SetGlobalVector("_Season", new Vector4(thaw, time, m.Snow, m.Wet)); Shader.SetGlobalVector("_SkyUp", (m.Up * (1 + Flash)).V(0)); Shader.SetGlobalVector("_SkySide", m.Side.V(0)); Shader.SetGlobalVector("_SkyDown", m.Down.V(0));
            Shader.SetGlobalVector("_FogNear", m.Fog.V(0)); Shader.SetGlobalVector("_FogSun", m.FogSun.V(0)); Shader.SetGlobalVector("_FogParams", new Vector4(m.Density, m.Falloff, m.Start, m.MostFog)); Shader.SetGlobalVector("_FogFar", new Color(m.Fog.r * .78f, m.Fog.g * .90f, m.Fog.b * 1.06f).V(Mathf.Lerp(.45f, .92f, High) * (1 - Hush)));
            Shader.SetGlobalVector("_SkyZenith", m.Zenith); Shader.SetGlobalVector("_SkyMiddle", m.Middle); Shader.SetGlobalVector("_SkyHorizon", m.Horizon); Shader.SetGlobalVector("_SkyCloud", m.Cloud); Shader.SetGlobalVector("_SkyExtra", new Vector4(m.Stars, m.Cover, m.SunGlow, m.Aurora));
            float gust = .5f + .5f * Mathf.PerlinNoise(time * .23f, 3); float wind = Mathf.Lerp(.9f, .32f, Ease.Smooth(.1f, .7f, thaw)) * (.6f + gust * .8f); Shader.SetGlobalVector("_Wind", new Vector4(.83f, .55f, wind, gust));
            for (int i = 0; i < 6; i++) { if (heatLeft[i] > 0) heatLeft[i] = Mathf.Max(0, heatLeft[i] - dt * heatBase[i].w); float k = heatLeft[i] < 0 ? 1 : heatLeft[i] * heatLeft[i]; heatColor[i] = heatBase[i] * k; } Shader.SetGlobalVectorArray("_Heat", heat); Shader.SetGlobalVectorArray("_HeatColor", heatColor);
            if (volume) { Flash = Mathf.Max(0, Flash - dt * 1.6f); bloom.intensity.value = m.Bloom + Flash * .8f; colour.postExposure.value = m.Exposure + Flash * .5f; colour.contrast.value = 9 + High * 8; colour.saturation.value = Mathf.Lerp(Mathf.Lerp(10, 17, thaw) + High * 6, -38, Frost); edge.intensity.value = Mathf.Lerp(Mathf.Lerp(.30f, .17f, thaw), .52f, Frost); edge.color.value = Color.Lerp(Ink, Rime, Frost * .7f); colour.colorFilter.Override(Color.Lerp(Color.white, Chilled, Frost * .6f)); }
        }
    }
}
