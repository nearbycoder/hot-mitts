using System.Collections.Generic;
using UnityEngine;

namespace HotMitts
{
    /// <summary>The Sun himself: an enormous sleeper in a nightcap behind the northern hills. He snores, and every time somebody toots at him he wakes up a little more.</summary>
    public class SunFace : MonoBehaviour
    {
        public const float Side = 14; const float Low = 58, High = 88, Out = 262, Size = 50, Breath = 5;   // degrees from north, metres from the hearth, his radius, how high he rests and rises
        Valley v; Puppet p; Material skin; Transform cap, capMid, capTip, pom, bubble, sleep, smile, rays; readonly Transform[] lid = new Transform[2], pupil = new Transform[2]; readonly Vector3[] pupilAt = new Vector3[2]; readonly Transform[] zed = new Transform[3]; Vector3 capAt, sleepAt, bubbleAt; readonly float[] open = new float[2];
        readonly Transform[] pillow = new Transform[5]; Material wool, halo, ink; Transform glow; float t, snoreWait, yawn = 9, yawnWait = 9, wink = 9, wave = 9, blink = 9, blinkWait = 4, gone = -1, spin, smiling; Vector2 look; bool fresh = true;

        /// <summary>How awake he is now, 0..1. Wild.Awake is where he is going.</summary>
        public float Now { get; private set; }
        /// <summary>The middle of his face, for cameras, and how far it is from there to his chin.</summary>
        public Vector3 At => p.T.position; public float Radius => Size;

        public void Build(Valley valley)
        {
            v = valley; skin = Art.New("Toy"); skin.SetFloat("_Snow", 0); skin.SetFloat("_Fade", 0); skin.SetFloat("_Gloss", .1f); p = Art.Make("sky/sun", transform, skin, On.Props, false); float a = Side * Mathf.Deg2Rad; p.T.position = new Vector3(Mathf.Sin(a) * Out, Low, Mathf.Cos(a) * Out); p.T.rotation = Quaternion.Euler(0, Side + 180, 0); p.T.localScale = Vector3.one * Size;
            rays = p["rays"]; cap = p["cap"]; capMid = p["cap_mid"]; capTip = p["cap_tip"]; pom = p["pompom"]; bubble = p["bubble"]; sleep = p["mouth_sleep"]; smile = p["mouth_smile"]; capAt = cap.localPosition; sleepAt = sleep.localPosition; for (int i = 0; i < 2; i++) { string s = i == 0 ? "l" : "r"; lid[i] = p["lid_" + s]; pupil[i] = p["pupil_" + s]; pupilAt[i] = pupil[i].localPosition; }
            ink = Art.New("Toy"); ink.SetFloat("_Snow", 0); ink.SetFloat("_Fade", 0); ink.SetFloat("_Glow", 1.05f); ink.SetFloat("_Fog", .16f); p.Skins["bubble"].sharedMaterial = ink; bubbleAt = bubble.localPosition;
            for (int i = 0; i < 3; i++) { var go = new GameObject("zed"); zed[i] = go.transform; zed[i].SetParent(transform, false); go.AddComponent<MeshFilter>().sharedMesh = Letter(); var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = ink; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
            // a bed of cloud along the hilltops, and the warmth he gives off even while he sleeps
            wool = Art.New("Toy"); wool.SetFloat("_Snow", 0); wool.SetFloat("_Fade", 0); wool.SetFloat("_Gloss", .02f); for (int i = 0; i < 5; i++) { var c = Art.Make("cloud_" + (i * 3 + 1) % 4, transform, wool, On.Props, false); pillow[i] = c.T; c.T.rotation = Quaternion.Euler(0, Side + (i % 2) * 180 + (i - 2) * 9, 0); }
            halo = Art.New("Spark"); halo.SetFloat("_Shape", 0); halo.SetFloat("_Add", 1); halo.SetFloat("_Dst", (float)UnityEngine.Rendering.BlendMode.One); halo.renderQueue = 2900; var h = new GameObject("halo"); glow = h.transform; glow.SetParent(transform, false); haze = Object.Instantiate(Art.Quad); h.AddComponent<MeshFilter>().sharedMesh = haze; var hr = h.AddComponent<MeshRenderer>(); hr.sharedMaterial = halo; hr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Tick(0);
        }
        Mesh haze; readonly Color32[] hazeCol = new Color32[4]; void OnDestroy() { if (haze) Destroy(haze); }

        static Mesh letter;
        /// <summary>A fat, soft Z.</summary>
        static Mesh Letter()
        {
            if (letter) return letter; var o = new[] { new Vector2(-.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .27f), new Vector2(-.14f, -.27f), new Vector2(.5f, -.27f), new Vector2(.5f, -.5f), new Vector2(-.5f, -.5f), new Vector2(-.5f, -.27f), new Vector2(.14f, .27f), new Vector2(-.5f, .27f) }; int[] front = { 0, 1, 8, 0, 8, 9, 1, 2, 8, 8, 2, 3, 8, 3, 7, 7, 3, 6, 3, 4, 5, 3, 5, 6 };
            var pos = new List<Vector3>(); var nor = new List<Vector3>(); var tri = new List<int>(); var col = new List<Color32>(); for (int s = 0; s < 2; s++) { int b = pos.Count; foreach (var q in o) { pos.Add(new Vector3(q.x, q.y, s == 0 ? .12f : -.12f)); nor.Add(s == 0 ? Vector3.forward : Vector3.back); col.Add(new Color32(214, 232, 255, 235)); } for (int i = 0; i < front.Length; i += 3) { tri.Add(b + front[i]); tri.Add(b + front[i + (s == 0 ? 2 : 1)]); tri.Add(b + front[i + (s == 0 ? 1 : 2)]); } }
            for (int i = 0; i < o.Length; i++) { var a = o[i]; var c = o[(i + 1) % o.Length]; var n = new Vector3(-(c - a).y, (c - a).x, 0).normalized; int b = pos.Count; for (int k = 0; k < 4; k++) { var q = k is 0 or 3 ? a : c; pos.Add(new Vector3(q.x, q.y, k < 2 ? .12f : -.12f)); nor.Add(n); col.Add(new Color32(150, 180, 240, 235)); } tri.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 }); }
            letter = new Mesh { name = "zed" }; letter.SetVertices(pos); letter.SetNormals(nor); letter.SetColors(col); letter.SetTriangles(tri, 0); letter.RecalculateBounds(); return letter;
        }

        /// <summary>1: there is music in the square, and he nods and hops to it.</summary>
        public float Lean; float leaning;

        // ---- for scenes --------------------------------------------------------------------------------

        /// <summary>One eye, quickly, so that nobody else sees it.</summary>
        public void Wink() { wink = 0; }
        public void Yawn() { if (yawn < 2.6f) return; yawn = 0; yawnWait = Random.Range(16f, 26f); v.Sound.Play("sun_yawn", Loud(.75f, .3f)); }
        /// <summary>He has no hands, so he waves with everything else.</summary>
        public void Wave() { wave = 0; }

        /// <summary>He is loud up there and far away down here.</summary>
        float Loud(float up, float down) { var f = v.Hero ? v.Hero.Feet : Vector3.zero; return Mathf.Lerp(down, up, Mathf.Max(Ease.Smooth(5, 34, f.y), Ease.Smooth(50, 105, f.z) * .6f)); }

        static float Part(float a, float b, float x) => Mathf.Clamp01((x - a) / (b - a));

        public void Tick(float dt)
        {
            float want = Mathf.Clamp01(v.Wild ? v.Wild.Awake : 0); if (fresh) { if (v.Ready) fresh = false; Now = want; gone = want > .9f ? 9 : -1; } Now = Mathf.MoveTowards(Now, want, dt * (want > .8f ? .34f : .22f)); float a = Now, asleep = 1 - Part(.08f, .26f, a), full = Ease.Smooth(.80f, 1, a); t += dt; yawn += dt; wink += dt; wave += dt; blink += dt; var hero = v.Hero ? v.Hero.Chest : Vector3.zero; bool less = v.UI && v.UI.LessMotion;
            // ---- breathing: in with a rattle, out with a whistle, in step with the sound
            float c = t / Breath % 1, inAir = Ease.Smooth(.03f, .42f, c) * (1 - Ease.Smooth(.50f, .90f, c)), outAir = Ease.Smooth(.50f, .58f, c) * (1 - Ease.Smooth(.82f, .90f, c));
            if ((snoreWait -= dt) < 0) { snoreWait = (1 - c) * Breath; if (asleep > .5f && v.Playing && !v.Paused && dt > 0 && c < .04f) { float loud = Loud(.42f, v.Clock < 70 ? .10f : 0); if (loud > .015f) v.Sound.Play("sun_snore", loud, 1, 0); } }
            // ---- yawning, when he is neither here nor there
            if (a is > .45f and < .84f && (yawnWait -= dt) < 0 && v.Playing) Yawn(); float gape = Ease.Smooth(0, .9f, yawn) * (1 - Ease.Smooth(1.7f, 2.5f, yawn));
            float waving = wave < 2.4f ? Mathf.Sin(wave * 8.5f) * Ease.Hump(wave / 2.4f) : 0, sway = less ? 0 : Mathf.Sin(t * .5f) * .8f;
            leaning = Mathf.MoveTowards(leaning, Lean * full, dt * .5f); bool ball = leaning > .5f && v.Wild.Dancing; float nod = ball && !less ? Mathf.Sin(v.Wild.Beat * Mathf.PI * .5f) : 0, hop = ball ? Mathf.Abs(Mathf.Sin(v.Wild.Beat * Mathf.PI)) * (less ? .5f : 2.2f) : 0;
            float y = Mathf.Lerp(Low, High, full) + hop + (inAir * 1.2f + Mathf.Sin(t * .8f) * full * 1.6f) * (less ? .4f : 1); p.T.position = new Vector3(p.T.position.x, y, p.T.position.z); float fat = 1 + .022f * inAir + .05f * gape + .04f * full; p.T.localScale = new Vector3(Size * (fat + .008f * inAir), Size * (fat + .05f * gape), Size * fat); p.T.rotation = Quaternion.Euler(Mathf.Lerp(9, 14, full) - gape * 9 - inAir * 1.5f, Side + 180, sway + waving * 9 + nod * 5);
            // ---- eyes
            if ((blinkWait -= dt) < 0) { blinkWait = Random.Range(2.5f, 6); blink = 0; } float lazy = Mathf.Lerp(1.1f, .22f, full), shut = blink < lazy ? Mathf.Pow(Ease.Hump(blink / lazy), .6f) : 0; Eye(0, a < .3f ? Part(.10f, .3f, a) * .34f : a < .6f ? Mathf.Lerp(.34f, .56f, Part(.42f, .6f, a)) : Mathf.Lerp(.56f, 1, Part(.72f, 1, a)), shut, gape, dt); Eye(1, a < .6f ? Part(.42f, .6f, a) * .48f : Mathf.Lerp(.48f, 1, Part(.72f, 1, a)), shut, gape, dt);
            var d = p.T.InverseTransformDirection((hero - p.T.position).normalized); var to = new Vector2(Mathf.Clamp(d.x * .30f, -.065f, .065f), Mathf.Clamp(d.y * .22f, -.07f, .05f)); look = Vector2.Lerp(look, to, Ease.Towards(4, dt)); for (int i = 0; i < 2; i++) pupil[i].localPosition = pupilAt[i] + new Vector3(look.x, look.y, Mathf.Abs(look.x) * .14f + Mathf.Abs(look.y) * .34f);
            // ---- mouth and bubble
            smiling = Mathf.MoveTowards(smiling, a > .84f || wink < 1.6f || wave < 2.2f ? 1 : 0, dt * 5); if (yawn < 2.6f) smiling = 0; bool happy = smiling > .5f; if (smile.gameObject.activeSelf != happy) { smile.gameObject.SetActive(happy); sleep.gameObject.SetActive(!happy); } float grin = Mathf.Abs(smiling * 2 - 1); if (happy) smile.localScale = new Vector3(Mathf.Lerp(.6f, 1, grin), Mathf.Lerp(.2f, 1 + .05f * Mathf.Sin(t * 3), grin) * Mathf.Lerp(.62f, 1, full), 1);
            else { float m = Mathf.Lerp(.9f + .35f * inAir - .18f * outAir, .9f, 1 - asleep); sleep.localScale = new Vector3(m + gape * 1.5f, m + gape * 2.3f, 1) * Mathf.Max(.3f, grin); sleep.localPosition = sleepAt + Vector3.down * (gape * .07f); }
            float blown = asleep * Ease.InOut(Part(.50f, .86f, c)) * (c < .885f ? 1 : 0); bool on = blown > .02f && !happy && gape < .05f; if (bubble.gameObject.activeSelf != on) { bubble.gameObject.SetActive(on); if (!on && c > .88f && v.Fx && dt > 0 && asleep > .5f) v.Fx.Star(bubble.position + p.T.forward * 8, Fx.Frost, 26, .22f); } if (on) { float w = 1 + .05f * Mathf.Sin(t * 13) * blown; bubble.localScale = new Vector3(w, 2 - w, 1) * (.25f + 2.1f * blown); bubble.localPosition = bubbleAt + new Vector3(.02f, .17f + .10f * blown, .05f); }
            // ---- rays: folded away for the night
            spin += dt * (full * 7 + .4f); float unfold = Mathf.Lerp(.93f, 1.05f, Mathf.Clamp01(a * .55f + full * .6f)) + .012f * inAir + gape * .06f + full * .02f * Mathf.Sin(t * 2.1f) + Mathf.Abs(waving) * .05f; rays.localRotation = Quaternion.Euler(0, 0, spin + waving * 6); rays.localScale = new Vector3(unfold, unfold, 1);
            Cap(dt, full, inAir, waving, gape); Zeds(asleep); Colours(a, full, inAir, asleep);
            for (int i = 0; i < 5; i++) { int o = i - 2; float ang = (Side + o * (9.5f + full * 5)) * Mathf.Deg2Rad, r = Out - 46 + Mathf.Abs(o) * 5; pillow[i].position = new Vector3(Mathf.Sin(ang) * r, (o == 0 ? 6 : 10 + Mathf.Abs(o) * 4) - full * 24 + inAir * (o == 0 ? .5f : .9f) + Mathf.Sin(t * .4f + i * 2) * .7f, Mathf.Cos(ang) * r); pillow[i].localScale = new Vector3(5.4f, 5.6f + (i * 7 % 3) * .4f, 5.5f) * (1 + .012f * inAir); }
        }

        void Eye(int i, float k, float shut, float gape, float dt)
        {
            k *= 1 - shut; k *= 1 - gape * .85f; if (i == 1 && wink < .75f) k *= 1 - Mathf.Pow(Ease.Hump(wink / .75f), .4f); if (i == 0 && wink < 1.4f) k = Mathf.Max(k, .45f * Ease.Hump(wink / 1.4f)); open[i] = Mathf.Lerp(open[i], k, dt <= 0 ? 1 : Ease.Towards(16, dt)); k = open[i];
            // the lid rolls up under the brow
            lid[i].gameObject.SetActive(k < .97f); lid[i].localScale = new Vector3(1 + .03f * k, Mathf.Lerp(1, .13f, k), Mathf.Lerp(1, .80f, k)); lid[i].localRotation = Quaternion.Euler(-14 * k, 0, 0);
        }

        void Cap(float dt, float full, float inAir, float waving, float gape)
        {
            if (full > .55f && gone < 0) { gone = 0; if (!fresh) v.Sound.Play("sun_wake", Loud(.9f, .65f)); } else if (full < .05f && gone >= 0) { gone = -1; cap.gameObject.SetActive(true); cap.localScale = Vector3.one; }
            if (gone > 4) { if (cap.gameObject.activeSelf) cap.gameObject.SetActive(false); return; } float off = 0; if (gone >= 0) { gone += dt; off = gone; }
            // off it goes: up, over, and down behind the mountains
            float w = Mathf.Sin(t * 1.25f), w2 = Mathf.Sin(t * 1.25f - .8f), w3 = Mathf.Sin(t * 1.25f - 1.5f), fly = Mathf.Min(off, 4); cap.localPosition = capAt + new Vector3(-.35f * fly, 1.9f * fly - .55f * fly * fly, -.25f * fly); cap.localRotation = Quaternion.Euler(fly * -60, 0, w * 1.2f + waving * 5 + gape * 4 + fly * 130); capMid.localRotation = Quaternion.Euler(0, 0, w2 * 4 - inAir * 4 + waving * 14); capTip.localRotation = Quaternion.Euler(0, w3 * 6, w3 * 11 - inAir * 5 + waving * 26); pom.localRotation = Quaternion.Euler(0, 0, w3 * 9 + waving * 20);
        }

        void Zeds(float asleep)
        {
            var from = p.T.TransformPoint(new Vector3(.86f, .50f, .4f)); for (int i = 0; i < 3; i++)
            {
                float k = (t / (Breath * 1.5f) + i / 3f) % 1, big = asleep * Mathf.Min(1, k * 5) * (1 - Ease.Smooth(.75f, 1, k)); bool on = big > .02f; if (zed[i].gameObject.activeSelf != on) zed[i].gameObject.SetActive(on); if (!on) continue;
                zed[i].position = from + p.T.right * (k * Size * .62f + Mathf.Sin(k * 9 + i) * Size * .05f) + Vector3.up * (k * Size * .85f); zed[i].rotation = p.T.rotation * Quaternion.Euler(0, 180, Mathf.Sin(t * 1.4f + i * 2) * 12 - 6); zed[i].localScale = Vector3.one * (Size * Mathf.Lerp(.10f, .30f, k) * big);
            }
        }

        static readonly Color Dusk = new Color(1.04f, .83f, .66f), Rosy = new Color(1, .84f, .76f), Gold = new Color(1.05f, .84f, .60f);
        void Colours(float a, float full, float inAir, float asleep)
        {
            float thaw = v.Look ? v.Look.Thaw : 0, night = v.Look ? v.Look.Night : 0, day = Ease.Smooth(.05f, .6f, thaw) * (1 - night); var tint = Color.Lerp(Color.Lerp(Dusk, Rosy, day), Gold, Mathf.Max(full, Ease.Smooth(.45f, .85f, thaw) * (1 - night))); skin.SetColor("_Tint", tint); // asleep in the dark he glows like an ember that somebody breathes on
            float ember = (1 - day) * (1 - full) * (.5f + .5f * asleep); skin.SetFloat("_Glow", Mathf.Lerp(Mathf.Lerp(.84f, 1.10f, day), 1.62f, full) + a * .12f + inAir * (.05f + .18f * ember)); skin.SetFloat("_Fog", Mathf.Lerp(Mathf.Lerp(.20f, .32f, day), .04f, full));
            wool.SetColor("_Tint", Color.Lerp(new Color(.62f, .66f, .92f), Color.white, day)); wool.SetFloat("_Glow", Mathf.Lerp(.7f, 1.3f, day)); wool.SetFloat("_Fog", Mathf.Lerp(.62f, .42f, day));
            // the glow in the sky and in the mist is around him
            var eye = v.Eye ? v.Eye.T.position : Vector3.up * 3; var way = (p.T.position - eye).normalized; Shader.SetGlobalVector("_SunAt", way); glow.SetPositionAndRotation(p.T.position + way * 14, Quaternion.LookRotation(way)); glow.localScale = Vector3.one * (Size * (4.4f + .25f * inAir + full * 1.4f)); var w = Color.Lerp(new Color(.98f, .47f, .24f), new Color(.80f, .50f, .26f), day) * Mathf.Lerp(.88f, 1.1f, full) * (.80f - .12f * ember + (.20f + .12f * ember) * inAir); w.a = 1; var c = (Color32)w; if (c.r == hazeCol[0].r && c.g == hazeCol[0].g) return; for (int i = 0; i < 4; i++) hazeCol[i] = c; haze.colors32 = hazeCol;
        }
    }
}
