using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace HotMitts
{
    /// <summary>Something in the valley that Coalby can use, punch or that just lives there.</summary>
    public abstract class Thing
    {
        public Valley V; public Vector3 At; public float Reach = 3.2f; protected Game G => V.G;
        /// <summary>What the prompt says, or null if there is nothing to do now.</summary>
        public virtual string Ask() => null;
        public virtual void Use() { }
        /// <summary>A mitt lands here. True if this was hit.</summary>
        public virtual bool Punch(Vector3 from, Vector3 dir) => false;
        public virtual void Tick(float dt) { }
        protected bool Under(Vector3 from, Vector3 dir, Vector3 middle, float radius, float reach = 2.7f) { var d = middle - from; float a = Mathf.Clamp(Vector3.Dot(d, dir), 0, reach); return (from + dir * a - middle).magnitude < radius && d.magnitude < reach + radius; }
    }

    /// <summary>A place that a toot has revealed.</summary>
    public class Mark { public Vector3 At; public string Icon; public float Left, Full; public Thing Of; /* the display sorts them: how far away, whose tag it shares, how many share its own */ public float Away, Rank; public Mark On; public int With; }

    /// <summary>One game: the valley, everything in it, and the order in which it is kept alive.</summary>
    public class Valley : MonoBehaviour
    {
        public static Valley Now; public static float Haste = 1; public Game G; public Ground Ground; public IceField Ice; public Loose Loose; public Flora Flora; public Look Look; public Fx Fx; public Eye Eye; public Hero Hero; public Sound Sound; public Music Music; public Ui UI; public Shots Shots; public Village Village; public Scenery Scenery; public Finds Finds; public Crew Crew; public Guide Guide; public Wild Wild; public Night Night;
        public readonly List<Thing> Things = new List<Thing>(); public readonly List<Mark> Marks = new List<Mark>(); public Thing Near; public bool Ready, Paused, Playing; public float Thaw, ThawShown; float stop, aimWait, saveWait; public float Clock; public Level Detail = Level.Full; public enum Level { Low, Middle, Full }
        public int KettleGoal, PlanterGoal; readonly float[] gone = new float[64]; public event Action Saved; float pickRun, musicWait; int pickStep;

        /// <summary>The Long Night is lost: nothing of this valley is kept any more.</summary>
        public bool Lost;
        /// <summary>How far spring may get before the Sun is up: weather and meadows stop here, the number on the display does not.</summary>
        public float Spring = 1;
        public float HomeRadius => 15 + 1.8f * G.S.size; public Vector3 HomeSpot => Ground.On(Plan.Start, .1f); public bool OnStalk => Village != null && Village.OnStalk(Hero.Feet);
        public float ColdNow => (G.S.mode == Mode.LongNight ? 1.15f : 1) * Mathf.Lerp(1, .55f, Thaw); public float FloorAt(Vector3 p) => Physics.Raycast(p + Vector3.up * .3f, Vector3.down, out var h, 120, On.Solid, QueryTriggerInteraction.Ignore) ? h.point.y : Ground.At(p.x, p.z);
        public bool IsWinter(Vector3 p) => Ground.ThawAt(p) < .25f;

        /// <summary>Builds the valley in steps, so that the loading screen keeps moving.</summary>
        public IEnumerator Build(Save save, Sound sound, Music music, Ui ui, Level detail, Action<float> done)
        {
            Now = this; if (save.mode == Mode.HighSummer && save.seconds <= 0) Everything(save); G = new Game(save); Sound = sound; Music = music; UI = ui; Detail = detail; Application.targetFrameRate = Application.isEditor && Application.isBatchMode ? 45 : Application.isMobilePlatform ? 60 : -1; for (int a = 8; a < 16; a++) for (int b = a; b < 16; b++) Physics.IgnoreLayerCollision(a, b, false); Physics.IgnoreLayerCollision(On.Loose, On.Hero); Physics.IgnoreLayerCollision(On.Loose, On.Helper); Physics.IgnoreLayerCollision(On.Helper, On.Hero); Physics.IgnoreLayerCollision(On.Helper, On.Helper);
            foreach (var pack in new[] { "hero", "ice", "works", "valley", "stalk", "sky", "keepsakes", "neighbours", "helpers" }) { Art.Load(pack); done(.02f); yield return null; }
            T Add<T>(string name) where T : Component { var go = new GameObject(name); go.transform.SetParent(transform, false); return go.AddComponent<T>(); }
            Look = Add<Look>("look"); Look.Build(); Look.Suit(detail); yield return null; Ground = Add<Ground>("ground"); Ground.Build(Plan.Heaps.Count); done(.3f); yield return null;
            var holes = new List<IceField.Hole>(); Finds = Add<Finds>("finds"); Finds.Holes(holes); Ice = Add<IceField>("ice"); Ice.MaxTumbling = detail == Level.Full ? 280 : detail == Level.Middle ? 150 : 80; Ice.Build(holes, save.ice); done(.6f); yield return null;
            Loose = Add<Loose>("loose"); Loose.Ice = Ice; Loose.MaxChips = detail == Level.Low ? 700 : 1300; Loose.MaxPuffs = detail == Level.Low ? 250 : 500; Flora = Add<Flora>("flora"); Flora.Density = detail == Level.Full ? 1 : detail == Level.Middle ? .7f : .4f; Flora.Far = detail == Level.Low ? 40 : 62; Ground.Woke = Flora.Wake; Ground.Iced = Ice.Covered;
            Eye = Add<Eye>("camera"); Eye.Build(); Sound.Ear = Eye.T; Fx = Add<Fx>("fx"); Fx.Lite = detail == Level.Low; Fx.Amount = detail == Level.Low ? .55f : detail == Level.Middle ? .8f : 1; Fx.Build(Eye.T); done(.7f); yield return null;
            Scenery = Add<Scenery>("scenery"); Scenery.Build(this); done(.82f); yield return null; Village = Add<Village>("village"); Village.Build(this); Finds.Build(this); done(.9f); yield return null;
            Hero = Add<Hero>("coalby"); Hero.Build(this); Fx.Shade(Hero.transform, 1.15f, .62f, FloorAt); Shots = Add<Shots>("shots"); Shots.Build(this); Crew = Add<Crew>("crew"); Crew.Build(this); Wild = Add<Wild>("wild"); Wild.Build(this); Night = Add<Night>("night"); Night.Build(this); Guide = Add<Guide>("guide"); Guide.Build(this);
            Hero.Put(save.placed ? new Vector3(save.x, Mathf.Max(save.y, Ground.At(save.x, save.z)) + .3f, save.z) : HomeSpot, 0); Eye.Snap(Hero.Chest, save.placed ? 0 : 8);
            Loose.Hand = () => Hero.Chest; Loose.Pick = Pick; Loose.Wants = b => b == Bit.Chip ? G.S.chips < G.BasketRoom : b != Bit.Puff || G.S.puffs < G.NetRoom; Loose.Restore(save.loose); Ice.Broken += Broke; Ice.Hurt += Hurt; Ice.Swept += h => Scenery.Swept(h); Ice.Knock += (p, s, k) => Sound.At("ice_fall", p, Mathf.Clamp01(s / 12) * .7f, 1.15f - k * .1f);
            Thaw = ThawShown = Ice.Whole; Measure(); Ground.Snap(); Look.Set(Mathf.Min(Thaw, Spring), 0); Scenery.Snap(); done(1); yield return null; Ready = true;
        }

        static void Everything(Save s) { s.size = Game.MaxSize; s.signals = 2; for (int i = 0; i < s.patches.Length; i++) s.patches[i] = Patches.All[i].Levels; for (int i = 0; i < s.keepsakes.Length; i++) s.keepsakes[i] = true; s.step = 99; }

        void Measure() { Thaw = G.S.finished ? 1 : Ice.Whole; G.S.thaw = Thaw; Ground.Aim(Ice.HeapGone, Mathf.Min(Thaw, Spring), HomeRadius); }

        // ---- picking up --------------------------------------------------------------------------------

        int Pick(Bit what, int n)
        {
            int took; if (what == Bit.Chip) took = G.TakeChips(n); else if (what == Bit.Puff) took = G.TakePuffs(n); else { took = n; G.Earn(what == Bit.Seed ? Coin.Seed : what == Bit.Button ? Coin.Button : Coin.Spool, n); }
            if (took <= 0) return 0; pickStep = Clock - pickRun < .5f ? pickStep + 1 : 0; pickRun = Clock;
            if (what == Bit.Chip) Sound.Play("chip_pick", .34f, 1, .01f, Mathf.Min(7, pickStep / 2)); else if (what == Bit.Puff) Sound.Play("puff_pick", .5f); else if (what == Bit.Seed) Sound.Play("seed_pick", .7f, 1 + Mathf.Min(pickStep, 8) * .03f); else if (what == Bit.Button) Sound.Play("button_get", .75f); else Sound.Play("spool_get", .9f);
            UI.Pop(what.ToString().ToLowerInvariant(), took); if (what > Bit.Puff) Fx.Glitter(Hero.Chest, what == Bit.Seed ? Fx.Gold : what == Bit.Button ? Fx.Mint : Fx.Rose, 10, 2.4f); return took;
        }

        // ---- ice ---------------------------------------------------------------------------------------

        float burst; int burstN;
        void Broke(int i, Cause cause, Vector3 from)
        {
            var p = Ice.At[i]; int kind = Ice.Kind[i], worth = IceField.Worth[kind]; float size = Ice.Size[i].x; G.S.tally.blocks++; if (G.Has(K.Horseshoe) && UnityEngine.Random.value < .1f) { worth *= 3; Fx.Star(p, Fx.Gold, 2, .3f); }
            var push = (p - from).normalized * (cause == Cause.Punch ? 2.4f : 3.2f); if (cause is Cause.Punch or Cause.Crack or Cause.Wave) push = (Hero.Chest - p).normalized * 2.2f; float far = (p - Eye.T.position).magnitude; float k = burstN > 40 ? .2f : burstN > 24 ? .35f : burstN > 10 ? .6f : 1; if (far > 60) k *= .4f; Fx.Shatter(p, size, kind, push, k); if (cause == Cause.Punch) Fx.Bang(p, size * 1.5f + .5f, .20f, true); else if (burstN < 12 && far < 40 && cause != Cause.Sun) Fx.Bang(p, size * 1.25f, .15f, true); if (Ice.HeapLeft[Ice.Heap[i]] == 0) Fx.Last(p, kind);
            burstN++; burst = .25f; string s = size > 1.7f ? "ice_break_big" : "ice_break"; Sound.At(s, p, cause == Cause.Punch ? .95f : .62f, Mathf.Lerp(1.18f, .80f, kind / 3f), 70, .07f);
            int pieces = burstN > 60 ? 1 : burstN > 20 ? 2 : Mathf.Min(6, 2 + kind); if (cause == Cause.Sun) { Shots.Swallow(p, worth, kind); return; }
            if (cause == Cause.Geyser) { for (int n = 0; n < Mathf.Min(2, pieces); n++) Loose.Throw(Bit.Chip, p, Vector3.up * UnityEngine.Random.Range(12f, 20f) + UnityEngine.Random.insideUnitSphere * 5, worth / 2 + (n == 0 ? worth % 2 : 0), kind, UnityEngine.Random.Range(.3f, .9f), KettleGoal); } else Loose.Shatter(p, size, worth, kind, push, pieces);
            Finds.Freed(p, size); if (UnityEngine.Random.value < .012f) Scenery.Knick(p, push);
        }
        void Hurt(int i, float damage, Cause cause, Vector3 from) { if (cause == Cause.Punch) return; var p = Ice.At[i]; if (burstN < 30) { Fx.Dots(p + (from - p).normalized * Ice.Half[i].x, Fx.Ember, 3, 2, .10f, .35f); Sound.At(cause == Cause.Toast ? "ice_hit" : "crack", p, .28f, 1.15f, 40); } }

        /// <summary>Things to punch that are not ice.</summary>
        public bool Punchable(Vector3 from, Vector3 dir) { foreach (var t in Things) if (t.Punch(from, dir)) return true; return false; }
        public void Nudge(Vector3 at, Vector3 dir, float dmg) { foreach (var c in Physics.OverlapSphere(at, 1.6f, 1 << On.Loose)) { var t = c.GetComponent<Tumbler>(); if (t) t.Push(dir * 4 + Vector3.up * 2); } }
        public void Flopped(Vector3 at, float r) { foreach (var t in Things) if ((t.At - at).magnitude < r * .7f) t.Punch(t.At + Vector3.up * 2, Vector3.down); }

        /// <summary>Holds the world for a moment when something hits hard.</summary>
        public void Stop(float s) { stop = Mathf.Max(stop, s); }
        public void Nope(string why) { Sound.Play("ui_no", .5f); if (why != null) UI.Say(why, 1.8f, true); }
        public float WarmthAt(Vector3 p) => Mathf.Max(Finds.WarmthAt(p), Shots.WarmthAt(p));

        // ---- tooting -----------------------------------------------------------------------------------

        public void Reveal(Vector3 at, string icon, float seconds, Thing of = null) { foreach (var m in Marks) if ((m.At - at).sqrMagnitude < .5f) { m.Left = m.Full = seconds; return; } Marks.Add(new Mark { At = at, Icon = icon, Left = seconds, Full = seconds, Of = of }); }
        public void Tooted()
        {
            float r = G.TootRange, s = G.TootSeconds; var p = Hero.Feet; Finds.Toot(p, r, s); if (Thaw > .80f || Ice.Alive < 900) { for (int h = 0; h < Plan.Heaps.Count; h++) if (Ice.HeapLeft[h] > 0 && Ground.On(Plan.Heaps[h].At, 2) is var q && (q - p).magnitude < r * 1.6f) Reveal(q, "ice", s); } Crew.Toot(p, r); Wild.Toot(p); Village.Toot(Hero.Feet);
        }

        // ---- freezing ----------------------------------------------------------------------------------

        public void Froze() => StartCoroutine(Rescue());
        /// <summary>A dandelion comes down, takes the block of ice with Coalby in it by the chimney, and off they go. He thaws at home, in front of the fire.</summary>
        IEnumerator Rescue()
        {
            var s = G.S; Music.Sting("stinger_freeze"); Lost |= Night.Deadly; bool two = s.bundle && s.chips + s.puffs > 0; if (s.chips + s.puffs > 0) { s.bundle = true; s.bundleChips = s.chips + s.bundleChips / 2; s.bundlePuffs = s.puffs + (s.bundlePuffs + 1) / 2; var f = Hero.Feet; s.bx = f.x; s.by = f.y; s.bz = f.z; s.chips = s.puffs = 0; Finds.Bundle(false); }
            yield return new WaitForSeconds(1.0f); if (Night.OnFreeze()) yield break;
            // the camera stays where it is and looks after him; he comes a little towards it, out of the ice
            var from = Hero.Feet; float yaw = Hero.Facing, t = 0; bool gone = false, over = false; var eye = Eye.T.position; var back = (eye - from).Flat().normalized; var look = eye + Eye.T.forward * Mathf.Max(3, (Hero.Chest - eye).magnitude); Eye.Cut(eye, look, Eye.Cam.fieldOfView); Sound.Play("rescue", .8f);
            // the hearth of the Long Night can go out meanwhile: that scene has the camera then
            bool Late() { if (!Guide.Acting) return false; Hero.Seed = -1; Hero.Put(HomeSpot, 0); Hero.Thaw(); if (s.bundle) Finds.Bundle(); return true; }
            for (; !over; t += Time.deltaTime)
            {
                if (Late()) yield break;
                float up = t - .55f; Hero.Seed = Mathf.Min(1, t / .55f); if (up > 0 && up - Time.deltaTime <= 0) { Sound.Play("ice_fall", .5f, 1.2f); Fx.Puff(from, Fx.SnowC, 10, 2, .6f, .8f); Fx.Shards(from + Vector3.up * .2f, .5f, 0, 8, 1.5f, Vector3.up); }
                if (up > 0) { float k = up / 1.9f; Hero.Put(from + back * (1.7f * Ease.InOut(up / 1.1f)) + new Vector3(Mathf.Sin(up * 2.1f) * .35f, 7 * k * k * (1.5f - .5f * k), 0), yaw + Mathf.Sin(up * 2.6f) * 14 * Mathf.Min(1, up)); } float gaze = Ease.InOut(t / 1.3f); Eye.SceneAt = eye + Vector3.up * (.5f * gaze); Eye.SceneLook = Vector3.Lerp(look, Hero.Chest + Vector3.up * .9f, gaze);
                if (!gone && t > 1.75f) { gone = true; UI.Blink(.8f, () => over = true); } yield return null;
            }
            // and down again in the square
            var home = HomeSpot; Eye.Snap(home + Vector3.up * .95f, 0); for (t = 0; t < 1; t += Time.deltaTime / .75f) { if (Late()) yield break; Hero.Seed = 1; Hero.Put(home + Vector3.up * (2.6f * (1 - t) * (1 - t)), 0); Eye.Snap(home + Vector3.up * .95f, Eye.Yaw, Eye.Pitch); yield return null; }
            Landed(); UI.Say(two ? "A dandelion carried you home. Half of your old bundle is in the new one." : s.bundle ? "A dandelion carried you home. Your bundle is still out there." : "A dandelion carried you home.", 3.6f); for (t = 0; t < 1; t += Time.deltaTime / .9f) { Hero.Seed = 1 + t; yield return null; } Hero.Seed = -1;
        }
        /// <summary>He stands in the square and the ice falls off him.</summary>
        void Landed() { Hero.Put(HomeSpot, 0); Hero.Thaw(); Fx.Shatter(Hero.Chest, 1.5f, 0, Vector3.up * 2, 1.5f); Fx.Glitter(Hero.Chest, Fx.Gold, 30, 4); Fx.Ring(Hero.Feet, 3, new Color(1.6f, .9f, .3f, .9f), .6f); Sound.Play("ice_break", .6f, 1.1f); Hero.Rig.Land(7); if (G.S.bundle) Finds.Bundle(); G.Touch(); }

        // ---- every frame -------------------------------------------------------------------------------

        void Update()
        {
            if (!Ready) return; float real = Mathf.Min(Time.unscaledDeltaTime, .1f); if (stop > 0) stop -= real; Time.timeScale = Paused ? 0 : stop > 0 && Haste < 1.5f ? .05f : Haste; float dt = Mathf.Min(Time.deltaTime, .05f); Clock += dt; burst -= dt; if (burst < 0) burstN = 0; else if (burstN > 0) burstN = Mathf.Max(0, burstN - (int)(dt * 120));
            Controls.Read(real); if (!Playing || Paused) { Controls.Quiet(); }
            if (Playing && !Paused) { G.S.seconds += dt; Loose.Reach = G.PickRadius; Loose.Awake = !Hero.Frozen; Hero.Tick(dt); Ask(); foreach (var t in Things) t.Tick(dt); Crew.Tick(dt); Night.Tick(dt); Guide.Tick(dt); }
            else if (!Paused) { foreach (var t in Things) t.Tick(dt); Crew.Tick(dt); }
            if (!Paused) { Ice.Tick(dt); Loose.Tick(dt); Shots.Tick(dt); Village.Tick(dt); Finds.Tick(dt); Scenery.Tick(dt); Wild.Tick(dt); Ground.Tick(dt); Fx.Tick(dt); for (int i = Marks.Count - 1; i >= 0; i--) if ((Marks[i].Left -= dt) <= 0) Marks.RemoveAt(i); }
            aimWait -= dt; if (aimWait < 0) { aimWait = .25f; Measure(); } ThawShown = Mathf.Lerp(ThawShown, Thaw, Ease.Towards(.8f, dt));
            if (Playing) { saveWait += dt; if (saveWait > 20) Keep(); }
        }

        void LateUpdate()
        {
            if (!Ready) return; float dt = Paused ? 0 : Mathf.Min(Time.deltaTime, .05f), real = Mathf.Min(Time.unscaledDeltaTime, .05f); if (!Paused) Eye.Tick(Hero.Chest + Vector3.up * .95f, Hero.Speed, Hero.Ground_, real); Flora.Tick(Eye.T.position); Loose.Draw(Eye.Cam); float flick = 1 + .10f * Mathf.Sin(Clock * 11) + .08f * Mathf.Sin(Clock * 17.3f); var belly = Hero.Rig.Belly; Look.Heat(0, Ground.On(Vector2.zero, 2.1f), HomeRadius + 4, new Color(1f, .50f, .17f), 1.35f * flick * Mathf.Lerp(1, .55f, Thaw) * Village.Fire); Look.Heat(1, belly + Hero.transform.forward * .9f, 7.5f, new Color(1f, .52f, .18f), (.35f + .85f * Hero.Warmth / G.WarmthMax) * flick * Mathf.Lerp(1.15f, .6f, Thaw));
            Fx.Calm = Ice.Calm = Eye.Less = UI.LessMotion; Look.Frost = Mathf.Lerp(Look.Frost, Hero.Frozen ? 1 : Mathf.Clamp01(1 - Hero.Warmth / (G.WarmthMax * .25f)) * .6f + Hero.Chill * .4f, Ease.Towards(3, real)); Look.Night = Night.Dark; Look.Set(Mathf.Min(ThawShown, Spring), dt); var clear = Hero.Chest; if (Hero.Frozen) clear += (clear - Eye.T.position).normalized * 2.2f; Shader.SetGlobalVector("_Hero", new Vector4(clear.x, clear.y, clear.z, Playing && (!Eye.Borrowed || Hero.Frozen) ? 1 : 0)); Fx.Sky(Look.Now.Snow, Look.Now.Wet, ThawShown, Mathf.Lerp(1, .3f, ThawShown)); Sounds(real);
        }

        void Sounds(float dt)
        {
            if (Playing && !UI.Table.Open && !Guide.Acting && (G.S.mode != Mode.LongNight || G.S.finished) && (musicWait -= dt) < 0) { musicWait = 2; Music.Set("valley", ThawShown); }
            float t = ThawShown, up = Mathf.Clamp01((Hero.Feet.y - 10) / 40); Sound.Loop("wind_loop", Mathf.Lerp(.50f, 0, Ease.Smooth(.12f, .55f, t)) + up * .3f); Sound.Loop("breeze_loop", .22f * Ease.Smooth(.35f, .7f, t)); Sound.Loop("rain_loop", .22f * Look.Now.Wet * (Look.Now.Wet > .45f ? 1 : 0)); Sound.Loop("birds_loop", .28f * Ease.Smooth(.6f, .85f, t)); float d = Hero.Feet.Flat().magnitude; Sound.Loop("hearth_loop", .5f * Mathf.Clamp01(1 - d / 17) * (1 - .7f * Village.Banked) * Mathf.Clamp01(Village.HearthPower * 2)); Sound.Loop("float_loop", Hero.Gliding ? .4f : 0); Sound.Tick(dt); Music.Tick(dt);
        }

        void Ask()
        {
            Near = null; if (Hero.Busy || Hero.Frozen) { UI.Prompt(null, null); return; } float best = 1e9f; string text = null; foreach (var t in Things) { float d = (t.At - Hero.Feet).magnitude; if (d > t.Reach) continue; if (Guide.GoalAt is Vector3 goal && (goal - t.At).Flat().sqrMagnitude < .5f) d *= .25f; if (d > best) continue; var a = t.Ask(); if (a == null) continue; best = d; Near = t; text = a; }
            UI.Prompt(Near == null ? null : Controls.Key(Act.Use), text); if (Near != null && Controls.Down(Act.Use)) Near.Use();
        }

        public void Keep()
        {
            // whoever is frozen is as good as home: the dandelion is on its way
            saveWait = 0; if (Lost) return; var s = G.S; var p = Hero.Frozen || OnStalk ? HomeSpot : Hero.Feet; if (Hero.Frozen) s.warmth = G.WarmthMax; s.x = p.x; s.y = p.y; s.z = p.z; s.placed = true; s.ice = Ice.Store(); s.loose = Loose.Store(); s.when = DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
            // what is just being boiled or carried waits in line again in the save
            int chips = Village.Kettle.Inside + Shots.Chips, puffs = 0; foreach (var h in Crew.All) if (h.Kind == Helper.Sort.Picnic) puffs += h.Load; else chips += h.Load; s.kettleQueue += chips; s.stalkQueue += puffs; Saved?.Invoke(); s.kettleQueue -= chips; s.stalkQueue -= puffs;
        }
        void OnDestroy() { Time.timeScale = 1; if (Now == this) Now = null; }
    }
}
