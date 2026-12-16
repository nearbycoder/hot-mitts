using System.Collections.Generic;
using UnityEngine;

namespace HotMitts
{
    /// <summary>What waits in the ice: hampers, keepsakes, neighbours and geysers, and the bundle Coalby leaves behind when he freezes.</summary>
    public class Finds : MonoBehaviour
    {
        Valley v; public readonly List<Hamper> Hampers = new List<Hamper>(); public readonly List<Keepsake> Keeps = new List<Keepsake>(); public readonly List<Neighbour> Neighbours = new List<Neighbour>(); public readonly List<Geyser> Geysers = new List<Geyser>(); Puppet bundle;

        public void Holes(List<IceField.Hole> o)
        {
            foreach (var h in Plan.Hampers) o.Add(new IceField.Hole { At = Ground.On(h.At, h.Up), R = .85f, H = .9f }); foreach (var k in Plan.Keeps) o.Add(new IceField.Hole { At = Ground.On(k.At, k.Up), R = .45f, H = .9f }); foreach (var n in Plan.Neighbours) o.Add(new IceField.Hole { At = Ground.On(n.At), R = 1.5f, H = 2.6f }); foreach (var g in Plan.Geysers) o.Add(new IceField.Hole { At = Ground.On(g.At), R = 2.4f, H = 4 });
        }

        public void Build(Valley valley)
        {
            v = valley; for (int i = 0; i < Plan.Hampers.Count; i++) { var t = new Hamper(v, i); Hampers.Add(t); v.Things.Add(t); } for (int i = 0; i < Plan.Keeps.Length; i++) if (!v.G.Has((K)i)) { var t = new Keepsake(v, (K)i); Keeps.Add(t); v.Things.Add(t); } for (int i = 0; i < 16; i++) { var t = new Neighbour(v, i); Neighbours.Add(t); v.Things.Add(t); } for (int i = 0; i < Plan.Geysers.Count; i++) { var t = new Geyser(v, i); Geysers.Add(t); v.Things.Add(t); } if (v.G.S.bundle) Bundle();
        }

        public float WarmthAt(Vector3 p) { foreach (var g in Geysers) if (g.Opened && (g.At - p).magnitude < 4.5f) return 1; return 0; }
        public void Freed(Vector3 p, float size) { }
        public void Toot(Vector3 p, float r, float s)
        {
            foreach (var h in Hampers) if (!h.Done && (h.At - p).magnitude < r) v.Reveal(h.At + Vector3.up, "button", s, h); foreach (var k in Keeps) if (!k.Done && (k.At - p).magnitude < r) v.Reveal(k.At + Vector3.up, "keepsake", s, k); foreach (var n in Neighbours) if (!n.Free && (n.At - p).magnitude < r) v.Reveal(n.At + Vector3.up * 2, "spool", s, n); foreach (var g in Geysers) if (!g.Opened && (g.At - p).magnitude < r) v.Reveal(g.At + Vector3.up, "geyser", s, g);
        }
        /// <summary>mark: it shows on the display at once. Coalby gets it only when he is home again.</summary>
        public void Bundle(bool mark = true) { v.Marks.RemoveAll(m => m.Icon == "bundle"); if (bundle != null) Destroy(bundle.Go); var s = v.G.S; bundle = Art.Make("bundle", transform, Art.ToyClean); bundle.T.position = new Vector3(s.bx, s.by, s.bz); if (mark) v.Reveal(bundle.T.position + Vector3.up, "bundle", 99999); }
        public void Tick(float dt)
        {
            if (bundle == null || !v.Playing) return; var s = v.G.S; bundle.T.position = new Vector3(s.bx, v.FloorAt(new Vector3(s.bx, s.by + .5f, s.bz)) + .08f + Mathf.Abs(Mathf.Sin(v.Clock * 3)) * .12f, s.bz); bundle.T.Rotate(0, 40 * dt, 0); if ((v.Hero.Feet - bundle.T.position).magnitude > 2.2f || v.Hero.Frozen) return; int c = Mathf.Clamp(G.BasketRoom - s.chips, 0, s.bundleChips), p = Mathf.Clamp(G.NetRoom - s.puffs, 0, s.bundlePuffs); bool all = c == s.bundleChips && p == s.bundlePuffs; if (c + p == 0 && !all) return;
            s.chips += c; s.puffs += p; s.bundleChips -= c; s.bundlePuffs -= p; v.Sound.Play("keepsake_get", .5f, 1.3f); v.Fx.Glitter(v.Hero.Chest, Fx.Rose, 16); v.UI.Say(all ? "You have your bundle back." : "You cannot carry more. The rest of your bundle stays here.", all ? 2 : 3, true); v.G.Touch(); if (!all) return; s.bundle = false; v.Marks.RemoveAll(m => m.Icon == "bundle"); Destroy(bundle.Go); bundle = null;
        }
        Game G => v.G;
    }

    /// <summary>A picnic hamper, frozen shut. Three good whacks open it: full of buttons.</summary>
    public class Hamper : Thing
    {
        readonly Puppet p; readonly int i; int hits; float wob, open = -1; public bool Done; readonly Quaternion lid; public int Worth => i < 4 ? 4 : i < 11 ? 5 : 6;
        public Hamper(Valley v, int index) { V = v; i = index; var q = Plan.Hampers[i]; At = Ground.On(q.At, q.Up); Reach = 2.6f; p = Art.Make("hamper", v.transform, Art.ToyClean); p.T.position = At; p.T.rotation = Quaternion.Euler(0, q.Turn, 0); var b = p.Go.AddComponent<BoxCollider>(); p.Go.layer = On.Slim; b.center = Vector3.up * .5f; b.size = new Vector3(1.4f, 1f, .9f); lid = p["lid"] ? p["lid"].localRotation : Quaternion.identity; Done = G.S.hampers[i]; if (Done) { open = 1; Pose(); } else p.Paint("_Frost", .75f); }
        public override string Ask() => Done ? null : "Punch the hamper open"; public override void Use() => Hit();
        public override bool Punch(Vector3 from, Vector3 dir) { if (Done || !Under(from, dir, At + Vector3.up * .5f, .95f)) return false; Hit(); return true; }
        void Hit()
        {
            if (Done) return; hits++; wob = 1; V.Sound.Play("hamper_hit", .8f, 1 + hits * .08f); V.Fx.Smack(At + Vector3.up * .8f, Vector3.up, 1, .6f); V.Eye.Jolt(.2f); p.Paint("_Frost", .75f - hits * .25f); if (hits < 3) return; Done = G.S.hampers[i] = true; open = 0; V.Sound.Play("hamper_open", .9f); V.Fx.Glitter(At + Vector3.up, Fx.Mint, 30, 5); int n = Worth; for (int k = 0; k < n; k++) V.Loose.Throw(Bit.Button, At + Vector3.up * .9f, new Vector3(Random.Range(-2.6f, 2.6f), Random.Range(6f, 9f), Random.Range(-2.6f, 2.6f)), 1, 0, .8f + k * .05f); V.Marks.RemoveAll(m => m.Of == this); V.Guide.Saw("hamper");
        }
        void Pose() { if (p["lid"]) p["lid"].localRotation = lid * Quaternion.Euler(-86 * Ease.OutBack(open), 0, 0); if (p["lock"]) p["lock"].gameObject.SetActive(false); }
        public override void Tick(float dt) { if (wob > 0) { wob = Mathf.Max(0, wob - dt * 3); p.T.localScale = new Vector3(1 + .12f * Mathf.Sin(wob * 14) * wob, 1 - .14f * Mathf.Sin(wob * 14) * wob, 1 + .12f * Mathf.Sin(wob * 14) * wob); } if (open >= 0 && open < 1) { open = Mathf.Min(1, open + dt * 2); Pose(); } }
    }

    /// <summary>A treasure in a ball of ice. One punch, and it is on the mantelpiece.</summary>
    public class Keepsake : Thing
    {
        public readonly K Id; readonly Puppet p, shell; public bool Done; float t = -1; readonly float up;
        public Keepsake(Valley v, K id) { V = v; Id = id; var q = Plan.Keeps[(int)id]; At = Ground.On(q.At, q.Up); up = q.Up; Reach = 2.5f; p = Art.Make("keepsakes/" + Keepsakes.All[(int)id].Model, v.transform, Art.ToyClean); p.T.position = At; shell = Art.Make("shell", v.transform, Art.Shared("shell", "Glowing", m => { m.SetColor("_Color", new Color(.55f, .85f, 1.2f, .9f)); m.SetFloat("_Kind", 0); m.SetFloat("_Power", 1.3f); }), On.Props, false); shell.T.position = At; }
        public override string Ask() => Done ? null : "Take the keepsake"; public override void Use() => Take();
        public override bool Punch(Vector3 from, Vector3 dir) { if (Done || !Under(from, dir, At + Vector3.up * .55f, .8f)) return false; Take(); return true; }
        void Take() { if (Done) return; Done = true; t = 0; shell.Go.SetActive(false); V.Fx.Shatter(At + Vector3.up * .5f, 1, 0, Vector3.up * 2, 1.5f); V.Sound.Play("ice_break", .8f, 1.3f); V.Marks.RemoveAll(m => m.Of == this); }
        public override void Tick(float dt)
        {
            if (Done && t < 0) return; if (t < 0) { float y = up > 0 ? V.Ice.Covered(At.x, At.z) ? At.y : Mathf.Lerp(At.y, Ground.At(At.x, At.z), Ease.Towards(4, dt)) : At.y; At = new Vector3(At.x, y, At.z); p.T.position = At + Vector3.up * (.18f + .06f * Mathf.Sin(V.Clock * 2)); p.T.Rotate(0, 30 * dt, 0); shell.T.position = At; if (Random.value < dt * 1.5f && (V.Eye.T.position - At).sqrMagnitude < 1600) V.Fx.Star(At + Vector3.up * .5f + Random.insideUnitSphere * .6f, Fx.Gold, .9f, .4f); return; }
            t += dt; var to = V.Hero.Feet + Vector3.up * 2.7f; float k = Ease.InOut(t / .5f); p.T.position = Vector3.Lerp(At, to, k); p.T.Rotate(0, 300 * dt, 0); p.T.localScale = Vector3.one * (1 + .5f * Ease.Hump(t / 1.5f)); if (t < 1.5f) return; t = -1; p.Go.SetActive(false); V.Sound.Play("keepsake_get", .9f); V.Fx.Glitter(to, Fx.Gold, 36, 5); G.Keep(Id); V.UI.Found(Id);
        }
    }

    /// <summary>A hot spring under an iron lid. Paid open once, it blows its top whenever enough steam has built up.</summary>
    public class Geyser : Thing
    {
        readonly Puppet p; readonly int i; public bool Opened; public float Wait; float blow = -1; Vector3 lidAt, spin; Quaternion lidTurn; float rumble, rain, mist, warm; MeshRenderer jet; const float Top = 12.5f;
        public Geyser(Valley v, int index) { V = v; i = index; var q = Plan.Geysers[i]; At = Ground.On(q.At); Reach = 3.4f; p = Village.Stand("geyser", q.At, q.Turn); lidAt = p["lid"] ? p["lid"].localPosition : Vector3.zero; lidTurn = p["lid"] ? p["lid"].localRotation : Quaternion.identity; Opened = G.S.geysers[i]; if (Opened) p.Show("chain", false); }
        int Price => Game.GeyserPrice[Mathf.Min(G.GeysersOpen, Game.GeyserPrice.Length - 1)];
        public override string Ask() => !Opened ? $"Unlock the geyser for {Price} sunseeds" : Wait <= 0 && blow < 0 ? "Knock on the lid" : null;
        public override void Use()
        {
            if (!Opened) { if (G.S.seeds < Price) { V.Nope($"This geyser wants {Price} sunseeds."); return; } G.S.seeds -= Price; Opened = G.S.geysers[i] = true; p.Show("chain", false); V.Fx.Glitter(At + Vector3.up, Fx.Gold, 24); V.Marks.RemoveAll(m => m.Of == this); G.Touch(); Blow(true); } else if (Wait <= 0) Blow(true);
        }
        public override bool Punch(Vector3 from, Vector3 dir) { if (!Opened || Wait > 0 || blow >= 0 || !Under(from, dir, At + Vector3.up * .5f, 1.6f)) return false; Blow(true); return true; }
        /// <summary>his: Coalby has knocked, it did not go off by itself.</summary>
        public void Blow(bool his = false) { if (blow >= 0) return; blow = 0; if ((V.Hero.Feet - At).magnitude < 28) V.Eye.Marvel(At + Vector3.up * (Top + 3), 2.7f, his); spin = new Vector3(Random.Range(-1f, 1f), .35f, Random.Range(-1f, 1f)).normalized; V.Sound.At("geyser_blow", At, 1, 1, 150); V.Eye.Jolt(.3f * Mathf.Clamp01(1 - (V.Hero.Feet - At).magnitude / 50)); G.S.tally.geysers++; }
        public override void Tick(float dt)
        {
            if (!Opened) return; float far = (V.Hero.Feet - At).magnitude; var lid = p["lid"]; if ((warm -= dt) < 0) { warm = .3f; if (blow > .6f) V.Ground.Warm(At, 8.5f, .4f); else if (V.Ground.ThawAt(At) < .5f) V.Ground.Warm(At, 5.2f, .06f); } // a ring of wet earth shows where it is warm
            if (blow < 0) { Wait -= dt; rumble = Mathf.Clamp01(1 - Wait / 8); if (lid) lid.localPosition = lidAt + Random.insideUnitSphere * .02f * rumble; if (Random.value < dt * (1.2f + rumble * 6)) V.Fx.SteamAt(At + Vector3.up * .5f + Random.insideUnitSphere * .8f, 1, .7f, Vector3.up * 1.5f); if (Wait <= 0 && G.Has(P.Clockwork) && V.Playing && Alive()) Blow(); return; }
            float before = blow; blow += dt; float high = blow < .5f ? 0 : Top * Ease.OutBack((blow - .5f) / .42f, 1.2f) * (1 - Ease.InCubic((blow - 2.55f) / .7f)), near = Mathf.Clamp01(1 - far / 45); var mouth = At + Vector3.up * .6f;
            if (lid) { if (blow < .5f) lid.localPosition = lidAt + Random.insideUnitSphere * (.03f + .10f * blow); else { float w = Mathf.Clamp01((blow - .5f) * 3) * Mathf.Clamp01((3.2f - blow) * 3); lid.localPosition = lidAt + new Vector3(Mathf.Sin(blow * 5.1f) * .5f * w, high + (2.5f + .4f * Mathf.Sin(blow * 13)) * w, Mathf.Cos(blow * 4.3f) * .5f * w); lid.localRotation = Quaternion.AngleAxis(1080 * Ease.OutCubic((blow - .5f) / 2.7f), spin) * lidTurn; } }
            if (blow > .5f)
            {
                if (!jet) jet = V.Fx.Jet(At + Vector3.up * .35f, i); if (before <= .5f) { jet.gameObject.SetActive(true); V.Fx.Puff(mouth, Fx.Steam, 9, 3, 1.1f, .7f, Vector3.up * 2); } float open = Ease.Smooth(.72f, 1.15f, blow) * (1 - Ease.Smooth(2.6f, 3.1f, blow)); var m = jet.sharedMaterial; m.SetFloat("_High", high); m.SetFloat("_Wide", Mathf.Lerp(.35f, 1, Mathf.Clamp01(high / 6)) * (1 + .25f * Ease.Hump((blow - .5f) / .5f))); m.SetFloat("_Crown", open * 1.3f);
                var top = mouth + Vector3.up * high; for (rain += Mathf.Min(dt, .05f) * (blow < 2.9f ? 85 : 0) * V.Fx.Amount; rain > 1; rain--) { float a = Random.value * 6.28f, o = Random.Range(1.2f, 5.2f); var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); V.Fx.Drop(top + d * Random.Range(.3f, 1.6f), d * o + Vector3.up * Random.Range(1f, 7f), Random.Range(.13f, .42f), Random.Range(1.2f, 1.9f)); }
                for (mist += Mathf.Min(dt, .05f) * (blow < 2.9f ? 16 : 0); mist > 1; mist--) { float a = Random.value * 6.28f; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); V.Fx.Puff(At + d * 1.1f + Vector3.up * .3f, Fx.Steam, 1, .4f, 1.5f, 1.1f, d * 4 + Vector3.up * .6f); if (a > 3) V.Fx.Puff(top + d * 1.5f, Fx.Steam, 1, .8f, 2.2f, 1.3f, d * 2 + Vector3.up); }
                if (blow < 2.6f) V.Eye.Jolt(dt * 1.75f * near);
            }
            if (before < .7f && blow >= .7f) { float r = 9 + 1.3f * G.S.size, d = 3 + G.PunchDamage * 1.6f; V.Ice.Blast(At, r, d, Cause.Geyser, 1.0f, .5f); V.Fx.Ring(At, r, new Color(1, 1.5f, 2, .9f), 1.1f); V.Fx.Ring(At, r * .55f, new Color(1.3f, 1.6f, 1.8f, .8f), .7f); V.Fx.Shell(At, r * .8f, new Color(.8f, 1.2f, 1.8f, .35f), .9f, 3); for (int k = 0; k < 16; k++) { float a = k * .3927f; var o = new Vector3(Mathf.Cos(a), .12f, Mathf.Sin(a)); V.Fx.Puff(At + o * 1.6f + Vector3.up * .2f, Fx.SnowC, 1, .4f, 1.5f, .8f, o * 8); V.Fx.Drop(mouth + o, o * Random.Range(5f, 9f) + Vector3.up * Random.Range(4f, 8f), Random.Range(.2f, .4f), 1.1f); } V.Eye.Jolt(.5f * near); V.Guide.Saw("geyser"); }
            if (blow > 3.3f) { blow = -1; Wait = G.GeyserWait; jet.gameObject.SetActive(false); if (lid) { lid.localPosition = lidAt; lid.localRotation = lidTurn; } V.Sound.At("ice_fall", At, .7f, .7f); V.Eye.Jolt(.22f * near * near); V.Fx.Puff(At, Fx.SnowC, 8, 3, .8f, .5f); }
        }
        bool Alive() { var n = V.Ice.Closest(At, 20); return n >= 0; }
    }

    /// <summary>A neighbour in a block of ice. A small puzzle thaws them out.</summary>
    public class Neighbour : Thing
    {
        public static readonly (string model, string name, string line)[] All = { ("badger", "Mr Thistle", "Post is late. By a winter."), ("hen", "Henrietta", "My buns! Are they still warm?"), ("goose", "Commodore Gus", "All hands on deck! Where is the deck?"), ("hedgehog", "Prickle", "Now where was I? Row four hundred."), ("fox", "Vesper", "And for my next trick: spring!"), ("mole", "Dot", "Shh. I was at the good part."), ("frog", "Lilo", "Is the pool open?"), ("goat", "Old Barnaby", "In my day winters were longer."), ("rabbit", "Clementine", "My carrots! They're ice lollies!"), ("bear", "Big Tam", "I was only going to nap a little."), ("mouse", "Pim", "The cheese is fine. Everyone calm down."), ("owl", "Professor Hoot", "Fascinating. And also very cold."), ("pig", "Rosalind", "The show must go ooooon!"), ("raccoon", "Scraps", "Nobody touch that. I can fix it."), ("duck", "Mabel", "Lovely weather. For somebody else."), ("cat", "Duchess", "You may carry my towel.") };
        public readonly int Index; public readonly Puppet P; readonly Puppet shell; public bool Free; public Vector3 HomeAt;
        public Neighbour(Valley v, int i) { V = v; Index = i; var q = Plan.Neighbours[i]; At = Ground.On(q.At); Reach = 3.2f; P = Art.Make("neighbours/" + All[i].model, v.transform, Art.Shared("folk " + i, "Toy", m => { m.SetFloat("_Snow", 0); m.SetFloat("_Gloss", .3f); }), On.Helper); P.T.position = At; P.T.rotation = Quaternion.Euler(0, q.Turn, 0); v.Fx.Shade(P.T, .95f, .5f); Free = G.S.neighbours[i]; if (!Free) { P.Paint("_Frost", .8f); shell = Art.Make("ice_shell", v.transform, Art.Shared("shell", "Glowing"), On.Props, false); shell.T.position = At; var c = shell.Go.AddComponent<CapsuleCollider>(); shell.Go.layer = On.Slim; c.radius = .75f; c.height = 2; c.center = Vector3.up; } }
        float buriedT; bool buried;
        /// <summary>Still too much ice around to get at them.</summary>
        public bool Buried { get { if (V.Clock > buriedT) { buriedT = V.Clock + .4f; buried = V.Ice.Near(At + Vector3.up, 1.8f).Count > 3; } return buried; } }
        public override string Ask() => Free || Buried ? null : $"Help {All[Index].name} out"; public override void Use() { if (!Free && !Buried) V.UI.OpenPuzzle(this); }
        /// <summary>Ice comes first: as long as it buries them, and when a block is in the way.</summary>
        public override bool Punch(Vector3 from, Vector3 dir) { if (Free || Buried || !Under(from, dir, At + Vector3.up, 1) || V.Ice.Aim(from, dir, 2.5f, .55f, out var ice) >= 0 && (ice - from).magnitude < (At + Vector3.up - from).magnitude - .75f) return false; V.Sound.Play("ice_hit", .5f, 1.3f); V.Fx.Smack(At + Vector3.up, -dir, 0, .3f); V.UI.Say($"{All[Index].name} is frozen too deep for punches. Use {Controls.Name(Act.Use)}.", 2.4f, true); return true; }
        /// <summary>The puzzle is solved.</summary>
        public void Thaw() { if (Free) return; Free = G.S.neighbours[Index] = true; P.Clean(); V.Fx.Shatter(At + Vector3.up, 1.6f, 0, Vector3.up * 3, 4); V.Fx.Glitter(At + Vector3.up * 1.5f, Fx.Rose, 40, 5); if (shell != null) Object.Destroy(shell.Go); V.Sound.Play("neighbour_free", .9f); V.Loose.Throw(Bit.Spool, At + Vector3.up * 1.8f, Vector3.up * 6 + (V.Hero.Feet - At).normalized * 2, 1, 0, .9f); V.Marks.RemoveAll(m => m.Of == this); V.UI.Bubble(P.T, All[Index].line); V.Wild.Join(this); V.Guide.Saw("neighbour"); V.Keep(); }
    }
}
