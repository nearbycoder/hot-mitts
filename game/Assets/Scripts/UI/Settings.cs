using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace HotMitts
{
    /// <summary>A sewing button that rolls along a thread.</summary>
    public class ThreadSlider : VisualElement, IStep
    {
        readonly float from, to, step, size; float value, at; readonly Action<float> set; readonly Func<float, string> say; readonly Label text; readonly VisualElement track; readonly Knob knob; bool drag;
        public ThreadSlider(float width, float height, float value, float from, float to, float step, Func<float, string> say, Action<float> set)
        {
            this.from = from; this.to = to; this.step = step; this.value = value; this.say = say; this.set = set; size = height > 80 ? 66 : 54; this.Size(width, height); const float room = 76; style.flexDirection = FlexDirection.Row; style.alignItems = Align.Center; style.flexShrink = 0; focusable = true; at = Mathf.InverseLerp(from, to, value);
            track = new VisualElement { pickingMode = PickingMode.Ignore }.Size(width - room, height); track.generateVisualContent += Draw; Add(track); track.Add(knob = new Knob(size, Kit.Honey, Kit.Red).At(0, (height - size) / 2)); Add((text = Kit.Text(say(value), 23, Kit.Cream, true)).Size(room, 32)); text.style.unityTextAlign = TextAnchor.MiddleRight; Roll();
            RegisterCallback<PointerDownEvent>(e => { drag = true; this.CapturePointer(e.pointerId); knob.Bounce(.12f); To(e.localPosition.x); e.StopPropagation(); }); RegisterCallback<PointerMoveEvent>(e => { if (drag) To(e.localPosition.x); }); RegisterCallback<PointerUpEvent>(e => { if (!drag) return; drag = false; this.ReleasePointer(e.pointerId); Settle(); }); RegisterCallback<PointerCancelEvent>(_ => { drag = false; Settle(); });
        }
        float Way => track.style.width.value.value - size;
        void To(float x) { at = Mathf.Clamp01((x - size / 2) / Way); Put(Mathf.Lerp(from, to, at)); Roll(); }
        void Settle() { float a = at, b = Mathf.InverseLerp(from, to, value); this.Tween(.12f, k => { if (drag) return; at = Mathf.Lerp(a, b, k); Roll(); }); }
        public void Step(int by) { Put(value + step * by); Settle(); }
        void Put(float v) { v = Mathf.Clamp(Mathf.Round(v / step) * step, from, to); if (Mathf.Abs(v - value) < step * .4f) return; value = v; text.Say(say(v)); set(v); App.Me.Sound.Play("tick", .5f, Mathf.Lerp(.8f, 1.35f, Mathf.InverseLerp(from, to, v))); }
        void Roll() { knob.style.translate = new Translate(at * Way, 0); knob.style.rotate = new Rotate(at * Way / (size * .5f) * Mathf.Rad2Deg); track.MarkDirtyRepaint(); }
        void Draw(MeshGenerationContext c)
        {
            var p = c.painter2D; float w = track.layout.width, y = track.layout.height / 2, x = size / 2 + at * Way; if (!(w > 10)) return; p.fillColor = new Color(.05f, .03f, .2f, .28f); Kit.Round(p, new Rect(4, y - 12, w - 8, 24), 12); p.Fill(); p.lineCap = LineCap.Round;
            // still to come: loose stitches. Behind the button: a fat twisted thread
            p.strokeColor = new Color(1, 1, 1, .42f); p.lineWidth = 3.5f; p.BeginPath(); for (float q = w - 16; q > x + size * .5f; q -= 19) { p.MoveTo(new Vector2(q, y)); p.LineTo(new Vector2(q - 9, y)); } p.Stroke(); if (x < 18) return; p.strokeColor = Kit.Dark(Kit.Orange, .12f); p.lineWidth = 10; p.BeginPath(); p.MoveTo(new Vector2(15, y)); p.LineTo(new Vector2(x, y)); p.Stroke(); p.strokeColor = Kit.Light(Kit.Honey, .35f); p.lineWidth = 2.6f; p.BeginPath(); for (float q = 18; q < x - 4; q += 9) { p.MoveTo(new Vector2(q - 3, y + 3.4f)); p.LineTo(new Vector2(q + 3, y - 3.4f)); } p.Stroke();
        }
    }

    /// <summary>On or off: a button that slides through a buttonhole.</summary>
    public class ButtonSwitch : Press
    {
        readonly Knob knob; readonly VisualElement hole; readonly Label word; bool on; float at;
        public ButtonSwitch(float height, bool value, Action<bool> set) : base(Color.clear, null, 20, 0, Color.clear)
        {
            on = value; at = on ? 1 : 0; hierarchy.ElementAt(0).Show(false); this.Size(196, height); style.flexShrink = 0; style.justifyContent = Justify.FlexEnd; Add((word = Kit.Text("", 24, Kit.Cream, true)).Gap(0, 0, 14)); hole = Kit.Box().Size(116, 58); hole.generateVisualContent += Draw; Add(hole); hole.Add(knob = new Knob(50, Kit.Honey, Kit.Red).At(4, 2)); Look();
            Tap = () => { on = !on; set(on); float a = at, b = on ? 1 : 0; this.Tween(Ui_ ? .01f : .2f, k => { at = Mathf.LerpUnclamped(a, b, Ease.OutBack(k, 1.1f)); Look(); }); };
        }
        static bool Ui_ => App.Me.Ui.LessMotion;
        void Look() { word.Say(on ? "On" : "Off"); knob.style.translate = new Translate(at * 58, 0); knob.style.rotate = new Rotate(at * 133); knob.Colour = Color.Lerp(Kit.Grey, Kit.Honey, at); hole.MarkDirtyRepaint(); }
        void Draw(MeshGenerationContext c) { var p = c.painter2D; var k = Color.Lerp(More.Hex("3b3664"), Kit.Mint, Mathf.Clamp01(at)); p.fillColor = Kit.Dark(k, .35f); Kit.Round(p, new Rect(0, 0, 116, 56), 28); p.Fill(); p.fillColor = k; Kit.Round(p, new Rect(0, 4, 116, 53), 26); p.Fill(); Kit.Stitch(p, new Rect(6, 10, 104, 41), 20, new Color(1, 1, 1, .5f), 2, 6, 5); }
    }

    /// <summary>One of a few words, with an arrow on each side.</summary>
    public class Stepper : VisualElement, IStep
    {
        readonly string[] words; int at; readonly Action<int> set; readonly Label text; readonly Press less, more;
        public Stepper(float width, float height, string[] words, int at, Action<int> set)
        {
            this.words = words; this.at = at; this.set = set; this.Size(width, height); style.flexDirection = FlexDirection.Row; style.alignItems = Align.Center; style.justifyContent = Justify.SpaceBetween; style.flexShrink = 0; focusable = true; float s = height > 80 ? 84 : 60; Press Arrow(int by) { var b = new Press(Kit.Plum, () => Step(by), 16, 5) { focusable = false, Noise = "ui_move" }.Size(s, s); var tip = Kit.Box().Size(26, 30); tip.generateVisualContent += c => { var p = c.painter2D; p.strokeColor = Kit.Cream; p.lineWidth = 7; p.lineCap = LineCap.Round; p.lineJoin = LineJoin.Round; p.BeginPath(); p.MoveTo(new Vector2(13 - by * 6, 4)); p.LineTo(new Vector2(13 + by * 7, 15)); p.LineTo(new Vector2(13 - by * 6, 26)); p.Stroke(); }; b.Add(tip); return b; }
            Add(less = Arrow(-1)); Add(text = Kit.Text(words[at], 25, Kit.Cream, true).Middle()); Add(more = Arrow(1)); Ends();
        }
        void Ends() { less.Off = at == 0; more.Off = at == words.Length - 1; }
        public void Step(int by) { int n = Mathf.Clamp(at + by, 0, words.Length - 1); if (n == at) return; at = n; text.Say(words[n]); text.Bounce(.12f); Ends(); App.Me.Sound.Play("tick", .5f, by > 0 ? 1.15f : .9f); set(n); }
    }

    /// <summary>All the knobs. Everything works at once.</summary>
    public class SettingsPage : LinePage
    {
        static readonly float[] Sizes = { .8f, .9f, 1, 1.15f, 1.3f }; static readonly string[] SizeWords = { "Tiny", "Small", "Normal", "Large", "Huge" }, Pictures = { "Auto", "Light", "Middle", "Best" }; Cloth card; float quake;
        public override void Lay()
        {
            Open(1140); var k = More.Hex("3560b8"); bool touch = Menus.Thumbs || UnityEngine.InputSystem.Touchscreen.current != null; float h = Menus.Thumbs ? 94 : 78; const float w = 500, wide = 288; card = Hang(k, 0, 1140, h * 5 + 250); card.Pad(50, 0); card.style.paddingTop = 46; card.style.paddingBottom = 30; card.Add(Head("Settings", k)); var p = Profile;
            VisualElement left = Kit.Column(), right = Kit.Column(); left.style.width = right.style.width = w; void Row(VisualElement to, string icon, string text, VisualElement control) { var r = Kit.Row(); r.style.height = h; r.Add(Kit.Icon(icon, 46).Gap(0, 0, 14)); r.Add(Kit.Text(text, 24, Color.white)); r.Add(Grow()); r.Add(control); to.Add(r); First ??= control; }
            static string Hundred(float v) => Mathf.RoundToInt(v * 100) + "%"; void Slider(VisualElement to, string icon, string text, float v, float a, float b, Action<float> set) => Row(to, icon, text, new ThreadSlider(wide, h, v, a, b, .05f, Hundred, x => { set(x); App.Apply(); }));
            void Switch(VisualElement to, string icon, string text, bool v, Action<bool> set) => Row(to, icon, text, new ButtonSwitch(h - 12, v, x => { set(x); App.Apply(); }));
            Slider(left, "u_music", "Music", p.music, 0, 1, x => p.music = x); Slider(left, "u_sound", "Sounds", p.sounds, 0, 1, x => p.sounds = x); Slider(left, "u_hand", "Look speed", p.look, .3f, 2.5f, x => p.look = x); Slider(left, "geyser", "Shake", p.shake, 0, 1.5f, x => { p.shake = x; quake = Calm ? 0 : .35f; }); Switch(left, "u_down", "Upside-down look", p.invertY, x => p.invertY = x);
            int size = 2; for (int i = 0; i < Sizes.Length; i++) if (Mathf.Abs(Sizes[i] - p.scale) < .04f) size = i; Row(right, "button", "Interface", new Stepper(wide, h, SizeWords, size, i => { p.scale = Sizes[i]; App.Apply(); })); Row(right, "u_star", "Picture", new Stepper(wide, h, Pictures, Mathf.Clamp(p.quality + 1, 0, 3), i => { p.quality = i - 1; App.Apply(); }));
            Switch(right, "coalby_sleep", "Less motion", p.lessMotion, x => p.lessMotion = x); if (!App.Phone || Browser.Grows) Switch(right, "u_screen", "Full screen", Screen.fullScreen, x => { if (Application.platform == RuntimePlatform.WebGLPlayer || !x) Screen.fullScreen = x; else { var r = Screen.currentResolution; Screen.SetResolution(r.width, r.height, FullScreenMode.FullScreenWindow); } });
            if (touch) Switch(right, "mitt", "Left-handed", p.leftHanded, x => p.leftHanded = x);
            var two = Kit.Row(left, right.Gap(1140 - 100 - w * 2)); two.style.alignItems = Align.FlexStart; card.Add(two.Gap(0, 14)); card.Add(Grow()); var foot = Kit.Row(Kit.Text("The rest of the picture changes the next time a valley loads.", 20, Kit.Cream.Alpha(.75f)).Wrap(560), Grow(), BackButton("Done")); card.Add(foot);
        }
        public override void Tick(float dt) { base.Tick(dt); if (quake <= 0) return; quake -= dt; float s = Mathf.Max(0, quake / .35f) * Profile.shake * 9; card.style.left = quake > 0 ? (Mathf.PerlinNoise(Time.unscaledTime * 31, 2) - .5f) * 2 * s : 0; card.style.top = 44 + (quake > 0 ? (Mathf.PerlinNoise(Time.unscaledTime * 29, 7) - .5f) * 2 * s : 0); }
    }

    /// <summary>How to play, for whatever is being held right now.</summary>
    public class HowPage : LinePage
    {
        VisualElement body; Controls.Kind shown; Label head; static readonly Color Tone = More.Hex("6a3f94");
        public override void Lay()
        {
            Open(1140); var c = Hang(Tone, 0, 1140, 806); c.Pad(50, 0); c.style.paddingTop = 44; c.style.paddingBottom = 28; c.Add(head = Head("How to play", Tone)); var loop = new Cloth(Kit.Linen, 24, 5, Kit.Brown.Alpha(.5f), 8); loop.style.flexDirection = FlexDirection.Row; loop.style.justifyContent = Justify.SpaceBetween; loop.style.alignItems = Align.Center; loop.style.height = 188; loop.Pad(30, 0);
            void Step(string icon, string title, string text, bool last = false) { var s = Kit.Column(Kit.Icon(icon, 78), Kit.Text(title, 24, Kit.Plum, true), Kit.Text(text, 20, Kit.Ink).Middle().Wrap(170)); s.style.alignItems = Align.Center; s.style.width = 172; loop.Add(s); if (last) return; var arrow = Kit.Box().Size(40, 40); arrow.generateVisualContent += g => { var p = g.painter2D; p.strokeColor = Kit.Orange; p.lineWidth = 6; p.lineCap = LineCap.Round; p.lineJoin = LineJoin.Round; p.BeginPath(); p.MoveTo(new Vector2(4, 20)); p.LineTo(new Vector2(12, 20)); p.MoveTo(new Vector2(20, 20)); p.LineTo(new Vector2(34, 20)); p.MoveTo(new Vector2(24, 9)); p.LineTo(new Vector2(35, 20)); p.LineTo(new Vector2(24, 31)); p.Stroke(); }; loop.Add(arrow); }
            Step("ice", "Punch", "Ice breaks into chips"); Step("kettle", "Boil", "Ten chips make a puff"); Step("stalk", "Feed", "The stalk drops seeds"); Step("quilt", "Sew", "Seeds buy patches"); Step("hearth", "Warm up", "Come home before you freeze", true); c.Add(loop.Gap(0, 14, 0, 18)); c.Add(body = Kit.Row()); body.style.alignItems = Align.FlexStart; body.style.justifyContent = Justify.SpaceBetween; c.Add(Grow()); First = BackButton("Got it"); c.Add(Kit.Row(Kit.Text("Walk up to things and Coalby does the rest:\nhe picks up, pours and feeds by himself.", 21, Kit.Cream.Alpha(.85f)), Grow(), First)); Fill();
        }

        void Fill()
        {
            shown = Controls.Now; body.Clear(); VisualElement a = Kit.Column(), b = Kit.Column(); a.style.width = b.style.width = 500; body.Add(a); body.Add(b); int n = 0; bool pad = shown == Controls.Kind.Pad, touch = shown == Controls.Kind.Touch; head.Say(touch ? "How to play with two thumbs" : pad ? "How to play with a gamepad" : "How to play");
            void Row(string text, params VisualElement[] keys) { var k = Kit.Row(keys); k.style.width = touch ? 92 : 218; k.style.flexShrink = 0; var r = Kit.Row(k, Kit.Text(text, 23, Color.white).Wrap(touch ? 400 : 280)); r.style.height = touch ? 74 : 60; (n++ < (touch ? 4 : 6) ? a : b).Add(r); }
            if (touch)
            {
                VisualElement Pic(string icon) { var d = new Disc(64, Kit.Teal, Kit.Cream.Alpha(.7f)); d.Add(Kit.Icon(icon, 46)); return d; }
                Row(Profile.leftHanded ? "Right thumb: walk. Push all the way to run" : "Left thumb: walk. Push all the way to run", Pic("p_Boots")); Row("Drag anywhere else to look around", Pic("u_hand")); Row("The mitt: punch. Hold it down", Pic("u_punch")); Row("Jump. Hold it to float with a dandelion", Pic("u_jump")); Row("Use and hug, when something is near", Pic("u_use")); Row("Toot: shows what is hidden in the ice", Pic("u_toot")); Row("Flash Boil, once it is on your Quilt", Pic("u_boil")); Row("Backdraft, once it is on your Quilt", Pic("u_fire")); return;
            }
            VisualElement K(string t) => Bits.Cap(t, pad); string Of(Act x) => Controls.Key(x);
            if (pad) { Row("Walk", K("L")); Row("Look around", K("R")); Row("Punch. Hold it down", K("RT")); Row("Run", K("LT")); } else { Row("Walk", Array.ConvertAll(Controls.Walk.Split(' '), K)); Row("Look around", Mouse(0)); Row("Punch. Hold it down", Mouse(1)); Row("Run", K("Shift")); }
            Row("Jump. Hold it to float", K(Of(Act.Jump))); Row("Use things and give hugs", K(Of(Act.Use))); Row("Toot: shows hidden things", K(Of(Act.Toot))); Row("Open the Quilt", K(Of(Act.Quilt))); Row("Flash Boil, once sewn on", K(Of(Act.Flash))); if (pad) Row("Backdraft, once sewn on", K(Of(Act.Fire))); else Row("Backdraft, once sewn on", K(Of(Act.Fire)), Mouse(2)); Row("Home, by Snow Globe", K(pad ? "D-pad" : Of(Act.Home))); Row("Tea break", K(Of(Act.Pause)));
        }

        /// <summary>A mouse. lit: 0 the whole thing, 1 the left button, 2 the right one.</summary>
        static VisualElement Mouse(int lit)
        {
            var m = Kit.Box().Size(40, 54); m.generateVisualContent += c => { var p = c.painter2D; p.fillColor = Kit.Dark(Kit.Cream, .4f); Kit.Round(p, new Rect(0, 4, 38, 50), 18); p.Fill(); p.fillColor = Kit.Cream; Kit.Round(p, new Rect(0, 0, 38, 50), 18); p.Fill(); if (lit > 0) { float x = lit == 1 ? 2 : 20; p.fillColor = Kit.Orange; p.BeginPath(); if (lit == 1) { p.MoveTo(new Vector2(18, 21)); p.LineTo(new Vector2(18, 2)); p.ArcTo(new Vector2(2, 2), new Vector2(2, 18), 16); p.LineTo(new Vector2(2, 21)); } else { p.MoveTo(new Vector2(x, 21)); p.LineTo(new Vector2(x, 2)); p.ArcTo(new Vector2(36, 2), new Vector2(36, 18), 16); p.LineTo(new Vector2(36, 21)); } p.ClosePath(); p.Fill(); } p.strokeColor = Kit.Ink.Alpha(.5f); p.lineWidth = 2; p.BeginPath(); p.MoveTo(new Vector2(19, 1)); p.LineTo(new Vector2(19, 22)); p.MoveTo(new Vector2(1, 22)); p.LineTo(new Vector2(37, 22)); p.Stroke(); p.strokeColor = lit == 0 ? Kit.Orange : Kit.Ink; p.lineWidth = 5; p.lineCap = LineCap.Round; p.BeginPath(); p.MoveTo(new Vector2(19, 10)); p.LineTo(new Vector2(19, 16)); p.Stroke(); if (lit == 0) { p.lineWidth = 3; p.BeginPath(); p.MoveTo(new Vector2(19, 29)); p.LineTo(new Vector2(19, 43)); p.MoveTo(new Vector2(12, 36)); p.LineTo(new Vector2(26, 36)); p.Stroke(); } }; return m.Gap(0, 0, 6);
        }
        public override void Tick(float dt) { base.Tick(dt); if (Controls.Now != shown) Fill(); }
    }
}
