using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Random = UnityEngine.Random;

namespace HotMitts
{
    /// <summary>All the helpers: lets new ones out of the hearth, keeps them out of each other's way, and looks after toast, hearts and snores.</summary>
    public class Crew : MonoBehaviour
    {
        Valley v; Game G => v.G; public Way Way { get; private set; } readonly List<Helper> all = new List<Helper>(24); readonly int[] have = new int[4]; float next = 1, told, quip, cheer; bool turnTaken, dancing;
        public IReadOnlyList<Helper> All => all;

        public void Build(Valley valley)
        {
            v = valley; Way = new Way(v); for (int k = 0; k < 4; k++) while (have[k] < Want(k)) { var h = Add(k); float a = (h.Nr * .618f + k * .25f) * 6.2832f; var p = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * (4.6f + (h.Nr % 3) * 1.1f); p.y = Ground.At(p.x, p.z); h.Stand(p, a * Mathf.Rad2Deg + 180); }
        }
        int Want(int kind) => kind == 0 ? G.Toasties : kind == 1 ? G.Cuppas : kind == 2 ? G.Mokas : G.Picnics;

        Helper Add(int kind)
        {
            int nr = have[kind]++; Helper h = kind switch { 0 => new Toastie(this, v, nr), 1 => new Cuppa(this, v, nr), 2 => new Moka(this, v, nr), _ => new Picnic(this, v, nr) }; all.Add(h); v.Things.Add(h); return h;
        }

        // ---- every frame -------------------------------------------------------------------------------

        public void Tick(float dt)
        {
            if (dt <= 0) return; next -= dt; told -= dt; quip -= dt; if (next < 0) { next = .45f; Count(); } if (all.Count == 0 && soft.Count == 0) return; turnTaken = false; Way.Tick(); bool ball = v.Wild && v.Wild.Dancing; if (ball != dancing) { dancing = ball; if (ball) Places(); else foreach (var h in all) h.DanceOver(); } if (cheer > 0) { cheer -= dt; if ((int)(cheer * 2.5f) != (int)((cheer + dt) * 2.5f)) foreach (var h in all) h.Jump(3.6f + (h.Nr & 1)); }
            foreach (var h in all) h.Run(dt); Toasts(dt); Softs(dt); Draw();
        }

        /// <summary>Who stands where when the dance begins. The camera looks in from the front, close to the ground: there is a gap there, with a low one or two to both sides of it. Cuppas with their saucers and Mokas with their lids begin further round, because they would hide Coalby.</summary>
        void Places()
        {
            const float Clear = 50; var low = new List<Helper>(); var tall = new List<Helper>(); foreach (var h in all) (h is Cuppa or Moka ? tall : low).Add(h); low.Sort((a, b) => a.Nr != b.Nr ? a.Nr - b.Nr : b.Kind - a.Kind); tall.Sort((a, b) => a.Nr != b.Nr ? a.Nr - b.Nr : a.Kind - b.Kind);
            int near = all.Count < 5 ? 0 : Mathf.Min(low.Count, all.Count < 12 ? 2 : 4); for (int i = 0; i < near; i++) low[i].Dance(Wild.Front + (i < 2 ? near > 2 ? 15 : 24 : 37) * (i % 2 == 0 ? 1 : -1));
            // the others share the rest of the ring, tall and low by turns
            int rest = all.Count - near, t = 0, l = near; for (int i = 0; i < rest; i++) { bool high = t < tall.Count && (l >= low.Count || t * (low.Count - near) <= (l - near) * tall.Count); var h = high ? tall[t++] : low[l++]; h.Dance(Wild.Front + (rest == 1 ? -105 : Mathf.Lerp(near == 0 ? 70 : Clear + 8, near == 0 ? 290 : 352 - Clear, i / (rest - 1f)))); }
        }

        /// <summary>A new patch or keepsake: somebody new wakes up, one at a time and not behind an open quilt.</summary>
        void Count()
        {
            for (int k = 0; k < 4; k++)
            {
                int want = Want(k); if (have[k] > want) { for (int i = all.Count - 1; i >= 0; i--) if ((int)all[i].Kind == k) { all[i].Gone(); all.RemoveAt(i); have[k]--; break; } }
                else if (have[k] < want && !(v.Playing && v.UI.Busy)) { var h = Add(k); float a = Mathf.Atan2(v.Hero.Feet.x, v.Hero.Feet.z) + Random.Range(-.9f, .9f); if (!v.Hero.InHome) a = Random.value * 6.28f; h.Arrive(Way.Ready ? Way.Free(new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * 5.2f, 0, 1.5f) : Ground.On(new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * 4.6f)); next = .7f; return; }
            }
        }

        static readonly string[] First = { "Toastie is awake, and cross with the ice.", "Cuppa is awake. Mind the rim, please.", "Moka is awake. He would rather not talk about it.", "Picnic is awake. Who is a good basket?" }, More_ = { "Another Toastie. Breakfast is getting loud.", "Another Cuppa. That makes it a tea party.", "Another Moka. They nod at each other, once.", "Another Picnic. They have sniffed each other already." };
        /// <summary>A new one has landed.</summary>
        public void Hello(Helper h) { if (v.Playing && told < 3) { told = 5; v.UI.Say((have[(int)h.Kind] > 1 ? More_ : First)[(int)h.Kind], 3.4f); } }
        /// <summary>One fell asleep far from home.</summary>
        public void Dozed(Helper h) { v.Reveal(h.At + Vector3.up * 1.5f, h.Icon, 16, h); if (told < 0 && v.Playing) { told = 70; v.UI.Say(h.Name + " dozed off out there. A hug would help.", 3.6f); } }

        // ---- who, where ----------------------------------------------------------------------------------

        /// <summary>Looking for something costs time: one helper per frame.</summary>
        public bool Turn(Helper h) { if (turnTaken) return false; return turnTaken = true; }
        public bool Aimed(int block, Toastie but) { foreach (var h in all) if (h != but && h is Toastie t && t.Target == block) return true; return false; }
        public bool Sought(Vector3 p, Helper but) { foreach (var h in all) if (h != but && (h is Carrier c && c.Seeks(p) || h is Moka m && (but is Moka ? m.Seeks(p) : m.Boils(p)))) return true; return false; }
        public Helper Neighbour(Helper of, float most) { Helper best = null; float d = most * most; foreach (var h in all) { float q = (h.At - of.At).sqrMagnitude; if (h != of && q < d) { d = q; best = h; } } return best; }

        /// <summary>Which way to shuffle so that nobody stands inside somebody else.</summary>
        public Vector2 Elbow(Helper me)
        {
            var push = Vector2.zero; foreach (var h in all) { if (h == me) continue; float dx = me.At.x - h.At.x, dz = me.At.z - h.At.z, m = dx * dx + dz * dz; if (m > 1.3f || Mathf.Abs(me.At.y - h.At.y) > 1.2f) continue; m = Mathf.Sqrt(m); if (m < .02f) { dx = me.Nr - h.Nr + .1f; dz = (int)me.Kind - (int)h.Kind; m = Mathf.Sqrt(dx * dx + dz * dz); push += new Vector2(dx, dz) / m * 2; continue; } push += new Vector2(dx, dz) / m * ((1.14f - m) * 4.5f); }
            var c = me.At - v.Hero.Feet; float far = c.Flat().magnitude; if (far < 1.15f && far > .01f && Mathf.Abs(c.y) < 1.2f) push += c.XZ() / far * ((1.2f - far) * 7); return push;
        }

        // ---- tooting and hugs ----------------------------------------------------------------------------

        /// <summary>Coalby whistles: everybody looks up and hops, Toasties come to the ice next to him, and sleepers show where they are.</summary>
        public void Toot(Vector3 p, float r)
        {
            bool ice = v.Ice.Closest(p + Vector3.up, 24) >= 0; foreach (var h in all) { if ((h.At - p).magnitude > r) continue; if (h.Asleep) { v.Reveal(h.At + Vector3.up * 1.5f, h.Icon, G.TootSeconds, h); continue; } if (!h.Awake) continue; h.LookAt(p + Vector3.up * 1.6f, 1.4f); h.Jump(5.2f + (h.Nr & 1) * .9f); if (ice && h is Toastie t) t.Call(); }
        }

        /// <summary>The end of winter, a medal: everybody who is awake hops for joy.</summary>
        /// <summary>At the party: the nearest dancer jumps into his arms. It counts for nothing, it is only nice.</summary>
        public bool Cuddle() { Helper best = null; float d = 9; foreach (var h in all) { float q = (h.At - v.Hero.Feet).magnitude; if (q < d && h.Awake) { d = q; best = h; } } if (best == null || !v.Wild.Dancing) return false; var to = best.At - v.Hero.Feet; v.Hero.Facing = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg; v.Hero.Rig.Hug(); best.Hugged(); v.Sound.Play("hug", .7f); return true; }
        public void Cheer(float seconds) => cheer = Mathf.Max(cheer, seconds);

        static readonly string[][] Lines = { new[] { "I was only resting my coils.", "Did I miss any ice?", "Crumbs. I'm up.", "Warm! Hot! Ready!" }, new[] { "Oh. That is nice. Careful, though.", "Not a drop spilled. Probably.", "Is it four o'clock already?", "One lump of hug, please." }, new[] { "Hmph. Very well. One more.", "This never happened.", "Mind the moustache.", "Strong. As it should be." }, new[] { "Again! Again!", "Was I good? I was good.", "Wuff. I mean: hello.", "You smell like toast." } };

        public void Hug(Helper h)
        {
            var hero = v.Hero; var d = h.At - hero.Feet; hero.Facing = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; hero.Speed *= .2f; hero.Rig.Hug(); bool slept = h.Asleep; h.Hugged(); G.S.tally.hugs++; v.Sound.Play("hug", .85f); v.Look.Flare(hero.Chest + d * .4f, 5, new Color(1, .5f, .4f), 1.6f, .7f); if (slept || quip < 0) { quip = 9; v.UI.Bubble(h.Doll.T, Lines[(int)h.Kind][Random.Range(0, 4)]); }
            if (!G.Has(K.Harmonica)) return; bool any = false; foreach (var o in all) if (o != h && o.Asleep && (o.At - hero.Feet).magnitude < 25) { any = true; o.Wake(); } if (any) { v.Fx.Ring(hero.Feet, 25, new Color(2.2f, 1.0f, 1.2f, .8f), 1.1f); v.Sound.Play("good", .5f); }
        }

        // ---- toast ---------------------------------------------------------------------------------------

        struct Slice { public Vector3 From, At, V; public int Block, Jumps; public float T, Time, Damage, Spin, Seed; public bool Spent; } readonly List<Slice> toast = new List<Slice>(32);

        /// <summary>Throws a slice at a block. It knows where the block is, even if that moves.</summary>
        public void Toss(Vector3 from, int block, float damage, int jumps, float seed) { float d = (v.Ice.At[block] - from).magnitude; toast.Add(new Slice { From = from, At = from, Block = block, Damage = damage, Jumps = jumps, Time = .34f + d * .045f, Seed = seed + Random.value, Spin = Random.Range(500f, 900f) * (Random.value < .5f ? -1 : 1) }); }

        void Toasts(float dt)
        {
            for (int i = toast.Count - 1; i >= 0; i--)
            {
                var s = toast[i]; s.T += dt; if (s.Spent) { s.V.y -= 20 * dt; s.At += s.V * dt; if (s.T > .75f) { toast.RemoveAt(i); continue; } toast[i] = s; continue; }
                var ice = v.Ice; var to = ice.At[s.Block]; float k = s.T / s.Time; if (k >= 1) { Lands(ref s, to); toast[i] = s; continue; }
                var p = Vector3.Lerp(s.From, to, k); float high = .9f + (to - s.From).magnitude * .17f; p.y += high * 4 * k * (1 - k); s.V = (p - s.At) / Mathf.Max(dt, .001f); s.At = p; toast[i] = s; if (Random.value < dt * 34) v.Fx.Dots(p, Fx.Ember, 1, .3f, .09f, .35f);
            }
        }

        void Lands(ref Slice s, Vector3 to)
        {
            var ice = v.Ice; int b = s.Block; var back = (s.From - to).Flat().normalized; var skin = to + (back + Vector3.up * .35f).normalized * (ice.Half[b].x * .9f); if (ice.State[b] == 0) b = ice.Closest(to, 2); v.Fx.Puff(skin, new Color(1f, .78f, .42f, .9f), 2, .9f, .30f, .4f, back); v.Fx.Dots(skin, Fx.Gold, 4, 2.6f, .10f, .4f, back * 1.5f); v.Fx.Bang(skin, .95f, .13f);
            if (b >= 0)
            {
                // what breaks jumps towards the toaster instead of into the heap, where nobody can fetch it
                bool breaks = ice.Hp[b] <= s.Damage; var from = breaks ? ice.At[b] - back * .8f - Vector3.up * .5f : s.From; ice.Hit(b, s.Damage, from, Cause.Toast); if (s.Jumps > 0) ice.Crackle(b, s.Jumps, s.Damage * .75f, Cause.Toast);
            }
            s.Spent = true; s.T = 0; s.At = skin; s.V = back * Random.Range(1.5f, 3f) + Vector3.up * Random.Range(3.4f, 5f) + Random.insideUnitSphere;
        }

        // ---- hearts, snores, and chips on their way into a cup ---------------------------------------------

        enum What { Heart, Zed, Chip, Puff } struct Soft { public What What; public Vector3 At, V; public float T, Life, Size, Seed; public Helper To; } readonly List<Soft> soft = new List<Soft>(96);
        public void Heart(Vector3 p) { if (soft.Count < 90) soft.Add(new Soft { What = What.Heart, At = p + Random.insideUnitSphere * .35f, V = new Vector3(Random.Range(-.7f, .7f), Random.Range(1.3f, 2.2f), Random.Range(-.7f, .7f)), Life = Random.Range(1.1f, 1.7f), Size = Random.Range(.20f, .38f), Seed = Random.value }); }
        public void Zed(Vector3 p) { if (soft.Count < 90) soft.Add(new Soft { What = What.Zed, At = p, V = new Vector3(.22f, .55f, 0), Life = 2.6f, Size = .30f, Seed = Random.value }); }
        public void Suck(Bit what, Vector3 p, Helper to) { if (soft.Count < 90 && (p - v.Eye.T.position).sqrMagnitude < 3600) soft.Add(new Soft { What = what == Bit.Chip ? What.Chip : What.Puff, At = p, V = p, Life = Random.Range(.22f, .36f), Size = 1, Seed = Random.value, To = to }); }

        void Softs(float dt)
        {
            for (int i = soft.Count - 1; i >= 0; i--)
            {
                var s = soft[i]; s.T += dt; if (s.T >= s.Life) { soft[i] = soft[^1]; soft.RemoveAt(soft.Count - 1); continue; }
                if (s.To != null && !all.Contains(s.To)) s.To = null; if (s.To != null) { float k = s.T / s.Life; var to = s.To is Carrier c ? c.Opening : s.To is Moka m ? m.Opening : s.To.At; s.At = Vector3.Lerp(s.V, to, k * k) + Vector3.up * (Ease.Hump(k) * .9f); } else { s.V.y *= 1 - .5f * dt; s.At += (s.V + new Vector3(Mathf.Sin(s.T * 5 + s.Seed * 9), 0, Mathf.Cos(s.T * 4 + s.Seed * 5)) * .35f) * dt; } soft[i] = s;
            }
        }

        // ---- drawing: everything small in five batches ---------------------------------------------------

        class Batch { public Mesh Mesh; public Material Skin; public readonly Matrix4x4[] M = new Matrix4x4[256]; public readonly Vector4[] E = new Vector4[256]; public int N; public void Add(in Matrix4x4 m, Vector4 e) { if (N < 256) { M[N] = m; E[N++] = e; } } }
        Batch hearts, zeds, slices, chips, puffs; Batch[] batches; MaterialPropertyBlock block; static readonly int Each = Shader.PropertyToID("_Each");
        /// <summary>Draws one chip or puff this frame, for what helpers carry.</summary>
        public void Put(Bit what, in Matrix4x4 m, Vector4 each) => (what == Bit.Chip ? chips : puffs).Add(m, each);

        void Draw()
        {
            if (batches == null) { Mesh toastMesh = Art.Ball; foreach (var n in Art.Nodes("toastie")) if (n.Name == "toast_r") toastMesh = n.Mesh; hearts = new Batch { Mesh = Shapes.Heart(), Skin = Art.ToyMany }; zeds = new Batch { Mesh = Shapes.Zed(), Skin = Art.ToyMany }; slices = new Batch { Mesh = toastMesh, Skin = Art.ToyMany }; chips = new Batch { Mesh = Art.Mesh("chip_1"), Skin = Art.IceChips }; puffs = new Batch { Mesh = Art.Mesh("puff"), Skin = Art.ToyMany }; batches = new[] { hearts, zeds, slices, chips, puffs }; block = new MaterialPropertyBlock(); }
            foreach (var b in batches) b.N = 0; foreach (var h in all) if ((h.At - v.Eye.T.position).sqrMagnitude < 4900) h.Carry(); var face = v.Eye.T.rotation; float brown = G.Level(P.Browning) / 4f; var tint = Vector4.Lerp(new Vector4(1.1f, 1.08f, 1, .10f), new Vector4(.62f, .50f, .42f, .16f), brown);
            foreach (var s in toast) { float size = s.Spent ? Mathf.Clamp01(1.5f - s.T * 2) * 1.4f : 1.4f; slices.Add(Matrix4x4.TRS(s.At, Quaternion.Euler(s.T * s.Spin, s.Seed * 360, s.T * s.Spin * .3f), Vector3.one * size) * Middle, tint); }
            foreach (var s in soft)
            {
                float k = s.T / s.Life; if (s.What == What.Chip) chips.Add(Matrix4x4.TRS(s.At, Quaternion.Euler(s.Seed * 360, s.T * 900, 0), Vector3.one * Mathf.Lerp(1.4f, .9f, k)), new Vector4(0, 0, s.Seed, .4f)); else if (s.What == What.Puff) puffs.Add(Matrix4x4.TRS(s.At, Quaternion.Euler(0, s.Seed * 360, 0), Vector3.one * Mathf.Lerp(.82f, .5f, k)), new Vector4(1, 1, 1, .05f));
                else { float size = s.Size * Mathf.Min(1, Ease.OutBack(k * 5)) * (1 - Ease.Smooth(.72f, 1, k)) * (s.What == What.Zed ? .7f + k * .7f : 1); if (s.What == What.Heart) hearts.Add(Matrix4x4.TRS(s.At, face * Quaternion.Euler(0, 180 + Mathf.Sin(s.T * 6 + s.Seed * 9) * 28, Mathf.Sin(s.T * 4 + s.Seed * 7) * 16), Vector3.one * size), new Vector4(1, 1, 1, .20f)); else zeds.Add(Matrix4x4.TRS(s.At, face * Quaternion.Euler(0, 0, Mathf.Sin(s.T * 2.4f + s.Seed * 6) * 18), Vector3.one * size), new Vector4(1, 1, 1, .12f)); }
            }
            foreach (var b in batches) { if (b.N == 0) continue; block.SetVectorArray(Each, b.E); if (!Art.Blind) Graphics.RenderMeshInstanced(new RenderParams(b.Skin) { matProps = block, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true, layer = On.Helper, worldBounds = new Bounds(Vector3.zero, Vector3.one * 600) }, b.Mesh, 0, b.M, b.N); }
        }
        static readonly Matrix4x4 Middle = Matrix4x4.Translate(new Vector3(0, -.18f, 0));

        /// <summary>Two small shapes that no model pack has.</summary>
        static class Shapes
        {
            static Mesh Done(string name, List<Vector3> p, List<int> t, Color low, Color top) { low = low.linear; top = top.linear; var m = new Mesh { name = name }; m.SetVertices(p); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds(); var b = m.bounds; var c = new Color32[p.Count]; for (int i = 0; i < c.Length; i++) c[i] = Color.Lerp(low, top, Mathf.InverseLerp(b.min.y, b.max.y, p[i].y)); m.colors32 = c; return m; }

            /// <summary>A plump heart like a little pillow, about one metre wide.</summary>
            public static Mesh Heart()
            {
                const int n = 30; var p = new List<Vector3>(); var t = new List<int>(); (float s, float z)[] ring = { (.30f, .25f), (.70f, .20f), (.93f, .10f), (1, 0), (.93f, -.10f), (.70f, -.20f), (.30f, -.25f) }; p.Add(new Vector3(0, -.04f, .27f)); foreach (var (s, z) in ring) for (int i = 0; i < n; i++) { float a = i / (float)n * 6.2832f, x = 16 * Mathf.Pow(Mathf.Sin(a), 3), y = 13 * Mathf.Cos(a) - 5 * Mathf.Cos(2 * a) - 2 * Mathf.Cos(3 * a) - Mathf.Cos(4 * a); p.Add(new Vector3(x / 32 * s, (y + 2.5f) / 32 * s - .04f, z)); } p.Add(new Vector3(0, -.04f, -.27f));
                for (int i = 0; i < n; i++) { int j = (i + 1) % n; t.Add(0); t.Add(1 + j); t.Add(1 + i); for (int r = 0; r + 1 < ring.Length; r++) { int a = 1 + r * n + i, b = 1 + r * n + j, c = a + n, d = b + n; t.Add(a); t.Add(b); t.Add(c); t.Add(b); t.Add(d); t.Add(c); } int e = 1 + (ring.Length - 1) * n; t.Add(p.Count - 1); t.Add(e + i); t.Add(e + j); } return Done("heart", p, t, More.Hex("e8325f"), More.Hex("ff7f9c"));
            }

            /// <summary>A fat letter Z.</summary>
            public static Mesh Zed()
            {
                var p = new List<Vector3>(); var t = new List<int>(); void Bar(Vector2 a, Vector2 b, Vector2 c, Vector2 d) { const float z = .10f; var q = new[] { a, b, c, d }; void Quad(Vector3 e, Vector3 f, Vector3 g, Vector3 h) { int o = p.Count; p.Add(e); p.Add(f); p.Add(g); p.Add(h); t.Add(o); t.Add(o + 1); t.Add(o + 2); t.Add(o); t.Add(o + 2); t.Add(o + 3); } Vector3 V(Vector2 w, float s) => new Vector3(w.x, w.y, s); Quad(V(a, -z), V(b, -z), V(c, -z), V(d, -z)); Quad(V(d, z), V(c, z), V(b, z), V(a, z)); for (int i = 0; i < 4; i++) { var e = q[i]; var f = q[(i + 1) % 4]; Quad(V(e, -z), V(e, z), V(f, z), V(f, -z)); } }
                Bar(new(-.40f, .26f), new(-.40f, .50f), new(.42f, .50f), new(.42f, .26f)); Bar(new(-.42f, -.50f), new(-.42f, -.26f), new(.42f, -.26f), new(.42f, -.50f)); Bar(new(-.42f, -.27f), new(.10f, .27f), new(.42f, .27f), new(-.10f, -.27f)); return Done("zed", p, t, More.Hex("a9c8ff"), More.Hex("ffffff"));
            }
        }
    }
}
