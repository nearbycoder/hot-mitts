using System.Collections.Generic;
using UnityEngine;

namespace HotMitts
{
    /// <summary>The village square: hearth, Kettle, Sunstalk, Quilt stand, Great Bellows and the mantelpiece.</summary>
    public class Village : MonoBehaviour
    {
        Valley v; Game G => v.G; public Kettle Kettle; public Stalk Stalk; public QuiltStand Quilt; public GreatBellows Bellows; public Puppet Hearth; Puppet mantel; readonly Transform[] flames = new Transform[5]; Transform ring; readonly Puppet[] keeps = new Puppet[(int)K.Count]; public float HearthPower = 1; float ringR; Veil veil; float seen = 1;
        /// <summary>1: only embers in the hearth, as on the title before somebody lights it. In play it always burns.</summary>
        public float Banked { get; private set; } float blaze; bool dim; public void Bank() { Banked = 1; blaze = 0; }
        /// <summary>How much fire there is: what the hearth has to eat, and what is made of it.</summary>
        public float Fire => HearthPower * (Mathf.Lerp(1, .22f, Banked) + blaze * .8f);
        /// <summary>The embers catch: a whoosh of flame and light that settles down to a good fire.</summary>
        public void Kindle(bool calm)
        {
            blaze = calm ? .35f : 1.5f; var p = Ground.On(Vector2.zero, 1.1f); v.Sound.Play("backdraft", .75f, .9f); v.Look.Flare(p + Vector3.up * 2, 30, new Color(1, .52f, .18f), calm ? .8f : 3.2f, 1.5f); v.Fx.Embers(p + Vector3.up * .5f, 46, 7); v.Fx.Dots(p + Vector3.up, Fx.Gold, 26, 4, .16f, 1.8f, Vector3.up * 5); v.Fx.Puff(p, Fx.Steam, 8, 2.4f, .9f, 1.2f, Vector3.up * 1.5f); if (!calm) v.Fx.Ring(Ground.On(Vector2.zero), v.HomeRadius, new Color(2.4f, 1.2f, .35f, .8f), .9f);
        }

        public void Build(Valley valley)
        {
            v = valley; Hearth = Stand("hearth", Vector2.zero, 0); float y = Ground.At(0, 0); veil = v.Eye.Veils[^1]; veil.Add(Hearth.T, new Bounds(new Vector3(0, 1.9f, 0), new Vector3(1.3f, 2.2f, 1.3f))); for (int i = 0; i < 5; i++) { float a = i * 1.2566f; var p = new Vector3(Mathf.Sin(a) * (i == 0 ? 0 : .55f), y + .75f, Mathf.Cos(a) * (i == 0 ? 0 : .55f)); flames[i] = v.Fx.Keep(4, p, i == 0 ? 1.6f : 1f, i == 0 ? 1.9f : 1.1f, Flame, new Color(2.5f, 1.2f, .66f, 1)); }
            ring = v.Fx.Keep(5, new Vector3(0, y + .10f, 0), v.HomeRadius, 1, new Color(2.6f, 1.5f, .55f, .9f), Color.white); ringR = v.HomeRadius;
            Kettle = new Kettle(v); Stalk = new Stalk(v); Quilt = new QuiltStand(v); Bellows = new GreatBellows(v); v.Things.Add(Kettle); v.Things.Add(Stalk); v.Things.Add(Quilt); v.Things.Add(Bellows);
            mantel = Stand("mantel", Plan.Mantel, 0); v.G.Found += _ => Mantel(); Mantel();
        }

        /// <summary>Puts a model on the ground, looking at the hearth unless told otherwise, and makes it solid.</summary>
        public static Puppet Stand(string model, Vector2 at, float? turn = null, bool solid = true) { var p = Art.Make(model, Valley.Now.transform); p.T.position = Ground.On(at); p.T.rotation = Quaternion.Euler(0, turn ?? Mathf.Atan2(-at.x, -at.y) * Mathf.Rad2Deg, 0); if (solid && p["body"]) { var f = p["body"].GetComponent<MeshFilter>(); if (f) { p["body"].gameObject.layer = On.Slim; p["body"].gameObject.AddComponent<MeshCollider>().sharedMesh = f.sharedMesh; } } if (model != "geyser") Valley.Now.Eye.Veils.Add(new Veil(p)); return p; }

        void Mantel() { for (int i = 0; i < keeps.Length; i++) if (keeps[i] == null && G.Has((K)i) && mantel["slot_" + i]) { keeps[i] = Art.Make("keepsakes/" + Keepsakes.All[i].Model, mantel["slot_" + i], Art.ToyClean); keeps[i].T.localScale = Vector3.one * .85f; } }
        public bool OnStalk(Vector3 p) => (p.XZ() - Plan.Planter).sqrMagnitude < 36 && p.y > Ground.At(Plan.Planter) + 2.6f;
        public void Toot(Vector3 p) => Stalk.Toot(p);

        static readonly Color Flame = new Color(2.2f, .55f, .08f, 1);
        public void Tick(float dt)
        {
            // flames before Coalby fade with the hearth; their light stays
            if (seen != veil.Left) { seen = veil.Left; foreach (var f in flames) v.Fx.Colour(f, Flame.V(Mathf.Lerp(.045f, 1, seen * seen * seen))); }
            float t = v.Clock; if (v.Playing) Banked = 0; if (blaze > 0) { Banked = Mathf.MoveTowards(Banked, 0, dt * 7); blaze = Mathf.MoveTowards(blaze, 0, dt * (.35f + blaze * 1.1f)); } if (Banked > 0 || dim) { dim = Banked > 0; Hearth.Paint("_Glow", 2.2f + (.5f * Mathf.Sin(t * 1.7f) + .15f * Mathf.Sin(t * 9)) * Banked); }
            for (int i = 0; i < 5; i++) { float k = (1 + .18f * Mathf.Sin(t * (7 + i) + i * 2)) * HearthPower * (1 - Banked * (i == 0 ? .84f : .93f) + blaze * (i == 0 ? 1 : .8f)); flames[i].localScale = new Vector3((i == 0 ? 1.6f : 1f) * Mathf.Sqrt(Mathf.Max(0, k)), (i == 0 ? 1.9f : 1.1f) * k, (i == 0 ? 1.6f : 1f) * Mathf.Sqrt(Mathf.Max(0, k))); } if (Random.value < dt * 9 * Fire) v.Fx.Dots(new Vector3(0, Ground.At(0, 0) + 1.6f, 0), Fx.Ember, 1, .8f, .10f, 1.6f, Vector3.up * 2.2f);
            ringR = Mathf.Lerp(ringR, v.HomeRadius, Ease.Towards(2, dt)); ring.localScale = new Vector3(ringR, 1, ringR); v.Fx.Colour(ring, new Color(2.6f, 1.5f, .55f, Mathf.Lerp(.9f, .25f, v.Thaw) * HearthPower * (1 - .75f * Banked))); Stalk.Grow(dt);
        }
    }

    /// <summary>Boils chips into puffs.</summary>
    public class Kettle : Thing
    {
        public readonly Puppet P; readonly Vector3 inAt, outAt; float cook, fill, wob; readonly Quaternion needle, lid; int batch; float calm; public float Progress => batch > 0 ? cook : 0; public int Inside => batch; Vector3 spoutScale;
        public Kettle(Valley v) { V = v; P = Village.Stand("kettle", Plan.Kettle); At = P.T.position; Reach = 4.6f; inAt = P.Has("in") ? P["in"].position : At + Vector3.up * 2.5f; outAt = P.Has("out") ? P["out"].position : At + Vector3.up * 2.5f; needle = P["needle"] ? P["needle"].localRotation : default; lid = P["lid"] ? P["lid"].localRotation : default; v.KettleGoal = v.Loose.Goals.Count; v.Loose.Goals.Add(new Loose.Goal { Where = () => inAt, Take = (w, n, k) => Take(n), Speed = 15 }); }
        public void Take(int n) { G.S.kettleQueue += n; V.Sound.At("kettle_load", inAt, .5f); wob = 1; V.Fx.Dots(inAt, Fx.Frost, 2, 1.5f, .14f, .3f); }
        public override string Ask() => G.S.chips > 0 ? $"Throw in {More.Short(G.S.chips)} {(G.S.chips == 1 ? "chip" : "chips")}" : null;
        public override void Use() { Load(G.S.chips); }
        void Load(int n)
        {
            if (n <= 0) return; G.S.chips -= n; int shown = Mathf.Clamp(n, 1, 16); for (int i = 0; i < shown; i++) V.Loose.Throw(Bit.Chip, V.Hero.Chest + Random.insideUnitSphere * .3f + Vector3.up * .3f, (inAt - V.Hero.Chest).normalized * 5 + Vector3.up * Random.Range(4f, 7f) + Random.insideUnitSphere, n / shown + (i < n % shown ? 1 : 0), 0, i * .035f, V.KettleGoal); V.Hero.Rig.Puff(); G.Touch();
        }
        public override void Tick(float dt)
        {
            // walking up to the hopper is enough
            calm -= dt; if (V.Playing && calm < 0 && G.S.chips > 0 && (V.Hero.Feet - new Vector3(inAt.x, At.y, inAt.z)).magnitude < 3.6f && !V.Hero.Busy && !V.Hero.Frozen) { calm = .5f; Load(G.S.chips); }
            var s = G.S; if (batch == 0 && s.kettleQueue >= Game.ChipsPerPuff) { batch = Mathf.Min(s.kettleQueue / Game.ChipsPerPuff * Game.ChipsPerPuff, G.BatchChips); s.kettleQueue -= batch; cook = 0; }
            if (batch > 0) { cook += dt / G.BoilSeconds * (1 + s.kettleQueue / 120f); wob = Mathf.Max(wob, .35f + cook * .5f); if (Random.value < dt * 6) V.Fx.SteamAt(outAt, 1, .5f, Vector3.up); if (cook >= 1) { Pour(batch / Game.ChipsPerPuff + (G.Has(K.Spoon) ? 1 : 0)); batch = 0; } }
            V.Sound.Loop("kettle_boil", batch > 0 ? .30f * Mathf.Clamp01(1 - (V.Hero.Feet - At).magnitude / 24) : 0, .9f + cook * .3f); wob = Mathf.Max(0, wob - dt * 1.2f); float t = V.Clock; if (P["lid"]) P["lid"].localRotation = lid * Quaternion.Euler(Mathf.Sin(t * 37) * 5 * wob, 0, Mathf.Sin(t * 31) * 5 * wob); fill = Mathf.Lerp(fill, batch > 0 ? cook : Mathf.Clamp01(s.kettleQueue / 10f) * .3f, Ease.Towards(6, dt)); if (P["needle"]) P["needle"].localRotation = needle * Quaternion.Euler(0, 0, Mathf.Lerp(-118, 118, fill) + Mathf.Sin(t * 23) * 4 * wob); P["body"].localScale = new Vector3(1 + wob * .012f * Mathf.Sin(t * 29), 1 + wob * .016f * Mathf.Sin(t * 33), 1 + wob * .012f * Mathf.Sin(t * 29)); if (P["spout"]) P["spout"].localScale = Vector3.Lerp(P["spout"].localScale, Vector3.one, Ease.Towards(9, dt));
        }
        /// <summary>For the party: a whistle and a cloud, with nothing in it.</summary>
        public void Whistle() { wob = 1; V.Sound.At("kettle_whistle", outAt, .5f); if (P["spout"]) P["spout"].localScale = new Vector3(1.3f, .75f, 1.3f); V.Fx.SteamAt(outAt, 16, 1.2f, Vector3.up * 4.5f); V.Fx.Dots(outAt, Fx.Rose, 16, 3, .3f, 1.2f, Vector3.up * 5); for (int i = 0; i < 3; i++) V.Wild.Note(outAt + Vector3.up * (.6f + i * .5f) + Random.insideUnitSphere * .7f); }
        void Pour(int n)
        {
            G.S.tally.puffs += 0; V.Sound.At("kettle_pop", outAt, .8f); V.Fx.SteamAt(outAt, 7, .8f, Vector3.up * 1.5f); if (P["spout"]) P["spout"].localScale = new Vector3(1.25f, .8f, 1.25f); var dir = (Vector3.zero - At).Flat().normalized; dir = Quaternion.Euler(0, -38, 0) * dir; int shown = Mathf.Min(8, n); for (int i = 0; i < shown; i++) V.Loose.Throw(Bit.Puff, outAt, dir * Random.Range(2.2f, 4.4f) + Vector3.up * Random.Range(4f, 6f) + Random.insideUnitSphere, n / shown + (i < n % shown ? 1 : 0), 0, .7f); V.Guide.Saw("puff");
        }
    }

    /// <summary>The Sunstalk: drinks puffs, drops sunseeds and grows up to the clouds.</summary>
    public class Stalk : Thing
    {
        readonly Puppet pot, bud; Vector3 mouth; readonly List<Transform> stems = new List<Transform>(), leaves = new List<Transform>(); readonly List<float> leafAge = new List<float>(); float height, drink, gulp, calm, mouthWob; Transform top; readonly List<Collider> topLeaves = new List<Collider>(); Vector3 foot; public float Open; float rideT; bool riding; float rideTo, view, turned, his; Vector3 swing; float act; const float Step = 2.05f, Turn = 63; readonly Quaternion[] petals = new Quaternion[8];
        public float Height => height; public Vector3 TopAt => foot + Vector3.up * height;
        /// <summary>Where the top leaves really are: the wind moves them.</summary>
        public Vector3 Crown => top.position;
        /// <summary>A scene is played up here: the wind drops and the bud makes itself small, so that nobody has to stand inside it. Afterwards it opens up again.</summary>
        public void Hold(bool on) { holds = on; if (on) { act = 1; Shape(0, true); Physics.SyncTransforms(); } } bool holds;
        public static float Tall(int seeds) => 3.2f + 56 * (1 - Mathf.Exp(-seeds / 330f));
        public Stalk(Valley v)
        {
            V = v; pot = Village.Stand("planter", Plan.Planter); At = pot.T.position; Reach = 4.4f; foot = At + Vector3.up * 1.25f; mouth = pot["mouth"] ? pot["mouth"].position : At + Vector3.up; v.PlanterGoal = v.Loose.Goals.Count; v.Loose.Goals.Add(new Loose.Goal { Where = () => mouth, Take = Take, Speed = 14 }); height = Tall(G.S.stalkFed); bud = Art.Make("bud", v.transform, Art.ToyClean); v.Eye.Veils.Add(new Veil(bud)); for (int i = 0; i < 8; i++) if (bud["petal_" + i]) petals[i] = bud["petal_" + i].localRotation;
            top = new GameObject("stalk top").transform; top.SetParent(v.transform, false); for (int i = 0; i < 3; i++) { var l = Leaf(top, 1.05f); l.localRotation = Quaternion.Euler(0, i * 120, 0); } Shape(0, true);
        }
        Transform Leaf(Transform parent, float size) { var p = Art.Make("leaf", parent, Art.ToyClean); V.Eye.Veils.Add(new Veil(p)); p.T.localScale = Vector3.one * size; var f = p["body"] ? p["body"].GetComponent<MeshFilter>() : p.T.GetComponentInChildren<MeshFilter>(); if (f) { f.gameObject.layer = On.Slim; f.gameObject.AddComponent<MeshCollider>().sharedMesh = f.sharedMesh; } return p.T; }
        void Take(Bit what, int n, int kind) { G.S.stalkQueue += n; V.Sound.At("stalk_drink", mouth, .6f); mouthWob = 1; V.Fx.SteamAt(mouth, 2, .5f, Vector3.up); }

        public override string Ask() { if (G.S.puffs > 0) return $"Feed {G.S.puffs} puff" + (G.S.puffs == 1 ? "" : "s"); return height > 4 && !V.OnStalk && G.Level(P.Coal) + G.S.size > 1 ? "Ride to the top" : null; }
        public override void Use() { if (G.S.puffs > 0) Feed(); else if (!riding) { riding = true; rideT = his = 0; view = Outlook(); rideTo = view + Right; turned = top.eulerAngles.y; V.Hero.Riding = V.Hero.Busy = true; V.Sound.Play("steam_hop", .8f, .7f); } }
        void Feed() { int n = G.S.puffs; if (n <= 0) return; G.S.puffs = 0; int shown = Mathf.Min(14, n); for (int i = 0; i < shown; i++) V.Loose.Throw(Bit.Puff, V.Hero.Chest + Vector3.up * .6f, (mouth - V.Hero.Chest).normalized * 4 + Vector3.up * Random.Range(3f, 6f) + Random.insideUnitSphere, n / shown + (i < n % shown ? 1 : 0), 0, i * .05f, V.PlanterGoal); G.Touch(); V.Guide.Saw("fed"); }

        public override void Tick(float dt)
        {
            calm -= dt; if (V.Playing && calm < 0 && G.S.puffs > 0 && (V.Hero.Feet - At).magnitude < 4.0f && !V.Hero.Busy && !V.Hero.Frozen) { calm = .5f; Feed(); } var s = G.S;
            drink += dt; if (s.stalkQueue >= Game.PuffsPerSeed && drink > G.DrinkSeconds) { drink = 0; int seeds = Mathf.Max(1, s.stalkQueue / Game.PuffsPerSeed / 8); s.stalkQueue -= seeds * Game.PuffsPerSeed; s.stalkFed += seeds; gulp = 1; V.Sound.At("stalk_grow", mouth, .5f); V.Sound.At("seed_drop", mouth, .7f); var dir = (Vector3.zero - At).Flat().normalized; dir = Quaternion.Euler(0, Random.Range(-35f, 35f), 0) * dir; V.Loose.Throw(Bit.Seed, mouth + Vector3.up * .5f + dir * .6f, dir * Random.Range(2.5f, 4f) + Vector3.up * 6, seeds, 0, .55f); V.Fx.Glitter(mouth + Vector3.up * .5f, Fx.Gold, 10); V.Guide.Saw("seed"); }
            mouthWob = Mathf.Max(0, mouthWob - dt * 3); if (pot["mouth"]) pot["mouth"].localScale = Vector3.one * (1 + .25f * Ease.Hump(mouthWob)); if (riding) Ride(dt);
        }

        void Ride(float dt)
        {
            float len = Mathf.Clamp(height * .045f, .9f, 2.4f); rideT += dt / len; float k = Ease.InOut(rideT), a = rideTo * Mathf.Deg2Rad - (1 - k) * height * .18f, r = Mathf.Lerp(2.3f, Beside_, k); var p = foot + new Vector3(Mathf.Sin(a) * r, Mathf.Lerp(-.6f, height + 1.4f, k), Mathf.Cos(a) * r); top.rotation = Quaternion.Euler(0, Mathf.LerpAngle(turned, Leafward(turned), k), 0); V.Hero.Put(p, a * Mathf.Rad2Deg + 90); V.Hero.Ground_ = false; V.Hero.Speed = Vector3.up * 8; V.Eye.Rising = rideT < 1 ? (height + 2) * 6 * rideT * (1 - rideT) / len : 0; his += Controls.Turn.magnitude; if (his < 6) { V.Eye.Yaw = Mathf.LerpAngle(V.Eye.Yaw, view, Ease.Towards(3.5f, dt)); V.Eye.Pitch = Mathf.Lerp(V.Eye.Pitch, (1 - rideT) * len > 1.1f ? Mathf.Min(17, Down) : Down, Ease.Towards(3.2f, dt)); } V.Fx.SteamAt(p + Vector3.down * .4f, 1, .9f, Vector3.down * 2); if (rideT < 1) return; riding = false; V.Hero.Riding = V.Hero.Busy = false; V.Hero.Put(top.position + Vector3.up * 1.2f + Quaternion.Euler(0, rideTo, 0) * Vector3.forward * Beside_, view); V.Hero.HasDandelion = true; V.Guide.Saw("top");
        }

        // ---- on the top: beside the bud, with the valley in front of him
        float Beside_ => 2.2f * top.localScale.x; bool Asked => G.NeedsSignal || V.Ice.Alive <= 0 && !G.S.finished;
        /// <summary>How far to look down from up there: the taller the stalk, the more of the valley lies below. The Sun is straight ahead.</summary>
        float Down => Asked ? 5 : Mathf.Lerp(17, 25, (height - 16) / 12);
        /// <summary>Which way to look from up there: at the Sun if he is to be tooted at, otherwise to where the next work is, or to the ice that needs the smallest turn.</summary>
        float Outlook()
        {
            float Yaw(Vector3 p) { var d = (p - foot).Flat(); return Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; } if (Asked) return Yaw(V.Wild.Sun.At); if (V.Guide.GoalAt is Vector3 goal && (goal - foot).Flat().magnitude is > 24 and < 130) return Yaw(goal);
            float best = 999, way = Yaw(Vector3.zero); for (int h = 0; h < Plan.Heaps.Count; h++) { var q = Ground.On(Plan.Heaps[h].At); float off = Mathf.Abs(Mathf.DeltaAngle(V.Eye.Yaw, Yaw(q))); if (V.Ice.HeapLeft[h] > 0 && (q - foot).Flat().magnitude > 24 && off < best) { best = off; way = Yaw(q); } } return way;
        }
        /// <summary>His place on one of the three leaves lies to the right of the bud for somebody who looks that way: there it covers neither him nor the valley. So the crown turns a leaf to that side while he rides up.</summary>
        const float Right = 105; float Leafward(float from) => from + Mathf.DeltaAngle(0, (rideTo - from) * 3) / 3;
        /// <summary>Puts him up there after a scene, with the view down into the valley.</summary>
        public void Rest() { float yaw = Outlook(); rideTo = yaw + Right; top.rotation = Quaternion.Euler(0, Leafward(top.eulerAngles.y), 0); Physics.SyncTransforms(); V.Hero.Put(top.position + Vector3.up * .5f + Quaternion.Euler(0, rideTo, 0) * Vector3.forward * Beside_, yaw); V.Hero.HasDandelion = true; V.Eye.Snap(V.Hero.Chest + Vector3.up * .95f, yaw, Mathf.Min(17, Down)); }

        public void Toot(Vector3 p) { if (V.OnStalk && p.y > foot.y + height - 2.5f) V.Guide.Signal(); }

        /// <summary>Brings stem, leaves and bud to the height that has been paid for.</summary>
        public void Grow(float dt) { float want = Tall(G.S.stalkFed); if (Mathf.Abs(want - height) > .002f || gulp > 0 || Open > 0) { height = Mathf.Lerp(height, want, Ease.Towards(1.6f, dt)); gulp = Mathf.Max(0, gulp - dt * 1.4f); Shape(dt, false); } else Shape(dt, false); }

        void Shape(float dt, bool now)
        {
            // the bud makes room for whoever comes up
            bool guest = !now && V.Hero && V.Playing && (riding ? rideT > .6f : V.OnStalk && V.Hero.Feet.y > foot.y + height - 2.5f); int n = Mathf.CeilToInt(height / 2); while (stems.Count < n) { var p = Art.Make("stem", V.transform, Art.ToyClean); stems.Add(p.T); if (stems.Count < 33) { var c = p.Go.AddComponent<CapsuleCollider>(); p.Go.layer = On.Slim; c.radius = .5f; c.height = 2.4f; c.center = Vector3.up; } } if (!holds) act = Mathf.MoveTowards(act, guest ? .5f : 0, dt * .8f); float room = Ease.InOut(act), sway = Mathf.Min(1.2f, height * .02f) * (1 - .8f * room) * (V.UI && V.UI.LessMotion ? .3f : 1); float t = V.Clock; var was = swing; swing = new Vector3(Mathf.Sin(t * .6f), 0, Mathf.Cos(t * .47f) * .7f) * sway; float Give(float y) { float k = y / Mathf.Max(12, height); return k * k; } Vector3 Bend(float y) => swing * Give(y);
            for (int i = 0; i < stems.Count; i++) { float y = height - (stems.Count - i) * 2; float thick = Mathf.Lerp(1.0f, .62f, Mathf.Clamp01(y / Mathf.Max(8, height))) * Mathf.Lerp(.55f, 1, Mathf.Clamp01(height / 14)); float g = gulp > 0 ? 1 + .22f * Mathf.Exp(-Mathf.Pow((y + 1 - (1 - gulp) * (height + 4)) * .5f, 2)) : 1; stems[i].position = foot + Vector3.up * y + Bend(y); stems[i].localScale = new Vector3(thick * g, 1, thick * g); }
            int m = Mathf.Max(0, Mathf.FloorToInt((height - 2.6f) / Step)); while (leaves.Count < m) { leaves.Add(Leaf(V.transform, 1)); leafAge.Add(now ? 1 : 0); }
            for (int i = 0; i < leaves.Count; i++) { leafAge[i] = Mathf.Min(1, leafAge[i] + dt * 1.2f); float y = 1.6f + i * Step; float k = Ease.OutElastic(leafAge[i]); leaves[i].position = foot + Vector3.up * y + Bend(y); leaves[i].rotation = Quaternion.Euler(0, 150 + i * Turn, 0); leaves[i].localScale = Vector3.one * Mathf.Max(.01f, k); }

            // whoever stands on a leaf sways along and does not slide off
            var hero = V.Hero; if (!now && !holds && !riding && hero && hero.Ground_ && V.Playing && V.OnStalk) hero.Body.Move((swing - was) * Give(Mathf.Clamp(hero.Feet.y - foot.y, 0, height)));
            top.position = foot + Vector3.up * (height - .05f) + Bend(height); top.localScale = Vector3.one * Mathf.Lerp(.5f, 1, Mathf.Clamp01((height - 3) / 9)); bud.T.position = foot + Vector3.up * (height + .05f) + Bend(height); float size = Mathf.Lerp(.55f, 1.25f, height / 50); size = Mathf.Lerp(size, Mathf.Min(size, .62f), room); bud.T.localScale = Vector3.one * size * (1 + gulp * .12f * Mathf.Sin(gulp * 20)); float o = Mathf.Max(Open, .10f + .06f * Mathf.Sin(t * 1.1f)); for (int i = 0; i < 8; i++) { var p = bud["petal_" + i]; if (p) p.localRotation = petals[i] * Quaternion.Euler(Mathf.Lerp(0, 105, o), 0, 0); }
        }
    }

    /// <summary>Where the quilt hangs. Using it opens the upgrade screen.</summary>
    public class QuiltStand : Thing
    {
        /// <summary>The title's camera stands right behind the frame and would show the back of its cloth in the corner.</summary>
        public bool Away { set { p.T.gameObject.SetActive(!value); if (!value && V.Crew) V.Crew.Way.Stir(At, 2.5f); /* helpers walk round it again */ } }
        readonly Puppet p; float t; readonly Vector3 bar; public QuiltStand(Valley v) { V = v; p = Village.Stand("quilt_stand", Plan.Quilt); bar = p["needlebar"] ? p["needlebar"].localPosition : default; At = p.T.position; Reach = 4.2f; v.G.Sewn += _ => t = 1.2f; }
        public override string Ask() => "Open the Quilt"; public override void Use() => V.UI.OpenQuilt();
        public override void Tick(float dt) { t -= dt; float w = V.Clock; if (p["cloth"]) p["cloth"].localRotation = Quaternion.Euler(Mathf.Sin(w * 1.3f) * 2.4f, 0, 0); if (p["wheel"] && t > 0) p["wheel"].Rotate(900 * dt, 0, 0); if (p["needlebar"]) p["needlebar"].localPosition = bar + Vector3.up * (t > 0 ? .06f * Mathf.Abs(Mathf.Sin(w * 38)) : 0); }
    }

    /// <summary>Breathes in everything that lies around.</summary>
    public class GreatBellows : Thing
    {
        readonly Puppet p; public float Wait; float breath = -1; readonly Quaternion topTurn; readonly Vector3 mouth; bool shown;
        public GreatBellows(Valley v) { V = v; p = Village.Stand("bellows", Plan.Bellows, Mathf.Atan2(Plan.Bellows.x, Plan.Bellows.y) * Mathf.Rad2Deg); At = p.T.position; Reach = 4.8f; topTurn = p["top"] ? p["top"].localRotation : default; mouth = p.Has("mouth") ? p["mouth"].position : At + Vector3.up * 3; shown = v.G.Has(P.Bellows); p.Go.SetActive(shown); v.G.Sewn += id => { if (id == P.Bellows) { p.Go.SetActive(true); shown = true; v.Fx.Glitter(At + Vector3.up * 2, Fx.Gold, 40, 6); v.Sound.Play("objective", .7f); } }; }
        public override string Ask() => !shown ? null : Wait > 0 ? null : "Ring for the Great Bellows"; public override void Use() { if (Wait <= 0) Breathe(true); }
        /// <summary>Everything that lies around flies home. byHand: somebody rang, sees a wave of wind and is told what came of it. Alone the Bellows only show the gusts and a number: they do it all the time.</summary>
        public void Breathe(bool byHand = false) { Wait = G.BellowsWait; breath = 0; V.Sound.At("bellows_in", At, 1, 1, 120); int n = V.Loose.Call(Bit.Chip, At, G.BellowsReach, V.KettleGoal), m = V.Loose.Call(Bit.Puff, At, G.BellowsReach, V.PlanterGoal); if (byHand) V.Fx.Shell(mouth, Mathf.Min(60, G.BellowsReach), new Color(.8f, 1.1f, 1.4f, .5f), 1.2f, 3); if (!byHand) { V.UI.Over(mouth + Vector3.up * .8f, "chip", n); V.UI.Over(mouth + Vector3.up * .8f, "puff", m); return; } string a = n == 0 ? null : n == 1 ? "a chip" : More.Full(n) + " chips", b = m == 0 ? null : m == 1 ? "a puff" : More.Full(m) + " puffs"; V.UI.Say(n + m == 0 ? "Nothing lies around. The Bellows enjoyed the stretch." : "The Bellows bring home " + (a != null && b != null ? a + " and " + b : a ?? b) + ".", 2.6f, true); }
        public override void Tick(float dt)
        {
            if (!shown) return; Wait = Mathf.Max(0, Wait - dt); if (Wait <= 0 && G.Has(P.BellowsAuto) && V.Playing && V.Loose.Lying(Bit.Chip) + V.Loose.Lying(Bit.Puff) > 0) Breathe(); if (breath >= 0) { breath += dt / 2.4f; if (breath > 1) breath = -1; } float k = breath < 0 ? 0 : breath < .75f ? Ease.InOut(breath / .75f) : 1 - Ease.OutCubic((breath - .75f) / .25f); if (p["top"]) p["top"].localRotation = topTurn * Quaternion.Euler(-19 * k, 0, 0); for (int i = 0; i < 2; i++) if (p["leather_" + i]) p["leather_" + i].localScale = new Vector3(1, Mathf.Tan((15 + 19 * k) * Mathf.Deg2Rad) / .268f, 1); if (breath > 0 && breath < .7f && Random.value < dt * 40) { var o = Random.onUnitSphere; o.y = Mathf.Abs(o.y) * .5f; V.Fx.Streaks(mouth + o * 6, Fx.Frost, 1, .1f, .4f, -o * 14); var far = At + Quaternion.Euler(0, Random.value * 360, 0) * Vector3.forward * Random.Range(7f, 15f); far.y = Ground.At(far.x, far.z) + Random.Range(.25f, .9f); var way = mouth - far; V.Fx.Streaks(far, Fx.Frost, 1, .1f, way.magnitude / 24, way.normalized * 22); }
        }
    }
}
