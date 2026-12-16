using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Random = UnityEngine.Random;

namespace HotMitts
{
    /// <summary>Splinters, sparks, steam, snow and rings of light. All bursts come out of a few shared particle systems.</summary>
    public class Fx : MonoBehaviour
    {
        ParticleSystem dots, stars, smoke, shards, flakes, rain, fluff, streaks, bangs, drops, scraps; public float Amount = 1; public bool Lite, Calm; Transform eye; ParticleSystem.EmitParams e;
        public static readonly Color Ember = new Color(3.2f, 1.15f, .22f), Gold = new Color(2.6f, 1.7f, .5f), Frost = new Color(.75f, 1.1f, 1.7f), Steam = new Color(.96f, .97f, 1f), SnowC = new Color(.86f, .92f, 1f), Mint = new Color(.5f, 2.0f, 1.3f), Rose = new Color(2.3f, .75f, 1.0f);
        /// <summary>Splinters have to show on snow: deeper than the ice they come from.</summary>
        static readonly Color[] ShardC = { new Color(.52f, .82f, 1f), new Color(.36f, .72f, 1f), new Color(.48f, .58f, 1f), new Color(.74f, .57f, 1f) };
        public static readonly Color[] IceC = { new Color(.80f, .91f, 1f), new Color(.42f, .74f, 1f), new Color(.42f, .50f, 1f), new Color(.62f, .48f, 1f) };

        static Material Spark(int shape, bool add, float lit = 0, float cover = 0, float pull = 0) => Art.Shared("spark " + shape + add + lit + cover + pull, "Spark", m => { m.SetFloat("_Shape", shape); m.SetFloat("_Add", add ? 1 : 0); m.SetFloat("_Dst", (float)(add && cover == 0 ? BlendMode.One : BlendMode.OneMinusSrcAlpha)); m.SetFloat("_Lit", lit); m.SetFloat("_Cover", cover); m.SetFloat("_Pull", pull); if (shape == 6 || shape == 8) m.renderQueue = 3010; });

        ParticleSystem Make(string name, Material skin, int most, float gravity, bool grow, ParticleSystemRenderMode mode = ParticleSystemRenderMode.Billboard, Mesh mesh = null)
        {
            var go = new GameObject(name); go.transform.SetParent(transform, false); var p = go.AddComponent<ParticleSystem>(); p.Stop(); var m = p.main; m.loop = true; m.playOnAwake = false; m.maxParticles = most; m.simulationSpace = ParticleSystemSimulationSpace.World; m.gravityModifier = gravity; m.startSpeed = 0; m.scalingMode = ParticleSystemScalingMode.Local;
            var em = p.emission; em.enabled = false; var sh = p.shape; sh.enabled = false; var size = p.sizeOverLifetime; size.enabled = true; size.size = new ParticleSystem.MinMaxCurve(1, grow ? new AnimationCurve(new Keyframe(0, .35f, 0, 3), new Keyframe(.3f, .85f), new Keyframe(1, 1.15f)) : new AnimationCurve(new Keyframe(0, 1), new Keyframe(.5f, .85f), new Keyframe(1, 0)));
            var col = p.colorOverLifetime; col.enabled = mode != ParticleSystemRenderMode.Mesh; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0) }, grow ? new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .12f), new GradientAlphaKey(.6f, .5f), new GradientAlphaKey(0, 1) } : new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, .6f), new GradientAlphaKey(0, 1) }); col.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>(); r.renderMode = mode; r.sharedMaterial = skin; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; if (mesh) { r.mesh = mesh; r.alignment = ParticleSystemRenderSpace.World; r.enableGPUInstancing = false; } r.minParticleSize = 0; r.maxParticleSize = 3; p.Play(); return p;
        }

        public void Build(Transform camera)
        {
            eye = camera; dots = Make("dots", Spark(0, true, 0, .75f), 1400, .35f, false); stars = Make("stars", Spark(1, true, 0, .75f), 300, 0, false); smoke = Make("smoke", Spark(2, false, 1), 700, -.02f, true); streaks = Make("streaks", Spark(8, false, 0, 0, .6f), 300, .5f, false, ParticleSystemRenderMode.Stretch);
            bangs = Make("bangs", Spark(6, false), 40, 0, false); var bs = bangs.sizeOverLifetime; bs.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, .82f, 0, 2.2f), new Keyframe(.25f, 1.05f, .3f, .3f), new Keyframe(1, 1.18f))); var bc = bangs.colorOverLifetime; var bg = new Gradient(); bg.SetKeys(new[] { new GradientColorKey(Color.white, 0) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) }); bc.color = bg;
            drops = Make("drops", Spark(7, false, 1), 260, 1.6f, false, ParticleSystemRenderMode.Stretch); var dr = drops.GetComponent<ParticleSystemRenderer>(); dr.velocityScale = .022f; dr.lengthScale = 1;
            var sr = streaks.GetComponent<ParticleSystemRenderer>(); sr.velocityScale = .07f; sr.lengthScale = 2.2f; shards = Make("shards", Art.Shared("toy splinter", "Toy", m => { m.SetFloat("_Snow", 0); m.SetFloat("_Gloss", .7f); m.SetFloat("_Frost", .45f); m.SetColor("_Flash", new Color(.50f, .80f, 1.15f, .20f)); }), 900, 1.7f, false, ParticleSystemRenderMode.Mesh, Art.Mesh("chip_0")); shards.GetComponent<ParticleSystemRenderer>().SetMeshes(new[] { Art.Mesh("chip_0"), Art.Mesh("chip_1"), Art.Mesh("chip_2") }, 3);
            var sl = smoke.limitVelocityOverLifetime; sl.enabled = true; sl.dampen = .12f; sl.limit = .6f; var rs = smoke.rotationOverLifetime; rs.enabled = true; rs.z = new ParticleSystem.MinMaxCurve(-.5f, .5f);
            var col = shards.collision; col.enabled = !Lite; col.type = ParticleSystemCollisionType.World; col.mode = ParticleSystemCollisionMode.Collision3D; col.collidesWith = 1 << On.Ground; col.bounce = .35f; col.dampen = .4f; col.quality = ParticleSystemCollisionQuality.Low; col.maxCollisionShapes = 32;
            flakes = Weather("snowfall", Spark(4, false, 1), Lite ? 900 : 2200, new Vector3(46, 1, 46), 11, 5.5f, new Vector2(.035f, .10f), ParticleSystemRenderMode.Billboard); rain = Weather("rain", Spark(5, false, 1), 900, new Vector3(34, 1, 34), 13, .9f, new Vector2(.018f, .03f), ParticleSystemRenderMode.Stretch); fluff = Weather("fluff", Spark(0, false, 1), 160, new Vector3(44, 14, 44), 3, 9, new Vector2(.05f, .11f), ParticleSystemRenderMode.Billboard);
            var rr = rain.GetComponent<ParticleSystemRenderer>(); rr.velocityScale = .045f; rr.lengthScale = 3; var rm = rain.main; rm.startColor = new Color(.75f, .85f, 1f, .42f); var fm = fluff.main; fm.startColor = new Color(1.3f, 1.25f, 1f, .8f);
        }

        ParticleSystem Weather(string name, Material skin, int most, Vector3 box, float up, float life, Vector2 size, ParticleSystemRenderMode mode)
        {
            var go = new GameObject(name); go.transform.SetParent(transform, false); var p = go.AddComponent<ParticleSystem>(); p.Stop(); var m = p.main; m.loop = true; m.maxParticles = most; m.simulationSpace = ParticleSystemSimulationSpace.World; m.startLifetime = life; m.startSpeed = 0; m.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y); m.startColor = new Color(.95f, .98f, 1f, .95f);
            var sh = p.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = box; sh.position = new Vector3(0, up, 0); var em = p.emission; em.enabled = true; em.rateOverTime = 0; var v = p.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World;
            if (name != "rain") { var n = p.noise; n.enabled = true; n.strength = .5f; n.frequency = .22f; n.quality = ParticleSystemNoiseQuality.Low; } var r = go.GetComponent<ParticleSystemRenderer>(); r.renderMode = mode; r.sharedMaterial = skin; r.shadowCastingMode = ShadowCastingMode.Off; r.minParticleSize = .0012f; r.maxParticleSize = .5f; p.Play(); return p;
        }

        /// <summary>snow, wet: 0..1 from the season. thaw decides about fluff in the air.</summary>
        public void Sky(float snow, float wet, float thaw, float wind)
        {
            void Set(ParticleSystem p, float rate, Vector3 v, float spread) { var em = p.emission; em.rateOverTime = rate * Amount; var vel = p.velocityOverLifetime; vel.x = new ParticleSystem.MinMaxCurve(v.x - spread, v.x + spread); vel.y = new ParticleSystem.MinMaxCurve(v.y * 1.2f, v.y * .8f); vel.z = new ParticleSystem.MinMaxCurve(v.z - spread, v.z + spread); }
            var w = new Vector3(.83f, 0, .55f) * wind; float s = snow; Set(flakes, s * (Lite ? 150 : 380), new Vector3(w.x * 9 * s, -1.7f - 2.2f * s, w.z * 9 * s), .6f); Set(rain, wet > .45f ? (wet - .45f) * 800 * (Lite ? .5f : 1) : 0, new Vector3(1.2f, -17, .8f), .2f); Set(fluff, thaw > .62f ? (thaw - .62f) * 40 : 0, new Vector3(.5f, -.05f, .35f), .3f);
            var p = eye.position; flakes.transform.position = rain.transform.position = fluff.transform.position = p + Vector3.Scale(eye.forward, new Vector3(12, 0, 12));
        }

        void Emit(ParticleSystem p, Vector3 at, Vector3 v, float size, float life, Color c) { e.position = at; e.velocity = v; e.startSize = size; e.startLifetime = life; e.startColor = c; p.Emit(e, 1); }
        static Vector3 Ball => Random.insideUnitSphere; int N(float n) => Mathf.CeilToInt(n * Amount);
        Color Tint(Color c, float a) { // particle colours are 8 bit: bright ones are made by stacking
            float m = Mathf.Max(1, c.maxColorComponent); return new Color(c.r / m, c.g / m, c.b / m, a); }

        public void Dots(Vector3 at, Color c, int n, float speed, float size, float life, Vector3 push = default) { var k = Tint(c, 1); for (int i = N(n); i > 0; i--) Emit(dots, at + Ball * .15f, Ball * speed + push + Vector3.up * speed * .3f, size * Random.Range(.5f, 1.3f), life * Random.Range(.5f, 1.2f), k); }
        public void Star(Vector3 at, Color c, float size, float life = .16f) { e.rotation = Random.Range(0f, 360f); Emit(stars, at, Vector3.zero, size, life, Tint(c, 1)); e.rotation = 0; }
        public void Puff(Vector3 at, Color c, int n, float speed, float size, float life, Vector3 push = default) { for (int i = N(n); i > 0; i--) { e.rotation = Random.Range(0f, 360f); Emit(smoke, at + Ball * size * .3f, Ball * speed + push, size * Random.Range(.7f, 1.3f), life * Random.Range(.7f, 1.2f), new Color(c.r, c.g, c.b, c.a * Random.Range(.55f, .85f))); } e.rotation = 0; }
        public void Streaks(Vector3 at, Color c, int n, float speed, float life, Vector3 push = default) { var k = Tint(c, 1); for (int i = N(n); i > 0; i--) { var v = Ball.normalized * speed * Random.Range(.5f, 1.2f) + push; Emit(streaks, at, v, .07f, life * Random.Range(.6f, 1.1f), k); } }
        void Shard(Vector3 at, Vector3 v, int kind, float size, float life) { var c = ((Random.value < .3f ? IceC[kind] : ShardC[kind]) * Random.Range(.84f, 1.04f)).gamma; e.rotation3D = new Vector3(Random.Range(0, 360), Random.Range(0, 360), Random.Range(0, 360)); e.angularVelocity3D = Ball * 800; Emit(shards, at, v, size, life, new Color(c.r, c.g, c.b, 0)); e.ResetRotation(); e.ResetAngularVelocity(); }
        public void Shards(Vector3 at, float spread, int kind, int n, float speed, Vector3 push) { for (int i = N(n); i > 0; i--) Shard(at + Ball * spread, Ball * speed + push + Vector3.up * speed * .5f, kind, Random.Range(.7f, 2.2f), Random.Range(.5f, 1.0f)); }
        /// <summary>So far behind the middle of Coalby the stars are drawn: behind his back, but in front of the mitt that hits.</summary>
        const float Behind = .42f;
        /// <summary>How far from the line of sight to a place Coalby is, and how far from the lens he is.</summary>
        float Beside(Vector3 at, out float body) { var him = Valley.Now.Hero.Chest - eye.position; body = him.magnitude; var way = (at - eye.position).normalized; return (him - way * Vector3.Dot(him, way)).magnitude; }
        /// <summary>The star of a comic book: hot where a mitt lands, cold where ice bursts. Close to Coalby it is hardly taller than he is, and where it would hide him it is drawn behind his back, at the same spot of the picture. before: never mind him, as when a film looks at him from the front.</summary>
        public void Bang(Vector3 at, float size, float life = .15f, bool cold = false, float pull = .5f, bool before = false) { var to = eye.position - at; float far = to.magnitude; pull = Mathf.Min(pull, far * .6f); size = Mathf.Min(size, 2.8f + Mathf.Max(0, (at - Valley.Now.Hero.Chest).magnitude - 2.5f) * 1.2f, far * .36f) * (1 - pull / Mathf.Max(far, .01f)); at += to * (pull / Mathf.Max(far, .01f)); far -= pull;
            float off = Beside(at, out float body), back = body + Behind; if (!before && body > 2 && far < back && off < size * .5f * body / Mathf.Max(far, .01f) + 1.2f) { at = eye.position - to.normalized * back; size = Mathf.Min(2.9f, size * back / Mathf.Max(far, .01f)); } at.y = Mathf.Max(at.y, Ground.At(at.x, at.z) + size * .46f); if (Calm) { size *= .7f; life *= 1.3f; } e.rotation = Random.Range(0f, 360f); Emit(bangs, at, Vector3.zero, size, life, cold ? new Color(.16f, .50f, 1) : new Color(1, .36f, .03f)); e.rotation = 0; }

        /// <summary>A mitt lands on ice. power: 0 at the start, 1 with everything sewn on.</summary>
        public void Smack(Vector3 at, Vector3 back, int kind, float power)
        {
            // seen from the camera Coalby stands right in front of what he hits: the star peeks out above his shoulder
            Vector3 r = eye.right, u = eye.up, f = eye.forward, d0 = at - eye.position, d1 = Valley.Now.Hero.Chest - eye.position; float deep = Vector3.Dot(d0, f), body = Vector3.Dot(d1, f), pull = .5f; bool away = deep > body && body > 2; if (away)
            {
                pull = Mathf.Max(.2f, deep - body - Behind); var o = new Vector2(Vector3.Dot(d0, r) / deep - Vector3.Dot(d1, r) / body, Vector3.Dot(d0, u) / deep - Vector3.Dot(d1, u) / body); var want = o + new Vector2(0, .045f); float m = want.magnitude; float least = .085f + power * .035f; if (m < least) want *= least / Mathf.Max(m, .001f); at += (r * (want.x - o.x) + u * (want.y - o.y)) * deep;
            }
            Bang(at, 1.7f + power * 1.2f, .14f + power * .05f, false, pull, !away); int n = N(7 + power * 7); float a0 = Random.value * 6.28f;
            for (int i = 0; i < n; i++) { float a = a0 + (i + Random.Range(-.3f, .3f)) * 6.283f / n, far = Random.Range(.4f, .65f) + power * .5f; var d = r * Mathf.Cos(a) + u * Mathf.Sin(a); Emit(streaks, at + d * far, d * Random.Range(4.5f, 8.5f) * (1 + power * .5f) + back, .17f + power * .07f, Random.Range(.14f, .26f), i % 3 == 0 ? new Color(1, .74f, .10f) : new Color(1, .33f, .03f)); }
            for (int i = N(4 + power * 4); i > 0; i--) Shard(at + Ball * .12f, (r * Random.Range(-1f, 1f) + u * Random.Range(.5f, 1.7f)) * (3.2f + power) + back * 2.5f, kind, Random.Range(.7f, 1.3f), Random.Range(.4f, .7f)); Puff(at, SnowC, 2, .7f, .45f + power * .2f, .5f, back);
        }
        /// <summary>A block bursts. The splinters fly up and to both sides, and never across Coalby. k: less of it when many burst at once.</summary>
        public void Shatter(Vector3 at, float size, int kind, Vector3 push, float k = 1)
        {
            Vector3 r = eye.right.Flat().normalized, near = (eye.position - at).normalized, d = at - Valley.Now.Hero.Chest; float x = Vector3.Dot(d, r); bool before = Vector3.Dot(d, near) > -.6f && Mathf.Abs(x) < 4, close = d.sqrMagnitude < 25, touching = d.sqrMagnitude < 8; int n = N((9 + size * 4) * k);
            for (int i = 0; i < n; i++) { bool big = i % 4 == 0; float side = (i & 1) == 0 || before ? Mathf.Sign(x) : -Mathf.Sign(x); Shard(at + near * size * .3f + Ball * size * .38f, r * side * Random.Range(1.6f, 5.6f) + Vector3.up * Random.Range(3f, 7.4f) + near * (before ? 0 : Random.Range(.2f, 1.8f)) + push * .2f + Ball, kind, (big ? Random.Range(2.3f, 3.3f) : Random.Range(1.1f, 2.1f)) * Mathf.Lerp(.8f, 1.15f, size - .8f), Random.Range(.65f, 1.1f)); }
            if (!(before && close) && Random.value < k * (touching ? .7f : 1.6f)) Puff(at, Color.Lerp(SnowC, IceC[kind], .35f), k > .9f && !touching ? 3 : 1, 1.0f, size * (touching ? .5f : close ? .7f : 1), .6f, close ? r * Mathf.Sign(x) * 1.6f + Vector3.up - near : push * .35f); Dots(at, Frost, (int)(5 * k), 2.6f, .16f, .5f, push * .5f);
        }
        /// <summary>The very last block of a heap: everything at once.</summary>
        public void Last(Vector3 at, int kind) { Bang(at + Vector3.up * .3f, 4.2f, .3f); Shards(at, .5f, kind, 26, 5, Vector3.up * 4); Streaks(at, Gold, 22, 11, .45f, Vector3.up * 2); Shell(at, 4.5f, new Color(2.2f, 1.3f, .4f, .9f), .5f); }
        public void SteamAt(Vector3 at, int n, float size, Vector3 push) => Puff(at, Steam, n, .5f, size, 1.1f, push);
        public void Embers(Vector3 at, int n, float speed) => Dots(at, Ember, n, speed, .13f, .9f, Vector3.up * .8f);
        public void Glitter(Vector3 at, Color c, int n = 18, float speed = 3) { Dots(at, c, n, speed, .20f, .9f); Star(at, c, 2.2f, .3f); }

        /// <summary>A fat drop of water that flies in a bow.</summary>
        public void Drop(Vector3 at, Vector3 v, float size, float life) => Emit(drops, at, v, size, life, new Color(.42f, .80f, 1f));

        static Mesh grid; static Mesh Grid { get { if (grid) return grid; const int a = 40, b = 32; var p = new Vector3[(a + 1) * (b + 1)]; var uv = new Vector2[p.Length]; var t = new int[a * b * 6]; for (int y = 0; y <= b; y++) for (int x = 0; x <= a; x++) uv[y * (a + 1) + x] = new Vector2(x / (float)a, y / (float)b); for (int y = 0, k = 0; y < b; y++) for (int x = 0; x < a; x++) { int i = y * (a + 1) + x; t[k++] = i; t[k++] = i + a + 1; t[k++] = i + 1; t[k++] = i + 1; t[k++] = i + a + 1; t[k++] = i + a + 2; } return grid = new Mesh { name = "jet", vertices = p, uv = uv, triangles = t, bounds = new Bounds(new Vector3(0, 10, 0), new Vector3(14, 26, 14)) }; } }
        /// <summary>The water of a geyser. Finds sets its height, thickness and crown while it blows.</summary>
        public MeshRenderer Jet(Vector3 at, int i) { var go = new GameObject("jet"); go.transform.SetParent(transform, false); go.transform.position = at; go.AddComponent<MeshFilter>().sharedMesh = Grid; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = Art.Shared("jet " + i, "Jet", m => m.SetFloat("_Seed", i * 1.7f)); r.shadowCastingMode = ShadowCastingMode.Off; return r; }

        static readonly Color[] Cloths = { More.Hex("e5484d"), More.Hex("ff8a3c"), More.Hex("ffc145"), More.Hex("4fcf9d"), More.Hex("55b7f2"), More.Hex("ff8fa8"), More.Hex("8a5cd0"), More.Hex("fff3da") };
        /// <summary>Little scraps of cloth in the colours of the quilt. They fly up, turn over and take their time to come down.</summary>
        public void Confetti(Vector3 at, int n, float speed, Vector3 push)
        {
            if (!scraps)
            {
                // a square with a fold in the middle
                var m = new Mesh { name = "scrap", vertices = new[] { new Vector3(-.5f, .12f, -.5f), new Vector3(0, 0, -.5f), new Vector3(.5f, .12f, -.5f), new Vector3(-.5f, .12f, .5f), new Vector3(0, 0, .5f), new Vector3(.5f, .12f, .5f) }, triangles = new[] { 0, 3, 1, 1, 3, 4, 1, 4, 2, 2, 4, 5 }, colors32 = new[] { new Color32(255, 255, 255, 255), new Color32(225, 225, 225, 255), new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 255), new Color32(225, 225, 225, 255), new Color32(255, 255, 255, 255) } }; m.RecalculateNormals();
                scraps = Make("confetti", Art.Shared("confetti", "Toy", k => { k.SetFloat("_Snow", 0); k.SetFloat("_Fade", 0); k.SetFloat("_Gloss", .1f); k.SetFloat("_Glow", 1.25f); k.SetFloat("_Cull", 0); }), Lite ? 120 : 280, .30f, false, ParticleSystemRenderMode.Mesh, m); var sl = scraps.limitVelocityOverLifetime; sl.enabled = true; sl.dampen = .06f; sl.limit = 1.3f; var size = scraps.sizeOverLifetime; size.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, .4f), new Keyframe(.06f, 1), new Keyframe(.86f, 1), new Keyframe(1, 0)));
            }
            for (int i = N(n); i > 0; i--) { var c = Cloths[Random.Range(0, Cloths.Length)]; e.rotation3D = new Vector3(Random.Range(0, 360), Random.Range(0, 360), Random.Range(0, 360)); e.angularVelocity3D = Ball * 420; Emit(scraps, at + Ball * .4f, Ball * speed + push * Random.Range(.6f, 1.15f), Random.Range(.20f, .36f), Random.Range(4.2f, 6.6f), new Color(c.r, c.g, c.b, .35f)); } e.ResetRotation(); e.ResetAngularVelocity();
        }

        // ---- big shapes of light -------------------------------------------------------------------------

        class Glow { public GameObject Go; public Material Skin; public float T, Life, From, To, Height; public int Kind; public Color C; public Transform Follow; public bool Stay; }
        readonly List<Glow> glows = new List<Glow>(); readonly Stack<Glow> spare = new Stack<Glow>();
        Glow Take(int kind, Mesh mesh, Color c, Color core, float power) { Glow g; if (spare.Count > 0) g = spare.Pop(); else { g = new Glow { Go = new GameObject("glow"), Skin = Art.New("Glowing") }; g.Go.transform.SetParent(transform, false); g.Go.AddComponent<MeshFilter>(); var r = g.Go.AddComponent<MeshRenderer>(); r.sharedMaterial = g.Skin; r.shadowCastingMode = ShadowCastingMode.Off; } g.Go.SetActive(true); g.Go.GetComponent<MeshFilter>().sharedMesh = mesh; g.Skin.SetFloat("_Kind", kind); g.Skin.SetColor("_Color", c); g.Skin.SetColor("_Core", core); g.Skin.SetFloat("_Power", power); g.Skin.SetFloat("_Phase", Random.value * 9); g.C = c; g.Kind = kind; g.T = 0; g.Follow = null; g.Stay = false; g.Go.transform.rotation = Quaternion.identity; glows.Add(g); return g; }
        static readonly Color White = new Color(1.6f, 1.5f, 1.3f, 1);
        /// <summary>A ball of light that grows and fades: shockwaves, whistles.</summary>
        public void Shell(Vector3 at, float to, Color c, float life, float power = 2.2f, float from = .2f) { var g = Take(0, Art.Ball, c, White, power); g.Go.transform.position = at; g.From = from; g.To = to; g.Life = life; }
        public void Ring(Vector3 at, float to, Color c, float life, float from = .3f) { var g = Take(2, Art.Disc, c, White, 2); g.Go.transform.position = at + Vector3.up * .12f; g.From = from; g.To = to; g.Life = life; }
        public void Beam(Vector3 at, float r, float height, Color c, float life) { var g = Take(3, Art.Column, c, White, 1.4f); g.Go.transform.position = at; g.From = g.To = r; g.Height = height; g.Life = life; }
        /// <summary>A light that stays until Done is called: 1 sun, 2 ring, 3 column, 4 flame.</summary>
        public Transform Keep(int kind, Vector3 at, float r, float height, Color c, Color core, float power = 1.5f) { var g = Take(kind, kind == 1 || kind == 0 ? Art.Ball : kind == 2 || kind >= 5 ? Art.Disc : kind == 3 ? Art.Column : Art.Flame, c, core, power); g.Stay = true; g.Go.transform.position = at; g.Go.transform.localScale = new Vector3(r, height, r); return g.Go.transform; }
        public void Colour(Transform t, Color c) { foreach (var g in glows) if (g.Go.transform == t) g.Skin.SetColor("_Color", c); }
        public void Done(Transform t) { for (int i = 0; i < glows.Count; i++) if (glows[i].Go.transform == t) { Free(i); return; } }
        void Free(int i) { var g = glows[i]; g.Go.SetActive(false); spare.Push(g); glows.RemoveAt(i); }

        // ---- soft shades under everything that moves --------------------------------------------------------
        class Under { public Transform Of, T; public Material Skin; public float R, Dark; public Func<Vector3, float> Floor; public bool Still; }
        readonly List<Under> shades = new List<Under>();
        /// <summary>Keeps a soft dark spot on the ground below something, so that it stands instead of floating.</summary>
        public void Shade(Transform of, float r, float dark = .5f, Func<Vector3, float> floor = null) { var t = Keep(6, of.position, r, 1, new Color(0, 0, 0, dark), Color.black); shades.Add(new Under { Of = of, T = t, Skin = t.GetComponent<MeshRenderer>().sharedMaterial, R = r, Dark = dark, Floor = floor }); }
        public void Unshade(Transform of) { for (int i = shades.Count - 1; i >= 0; i--) if (shades[i].Of == of) { Done(shades[i].T); shades.RemoveAt(i); } }
        void Shades()
        {
            for (int i = shades.Count - 1; i >= 0; i--)
            {
                var s = shades[i]; if (!s.Of) { Done(s.T); shades.RemoveAt(i); continue; } var p = s.Of.position; bool near = s.Of.gameObject.activeInHierarchy && (p - eye.position).sqrMagnitude < 2500; if (s.T.gameObject.activeSelf != near) s.T.gameObject.SetActive(near); if (!near) continue;
                float g = s.Floor != null ? s.Floor(p) : Ground.At(p.x, p.z), up = Mathf.Max(0, p.y - g), k = Mathf.Exp(-up * .45f); s.T.position = new Vector3(p.x, g + .035f, p.z); s.T.rotation = Quaternion.FromToRotation(Vector3.up, g - Ground.At(p.x, p.z) < .15f ? Ground.Normal(p.x, p.z) : Vector3.up); float r = s.R * (1.25f - .25f * k); s.T.localScale = new Vector3(r, 1, r); s.Skin.SetColor("_Color", new Color(0, 0, 0, s.Dark * k));
            }
        }

        public void Tick(float dt)
        {
            Shades();
            for (int i = glows.Count - 1; i >= 0; i--)
            {
                var g = glows[i]; if (g.Stay) continue; g.T += dt; float k = g.T / g.Life; if (k >= 1) { Free(i); continue; } float s = Mathf.Lerp(g.From, g.To, Ease.OutCubic(k)); var c = g.C; c.a *= g.Kind == 3 ? Ease.Hump(Mathf.Min(1, k * 1.0f + .12f)) : (1 - k) * (1 - k) * 1.3f; g.Skin.SetColor("_Color", c); g.Go.transform.localScale = g.Kind == 3 ? new Vector3(s, g.Height, s) : g.Kind == 2 ? new Vector3(s, 1, s) : Vector3.one * s;
            }
        }
    }
}
