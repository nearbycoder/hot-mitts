using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UIElements;

namespace HotMitts
{
    /// <summary>What the camera does behind the title: it drifts around the hearth while Coalby warms his mitts there.</summary>
    public class TitleView
    {
        readonly Valley v; bool on, parked, walking; float angle, time, stand, turn, fun = 5; Vector3 home; float homeYaw, speed;
        // from the south the Kettle and the Sunstalk both look at you, and the Glacier stands behind them
        const float South = 171, Swing = 17;
        public TitleView(Valley v) { this.v = v; }
        /// <summary>Is the place where Coalby goes on close enough to fly there?</summary>
        public bool Near => !parked || home.Flat().magnitude < 34;

        /// <summary>at once: no flight from where the camera is now.</summary>
        public void Begin(bool atOnce)
        {
            on = true; time = 0; Place(); stand = Spot; turn = stand + 150; if (!parked) { parked = true; home = v.Hero.Feet; homeYaw = v.Hero.Facing; } v.Hero.Body.enabled = false; var r = v.Hero.Rig; r.Plump = 1 + .13f * v.G.Level(P.Stuffing); r.Golden = v.G.Has(P.GoldenMitts); r.Load = v.G.S.chips / (float)v.G.BasketRoom; r.Net = v.G.S.puffs / (float)v.G.NetRoom; Put(); v.Eye.Borrowed = true; if (atOnce) v.Eye.T.SetPositionAndRotation(v.Eye.SceneAt, Quaternion.LookRotation(v.Eye.SceneLook - v.Eye.SceneAt));
        }
        /// <summary>Gives the camera back and puts Coalby where he was.</summary>
        public void End() { if (!on) return; on = false; v.Eye.Borrowed = false; if (parked) v.Hero.Put(home, homeYaw); parked = false; v.Eye.Yaw = homeYaw; }

        /// <summary>A slow swing around the hearth, a little nearer, a little further, up and down. The fire stands in the middle of what the menu leaves free.</summary>
        void Place()
        {
            angle = South + Swing * Mathf.Sin(time * .05f - .5f); float far = 14.1f - (angle - South) * .085f + .6f * Mathf.Sin(time * .071f), y = Ground.At(0, 0), fov = 56, wide = Mathf.Tan(fov * .5f * Mathf.Deg2Rad) * v.Eye.Cam.aspect, middle = .5f + 277 / (900 * v.Eye.Cam.aspect); var at = Quaternion.Euler(0, angle, 0) * Vector3.forward * far; at.y = y + 3.5f + .55f * Mathf.Sin(time * .057f + 1);
            var dir = new Vector3(0, y + 2.75f, 0) - at; float off = Mathf.Atan((middle * 2 - 1) * wide) * Mathf.Rad2Deg; v.Eye.SceneAt = at; v.Eye.SceneLook = at + Quaternion.Euler(0, -off, 0) * dir; v.Eye.SceneFov = fov;
        }

        // he keeps to the side of the fire that the camera sees
        float Spot => angle + 44;
        void Put() { var p = Quaternion.Euler(0, stand, 0) * Vector3.forward * 3.5f; p.y = Ground.At(p.x, p.z) + .04f; v.Hero.transform.SetPositionAndRotation(p, Quaternion.Euler(0, turn, 0)); }

        public void Tick(float dt)
        {
            if (!on || v.Playing) return; time += dt * (v.UI.LessMotion ? .4f : 1); Place(); v.Eye.Want = 7.4f;
            float off = Mathf.DeltaAngle(stand, Spot); if (Mathf.Abs(off) > 26) walking = true; else if (Mathf.Abs(off) < 3) walking = false; speed = Mathf.MoveTowards(speed, walking ? 1.9f : 0, dt * 5); stand += Mathf.Sign(off) * speed / 3.5f * Mathf.Rad2Deg * dt;
            // walking he looks ahead, standing he looks half at the fire and half at you
            var to = v.Eye.T.position - v.Hero.Feet; float cam = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, fire = stand + 180, want = walking ? stand + Mathf.Sign(off) * 90 : Mathf.LerpAngle(fire, cam, .5f + .32f * Mathf.Sin(time * .37f)); turn = Mathf.LerpAngle(turn, want, Ease.Towards(3.2f, dt)); Put();
            var rig = v.Hero.Rig; if (!walking && Mathf.Sin(time * .31f + 1) > -.35f) rig.LookAt(new Vector2(Mathf.Clamp(Mathf.DeltaAngle(turn, cam) / 45, -1, 1), .25f)); fun -= dt; if (fun < 0 && !walking) { fun = UnityEngine.Random.Range(7f, 13f); if (UnityEngine.Random.value < .5f) { rig.Toot(); v.Fx.SteamAt(rig.Chimney, 4, .35f, Vector3.up * 1.4f); } else { rig.Hop(1.1f); rig.Cheer = 1; } } if (rig.Cheer > 0) rig.Cheer = Mathf.Max(0, rig.Cheer - dt * .8f); rig.Tick(Vector3.forward * (speed / 6.6f), speed, 6.6f, true, 0, 0, dt); rig.Skin();
        }
    }

    /// <summary>HOT MITTS in letters like fat oven mitts. Uses the picture "logo" as soon as there is one.</summary>
    public class Logo : VisualElement
    {
        readonly List<VisualElement> letters = new List<VisualElement>(); float time; VisualElement picture;
        public Logo(float size)
        {
            pickingMode = PickingMode.Ignore; if (Kit.HasIcon("logo")) { Add(picture = Kit.Icon("logo", 10).Size(size * 4.1f, size * 2.05f)); return; }
            void Word(string text, float big, Color[] colours, float left, float gap) { var row = Kit.Row().Gap(left, gap); row.style.alignItems = Align.FlexEnd; for (int i = 0; i < text.Length; i++) { var k = colours[i % colours.Length]; string c = text[i].ToString(); var box = Kit.Box(); var deep = Kit.Text(c, big, Kit.Dark(k, .55f), true, big * .10f, Kit.Night).At(0, big * .075f); box.Add(deep); box.Add(Kit.Text(c, big, k, true, big * .045f, Kit.Cream)); row.Add(box.Gap(0, 0, -big * .02f)); box.style.transformOrigin = new TransformOrigin(Length.Percent(50), Length.Percent(80)); letters.Add(box); } Add(row); }
            Word("HOT", size, new[] { Kit.Honey, Kit.Orange, More.Hex("ff6a3c") }, 0, 0); Word("MITTS", size, new[] { Kit.Red }, 0, -size * .36f);
        }
        public void Tick(float dt, bool calm)
        {
            time += dt; if (picture != null) { picture.style.rotate = new Rotate(Mathf.Sin(time * 1.1f) * (calm ? .3f : 1.4f)); return; } float k = calm ? .3f : 1;
            for (int i = 0; i < letters.Count; i++) { float a = time * 1.9f - i * .55f; letters[i].style.rotate = new Rotate((Mathf.Sin(a) * 4 + (i % 2 == 0 ? -3 : 3)) * k); letters[i].style.translate = new Translate(0, Mathf.Sin(a * 1.31f + 1) * 5 * k); }
        }
    }

    /// <summary>The title. The valley of the last game goes on behind it.</summary>
    public class TitlePage : Page
    {
        // a browser lets no sound out before the first click
        public static bool Knocked = Application.platform != RuntimePlatform.WebGLPlayer;
        VisualElement column, shadow, door, sign; Logo logo; readonly List<VisualElement> slides = new List<VisualElement>(); float time; Label ask;
        public override float Shade => 0; public override bool Root => true;

        public override void Lay()
        {
            shadow = Bits.Dusk(More.Hex("17103d").Alpha(.76f)).At(0, 0, null, 0); shadow.style.width = 900; Add(shadow);
            column = Kit.Column().At(64 + Menus.Edge().x, 0); column.style.width = 470; column.style.justifyContent = Justify.Center; Add(column); RegisterCallback<GeometryChangedEvent>(_ => { float k = Mathf.Min(1, layout.height / 890), h = layout.height / k; column.style.top = (layout.height - h) / 2; column.style.height = h; column.style.transformOrigin = new TransformOrigin(0, Length.Percent(50)); column.style.scale = new Scale(new Vector3(k, k, 1)); });
            column.Add(logo = new Logo(148)); var line = Kit.Text("The sun overslept. The stove did not.", 23, Kit.Cream, false, 1, Kit.Night).Gap(8, 2, 0, 22); column.Add(line); slides.Add(logo); slides.Add(line);
            var s = App.Latest(); float h = Menus.Thumbs ? 92 : 76;
            if (s != null) { var m = s.mode; First = Line(Button("u_play", "Continue", Modes.Name(m) + " · " + Mathf.FloorToInt(s.thaw * 100 + .01f) + "% thawed · " + Menus.Span(s.seconds) + "\n" + When(s.when), Kit.Orange, 124, () => Menus.Start(m, false), 40)); Line(Button("mitt", "New game", null, Kit.Teal, h, () => Menus.Push(new ModesPage()), 29)); }
            else { First = Line(Button("u_play", "Play", "Dapplebrook, deep winter", Kit.Orange, 112, () => Menus.Start(Mode.Cosy, false), 42)); Line(Button("m_summer", "Other ways to play", null, Kit.Teal, h, () => Menus.Push(new ModesPage()), 27)); }
            Line(Button("u_badge", "Badges", null, Kit.Plum, h, () => Menus.Push(new BadgesPage()), 25), Button("u_settings", "Settings", null, Kit.Blue, h, () => Menus.Push(new SettingsPage()), 25));
            bool quit = Application.platform != RuntimePlatform.WebGLPlayer && !App.Phone; var credits = Button("u_credits", "Credits", null, Kit.Brown, h, () => Menus.Push(new CreditsPage()), 25); if (quit) Line(credits, Button("u_quit", "Quit", null, More.Hex("5b5677"), h, App.Quit, 25)); else Line(credits);
            Add(sign = Kit.Text("Nearby Games · " + Application.version, 20, Kit.Cream.Alpha(.85f), false, 1, Kit.Night.Alpha(.6f)).At(null, null, 26 + Menus.Edge().y, 18)); In(.12f);
            if (Knocked) return; column.Show(false); shadow.Show(false); door = Kit.Column().Fill(); door.style.alignItems = Align.Center; door.style.justifyContent = Justify.SpaceBetween; door.Pad(0, 56); var big = new Logo(176); door.Add(big); door.Add(ask = Kit.Text(Menus.Thumbs ? "Tap to light the fire" : "Click to light the fire", 44, Kit.Cream, true, 3.4f, Kit.Night)); Add(door); door.Solid(); door.RegisterCallback<PointerUpEvent>(_ => Knock()); logo = big;
        }
        void Knock()
        {
            if (Knocked) return; Knocked = true; App.Music.Set(""); App.Music.Set("title"); App.Sound.Play("ui_ok", .6f); door.RemoveFromHierarchy(); column.Show(true); shadow.Show(true); logo = (Logo)slides[0]; In(0);
        }

        VisualElement Line(params Press[] inside) { var r = Kit.Row().Gap(0, 0, 0, 14); for (int i = 0; i < inside.Length; i++) { inside[i].style.flexGrow = 1; inside[i].style.flexBasis = 0; if (i > 0) inside[i].style.marginLeft = 14; r.Add(inside[i]); } column.Add(r); slides.Add(r); return inside[0]; }
        static Press Button(string icon, string text, string small, Color c, float h, Action tap, float size)
        {
            var b = new Press(c, tap, 22, 8); b.style.height = h; b.style.justifyContent = Justify.FlexStart; b.Pad(20, 0); b.Add(Kit.Icon(icon, h * (small != null ? .60f : .62f)).Gap(0, 0, 14)); var words = Kit.Column(Kit.Text(text, size, Color.white, true, 1.8f, Kit.Dark(c, .5f))); if (small != null) words.Add(Kit.Text(small, 20, Kit.Cream).Gap(1, 1)); b.Add(words); return b;
        }
        static string When(string s)
        {
            if (!DateTime.TryParseExact(s, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)) return "a while ago"; int days = (DateTime.Today - d.Date).Days; return days == 0 ? "today at " + d.ToString("H:mm", CultureInfo.InvariantCulture) : days == 1 ? "yesterday at " + d.ToString("H:mm", CultureInfo.InvariantCulture) : d.ToString(days < 300 ? "d MMMM" : "d MMMM yyyy", CultureInfo.InvariantCulture);
        }

        bool out_; float Dusk => Mathf.Lerp(1, .68f, V.Thaw);
        // the lines of the column slide in one after the other
        void In(float wait) { out_ = false; for (int i = 0; i < slides.Count; i++) { var e = slides[i]; float late = wait + i * .055f, all = late + .42f; e.Tween(all, k => { if (out_) return; float q = Mathf.Clamp01((k * all - late) / .42f); e.style.opacity = Mathf.Clamp01(q * 2); e.style.translate = new Translate(Calm ? 0 : Mathf.LerpUnclamped(-620, 0, Ease.OutBack(q, .9f)), 0); }); } shadow.Tween(.4f, k => { if (!out_) { shadow.style.opacity = k * Dusk; sign.style.opacity = k; } }); }
        public override void Cover(bool on) { if (!on) { In(0); return; } Leave(); }
        public override float Leave() { out_ = true; for (int i = 0; i < slides.Count; i++) { var e = slides[i]; e.Tween(.2f, k => { if (!out_) return; e.style.opacity = 1 - k * k; if (!Calm) e.style.translate = new Translate(-620 * Ease.InCubic(k), 0); }); } shadow.Tween(.2f, k => { if (out_) { shadow.style.opacity = (1 - k) * Dusk; sign.style.opacity = 1 - k; } }); return .22f; }

        public override void Tick(float dt)
        {
            time += dt; logo.Tick(dt, Calm); var e = Menus.Edge(); column.style.left = 64 + e.x; sign.style.right = 26 + e.y; if (Knocked) return; ask.style.opacity = .8f + .2f * Mathf.Sin(time * 3); var k = UnityEngine.InputSystem.Keyboard.current; var g = UnityEngine.InputSystem.Gamepad.current; if (k != null && k.anyKey.wasPressedThisFrame || g != null && g.buttonSouth.wasPressedThisFrame) Knock();
        }
    }

    public static class Modes
    {
        public static string Name(Mode m) => m switch { Mode.Cosy => "Cosy", Mode.HighSummer => "High Summer", _ => "The Long Night" };
        public static string Icon(Mode m) => m switch { Mode.Cosy => "m_cosy", Mode.HighSummer => "m_summer", _ => "m_night" };
        public static Color Colour(Mode m) => m switch { Mode.Cosy => Kit.Orange, Mode.HighSummer => Kit.Teal, _ => More.Hex("4a4796") };
    }

    /// <summary>Three ways to play, on three cloths.</summary>
    public class ModesPage : LinePage
    {
        public override void Lay() { Open(1124); for (int i = 0; i < 3; i++) Card((Mode)i, i); var back = BackButton(); Lay(back.At((1124 - 220) / 2f, 796).Size(220, Menus.Thumbs ? 88 : 72)); }

        void Card(Mode m, int i)
        {
            bool open = App.Allowed(m); var s = App.Read(m); double best = m == Mode.Cosy ? Profile.bestCosy : m == Mode.HighSummer ? Profile.bestSummer : Profile.bestNight; var colour = open ? Modes.Colour(m) : More.Hex("6f6b8c"); var c = Hang(colour, i * 386, 352, 700); c.Pad(28, 0); c.style.alignItems = Align.Center; c.style.paddingTop = 48; c.style.paddingBottom = 30;
            var pic = new Disc(176, Kit.Dark(colour, .30f), Kit.Honey.Alpha(.9f)); var sign = Kit.Icon(Modes.Icon(m), 136); pic.Add(sign); if (!open) { sign.style.unityBackgroundImageTintColor = new Color(.5f, .48f, .62f, .55f); pic.Add(Kit.Icon("u_lock", 76).At(null, null, -8, -8)); } c.Add(pic); c.Add(Head(Modes.Name(m), colour, 37).Gap(0, 16, 0, 8));
            c.Add(Kit.Text(m == Mode.Cosy ? "One frozen valley, two large mitts and all the time in the world." : m == Mode.HighSummer ? "Every patch and keepsake from the start. The only thing missing is time." : "One spare dandelion and a hungry hearth. Feed it for twelve nights, or winter keeps the valley.", 23, Kit.Cream).Middle().Wrap(296)); c.Add(Grow());
            if (!open) { c.Add(Kit.Text("Wake the Sun in Cosy, then this one is yours.", 22, Kit.Honey).Middle().Wrap(280)); return; }
            if (best > 0) c.Add(Fact("u_star", (m == Mode.LongNight ? "Longest: " : "Best: ") + More.Clock(best))); if (s != null) c.Add(Fact("u_clock", Mathf.FloorToInt(s.thaw * 100 + .01f) + "% thawed, " + Menus.Span(s.seconds)));
            Press Button(string text, string icon, Color k, Action tap) { var b = Press.Make(text, k, tap, 26, 290, icon); b.style.height = Menus.Thumbs ? 90 : 72; b.Pad(12, 0); c.Add(b.Gap(0, 14)); First ??= b; return b; }
            if (s == null) { Button("Start", "u_play", Kit.Red, () => Menus.Start(m, false)); return; }
            Button("Continue", "u_play", Kit.Red, () => Menus.Start(m, false)); Button("Start again", "u_restart", Kit.Dark(colour, .30f), () => Menus.Push(new AskPage("Start again?", Modes.Name(m) + " is " + Mathf.FloorToInt(s.thaw * 100 + .01f) + "% thawed after " + Menus.Span(s.seconds) + ". A new game lets all of it freeze over again.", "Freeze it all", "Keep my valley", () => Menus.Start(m, true))));
        }
        static VisualElement Fact(string icon, string text) => Kit.Row(Kit.Icon(icon, 30).Gap(0, 0, 8), Kit.Text(text, 22, Kit.Cream)).Gap(0, 4);
    }

    /// <summary>Are you sure?</summary>
    public class AskPage : LinePage
    {
        readonly string title, text, yes, no; readonly Action tap; public AskPage(string title, string text, string yes, string no, Action tap) { this.title = title; this.text = text; this.yes = yes; this.no = no; this.tap = tap; }
        public override float Shade => .62f;
        public override void Lay()
        {
            Open(720); var k = More.Hex("b8434f"); var c = Hang(k, 0, 720, 366); c.Pad(48, 0); c.style.paddingTop = 54; c.style.paddingBottom = 36; c.Add(Head(title, k)); c.Add(Kit.Text(text, 26, Kit.Cream).Wrap(620).Gap(0, 14)); c.Add(Grow()); var keep = Press.Make(no, Kit.Teal, Back, 26, 0, "u_back"); keep.Noise = "ui_back"; var go = Press.Make(yes, Kit.Plum, tap, 26, 0, "ice"); foreach (var b in new[] { keep, go }) { b.style.height = Tall; b.style.flexGrow = 1; b.style.flexBasis = 0; b.Pad(14, 0); } go.style.marginLeft = 18; c.Add(Kit.Row(keep, go)); First = keep;
        }
    }

    /// <summary>The kettle is on. Everything waits.</summary>
    public class PausePage : LinePage
    {
        static readonly string[] Lines = { "Winter waits. It is good at that.", "The ice is not going anywhere. That is the problem.", "Coalby is holding very still for you.", "Put the kettle on. The real one.", "Nothing freezes while you are away." }; static int line;
        public override void Back() { App.Sound.Play("ui_back", .5f); App.Pause(false); }
        public override void Lay()
        {
            Open(1040); var k = More.Hex("2c8f93"); var c = Hang(k, 0, 480, 740); c.Pad(44, 0); c.style.paddingTop = 50; c.style.paddingBottom = 36; c.Add(Head("Tea break", k, 50)); c.Add(Kit.Icon("coalby_sleep", 104).At(null, 34, 38)); c.Add(Kit.Text(Lines[line++ % Lines.Length], 23, Kit.Cream).Wrap(392).Gap(0, 16)); c.Add(Grow());
            Press B(string text, string icon, Color col, Action tap, float size = 27) { var b = Press.Make(text, col, tap, size, 0, icon); b.style.height = Menus.Thumbs ? 94 : 84; b.style.justifyContent = Justify.FlexStart; b.Pad(24, 0); c.Add(b.Gap(0, 13)); return b; }
            First = B("Carry on", "u_play", Kit.Orange, () => App.Pause(false), 33); B("Settings", "u_settings", Kit.Blue, () => Menus.Push(new SettingsPage())); B("How to play", "u_question", Kit.Plum, () => Menus.Push(new HowPage())); B("Badges", "u_badge", Kit.Brown, () => Menus.Push(new BadgesPage())); B("Save and leave", "u_home", Kit.Red, App.ToTitle);
            // how far along this valley is
            var s = V.G.S; var d = Hang(Kit.Linen, 530, 510, 640); d.Thread = Kit.Brown.Alpha(.6f); d.Pad(40, 0); d.style.paddingTop = 50; d.style.paddingBottom = 32; d.Add(Kit.Text(Modes.Name(s.mode), 34, Kit.Ink, true)); d.Add(Kit.Text(Mathf.FloorToInt(V.Thaw * 100 + .01f) + "% thawed in " + Menus.Span(s.seconds), 24, Kit.Brown).Gap(0, 2, 0, 14)); d.Add(new Seam(V.Thaw).Size(430, 34)); d.Add(Grow());
            int people = 0, boxes = 0, things = 0; foreach (var b in s.neighbours) if (b) people++; foreach (var b in s.hampers) if (b) boxes++; foreach (var b in s.keepsakes) if (b) things++; void Row(string icon, string text, string value) { var r = Kit.Row(Kit.Icon(icon, 42).Gap(0, 0, 14), Kit.Text(text, 25, Kit.Ink), Grow(), Kit.Text(value, 27, Kit.Plum, true)); r.style.height = 54; d.Add(r); }
            Row("quilt", "Size of the quilt", s.size + " of " + Game.MaxSize); Row("neighbour", "Neighbours", people + " of 16"); Row("keepsake", "Keepsakes", things + " of " + (int)K.Count); Row("hamper", "Hampers", boxes + " of " + Plan.Hampers.Count); Row("geyser", "Geysers", V.G.GeysersOpen + " of " + Plan.Geysers.Count); Row("ice", "Blocks of ice", More.Short(s.tally.blocks)); Row("seed", "Sunseeds so far", More.Short(s.tally.seeds));
        }
    }

    /// <summary>A bar that is sewn instead of filled.</summary>
    public class Seam : VisualElement
    {
        public Seam(float part) { pickingMode = PickingMode.Ignore; generateVisualContent += c => { var p = c.painter2D; float w = layout.width, h = layout.height; if (!(w > 10)) return; p.fillColor = Kit.Dark(Kit.Linen, .16f); Kit.Round(p, new Rect(0, 0, w, h), h / 2); p.Fill(); float to = Mathf.Max(h, w * Mathf.Clamp01(part)); p.fillColor = Kit.Dark(Kit.Orange, .25f); Kit.Round(p, new Rect(0, 3, to, h - 3), h / 2); p.Fill(); p.fillColor = Kit.Orange; Kit.Round(p, new Rect(0, 0, to, h - 4), h / 2); p.Fill(); Kit.Stitch(p, new Rect(6, 6, to - 12, h - 16), (h - 16) / 2, Kit.Cream, 2, 7, 5); }; }
    }
}
