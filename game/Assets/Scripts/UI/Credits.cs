using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace HotMitts
{
    /// <summary>All badges on one blanket: earned ones in colour, the others in pale thread.</summary>
    public class BadgesPage : LinePage
    {
        public static readonly Color[] Colours = { Kit.Orange, Kit.Teal, Kit.Red, Kit.Blue, More.Hex("d99a1c"), Kit.Plum, More.Hex("2f9e6b"), More.Hex("d4557a") }; static readonly Color Tone = More.Hex("8a5a3c");
        VisualElement pic; Label called, how; Badges.Info last;
        public override void Lay()
        {
            Open(1140); var c = Hang(Tone, 0, 1140, 690); c.Pad(38, 0); c.style.paddingTop = 44; c.style.paddingBottom = 28; int have = 0; foreach (var b in Badges.All) if (Profile.badges.Contains(b.Id)) have++; c.Add(Kit.Row(Head("Badges", Tone), Grow(), Kit.Text(have + " of " + Badges.All.Length, 32, Kit.Honey, true, 2, Kit.Dark(Tone, .6f))).Gap(14, 0, 14, 12));
            // a little wider than its eight patches: every one is rounded to whole pixels, and the last must not slip into the next row
            var sheet = Kit.Row(); sheet.style.flexWrap = Wrap.Wrap; sheet.style.width = 8 * 133 + 24; c.Add(sheet); Press newest = null; for (int i = 0; i < Badges.All.Length; i++) { var b = Badges.All[i]; var p = Patch(b, i); sheet.Add(p); if (Profile.badges.Count > 0 && Profile.badges[^1] == b.Id) newest = p; First ??= p; }
            // the last square is the name tag of the blanket
            var tag = new Cloth(Kit.Honey, 14, 0, Kit.Red.Alpha(.7f), 7).Size(129, 129).Gap(2, 2, 2, 2); tag.style.alignItems = Align.Center; tag.style.justifyContent = Justify.Center; tag.Add(Kit.Icon("coalby", 100)); sheet.Add(tag);
            var foot = new Cloth(Kit.Linen, 22, 5, Kit.Brown.Alpha(.5f), 8); foot.style.flexDirection = FlexDirection.Row; foot.style.alignItems = Align.Center; foot.style.height = 118; foot.Pad(26, 0); foot.Add(pic = Kit.Icon(null, 84)); foot.Add(Kit.Column(called = Kit.Text("", 30, Kit.Plum, true), how = Kit.Text("", 23, Kit.Ink).Wrap(560)).Gap(22)); foot.Add(Grow()); foot.Add(BackButton()); c.Add(foot.Gap(2, 18, 2)); if (newest != null) First = newest; Tell((Badges.Info)First.userData);
        }
        Press Patch(Badges.Info b, int i)
        {
            bool mine = Profile.badges.Contains(b.Id); var p = new Press(mine ? Colours[i % Colours.Length] : More.Hex("c9ab86"), null, 14, 0, mine ? null : More.Hex("fff3da").Alpha(.75f)) { userData = b, Noise = "ui_move" }; p.Size(129, 129).Gap(2, 2, 2, 2); var icon = Kit.Icon("b_" + b.Id, 98); if (!mine) { icon.style.unityBackgroundImageTintColor = More.Hex("6b4a30").Alpha(.34f); } p.Add(icon); p.Tap = () => Tell(b); p.RegisterCallback<FocusInEvent>(_ => Tell(b)); return p;
        }
        void Tell(Badges.Info b) { if (last == b) return; last = b; bool mine = Profile.badges.Contains(b.Id); Kit.Show(pic, "b_" + b.Id); pic.style.unityBackgroundImageTintColor = mine ? Color.white : More.Hex("6b4a30").Alpha(.4f); called.Say(b.Name); how.Say(mine ? b.How + " Done." : b.How); if (!Calm) pic.Bounce(.15f); }
    }

    /// <summary>The long list of everybody who was there.</summary>
    public class Roll : VisualElement
    {
        readonly VisualElement list; readonly Logo logo; float at, rest; readonly float speed, start, wide; public bool Done { get; private set; } bool Slim => wide > 0;
        /// <param name="start">How far down the screen it begins.</param>
        /// <param name="wide">For a narrow cloth: how wide it is. The last words come to rest in the middle of it.</param>
        public Roll(float speed, float start = .92f, float wide = 0)
        {
            this.speed = speed; this.start = start; this.wide = wide; pickingMode = PickingMode.Ignore; style.overflow = Overflow.Hidden; list = Kit.Column(); list.style.alignItems = Align.Center; list.At(0, 0, 0); Add(list); list.Add(Kit.Icon("coalby", Slim ? 150 : 190)); list.Add(logo = new Logo(Slim ? Mathf.Min(118, wide / 4.3f) : 130)); Small("A game by Nearby Games", 32); Space(70);
            Head("In the order of warmth"); Cast("Coalby", "as himself"); Cast("The Kettle", "full of herself"); Cast("The Sunstalk", "always thirsty"); Cast("Toastie", "jumpy"); Cast("Cuppa", "carried away"); Cast("Moka", "short and strong"); Cast("Picnic", "bottomless"); Cast("Sixteen neighbours", "thawed, grateful, hungry"); Cast("The Garden Gnome", "saw everything"); Cast("The Sun", "late"); Cast("Winter", "had it coming"); Space(60);
            Head("Made of"); Small("Unity", 30); Small("Grandstander and Fredoka, two lovely typefaces,\nunder the SIL Open Font License", 26); Small("Models, music and sounds made in code for this game", 26); Space(60);
            Head("Also"); Small("No snowman was harmed. One was embarrassed.", 26); Small("All the chips were reusable.", 26); Small("The toaster did its own stunts.", 26); Space(80); list.Add(Kit.Icon("hearth", 120)); Big("Keep your mitts warm", Slim ? Mathf.Min(48, wide / 10.5f) : 48, Kit.Cream); Small("Thank you for playing", 30); RegisterCallback<GeometryChangedEvent>(_ => Place());
        }
        void Line(Label l, float gap) { l.style.unityTextAlign = TextAnchor.MiddleCenter; if (Slim) { l.style.whiteSpace = WhiteSpace.Normal; l.style.maxWidth = wide; } list.Add(l.Gap(0, gap)); } void Space(float h) { var s = Kit.Box(); s.style.height = h; list.Add(s); }
        void Big(string t, float size, Color c) => Line(Kit.Text(t, size, c, true, 3, Kit.Night), 10); void Small(string t, float size) => Line(Kit.Text(Slim ? t.Replace('\n', ' ') : t, size, Kit.Cream, false, 1, Kit.Night), 10); void Head(string t) => Line(Kit.Text(t, 34, Kit.Orange, true, 2, Kit.Night), 8);
        void Cast(string who, string what)
        {
            var l = Kit.Text(who, 28, Color.white, true, 1.6f, Kit.Night); var r = Kit.Text(what, 26, Kit.Cream, false, 1, Kit.Night); if (Slim && wide < 500) { Line(l, 10); Line(r, 0); return; }
            float half = Slim ? (wide - 20) * .5f : 330; l.style.width = half; l.style.unityTextAlign = TextAnchor.MiddleRight; r.style.width = half; if (Slim) { l.style.fontSize = 24; r.style.fontSize = 22; } list.Add(Kit.Row(l, r.Gap(Slim ? 20 : 28)).Gap(0, 9));
        }
        void Place() { list.style.translate = new Translate(0, layout.height * start - at); }
        float Stop => layout.height * start + list.layout.height - (Slim ? layout.height * .5f + 115 : 0); const float Rest = 3.4f;
        /// <summary>Seconds until the end.</summary>
        public float Left => !(list.layout.height > 10) ? 99 : (Stop - at) / speed + (Slim ? Rest - rest : 0);
        public void Tick(float dt) { if (Done || !(list.layout.height > 10)) return; logo.Tick(dt, App.Me.Ui.LessMotion); at = Mathf.Min(at + dt * speed, Stop); Place(); if (at < Stop) return; rest += dt; if (!Slim || rest > Rest) Done = true; }
        public void Again() { at = rest = 0; Done = false; }
    }

    /// <summary>The credits, from the title.</summary>
    public class CreditsPage : Page
    {
        readonly Roll roll = new Roll(62, .30f); VisualElement foot; public override float Shade => .58f;
        public override void Lay() { Add(roll.At(0, 0, 0, 0)); var b = Press.Make("Back", Kit.Plum, Back, 26, 0, "u_back"); b.Noise = "ui_back"; b.style.height = Tall; b.Pad(30, 0); foot = b.At(null, null, 40 + Menus.Edge().y, 34); Add(foot); First = b; this.Tween(.4f, k => style.opacity = k); }
        public override void Tick(float dt) { roll.Tick(dt); if (roll.Done) roll.Again(); }
        public override float Leave() { this.Tween(.2f, k => style.opacity = 1 - k); return .2f; }
    }

    /// <summary>The end of a game: a few lines, the credits, the sum of it all. After a win all of it is on a long cloth at the right, so that the party has the rest of the screen for itself.</summary>
    public class EndingPage : LinePage
    {
        /// <summary>The title that means the Long Night was lost: no credits then.</summary>
        public const string Lost = "The hearth went out";
        readonly string title; readonly string[] lines; readonly Action done; enum Part { Lines, Roll, Bow, Sum, Over } Part part; Label big, small; VisualElement veil; Roll roll; float time, held, hint; int at = -1; VisualElement skip, fill; bool Won => title != Lost;
        Cloth band; VisualElement tags, inner; Spring fall, swing; float wide, tall; bool gone;
        public EndingPage(string title, string[] lines, Action done) { this.title = title; this.lines = lines ?? Array.Empty<string>(); this.done = done; }
        public override bool Root => true; public override float Shade => Won ? part < Part.Sum ? 0 : .5f : .5f;
        /// <summary>The share of the screen's width that the cloth covers: the camera keeps the party out of there.</summary>
        public float Taken { get; private set; }
        /// <summary>Seconds until the credits have run through.</summary>
        public float Left => part == Part.Lines ? 99 : part == Part.Roll ? roll.Left : 0;

        public override void Lay()
        {
            App.Ui.Hud.Show(false); if (Won) RegisterCallback<GeometryChangedEvent>(_ => Band());
            else { veil = Kit.Column().Fill(); veil.style.alignItems = Align.Center; veil.style.justifyContent = Justify.SpaceBetween; veil.Pad(60, 64); Add(veil); var low = Bits.Haze(More.Hex("120d33").Alpha(.8f)).At(0, null, 0, 0); low.style.height = 380; veil.Add(low); big = Kit.Text(title, 92, Kit.Cream, true, 5, Kit.Night).Middle(); big.style.whiteSpace = WhiteSpace.Normal; small = Kit.Text("", 38, Kit.Cream, true, 2.6f, Kit.Night).Middle().Wrap(1400); small.style.minHeight = 110; small.style.unityTextAlign = TextAnchor.LowerCenter; veil.Add(big); veil.Add(small); small.style.opacity = 0; big.PopIn(.5f); }
            skip = new Cloth(Kit.Night, 16, 4, Kit.Honey.Alpha(.5f), 6).At(null, null, 44 + Menus.Edge().y, 30); skip.style.flexDirection = FlexDirection.Row; skip.style.alignItems = Align.Center; skip.Pad(22, 14); skip.Add(Kit.Text(Menus.Thumbs ? "Hold to skip" : "Hold any button to skip", 22, Kit.Cream)); var bar = Kit.Box().Size(120, 14).Gap(16); bar.style.backgroundColor = new Color(0, 0, 0, .35f); bar.style.borderTopLeftRadius = bar.style.borderTopRightRadius = bar.style.borderBottomLeftRadius = bar.style.borderBottomRightRadius = 7; fill = Kit.Box().Size(0, 14); fill.style.backgroundColor = Kit.Honey; fill.style.borderTopLeftRadius = fill.style.borderTopRightRadius = fill.style.borderBottomLeftRadius = fill.style.borderBottomRightRadius = 7; bar.Add(fill); skip.Add(bar); skip.style.opacity = 0; Add(skip); if (!Won) Next();
        }

        /// <summary>The cloth: it falls in from above, and its upper edge stays out of sight.</summary>
        void Band()
        {
            float w = layout.width, h = layout.height, edge = Menus.Edge().y; if (!(w > 10) || gone) return; wide = Mathf.Clamp(w * .36f, 420, 590); tall = h + 60 - 34; bool first = band == null; if (first) { band = new Cloth(Kit.Night, 30, 9, new Color(1, .76f, .27f, .55f), 13); band.style.transformOrigin = new TransformOrigin(Length.Percent(50), 0); Insert(0, band); }
            band.At(null, -60, 30 + edge).Size(wide, tall); Taken = (wide + 44 + edge) / w; skip.style.right = wide + 56 + edge; if (!first) return; if (!Calm) { fall.X = -tall - 60; fall.V = 2400; swing.V = -20; } Hung(); App.Sound.Play("quilt_open", .6f);
            inner = Kit.Column().At(36, 60 + 34, 36, 34); inner.style.alignItems = Align.Center; band.Add(inner); bool slim = wide < 500; if (h > 820) inner.Add(Kit.Icon("sun_awake", slim ? 84 : 112)); int gap = title.LastIndexOf(' '); big = Kit.Text(gap < 0 ? title : title.Remove(gap, 1).Insert(gap, "\u00a0"), title.Length > 16 ? slim ? 44 : 54 : slim ? 54 : 72, Kit.Cream, true, 5, More.Hex("0b0926")).Middle(); big.style.whiteSpace = WhiteSpace.Normal; big.style.maxWidth = wide - 60; inner.Add(big.Gap(0, 2, 0, slim ? 12 : 20)); tags = Kit.Column(); tags.style.alignSelf = Align.Stretch; inner.Add(tags); time = -.9f;
        }
        void Hung() { band.style.translate = new Translate(0, fall.X); band.style.rotate = new Rotate(swing.X); }
        /// <summary>One line of the story, on a tag of its own. They stay, so that nobody has to hurry. "icon|text".</summary>
        void Tag(string line)
        {
            int cut = line.IndexOf('|'); bool slim = wide < 500; var c = new Cloth(Kit.Linen, 16, 5, Kit.Brown.Alpha(.45f), 6); c.style.flexDirection = FlexDirection.Row; c.style.alignItems = Align.Center; c.Pad(slim ? 14 : 20, slim ? 9 : 12); float text = wide - 72 - (slim ? 28 : 40) - 2; if (cut > 0) { float icon = slim ? 38 : 48; c.Add(Kit.Icon(line.Substring(0, cut), icon).Gap(0, 0, 14)); text -= icon + 14; } c.Add(Kit.Text(line.Substring(cut + 1), slim ? 21 : 24, Kit.Ink).Wrap(text)); tags.Add(c.Gap(0, 0, 0, slim ? 11 : 14)); float lean = (at % 2 == 0 ? -1 : 1) * (.5f + at % 3 * .25f);
            c.Tween(Calm ? .3f : .42f, k => { c.style.opacity = Mathf.Clamp01(k * 3); if (Calm) return; float s = Mathf.Lerp(.7f, 1, Ease.OutBack(k)); c.style.scale = new Scale(new Vector3(s, s, 1)); c.style.rotate = new Rotate(lean * (1 + 4 * (1 - Ease.OutBack(k)))); }); App.Sound.Play("tile", .35f, .9f + at * .06f);
        }

        static bool Any() { var k = Keyboard.current; var m = Mouse.current; var g = Gamepad.current; var t = Touchscreen.current; return k != null && k.anyKey.isPressed || m != null && m.leftButton.isPressed || t != null && t.primaryTouch.press.isPressed || g != null && (g.buttonSouth.isPressed || g.buttonEast.isPressed || g.startButton.isPressed); }
        void Next() { at++; time = 0; if (at >= lines.Length) { After(false); return; } if (Won) Tag(lines[at]); else small.Say(lines[at]); }
        void After(bool hurry)
        {
            held = 0; if (part == Part.Lines && Won) { part = Part.Roll; inner.Tween(.5f, k => inner.style.opacity = 1 - k, () => inner.Show(false)); band.Add(roll = new Roll(64, .58f, wide - 72).At(0, 60 + 16, 0, 24)); var r = roll; r.Tween(1.1f, k => r.style.opacity = Mathf.Clamp01(k * 2.2f - 1)); return; }
            // the cloth goes up, and the party has the whole screen for its last bow
            if (part == Part.Roll && !hurry) { part = Part.Bow; time = 0; gone = true; Taken = 0; var b = band; b.Tween(.55f, k => { if (Calm) b.style.opacity = 1 - k; else b.style.translate = new Translate(0, -(tall + 80) * Ease.InCubic(k)); }, () => b.Show(false)); App.Sound.Play("quilt_open", .4f, .85f); return; }
            if (part == Part.Sum) return; if (Won) { if (!gone) { gone = true; band.Show(false); } Taken = 0; } else veil.Tween(.4f, k => veil.style.opacity = 1 - k, () => veil.Show(false)); part = Part.Sum; skip.Show(false); Sum();
        }

        void Sum()
        {
            var s = V.G.S; var k = Won ? More.Hex("2c8f93") : More.Hex("4a4796"); Open(1060); var c = Hang(k, 0, 1060, 770); c.Pad(50, 0); c.style.paddingTop = 46; c.style.paddingBottom = 30; c.Add(Head(Won ? "This winter in numbers" : "It was a good fire", k)); var sheet = Kit.Row(); sheet.style.flexWrap = Wrap.Wrap; sheet.style.width = 3 * 320 + 24; c.Add(sheet.Gap(0, 14)); int n = 0; double time = s.finished && s.finishSeconds > 0 ? s.finishSeconds : s.seconds;
            void Cell(string icon, long value, string text, Func<long, string> say) { var e = new Cloth(Kit.Linen, 20, 4, Kit.Brown.Alpha(.45f), 7).Size(308, 152).Gap(6, 6, 6, 8); e.style.flexDirection = FlexDirection.Row; e.style.alignItems = Align.Center; e.Pad(18, 0); var number = Kit.Text("", 36, Kit.Plum, true); e.Add(Kit.Icon(icon, 74)); e.Add(Kit.Column(number, Kit.Text(text, 21, Kit.Ink).Wrap(170)).Gap(16)); sheet.Add(e); float wait = .35f + n++ * .16f, all = wait + .7f; int tick = 0; e.style.opacity = 0; e.Tween(all, q => { float u = Mathf.Clamp01((q * all - wait) / .7f); e.style.opacity = Mathf.Clamp01(u * 5); number.Say(say((long)Math.Round(value * (double)Ease.OutCubic(u)))); int now = (int)(u * 6); if (now != tick) { tick = now; App.Sound.Play("coin_count", .3f, .8f + u * .5f); } }); }
            int badges = 0; foreach (var b in Badges.All) if (Profile.badges.Contains(b.Id)) badges++; string Plain(long v) => More.Short(v); Cell("u_clock", (long)time, "on the clock", v => More.Clock(v)); Cell("ice", s.tally.blocks, More.Of(s.tally.blocks, "block") + " of ice, retired", Plain); Cell("mitt", s.tally.punches, More.Of(s.tally.punches, "punch", "punches"), Plain); if (s.mode == Mode.LongNight) Cell("m_night", s.night, More.Of(s.night, "night"), Plain); else Cell("chip", s.tally.chips, More.Of(s.tally.chips, "chip"), Plain); Cell("puff", s.tally.puffs, More.Of(s.tally.puffs, "puff"), Plain); Cell("seed", s.tally.seeds, More.Of(s.tally.seeds, "sunseed"), Plain); Cell("u_hug", s.tally.hugs, More.Of(s.tally.hugs, "hug"), Plain); Cell("breath", s.tally.frozen, s.tally.frozen == 0 ? "times frozen. Show-off" : More.Of(s.tally.frozen, "time") + " frozen stiff", Plain); Cell("u_badge", badges, "of " + Badges.All.Length + " badges", Plain);
            c.Add(Grow()); var go = Press.Make(Won ? "Good morning" : "Good night", Kit.Orange, Finish, 30, 0, Won ? "sun_awake" : "coalby_sleep"); go.style.height = Menus.Thumbs ? 92 : 80; go.Pad(40, 0); c.Add(Kit.Row(Kit.Text(Won ? "The valley is yours. Stay as long as you like." : "Embers are patient. So is spring.", 24, Kit.Cream), Grow(), go)); First = go; if (!Menus.Thumbs) go.Focus(); App.Sound.Play("rank_up", .6f);
        }
        void Finish() { if (part == Part.Over) return; part = Part.Over; Menus.Close(); App.Ui.Hud.Show(App.Playing); done?.Invoke(); }

        public override void Tick(float dt)
        {
            if (part >= Part.Sum) { base.Tick(dt); return; } if (Won && band == null) return; if (Won && part != Part.Bow && !Calm && (Mathf.Abs(fall.X) + Mathf.Abs(fall.V) + Mathf.Abs(swing.X) * 20 + Mathf.Abs(swing.V) > .3f)) { fall.Tick(0, 120, 17, dt); if (fall.X > -60) swing.Tick(0, 50, 3.4f, dt); Hung(); }
            time += dt; bool any = Any(); if (any) hint = 2.5f; hint -= dt; held = any && time > .3f | at > 0 ? held + dt : Mathf.Max(0, held - dt * 3); fill.style.width = 120 * Mathf.Clamp01(held / 1.1f); skip.style.opacity = Mathf.MoveTowards(skip.style.opacity.value, hint > 0 ? 1 : 0, dt * 4); if (held > 1.1f) { After(true); return; }
            if (part == Part.Roll) { roll.Tick(dt); if (roll.Done) After(false); return; } if (part == Part.Bow) { if (time > 5) After(true); return; } if (Won) { if (time > (at < 0 ? 0 : 1.3f + lines[at].Length * .034f + (at == lines.Length - 1 ? 2.4f : 0))) Next(); return; }
            float stay = 2.2f + lines[at].Length * .045f, t = time - (at == 0 ? .9f : 0); small.style.opacity = Mathf.Clamp01(t * 2.2f) * Mathf.Clamp01((stay + .5f - t) * 2.4f); small.style.translate = new Translate(0, Calm ? 0 : 22 * (1 - Ease.OutCubic(Mathf.Clamp01(t * 1.6f)))); if (t > stay + .6f) Next();
        }
    }
}
