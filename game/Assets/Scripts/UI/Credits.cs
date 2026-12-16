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
            var sheet = Kit.Row(); sheet.style.flexWrap = Wrap.Wrap; sheet.style.width = 1064; c.Add(sheet); Press newest = null; for (int i = 0; i < Badges.All.Length; i++) { var b = Badges.All[i]; var p = Patch(b, i); sheet.Add(p); if (Profile.badges.Count > 0 && Profile.badges[^1] == b.Id) newest = p; First ??= p; }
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
        readonly VisualElement list; readonly Logo logo; float at; readonly float speed, start; public bool Done { get; private set; }
        /// <param name="start">How far down the screen it begins.</param>
        public Roll(float speed, float start = .92f)
        {
            this.speed = speed; this.start = start; pickingMode = PickingMode.Ignore; style.overflow = Overflow.Hidden; list = Kit.Column(); list.style.alignItems = Align.Center; list.At(0, 0, 0); Add(list); list.Add(Kit.Icon("coalby", 190)); list.Add(logo = new Logo(130)); Small("A game by Nearby Games", 32); Space(70);
            Head("In the order of warmth"); Cast("Coalby", "as himself"); Cast("The Kettle", "full of herself"); Cast("The Sunstalk", "always thirsty"); Cast("Toastie", "jumpy"); Cast("Cuppa", "carried away"); Cast("Moka", "short and strong"); Cast("Picnic", "bottomless"); Cast("Sixteen neighbours", "thawed, grateful, hungry"); Cast("The Garden Gnome", "saw everything"); Cast("The Sun", "late"); Cast("Winter", "had it coming"); Space(60);
            Head("Made of"); Small("Unity", 30); Small("Grandstander and Fredoka, two lovely typefaces,\nunder the SIL Open Font License", 26); Small("Models, music and sounds made in code for this game", 26); Space(60);
            Head("Also"); Small("No snowman was harmed. One was embarrassed.", 26); Small("All the chips were reusable.", 26); Small("The toaster did its own stunts.", 26); Space(80); list.Add(Kit.Icon("hearth", 120)); Big("Keep your mitts warm", 48, Kit.Cream); Small("Thank you for playing", 30); RegisterCallback<GeometryChangedEvent>(_ => Place());
        }
        void Line(Label l, float gap) { l.style.unityTextAlign = TextAnchor.MiddleCenter; list.Add(l.Gap(0, gap)); } void Space(float h) { var s = Kit.Box(); s.style.height = h; list.Add(s); }
        void Big(string t, float size, Color c) => Line(Kit.Text(t, size, c, true, 3, Kit.Night), 10); void Small(string t, float size) => Line(Kit.Text(t, size, Kit.Cream, false, 1, Kit.Night), 10); void Head(string t) => Line(Kit.Text(t, 34, Kit.Orange, true, 2, Kit.Night), 8);
        void Cast(string who, string what) { var l = Kit.Text(who, 28, Color.white, true, 1.6f, Kit.Night); l.style.width = 330; l.style.unityTextAlign = TextAnchor.MiddleRight; var r = Kit.Text(what, 26, Kit.Cream, false, 1, Kit.Night); r.style.width = 330; list.Add(Kit.Row(l, r.Gap(28)).Gap(0, 9)); }
        void Place() { list.style.translate = new Translate(0, layout.height * start - at); }
        public void Tick(float dt) { if (Done || !(list.layout.height > 10)) return; logo.Tick(dt, App.Me.Ui.LessMotion); at += dt * speed; Place(); if (at > layout.height * start + list.layout.height) Done = true; }
        public void Again() { at = 0; Done = false; }
    }

    /// <summary>The credits, from the title.</summary>
    public class CreditsPage : Page
    {
        readonly Roll roll = new Roll(62, .30f); VisualElement foot; public override float Shade => .58f;
        public override void Lay() { Add(roll.At(0, 0, 0, 0)); var b = Press.Make("Back", Kit.Plum, Back, 26, 0, "u_back"); b.Noise = "ui_back"; b.style.height = Tall; b.Pad(30, 0); foot = b.At(null, null, 40 + Menus.Edge().y, 34); Add(foot); First = b; this.Tween(.4f, k => style.opacity = k); }
        public override void Tick(float dt) { roll.Tick(dt); if (roll.Done) roll.Again(); }
        public override float Leave() { this.Tween(.2f, k => style.opacity = 1 - k); return .2f; }
    }

    /// <summary>The end of a game: a few lines, the credits, the sum of it all.</summary>
    public class EndingPage : LinePage
    {
        /// <summary>The title that means the Long Night was lost: no credits then.</summary>
        public const string Lost = "The hearth went out";
        readonly string title; readonly string[] lines; readonly Action done; enum Part { Lines, Roll, Sum, Over } Part part; Label big, small; VisualElement veil; Roll roll; float time, held, hint; int at = -1; VisualElement skip, fill; bool Won => title != Lost;
        public EndingPage(string title, string[] lines, Action done) { this.title = title; this.lines = lines ?? Array.Empty<string>(); this.done = done; }
        public override bool Root => true; public override float Shade => part == Part.Lines ? Won ? .12f : .5f : part == Part.Roll ? .42f : .5f;

        public override void Lay()
        {
            App.Ui.Hud.Show(false); veil = Kit.Column().Fill(); veil.style.alignItems = Align.Center; veil.style.justifyContent = Justify.SpaceBetween; veil.Pad(60, 64); Add(veil); var low = Bits.Haze(More.Hex("120d33").Alpha(.8f)).At(0, null, 0, 0); low.style.height = 380; veil.Add(low); big = Kit.Text(title, 92, Won ? Kit.Honey : Kit.Cream, true, 5, Kit.Night).Middle(); big.style.whiteSpace = WhiteSpace.Normal; small = Kit.Text("", 38, Kit.Cream, true, 2.6f, Kit.Night).Middle().Wrap(1240); small.style.minHeight = 110; small.style.unityTextAlign = TextAnchor.LowerCenter; veil.Add(big); veil.Add(small); small.style.opacity = 0; big.PopIn(.5f);
            skip = Kit.Row(Kit.Text(Menus.Thumbs ? "Hold to skip" : "Hold any button to skip", 22, Kit.Cream)).At(null, null, 44 + Menus.Edge().y, 36); var bar = Kit.Box().Size(120, 14).Gap(16); bar.style.backgroundColor = new Color(0, 0, 0, .35f); bar.style.borderTopLeftRadius = bar.style.borderTopRightRadius = bar.style.borderBottomLeftRadius = bar.style.borderBottomRightRadius = 7; fill = Kit.Box().Size(0, 14); fill.style.backgroundColor = Kit.Honey; fill.style.borderTopLeftRadius = fill.style.borderTopRightRadius = fill.style.borderBottomLeftRadius = fill.style.borderBottomRightRadius = 7; bar.Add(fill); skip.Add(bar); skip.style.opacity = 0; Add(skip); Next();
        }

        static bool Any() { var k = Keyboard.current; var m = Mouse.current; var g = Gamepad.current; var t = Touchscreen.current; return k != null && k.anyKey.isPressed || m != null && m.leftButton.isPressed || t != null && t.primaryTouch.press.isPressed || g != null && (g.buttonSouth.isPressed || g.buttonEast.isPressed || g.startButton.isPressed); }
        void Next() { at++; time = 0; if (at >= lines.Length) { After(); return; } small.Say(lines[at]); }
        void After()
        {
            held = 0; if (part == Part.Lines && Won) { part = Part.Roll; veil.Tween(.6f, k => veil.style.opacity = 1 - k, () => veil.Show(false)); Add(roll = new Roll(74).At(0, 0, 0, 0)); skip.BringToFront(); return; }
            if (part == Part.Sum) return; if (roll != null) roll.Show(false); else veil.Tween(.4f, k => veil.style.opacity = 1 - k, () => veil.Show(false)); part = Part.Sum; skip.Show(false); Sum();
        }

        void Sum()
        {
            var s = V.G.S; var k = Won ? More.Hex("2c8f93") : More.Hex("4a4796"); Open(1060); var c = Hang(k, 0, 1060, 770); c.Pad(50, 0); c.style.paddingTop = 46; c.style.paddingBottom = 30; c.Add(Head(Won ? "This winter in numbers" : "It was a good fire", k)); var sheet = Kit.Row(); sheet.style.flexWrap = Wrap.Wrap; sheet.style.width = 960; c.Add(sheet.Gap(0, 14)); int n = 0; double time = s.finished && s.finishSeconds > 0 ? s.finishSeconds : s.seconds;
            void Cell(string icon, long value, string text, Func<long, string> say) { var e = new Cloth(Kit.Linen, 20, 4, Kit.Brown.Alpha(.45f), 7).Size(308, 152).Gap(6, 6, 6, 8); e.style.flexDirection = FlexDirection.Row; e.style.alignItems = Align.Center; e.Pad(18, 0); var number = Kit.Text("", 36, Kit.Plum, true); e.Add(Kit.Icon(icon, 74)); e.Add(Kit.Column(number, Kit.Text(text, 21, Kit.Ink).Wrap(170)).Gap(16)); sheet.Add(e); float wait = .35f + n++ * .16f, all = wait + .7f; int tick = 0; e.style.opacity = 0; e.Tween(all, q => { float u = Mathf.Clamp01((q * all - wait) / .7f); e.style.opacity = Mathf.Clamp01(u * 5); number.Say(say((long)Math.Round(value * (double)Ease.OutCubic(u)))); int now = (int)(u * 6); if (now != tick) { tick = now; App.Sound.Play("coin_count", .3f, .8f + u * .5f); } }); }
            int badges = 0; foreach (var b in Badges.All) if (Profile.badges.Contains(b.Id)) badges++; string Plain(long v) => More.Short(v); Cell("u_clock", (long)time, "on the clock", v => More.Clock(v)); Cell("ice", s.tally.blocks, "blocks of ice, retired", Plain); Cell("mitt", s.tally.punches, "punches", Plain); if (s.mode == Mode.LongNight) Cell("m_night", s.night, "nights", Plain); else Cell("chip", s.tally.chips, "chips", Plain); Cell("puff", s.tally.puffs, "puffs", Plain); Cell("seed", s.tally.seeds, "sunseeds", Plain); Cell("u_hug", s.tally.hugs, "hugs", Plain); Cell("breath", s.tally.frozen, s.tally.frozen == 0 ? "times frozen. Show-off" : "times frozen stiff", Plain); Cell("u_badge", badges, "of " + Badges.All.Length + " badges", Plain);
            c.Add(Grow()); var go = Press.Make(Won ? "Good morning" : "Good night", Kit.Orange, Finish, 30, 0, Won ? "sun_awake" : "coalby_sleep"); go.style.height = Menus.Thumbs ? 92 : 80; go.Pad(40, 0); c.Add(Kit.Row(Kit.Text(Won ? "The valley is yours. Stay as long as you like." : "Embers are patient. So is spring.", 24, Kit.Cream), Grow(), go)); First = go; if (!Menus.Thumbs) go.Focus(); App.Sound.Play("rank_up", .6f);
        }
        void Finish() { if (part == Part.Over) return; part = Part.Over; Menus.Close(); App.Ui.Hud.Show(App.Playing); done?.Invoke(); }

        public override void Tick(float dt)
        {
            if (part >= Part.Sum) { base.Tick(dt); return; } time += dt; bool any = Any(); if (any) hint = 2.5f; hint -= dt; held = any && time > .3f | at > 0 ? held + dt : Mathf.Max(0, held - dt * 3); fill.style.width = 120 * Mathf.Clamp01(held / 1.1f); skip.style.opacity = Mathf.MoveTowards(skip.style.opacity.value, hint > 0 ? 1 : 0, dt * 4); if (held > 1.1f) { After(); return; }
            if (part == Part.Roll) { roll.Tick(dt); if (roll.Done) After(); return; } float stay = 2.2f + lines[at].Length * .045f, t = time - (at == 0 ? .9f : 0); small.style.opacity = Mathf.Clamp01(t * 2.2f) * Mathf.Clamp01((stay + .5f - t) * 2.4f); small.style.translate = new Translate(0, Calm ? 0 : 22 * (1 - Ease.OutCubic(Mathf.Clamp01(t * 1.6f)))); if (t > stay + .6f) Next();
        }
    }
}
