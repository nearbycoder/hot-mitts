using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace HotMitts
{
    /// <summary>The frame around a scene: two strips of cloth, one line of text between them and a way out that only shows when somebody looks for it.</summary>
    public class Film : VisualElement
    {
        const float Thick = 92; readonly Cloth top = new Cloth(Kit.Night, 20, 6, new Color(1, .76f, .27f, .55f), 13), bottom = new Cloth(Kit.Night, 20, 6, new Color(1, .76f, .27f, .55f), 13); readonly Label line = Kit.Text("", 32, Kit.Cream).Middle(), key = Kit.Text("", 24, Kit.Ink, true); readonly Press skip; readonly VisualElement words = Kit.Centre(); float k, hint; int turn; public Action Skip; public bool Asked => hint > 0;

        public Film()
        {
            this.Fill(); pickingMode = PickingMode.Position; Add(top.At(-40, -40, -40)); Add(bottom.At(-40, null, -40, -40)); top.style.height = bottom.style.height = Thick + 40; bottom.style.scale = new Scale(new Vector3(1, -1, 1)); Add(words.At(200, null, 200, 0)); words.style.height = Thick; words.Add(line.Wrap(1100)); skip = new Press(Kit.Cream, () => Skip?.Invoke(), 18, 5) { Thread = Trim.Alpha(Kit.Orange, .7f), focusable = false }; skip.Pad(26, 0); skip.Add(key); Add(skip.At(null, null, 26, 10)); skip.Show(false); Slide(0); this.Show(false);
            RegisterCallback<PointerDownEvent>(_ => Ask());
        }
        void Slide(float to) { k = to; float off = (1 - to) * (Thick + 12); top.style.translate = new Translate(0, -off); bottom.style.translate = words.style.translate = new Translate(0, off); }
        public void Open() { this.Show(true); line.style.opacity = 0; line.Say(""); Hint(0); float from = k; int me = ++turn; this.Tween(.6f, t => { if (me == turn) Slide(Mathf.Lerp(from, 1, Ease.OutCubic(t))); }); }
        public void Close() { Hint(0); float from = k, said = line.style.opacity.value; int me = ++turn; this.Tween(.45f, t => { if (me == turn) { Slide(Mathf.Lerp(from, 0, Ease.InCubic(t))); line.style.opacity = said * (1 - t); } }, () => { if (me == turn) this.Show(false); }); }
        /// <summary>A line of the story. Null: nothing.</summary>
        public void Say(string text) { if (text == null) { float from = line.style.opacity.value; line.Tween(.3f, t => line.style.opacity = from * (1 - t)); return; } line.Say(text); line.Tween(.45f, t => { line.style.opacity = t; line.style.translate = new Translate(0, 10 * (1 - Ease.OutCubic(t))); }); }
        /// <summary>The first press only asks; the second one, while the hint is up, leaves the scene.</summary>
        public void Ask() { bool touch = Controls.Now == Controls.Kind.Touch; key.Say(touch ? "Skip" : Controls.Key(Act.Jump) + "  Skip"); skip.style.height = touch ? 90 : 72; skip.style.minWidth = touch ? 170 : 0; skip.style.bottom = touch ? 1 : 10; skip.style.right = 26 + Mathf.Max(0, Screen.width - App.Safe.xMax) * layout.width / Mathf.Max(1, Screen.width); if (hint <= 0) { skip.Show(true); skip.PopIn(); } hint = 3; }
        void Hint(float left) { hint = left; if (left <= 0) skip.Show(false); }
        public void Tick(float dt) { if (hint > 0) Hint(hint - dt); }
    }

    /// <summary>
    /// Plays the scenes: how it begins, the two times the Sun opens an eye, the morning at the end, and the bad end of the Long Night.
    /// A scene is a list of shots, one after the other; what it changes for good is done in its last step, which also runs when somebody skips it.
    /// </summary>
    public class Finale : MonoBehaviour
    {
        Valley v; Film film; IEnumerator play, after, rest; Action end; float dt, age, T; bool open; readonly List<Transform> lights = new List<Transform>(); readonly List<(float at, float up, Vector3 p, Color c)> rockets = new List<(float, float, Vector3, Color)>(); Vector3 stage, bed; float leaf = 1; int beat;
        Game G => v.G; Save S => v.G.S; static readonly Color Warm = new Color(1.5f, .80f, .30f);
        /// <summary>A scene is running: Coalby, the clock of the Long Night and the music wait for it.</summary>
        public bool On => play != null;

        Vector3 Sun => v.Wild.Sun.At; float SunR => v.Wild.Sun.Radius;
        /// <summary>A place in front of the Sun, in his own sizes: to the right, up, and towards the valley.</summary>
        Vector3 By(float right, float up, float out_) { var s = bed; var f = s.Flat().normalized; return s + (Vector3.Cross(Vector3.up, f) * right + Vector3.up * up - f * out_) * SunR; }

        /// <summary>Set in Save.tips from the morning until the dance is over: whoever leaves in between still gets the dance.</summary>
        const int Owed = 1 << 30; bool Owes => S.finished && (S.tips & Owed) != 0;

        public void Build(Valley valley) { v = valley; if (Owes) rest = Party(); }
        void OnDestroy() => film?.RemoveFromHierarchy();

        // ---- running a scene ---------------------------------------------------------------------------

        void Run(IEnumerator scene, Action last, IEnumerator then = null, bool framed = true)
        {
            if (On) return; play = scene; end = last; after = then; age = 0; open = framed; stage = v.Hero.Feet; bed = Sun; v.Hero.Riding = v.Hero.Busy = true; v.UI.Hud.Show(false); v.UI.Prompt(null, null); if (film == null) { film = new Film { Skip = () => Leave() }; v.UI.Root.Insert(v.UI.Root.IndexOf(v.UI.Hud) + 1, film); } if (framed) film.Open();
        }

        public void Tick(float step)
        {
            if (!On && rest != null) { var q = rest; rest = null; Run(q, null, null, false); } if (!On) return; dt = step; age += dt; v.Hero.Riding = true; if (open) { film.Tick(dt); if (age > .7f && (Controls.Down(Act.Use) || Controls.Down(Act.Jump))) { if (film.Asked) { Leave(); return; } film.Ask(); } } for (int i = rockets.Count - 1; i >= 0; i--) Rocket(i); if (!play.MoveNext()) Leave();
        }
        // going back to the title in the middle of a scene skips it; what was to come after it waits until somebody plays again
        void Update() { if (!On || v.Playing) return; rest = after; after = null; Leave(); if (rest == null && Owes) rest = Party(); }

        /// <summary>Ends the scene now, as if somebody had skipped it.</summary>
        public void Leave()
        {
            foreach (var l in lights) v.Fx.Done(l); lights.Clear(); if (open) { open = false; film.Close(); } var e = end; end = null; e?.Invoke(); play = after; after = null; if (On) return;
            rockets.Clear(); v.Look.Glow = default; v.Hero.Rig.Cheer = 0; v.Hero.Riding = v.Hero.Busy = false; v.Eye.Borrowed = false; v.UI.Hud.Show(v.Playing); Controls.Quiet();
        }

        // ---- helpers for shots -------------------------------------------------------------------------

        void Shot(Vector3 at, Vector3 look, float wide) { v.Eye.Borrowed = true; v.Eye.SceneAt = at; v.Eye.SceneLook = look; v.Eye.SceneFov = wide; }
        void Cut(Vector3 at, Vector3 look, float wide) => v.Eye.Cut(Above(at), look, wide);
        static Vector3 Above(Vector3 p) { p.y = Mathf.Max(p.y, Ground.At(p.x, p.z) + .6f); return p; }
        static Vector3 Arc(Vector3 a, Vector3 b, float k) => Vector3.LerpUnclamped(a, b, k) + Vector3.up * (Mathf.Sin(Mathf.Clamp01(k) * Mathf.PI) * 13);
        Transform Light(int kind, Vector3 at, float r, Color c, float power = 1.5f) { var t = v.Fx.Keep(kind, at, r, 1, c, new Color(2.4f, 1.9f, 1.1f), power); lights.Add(t); return t; }
        void Face(float yaw) { v.Hero.Facing = yaw; v.Hero.transform.rotation = Quaternion.Euler(0, yaw, 0); }
        void Place(Vector3 p, float yaw) { v.Hero.Put(p, yaw); stage = p; }
        /// <summary>Coalby on a leaf half way to the Sun, and the camera on the same side, so that the bud is out of the way.</summary>
        void Stand()
        {
            var top = v.Village.Stalk.TopAt; var ahead = (Sun - top).Flat().normalized; Physics.SyncTransforms(); var p = v.Hero.Feet; leaf = 1;
            for (int i = 0; i < 14; i++) { float turn = (60 + (i / 2 + 1) / 2 * (i / 2 % 2 == 0 ? -10 : 10)) * (i % 2 == 0 ? 1 : -1); var q = top + Quaternion.Euler(0, turn, 0) * ahead * 1.7f + Vector3.up * .9f; float y = v.FloorAt(q); if (Mathf.Abs(y - top.y) > 1.4f) continue; p = new Vector3(q.x, y, q.z); leaf = turn < 0 ? -1 : 1; break; }
            Place(p, Mathf.Atan2(ahead.x, ahead.z) * Mathf.Rad2Deg); var (at, look) = Over(0); v.Eye.Cut(at, look, 50);
        }
        (Vector3, Vector3) Over(float k) { var h = stage + Vector3.up * .8f; var ahead = (Sun - h).Flat().normalized; var side = Vector3.Cross(Vector3.up, ahead) * leaf; return (h - ahead * (4.7f - k * .4f) + side * (3.3f - k * .2f) + Vector3.up * (.8f - k * .3f), h + ahead * 9 + side * 1.3f + Vector3.up * (1.3f + k * .4f)); }
        void Beside(float k) { Stay(); var (at, look) = Over(k); Shot(at, look, 50); }
        /// <summary>The leaf sways in the wind; he does not slide off it while the camera looks.</summary>
        void Stay() { float y = v.FloorAt(stage + Vector3.up * .8f); if (Mathf.Abs(y - stage.y) < .8f) stage.y = y; if ((v.Hero.Feet - stage).Flat().magnitude > .25f || v.Hero.Feet.y < stage.y - .15f) v.Hero.Put(stage, v.Hero.Facing); }
        bool At(float when) => T >= when && T - dt < when;
        /// <summary>The front of warm light on its way south. bloom: it also wakes whatever grows there.</summary>
        void Front(float far, float dark, float glow, float width, bool bloom)
        {
            var s = Sun; v.Look.Dawn = new Vector4(s.x, s.z, far, dark); v.Look.Glow = Warm.V(0) * glow; v.Look.Glow.w = width; if (!bloom) return;
            if (far > v.Ground.Front.z) v.Scenery.Sway(new Vector2(s.x, s.z), v.Ground.Front.z, far); v.Ground.Front = new Vector3(s.x, s.z, far); v.Ground.Hurry = 4;
        }
        /// <summary>Glitter along the front, where the camera looks.</summary>
        void Sparkle(float far, Vector3 near, float spread, float chance) { if (UnityEngine.Random.value > dt * chance) return; var s = Sun; var dir = (near - s).Flat(); float a = Mathf.Atan2(dir.x, dir.z) + UnityEngine.Random.Range(-spread, spread) / Mathf.Max(60, far); var p = new Vector2(s.x + Mathf.Sin(a) * far, s.z + Mathf.Cos(a) * far); if (p.magnitude > 125) return; v.Fx.Glitter(Ground.On(p, UnityEngine.Random.Range(.5f, 3)), UnityEngine.Random.value < .6f ? Fx.Gold : UnityEngine.Random.value < .5f ? Fx.Rose : Fx.Mint, 9, 3.4f); }

        /// <summary>Coalby's whistle, as loud as it gets: rings of steam that set off for the north.</summary>
        void BigToot() { v.Hero.Rig.Toot(); v.Sound.Play("toot_big", .95f); var at = v.Hero.Rig.Chimney; v.Fx.SteamAt(at + Vector3.up * .3f, 14, .9f, Vector3.up * 3 + Vector3.forward * 2); v.Fx.Shell(v.Hero.Chest, 13, new Color(1.2f, .95f, .5f, .6f), .9f, 3); v.Eye.Jolt(.25f); for (int i = 0; i < 3; i++) Light(2, at, .1f, new Color(1.9f, 1.25f, .5f, 0)).rotation = Quaternion.Euler(90, 0, 0); }
        /// <summary>The three rings on their way, k = 0..1. They grow, and they leave a little steam.</summary>
        void Travel(Vector3 from, Vector3 to, float k) { for (int i = 0; i < lights.Count && i < 3; i++) { float q = k - i * .045f; var p = Arc(from, to, q); var t = lights[i]; t.position = p; t.rotation = Quaternion.LookRotation(Arc(from, to, q + .02f) - p) * Quaternion.Euler(90, 0, 0); float r = Mathf.Lerp(1.2f, 11, Mathf.Clamp01(q)); t.localScale = new Vector3(r, 1, r); v.Fx.Colour(t, new Color(1.9f, 1.25f, .5f, Mathf.Clamp01(q * 14) * Mathf.Clamp01((1 - q) * 9))); if (q > 0 && UnityEngine.Random.value < dt * 16) v.Fx.Puff(p + UnityEngine.Random.insideUnitSphere * r, Fx.Steam, 1, .6f, 1.3f, 1.2f); } }

        // ---- the beginning -----------------------------------------------------------------------------

        /// <summary>The first seconds of a new game.</summary>
        public void Begin() => Run(Opening(), () => { v.Look.Clear = 0; v.Eye.Snap(v.Hero.Chest + Vector3.up * .95f, 0, 10); });
        IEnumerator Opening()
        {
            Place(v.HomeSpot, 0); Cut(By(-.55f, -.30f, 3.3f), By(0, .06f, 0), 46); film.Say("The Sun has overslept. Again.");
            for (T = 0; T < 3.5f; T += dt) { float k = T / 3.5f; v.Look.Clear = .9f; Shot(By(Mathf.Lerp(-.55f, -.35f, k), -.30f, Mathf.Lerp(3.3f, 2.9f, k)), By(0, .06f, 0), 46); if (At(.3f)) v.Sound.Play("sun_snore", .6f); yield return null; }
            film.Say("This time the whole valley froze solid."); Cut(new Vector3(24, 34, -78), new Vector3(0, 2, 26), 50);
            for (T = 0; T < 3.5f; T += dt) { float k = T / 3.5f; v.Look.Clear = .62f; Shot(new Vector3(Mathf.Lerp(24, 16, k), Mathf.Lerp(34, 25, k), Mathf.Lerp(-78, -62, k)), new Vector3(0, 2, 26), 50); yield return null; }
            film.Say("Only one small stove is still warm."); var h = v.Hero.Chest; Face(180); Cut(h + new Vector3(1.9f, .55f, -5.4f), h + new Vector3(0, .25f, 0), 40);
            for (T = 0; T < 3.2f; T += dt) { float k = Ease.InOut(T / 3.2f); v.Look.Clear = Mathf.Lerp(.3f, 0, k); Shot(h + new Vector3(Mathf.Lerp(1.9f, .9f, k), Mathf.Lerp(.55f, .40f, k), Mathf.Lerp(-5.4f, -4.5f, k)), h + new Vector3(0, .25f, 0), 40); if (At(1.1f)) { v.Hero.Rig.Hop(1.1f); v.Sound.Play("helper_hop", .5f, .8f); } if (At(1.7f)) { v.Hero.Rig.Puff(); v.Sound.Play("toot", .45f); v.Fx.SteamAt(v.Hero.Rig.Chimney + Vector3.up * .3f, 6, .5f, Vector3.up * 2); } yield return null; }
            Face(0);
        }

        // ---- the Sun opens an eye ----------------------------------------------------------------------

        public void Signal() { int n = S.signals; Run(Meeting(n), () => { S.signals = n + 1; v.Wild.Awake = Asleep(n + 1); v.Look.Clear = 0; v.Look.Dawn = v.Look.Glow = default; G.Touch(); v.Keep(); v.Sound.Play("rank_up", .7f); v.UI.Banner(n == 0 ? "One eye open" : "Both eyes open", n == 0 ? "The quilt has room for a new border" : "One more border, and it is the last"); }); }
        /// <summary>How far awake the Sun is after so many toots.</summary>
        public static float Asleep(int signals) => signals <= 0 ? 0 : signals == 1 ? .3f : .6f;

        IEnumerator Meeting(int n)
        {
            Stand();
            for (T = 0; T < 1.9f; T += dt) { if (At(.7f)) BigToot(); Beside(T / 1.9f); if (T > .7f) Travel(v.Hero.Rig.Chimney, Nose, Ease.InCubic((T - .7f) / 1.2f) * .06f); v.Look.Clear = Mathf.Clamp01(T) * .6f; yield return null; }
            foreach (var f in Fly(v.Hero.Rig.Chimney, 2.5f, .75f)) yield return f;
            foreach (var l in lights) v.Fx.Done(l); lights.Clear(); Cut(By(.34f, .56f, 3.0f), By(.05f, .10f, 0), 42); v.Fx.Glitter(Nose, Fx.Gold, 40, SunR * .5f); v.Sound.Play("good", .5f);
            for (T = 0; T < 5.0f; T += dt)
            {
                Shot(By(.34f, .56f, 3.0f - .4f * Ease.InOut(T / 5)), By(.05f, .10f, 0), 42); v.Look.Clear = .9f; if (At(.5f)) v.Wild.Sun.Yawn(); if (At(3.4f)) { v.Wild.Sun.Wink(); v.Sound.Play("seed_pick", .6f, .7f); film.Say(n == 0 ? "“Five more minutes.”" : "“All right, all right. Nearly up.”"); }
                if (T > 1.7f) v.Wild.Awake = Asleep(n + 1); if (T > 2.2f) v.Look.Flash = Mathf.Max(v.Look.Flash, .30f * Ease.Smooth(2.2f, 3.2f, T)); yield return null;
            }
            film.Say(null); var back = new Vector3(stage.x + 2, Mathf.Max(30, stage.y + 14), stage.z - 66); var mid = new Vector3(10, 17, 40); Cut(back, mid, 52); v.Sound.Play("sun_burst", .6f, .7f);
            for (T = 0; T < 2.5f; T += dt) { float k = T / 2.5f, far = Mathf.Lerp(Reach(150), Reach(-70), k); v.Look.Clear = .62f; Shot(back + new Vector3(0, -4 * k, 6 * k), mid + Vector3.back * (14 * k), 52); Front(far, .72f * (1 - k * .5f), 1.9f, 30, false); Sparkle(far, Vector3.zero, 70, 40); yield return null; }
            v.Look.Glow = default; v.Look.Clear = .5f; Stand(); var (near, _) = Over(1); Face(Mathf.Atan2(near.x - stage.x, near.z - stage.z) * Mathf.Rad2Deg); v.Hero.Rig.Cheer = 1; var h = v.Hero.Chest; near = h + (near - h) * .8f; Cut(near, h + Vector3.up * .5f, 46); v.Fx.Glitter(h + Vector3.up, Fx.Gold, 30, 4);
            for (T = 0; T < 1.7f; T += dt) { v.Look.Clear = Mathf.Max(0, .5f - T); if (At(.1f) || At(.8f)) v.Hero.Rig.Hop(1.2f); if (T < .1f) Stay(); Shot(near + Vector3.up * (T * .12f), h + Vector3.up * .5f, 46); yield return null; }
        }

        Vector3 Nose => By(0, -.07f, .42f);
        /// <summary>Behind the rings, over the roofs and the glacier.</summary>
        IEnumerable Fly(Vector3 from, float seconds, float clear)
        {
            var to = Nose; v.Sound.Play("flop_fall", .35f, .6f); bool first = true;
            for (T = 0; T < seconds; T += dt) { float k = Ease.InOut(T / seconds * .94f + .06f); var p = Arc(from, to, k); Travel(from, to, k); var at = Arc(from, to, k - .13f) + new Vector3(5, 6.5f, -11); if (first) { Cut(at, p, 56); first = false; } else Shot(Above(at), p, 56); v.Look.Clear = clear; yield return null; }
        }

        // ---- the end -----------------------------------------------------------------------------------

        /// <summary>The morning. tooted: Coalby stands on the Sunstalk; otherwise it is the hearth that calls (the Long Night).</summary>
        public void Wake(bool tooted) { Run(Morning(tooted), Settle, Party()); v.Music.Set(""); }

        IEnumerator Morning(bool tooted)
        {
            float hush = v.Look.Hush, dark = v.Night.Dark; v.Flora.Far = Mathf.Max(v.Flora.Far, v.Detail == Valley.Level.Low ? 50 : 90);
            if (tooted)
            {
                Stand();
                for (T = 0; T < 2.9f; T += dt) { Beside(T / 2.9f); v.Look.Hush = Mathf.Max(hush, Ease.InOut(T)); if (At(.5f)) { v.Hero.Rig.Puff(); v.Sound.Play("jump", .3f, .7f); } if (At(1.3f)) BigToot(); if (At(1.9f)) v.Sound.Play("kettle_whistle", .5f); if (T > 1.3f) Travel(v.Hero.Rig.Chimney, Nose, Ease.InCubic((T - 1.3f) / 1.6f) * .07f); yield return null; }
                foreach (var f in Fly(v.Hero.Rig.Chimney, 2.7f, .6f)) { v.Look.Hush = 1; yield return f; }
            }
            else
            {
                // twelve nights of fuel: the fire reaches up until somebody notices
                var fire = Ground.On(Vector2.zero, 1.2f); var pillar = Light(3, fire, 2.2f, new Color(2.6f, 1.2f, .35f, 0)); v.Sound.Play("backdraft", .8f, .7f); Cut(new Vector3(6, 2.2f, -10.5f), fire + Vector3.up * 3, 54); var glow = Light(3, fire, 4, new Color(2.2f, .8f, .25f, 0));
                for (T = 0; T < 3.6f; T += dt) { float k = T / 3.6f; float up = 6 + 150 * Ease.InCubic(k), wide = .7f + k * .5f + .06f * Mathf.Sin(T * 21); pillar.localScale = new Vector3(wide, up, wide); v.Fx.Colour(pillar, new Color(2.6f, 1.2f, .35f, Mathf.Clamp01(T * 1.5f))); wide *= 2.1f; glow.localScale = new Vector3(wide, up * .9f, wide); v.Fx.Colour(glow, new Color(2.2f, .8f, .25f, .45f * Mathf.Clamp01(T))); Shot(new Vector3(6 + k * .6f, 2.2f + k * .6f, -10.5f - k * 1.6f), fire + Vector3.up * Mathf.Lerp(2.5f, 9, Ease.InOut(k)), 54); v.Village.HearthPower = 1 + k; v.Fx.Embers(fire + Vector3.up * 2, 2, 5); if (At(1.2f)) film.Say("Twelve nights, and there is still a light on in Dapplebrook."); v.Night.Dark = Mathf.Lerp(dark, .55f, k); v.Look.Hush = Mathf.Max(hush, k); yield return null; }
                film.Say(null);
            }

            // from here on the shots follow the bars of the music
            foreach (var l in lights) v.Fx.Done(l); lights.Clear(); v.Music.Set("ending"); float was = v.Wild.Awake; dark = v.Night.Dark; T = 0; Cut(By(-.12f, .54f, 2.9f), By(0, .10f, 0), 42); v.Fx.Glitter(Nose, Fx.Gold, 46, SunR * .5f);
            for (; T < 6.3f; T += dt) { Shot(By(-.12f, .54f, Mathf.Lerp(2.9f, 2.4f, Ease.InOut(T / 6.3f))), By(0, .10f, 0), 42); v.Look.Clear = .9f; v.Look.Hush = v.ThawShown = 1; v.Night.Dark = Mathf.MoveTowards(v.Night.Dark, 0, dt * .2f); if (At(.8f)) film.Say("“Is it morning already?”"); if (At(2.6f)) { v.Wild.Sun.Yawn(); film.Say(null); } if (T > 3.6f) v.Wild.Awake = Mathf.Max(was, .79f); v.Look.Flash = Mathf.Max(v.Look.Flash, .35f * Ease.Smooth(4.6f, 6.3f, T)); yield return null; }

            // up he comes, the cap goes, and there is the light
            v.Sound.Play("sun_burst", .8f, .8f); v.Look.Flash = 1; v.Eye.Jolt(.5f); v.Fx.Shell(bed, SunR * 5, new Color(2.4f, 1.5f, .6f, 1), 2.2f, 2.2f, SunR); Cut(By(-1.1f, -.78f, 3.9f), By(0, .4f, 0), 54);
            for (; T < 9.5f; T += dt) { float k = (T - 6.3f) / 3.2f; v.Wild.Awake = Mathf.Lerp(.86f, 1, k * 1.35f); var s = Sun; Shot(By(-1.1f, -.78f + k * .06f, 3.9f + Ease.OutCubic(k) * .5f), Vector3.Lerp(bed, s, .72f) + Vector3.up * SunR * .30f, 54); v.Look.Hush = Mathf.Lerp(1, 0, Ease.InOut(k * 1.2f)); v.Look.Clear = .9f; v.ThawShown = 1; v.Look.Flash = Mathf.Max(v.Look.Flash, .45f * (1 - k)); if (UnityEngine.Random.value < dt * 22) v.Fx.Dots(s + UnityEngine.Random.onUnitSphere * SunR * 1.3f, Fx.Gold, 4, SunR * .4f, SunR * .05f, 1.6f, -bed.Flat().normalized * SunR * .3f); yield return null; }

            // over the valley: a wall of light comes south, and everything it touches gets up
            v.Look.Hush = 0; Cut(new Vector3(-32, 36, -70), new Vector3(16, 26, 52), 58); float a = Reach(168); v.Wild.Sun.Wave();
            for (; T < 15; T += dt) { float k = (T - 9.5f) / 5.5f; float far = Mathf.Lerp(a, Reach(34), k); Shot(new Vector3(-32 + 8 * k, 36 - 4 * k, -70 + 12 * k), new Vector3(16, 26 - 10 * k, 52), 58); v.Look.Clear = .8f; Sweep(far, .92f); Sparkle(far, new Vector3(0, 0, 40), 90, 34); yield return null; }

            // in the lane by the cottages, down in the grass
            var lane = Ground.On(new Vector2(15.5f, 8.5f), .85f); var house = Ground.On(new Vector2(33.5f, 24), 3.1f); Cut(lane, house, 54); float start = Reach(52), stop = Reach(4);
            for (; T < 20.3f; T += dt) { float k = (T - 15) / 5.3f, far = Mathf.Lerp(start, stop, k); Shot(lane + new Vector3(-1.6f * k, .5f * k, -1.2f * k), house + Vector3.up * (.6f * k), 54); v.Look.Clear = .3f; Sweep(far, .88f); Sparkle(far, lane, 22, 40); if (At(17.3f)) { v.Sound.Play("neighbour_free", .5f); v.Look.Flare(house + new Vector3(-2, .5f, -4), 13, new Color(1, .62f, .25f), 3, 2.6f); v.Fx.Glitter(house + new Vector3(-1.5f, 1.5f, -4), Fx.Gold, 40, 5); } yield return null; }

            // and on to the south
            start = stop; stop = Reach(-135); var fly = new Vector3(20, 25, 24);
            for (bool first = true; T < 25.6f; T += dt) { float k = (T - 20.3f) / 5.3f, far = Mathf.Lerp(start, stop, k); var p = fly + new Vector3(-16 * k, -6 * k, -44 * k); var look = new Vector3(Mathf.Lerp(8, -4, k), 1, Mathf.Lerp(-26, -84, k)); if (first) { Cut(p, look, 58); first = false; } else Shot(Above(p), look, 58); v.Look.Clear = .75f; Sweep(far, .9f * (1 - k * .5f)); Sparkle(far, new Vector3(0, 0, -50), 70, 34); yield return null; }
        }

        /// <summary>The radius at which the front stands at this z in the middle of the valley.</summary>
        float Reach(float z) => new Vector2(Sun.x, Sun.z - z).magnitude;
        void Sweep(float far, float dark)
        {
            Front(far, dark, 1.5f, 17, true); v.ThawShown = 1; v.Spring = Mathf.Lerp(Guide.Held, .99f, (T - 9.5f) / 14); var s = new Vector2(Sun.x, Sun.z);
            // in the Long Night there is still ice about: winter gives up heap by heap
            for (int h = 0; h < Plan.Heaps.Count; h++) if (v.Ice.HeapLeft[h] > 0 && (Plan.Heaps[h].At - s).magnitude < far) Burst(h);
        }
        void Burst(int h) { var q = Plan.Heaps[h]; v.Ice.ClearHeap(h); var p = Ground.On(q.At, q.H * .35f); v.Fx.Puff(p, Fx.SnowC, 26, 5, q.R * .55f, 1.6f, Vector3.up * 2); v.Fx.Shards(p, q.R * .6f, q.Kind, 60, 9, Vector3.up * 5); v.Fx.Ring(Ground.On(q.At), q.R * 1.8f, new Color(1.6f, 1.3f, .6f, .8f), 1.1f); v.Sound.At("avalanche", p, .5f, 1.1f, 160); }

        /// <summary>Everything the morning leaves behind, also when nobody watched it.</summary>
        void Settle()
        {
            for (int h = 0; h < Plan.Heaps.Count; h++) if (v.Ice.HeapLeft[h] > 0) v.Ice.ClearHeap(h); bool first = !App.Me.Profile.cleared; S.signals = Mathf.Max(S.signals, 2); Record(); S.finished = true; S.tips |= Owed; v.Wild.Awake = 1; v.Look.Hush = v.Look.Clear = 0; v.Look.Dawn = v.Look.Glow = default; v.Night.Dark = 0; v.Spring = 1; v.Thaw = v.ThawShown = 1; v.Ground.Front = default; v.Ground.Hurry = v.Ground.Open = 1; v.Ground.Aim(v.Ice.HeapGone, 1, v.HomeRadius); v.Ground.Snap(); v.Scenery.Snap(); if (v.OnStalk) v.Hero.Put(v.HomeSpot, 180); v.Keep(); Store.Write("profile", App.Me.Profile); opened = first;
        }
        bool opened;

        void Record()
        {
            var p = App.Me.Profile; var t = S.tally; if (S.finishSeconds <= 0 || S.mode != Mode.HighSummer) S.finishSeconds = S.seconds; double s = S.finishSeconds; static double Best(double old, double now) => old <= 0 ? now : Math.Min(old, now);
            if (S.mode == Mode.Cosy) { best = p.bestCosy > 0 && s < p.bestCosy; p.bestCosy = Best(p.bestCosy, s); } else if (S.mode == Mode.HighSummer) { best = p.bestSummer <= 0 || s < p.bestSummer; if (best) Array.Copy(S.splits, p.bestSplits, 3); p.bestSummer = Best(p.bestSummer, s); p.summerCleared = true; } else { p.nightCleared = true; p.bestNight = Math.Max(p.bestNight, s); } p.cleared = true;
            App.Me.Badge("cleared"); if (S.mode == Mode.Cosy) { if (s < 80 * 60) App.Me.Badge("early"); if (t.frozen == 0) App.Me.Badge("warm"); } else if (S.mode == Mode.HighSummer) { App.Me.Badge("summer"); if (s < 12 * 60) App.Me.Badge("summerfast"); } else App.Me.Badge("night");
        }
        bool best;

        string[] Story()
        {
            var t = S.tally; var o = new List<string>(); int asleep = 0; foreach (var f in S.neighbours) if (!f) asleep++; string N(long n, string one, string many) => n == 1 ? "one " + one : More.Short(n) + " " + many;
            o.Add(S.mode == Mode.LongNight ? "The Sun says he saw the light and got curious." : "The Sun says he was only resting his eyes.");
            o.Add(S.mode == Mode.HighSummer ? (best ? $"{More.Clock(S.finishSeconds)}. Nobody has ever been faster, as far as you know." : $"{More.Clock(S.finishSeconds)}. Your best is {More.Clock(App.Me.Profile.bestSummer)}.") : S.mode == Mode.LongNight ? $"Night {Mathf.Min(S.night + 1, Night.Nights)}, after {More.Clock(S.finishSeconds)}." : $"It took {More.Clock(S.finishSeconds)}, {N(t.blocks, "block", "blocks")} of ice and {N(t.punches, "punch", "punches")}." + (best ? " Your quickest yet." : ""));
            o.Add($"{N(t.puffs, "puff", "puffs")} boiled, {N(t.seeds, "sunseed", "sunseeds")} grown, {N(t.hugs, "hug", "hugs")} given."); o.Add(t.frozen == 0 ? "You never froze once. Not even a bit." : t.frozen == 1 ? "You froze once. It happens to the best stoves." : $"You froze {t.frozen} times. Nobody was counting.");
            if (asleep > 0) o.Add(asleep == 1 ? "One neighbour slept through all of it. Go and wake them." : $"{asleep} neighbours slept through all of it. Go and wake them."); if (opened && S.mode == Mode.Cosy) o.Add("Two new seasons are open on the title page."); return o.ToArray();
        }

        // where the dance starts in the music, and its beats a minute
        const float Waltz = 25.6f, Tempo = 98;
        /// <summary>A dance round the hearth, for as long as the credits take.</summary>
        IEnumerator Party()
        {
            v.Music.Set("ending"); if (Mathf.Abs(v.Music.At("ending") - Waltz) > .4f) v.Music.Seek("ending", Waltz); v.Wild.Tempo = Tempo; v.Wild.Dance(true); v.Wild.Beat = Mathf.Max(0, v.Music.At("ending") - Waltz) * Tempo / 60; Place(Ground.On(new Vector2(5.4f, -5.0f), .1f), 180); v.Hero.Rig.Cheer = 1; v.Village.Stalk.Open = 1; bool done = false, asked = false; beat = -1; var h = Ground.On(Vector2.zero, 0);
            for (T = 0; !done; T += dt)
            {
                float near = Ease.InOut((T - 9) / 9), a = -.24f - .03f * (1 - Mathf.Cos(T * .12f)), r = Mathf.Lerp(12.4f, 29, near), up = Mathf.Lerp(2.5f, 9.5f, near); var at = h + new Vector3(Mathf.Sin(a) * r, up, -Mathf.Cos(a) * r); var to = h + Vector3.up * Mathf.Lerp(4.3f, 12.4f, near); float wide = Mathf.Lerp(58, 60, near); if (T == 0) Cut(at, to, wide); else Shot(at, to, wide);
                int now = Mathf.FloorToInt(v.Wild.Beat); if (now != beat) { beat = now; v.Crew.Cheer(1); v.Hero.Rig.Hop(1.1f); v.Hero.Speed = Vector3.up * 4.4f; v.Hero.Ground_ = false; } Face(v.Hero.Facing + dt * 130); if (UnityEngine.Random.value < dt * (T < 9 ? 2.6f : .8f)) Fire(); if (!asked && T > 5.8f) { asked = true; v.UI.Menus.Ending(S.mode == Mode.LongNight ? "The night is over" : S.mode == Mode.HighSummer ? best ? "Summer, in record time" : "Summer, in good time" : "Summer at last", Story(), () => done = true); } yield return null;
            }
            S.tips &= ~Owed; v.Keep(); v.Wild.Dance(false); v.Village.Stalk.Open = 0; v.Hero.Rig.Cheer = 0; v.Eye.Snap(v.Hero.Chest + Vector3.up * .95f, 0, 14); v.UI.Say("The valley is yours. Take your time.", 4);
        }

        static readonly Color[] Petals = { new Color(1, .30f, .48f, .95f), new Color(1, .72f, .12f, .95f), new Color(.20f, .80f, .62f, .95f), new Color(1, .45f, .14f, .95f), new Color(.62f, .42f, 1, .95f), new Color(1, .95f, .88f, .95f) };
        /// <summary>Seeds that shoot up behind the dancers and burst into petals.</summary>
        void Fire() { var c = v.Eye.T; var q = c.position + c.forward.Flat().normalized * UnityEngine.Random.Range(30f, 52f) + c.right.Flat().normalized * UnityEngine.Random.Range(-25f, 25f); rockets.Add((T + UnityEngine.Random.Range(.8f, 1.1f), UnityEngine.Random.Range(8f, 14f), Ground.On(new Vector2(q.x, q.z), 1), Petals[UnityEngine.Random.Range(0, Petals.Length)])); v.Sound.Play("jump", .22f, 1.5f); }
        void Rocket(int i)
        {
            var (when, up, p, c) = rockets[i]; float left = Mathf.Max(0, when - T); var now = p + Vector3.up * (up * (1 - left * left)); if (left > 0) { v.Fx.Dots(now, Fx.Gold, 1, .6f, .7f, .5f); return; } rockets.RemoveAt(i);
            v.Fx.Puff(now, c, 44, 10.5f, 1.15f, 2.2f, Vector3.down * .8f); v.Fx.Puff(now, Color.Lerp(c, Color.white, .6f), 12, 5, .7f, 1.7f, Vector3.down * .5f); v.Fx.Dots(now, Fx.Gold, 26, 11, .8f, 1.4f); v.Fx.Star(now, Fx.Gold, 9, .2f); v.Look.Flare(now, 34, c, 1, .5f); v.Sound.Play("popcorn", .4f);
        }

        // ---- the bad end of the Long Night -------------------------------------------------------------

        /// <summary>The hearth went out, or Coalby froze out there.</summary>
        public void Lost(bool froze) { v.Music.Set(""); Run(Out(froze), null, Dark_(froze)); }
        IEnumerator Out(bool froze)
        {
            float dark = v.Night.Dark; var fire = Ground.On(Vector2.zero, 1.3f); if (froze) { var h = v.Hero.Chest; for (T = 0; T < 2.4f; T += dt) { Shot(h + new Vector3(1.6f, 1.2f + T * .5f, -5 - T * .8f), h, 42); v.Night.Dark = Mathf.Lerp(dark, 1, T / 2); yield return null; } }
            film.Say(froze ? "No dandelion came this time." : "The last log gives up with a sigh."); Cut(new Vector3(3.4f, 2.5f, -9.4f), fire, 44); float power = v.Village.HearthPower;
            for (T = 0; T < 4.4f; T += dt) { Shot(new Vector3(3.4f, 2.5f + T * .35f, -9.4f - T * .55f), fire, 44); v.Village.HearthPower = power * (1 - Ease.Smooth(.3f, 2.2f, T)); v.Village.Hearth.Paint("_Glow", 1 - .95f * Ease.Smooth(1.2f, 2.6f, T)); v.Night.Dark = Mathf.Max(v.Night.Dark, Ease.InOut(T / 2)); v.Look.Frost = Mathf.Lerp(v.Look.Frost, .7f * Ease.Smooth(2, 4, T), .5f); if (At(1.9f)) { v.Sound.Play("fire_out", 1); v.Fx.Puff(fire, Fx.Steam, 14, 1, 1.1f, 2.4f, Vector3.up * 1.4f); } if (At(2.8f)) v.Sound.Play("bell_night", .6f, .8f); yield return null; }
        }
        IEnumerator Dark_(bool froze)
        {
            var t = S.tally; var p = App.Me.Profile; bool far = S.seconds > p.bestNight, done = false; if (far) p.bestNight = S.seconds; var lines = new[] { (froze ? "Nobody was left to feed it. " : "") + (S.night == 0 ? "Not one night. Winter is almost embarrassed for you." : $"You kept the fire going for {(S.night == 1 ? "one night" : S.night + " nights")} of {Night.Nights}." + (far && S.night > 1 ? " Longer than ever." : "")), $"{Mathf.FloorToInt(v.Ice.Whole * 100)}% of the valley was free, after {More.Clock(S.seconds)}.", $"{More.Short(t.seeds)} sunseeds grown. Most of them burned rather well.", "It was only a bad dream. Coalby wakes up by a warm fire." };
            App.Me.Forget(S.mode); v.UI.Menus.Ending("The hearth went out", lines, () => done = true); for (T = 0; !done; T += dt) { v.Village.HearthPower = 0; v.Night.Dark = 1; float a = .36f + T * .03f; Shot(new Vector3(Mathf.Sin(a) * 13, 4.6f, -Mathf.Cos(a) * 13), new Vector3(0, 1.4f, 0), 46); yield return null; }
            App.Me.Lose();
        }
    }
}
