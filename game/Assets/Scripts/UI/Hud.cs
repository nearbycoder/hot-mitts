using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace HotMitts
{
    /// <summary>
    /// What you see while playing. Bottom left the warmth and what is carried, top left the goal, top middle the thaw, top right the purse, bottom middle the tricks.
    /// With touch the tricks become buttons (Touch.cs) and the warmth moves to the middle, away from the thumbs.
    /// </summary>
    public class Hud : VisualElement
    {
        readonly Ui ui; Valley v; Game G => v.G; public bool Card => false;
        readonly VisualElement gear = Kit.Box().Fill(), safe = Kit.Box().Fill(), talk = Kit.Box().Fill(), left = Kit.Column(), right = Kit.Column(), stack = Kit.Column(), tricks = Kit.Row();
        readonly Marks marks = new Marks(); readonly Bubbles bubbles = new Bubbles(); readonly Thumbs touch; readonly Pops pops; readonly Moments stage = new Moments(); readonly ThawRibbon ribbon = new ThawRibbon(); readonly Embers embers = new Embers(); readonly Steam steam = new Steam(); readonly GoalTag goal = new GoalTag(); readonly Candle candle = new Candle();
        readonly Pouch basket = new Pouch("basket", More.Hex("a5e4ff"), More.Hex("3f9fe6"), true), net = new Pouch("net", More.Hex("ffd9e6"), More.Hex("f2779c")); readonly PurseTag seeds = new PurseTag("seed"), buttons = new PurseTag("button"), spools = new PurseTag("spool");
        readonly RoundPatch quilt = new RoundPatch(68, Kit.Plum, "quilt", .80f); readonly VisualElement quiltRow; readonly KeyCap quiltKey = new KeyCap(30); readonly TrickPatch[] row;
        readonly VisualElement prompt = Kit.Row(), line = Kit.Centre(), click = Kit.Row(Kit.Icon("u_mouse", 44).Gap(0, 0, 10), Kit.Text("Click to look around", 26, Color.white)); readonly KeyCap promptKey = new KeyCap(38); readonly Label lineText = Kit.Text("", 24, Color.white); readonly Fat promptText = new Fat(26, Color.white);
        readonly Drawing aim, aimRing; float aimWait, aimOpen, lineLeft, lineOpen, lineAge, lineLeast, lineUp, settle, promptOpen, clickWait, clickOpen, shown = 1, time, count; bool inReach, asked, touchMode, lefty; int affordable; string askKey, askText; Vector2 size, ribbonAt; Vector4 edge; Controls.Kind keys = (Controls.Kind)(-1);

        // what is still to be said. Only one thing speaks at a time: a banner or a card, the line above the buttons, or a new badge (see Menus.Toasts)
        readonly List<(string text, float stay)> said = new List<(string, float)>(); bool answer;
        /// <summary>Something is being said, or waits for its turn.</summary>
        public bool Talks => stage.On || stage.Waits || said.Count > 0 || lineLeft > 0 || lineOpen > 0;
        /// <summary>Something waits for its turn, so nobody should take longer than needed.</summary>
        public bool Waits => stage.Waits || said.Count > 0;
        /// <summary>Where the column on the right ends, from the top.</summary>
        public float Under => right.worldBound.yMax is var y && y > 0 ? y : 250;

        /// <summary>Extra room at the edges (left, top, right, bottom), as if the screen had a notch. For tests.</summary>
        public static Vector4 Notch;

        public Hud(Ui ui)
        {
            this.ui = ui; pickingMode = PickingMode.Ignore; this.Fill(); touch = new Thumbs(ui); pops = new Pops(Landed);
            aim = new Drawing((p, r) => { p.fillColor = Trim.Alpha(Kit.Ink, .55f); Trim.Disc(p, r.center, 7); p.fillColor = Kit.Cream; Trim.Disc(p, r.center, 4.4f); }).Size(16, 16); aimRing = new Drawing((p, r) => { p.lineWidth = 7; p.strokeColor = Trim.Alpha(Kit.Ink, .45f); Trim.Ring(p, r.center, 17); p.lineWidth = 3.5f; p.strokeColor = Kit.Honey; p.SetDashPattern(9.4f, 8.4f); p.lineCap = LineCap.Round; Trim.Ring(p, r.center, 17); }).Size(48, 48);
            row = new[]
            {
                new TrickPatch(Act.Toot, Kit.Honey, "u_toot", v => true, v => (v.Hero.TootLeft / 1.1f, 0), v => true),
                new TrickPatch(Act.Flash, Kit.Sky, "u_boil", v => v.G.Has(P.FlashBoil), v => (v.Hero.FlashLeft / v.G.FlashWait, v.Hero.FlashLeft), v => v.G.S.chips >= Game.ChipsPerPuff && v.G.S.puffs < v.G.NetRoom),
                new TrickPatch(Act.Fire, Kit.Orange, "u_fire", v => v.G.Has(P.Backdraft), v => (v.Hero.FireLeft / v.G.BackdraftWait, v.Hero.FireLeft), v => true),
                new TrickPatch(Act.Jump, Kit.Teal, "u_jump", v => v.G.Has(P.SteamHop), v => (0, 0), v => v.Hero.HopsLeft > 0, v => v.Hero.HopsLeft),
                new TrickPatch(Act.Home, Kit.Blue, "u_home", v => v.G.Has(K.SnowGlobe), v => (v.Hero.HomeLeft / Game.HomeWait, v.Hero.HomeLeft), v => true),
            };
            foreach (var t in row) tricks.Add(t); tricks.style.justifyContent = Justify.Center;
            prompt.Pad(12, 7); prompt.style.paddingRight = 20; Trim.Pill(prompt, 26, .72f); prompt.Add(promptKey.Gap(0, 0, 12)); prompt.Add(promptText); click.Pad(16, 8); click.style.paddingRight = 24; Trim.Pill(click, 30, .78f); line.Pad(24, 9); Trim.Pill(line, 24, .78f); line.Add(lineText.Wrap(700).Middle());
            quiltRow = Kit.Centre(quilt, quiltKey.At(null, null, null, -20)).Gap(0, 8, -10); right.style.alignItems = Align.FlexEnd; stack.style.alignItems = Align.FlexStart;
            stack.With(Kit.Row(basket, net.Gap(12)).Gap(0, 0, 0, 14), embers, steam.Gap(8, 9)); left.style.alignItems = Align.FlexStart; left.With(goal, candle.Gap(0, 12));
            safe.With(left, ribbon, right.With(seeds, buttons, spools, quiltRow), stack, tricks, Wide(prompt, 152)); gear.With(marks, Kit.Centre(aimRing, aim).Fill(), Kit.Centre(click.Gap(0, 190)).Fill(), touch, safe); aim.style.position = aimRing.style.position = Position.Absolute; Add(gear); Add(talk.With(pops.Low, bubbles, Wide(line, 134), stage)); line.parent.style.justifyContent = Justify.FlexEnd; Add(pops);
        }
        // a row over the whole width, so that what is in it stays in the middle
        static VisualElement Wide(VisualElement inside, float bottom) { var e = Kit.Centre(inside).At(0, null, 0, bottom); e.style.height = 60; return e; }

        /// <summary>A new valley has been built.</summary>
        public void Enter(Valley v)
        {
            this.v = v; G.Changed += () => count = 0; count = 0; aimWait = 0; askKey = askText = null; lineLeft = lineUp = 0; said.Clear(); settle = 2.2f; promptOpen = lineOpen = 0; marks.Clear_(); bubbles.Clear_(); pops.Clear_(); stage.Clear_(); goal.Reset(); ribbon.Reset(); embers.Reset(); var s = G.S; foreach (var t in row) t.Reset();
            bool Paid(Coin c) { for (int i = 0; i < s.patches.Length; i++) if (s.patches[i] > 0 && Patches.All[i].Coin == c) return true; return false; } bool Any(bool[] a) { foreach (bool b in a) if (b) return true; return false; } seeds.Reset(s.seeds, s.tally.seeds > 0 || Paid(Coin.Seed)); buttons.Reset(s.buttons, Any(s.hampers) || Paid(Coin.Button)); spools.Reset(s.spools, Any(s.neighbours) || s.size > 1);
        }
        /// <summary>Shows or hides everything. Hiding lets go of all touch buttons.</summary>
        public void Show(bool on) { if (on && !this.Shown()) { settle = 2.2f; shown = 0; } Kit.Show(this, on); touch.Release(); }

        // ---- what the game says ------------------------------------------------------------------------

        public void Pop(string icon, int n) { if (v == null || n <= 0) return; pops.Add(icon, n, Target(icon)); }
        VisualElement Target(string icon) => icon switch { "chip" => basket.Picture, "puff" => net.Picture, "seed" => seeds.Wake(), "button" => buttons.Wake(), "spool" => spools.Wake(), _ => null };
        void Landed(string icon) { switch (icon) { case "chip": basket.Kick(); break; case "puff": net.Kick(); break; case "seed": seeds.Kick(); break; case "button": buttons.Kick(); break; case "spool": spools.Kick(); break; } }
        /// <summary>One line. It waits until nothing else is being said; now: it answers something the player did and cannot wait. A line that it cuts short comes back afterwards.</summary>
        public void Say(string text, float seconds, bool now = false)
        {
            if (string.IsNullOrEmpty(text)) return; bool on = lineLeft > 0; if (on && lineText.text == text) { if (now) { lineLeft = Mathf.Max(lineLeft, seconds); line.Bounce(.06f); } return; }
            if (!now) { foreach (var q in said) if (q.text == text) return; said.Add((text, seconds)); return; } if (on && !answer && lineAge < lineLeast) said.Insert(0, (lineText.text, Mathf.Max(lineLeft, lineLeast))); Line(text, seconds, true);
        }
        const float Raised = 82; float lineRoom = 700, lineWide = 900; bool lineHigh; bool Prompted => asked && !touchMode && !v.Hero.Frozen && settle <= 0;
        void Line(string text, float seconds, bool now) { if (lineOpen > .5f) line.Bounce(.06f); lineText.Say(text); lineLeft = seconds; lineAge = 0; lineLeast = Mathf.Min(seconds, .7f + text.Length * .045f); answer = now; lineHigh = text.Length * 12.2f > lineRoom && !touchMode; }
        void Speak(float W, float dt, bool calm)
        {
            bool hold = v.Guide.Acting, fresh = lineOpen <= 0, badge = ui.Menus.Toasting; lineLeft -= dt; lineAge += dt; if (Waits && !hold && lineAge > lineLeast) lineLeft = Mathf.Min(lineLeft, 0); if (lineLeft <= 0 && lineOpen <= 0 && said.Count > 0 && !hold && !badge && !stage.On && !stage.Waits) { var (text, stay) = said[0]; said.RemoveAt(0); Line(text, stay, false); }
            lineOpen = Mathf.MoveTowards(lineOpen, lineLeft > 0 ? 1 : 0, dt * 6); Grow(line, lineOpen, calm); stage.Tick(W, dt, calm, hold || badge || lineLeft > 0 || lineOpen > 0 || settle > .2f);     // and two seconds after a scene nothing covers the view
            // just above the buttons. A long line goes above the bags as well, and a prompt that comes up gets the place: then the line stays above it until it has been read
            if (lineOpen > 0) lineHigh |= Prompted; float up = lineHigh && lineOpen > 0 || Prompted ? Raised : 0; if (fresh) lineUp = up; else if (lineUp != up) lineUp = Mathf.MoveTowards(Mathf.Lerp(lineUp, up, Ease.Towards(12, dt)), up, dt * 20); if (lineOpen > 0) line.parent.Move(0, -lineUp);
        }
        public void Over(Vector3 at, string icon, int n) { if (v != null && n > 0) pops.Over(at, icon, n); }
        /// <summary>What a scene has to say comes before what has been waiting since then.</summary>
        public void Banner(string title, string text) => stage.Banner(title, text, v != null && v.Guide && v.Guide.Acting);
        public void Prompt(string key, string text) { asked = key != null && text != null; if (!asked) return; if (key != askKey) promptKey.Say(askKey = key); if (text != askText) promptText.Say(askText = text); }
        public void Found(K id) { int n = 0; foreach (bool b in G.S.keepsakes) if (b) n++; stage.Keepsake(id, n); }
        public void Bubble(Transform who, string text) { if (who && !string.IsNullOrEmpty(text)) bubbles.Say(who, text); }

        // ---- every frame -------------------------------------------------------------------------------

        public void Tick(float dt)
        {
            if (v == null || !(layout.width > 10)) return; time += dt; var h = v.Hero; var s = G.S; bool calm = ui.LessMotion, busy = ui.Busy || v.Paused, scene = v.Eye.Borrowed; float W = layout.width, H = layout.height; Lay(W, H);
            shown = Mathf.MoveTowards(shown, busy || scene ? 0 : 1, dt * 5); gear.Fade(shown); talk.Fade(busy ? Mathf.Min(shown, 1) : 1); if (busy || scene) touch.Release(); else if (Controls.Down(Act.Quilt) && !h.Frozen && !h.Riding) ui.OpenQuilt();
            if (shown > .01f)
            {
                embers.Tick(h.Warmth / Game.CoalSeconds, G.Coals, h.Warmth < G.WarmthMax * .25f && !h.Home, dt, calm); steam.Tick(h.Breath / G.BreathMax, h.Tired > 0 || h.Breath < G.BreathMax * .2f, dt); basket.Tick(s.chips, G.BasketRoom, dt, calm); net.Tick(s.puffs, G.NetRoom, dt, calm); seeds.Tick(s.seeds, dt); buttons.Tick(s.buttons, dt); spools.Tick(s.spools, dt);
                ribbon.Behind(v.Eye, v.Wild.Sun, ribbonAt.x, ribbonAt.y, W, H); ribbon.Tick(s.finished ? 1 : v.ThawShown, dt, calm); goal.Tick(v.Guide, dt, calm, settle > 1); candle.Tick(v.Night, G, dt, calm); if (!touchMode) foreach (var t in row) t.Tick(v, dt, calm); Quilt(dt); Aim(dt, calm); marks.Tick(v, W, H, dt, calm, settle > .7f);
                promptOpen = Mathf.MoveTowards(promptOpen, Prompted && (lineOpen <= 0 || lineUp > Raised - 14) ? 1 : 0, dt * 6); Grow(prompt, promptOpen, calm); clickWait = Controls.WantLock ? clickWait + dt : 0; clickOpen = Mathf.MoveTowards(clickOpen, clickWait > .7f ? 1 : 0, dt * 6); Grow(click, clickOpen, calm); if (touchMode && !busy && !scene) touch.Tick(v, asked ? askText : null, affordable, dt, calm);
            }
            if (busy) return; settle = scene ? 2.2f : Mathf.Max(0, settle - dt); Speak(W, dt, calm); bubbles.Tick(v, W, H, dt); pops.Tick(v, W, H, dt, this);
        }
        static void Grow(VisualElement e, float k, bool calm) { e.Fade(k); if (k <= 0) return; e.Zoom(calm ? 1 : .75f + .25f * Ease.OutBack(k)); e.Move(0, calm ? 0 : (1 - k) * 14); }

        void Quilt(float dt)
        {
            count -= dt; if (count <= 0) { count = 1.5f; affordable = 0; foreach (var p in Patches.All) if (G.Ask(p.Id) == Game.Can.Yes && v.Night.Spares(p.Coin, p.Price[G.Level(p.Id)])) affordable++; if (G.CanGrow && v.Night.Spares(Coin.Spool, G.NextSizePrice)) affordable++; } // what the hearth of the Long Night is waiting for does not count
            bool on = !touchMode && (seeds.On || buttons.On || spools.On); quiltRow.Show(on); if (!on) return; quilt.Badge(affordable); quilt.Tick(dt, ui.LessMotion); quilt.style.opacity = affordable > 0 ? 1 : .82f;
        }

        void Aim(float dt, bool calm)
        {
            aimWait -= dt; if (aimWait <= 0) { aimWait = .08f; var cam = v.Eye.T; var chest = v.Hero.Chest; var dir = (cam.position + cam.forward * (Vector3.Distance(cam.position, chest) + 3) - chest).normalized; inReach = !v.Hero.Gliding && v.Hero.Target(dir, out _) >= 0; }
            aimOpen = Mathf.Lerp(aimOpen, inReach ? 1 : 0, Ease.Towards(16, dt)); aim.Zoom(1 + aimOpen * .35f); aimRing.Fade(aimOpen); aimRing.Zoom(1.7f - .7f * aimOpen); if (!calm && aimOpen > .02f) aimRing.Turn(time * 40);
        }

        /// <summary>Puts everything in its place when the screen, the hand or the kind of controls has changed.</summary>
        void Lay(float W, float H)
        {
            var a = App.Safe; float kx = W / Mathf.Max(1, Screen.width), ky = H / Mathf.Max(1, Screen.height); var e = new Vector4(a.xMin * kx, (Screen.height - a.yMax) * ky, (Screen.width - a.xMax) * kx, a.yMin * ky) + Notch; bool t = Controls.Now == Controls.Kind.Touch, l = ui.App.Profile.leftHanded;
            if (keys != Controls.Now) { keys = Controls.Now; foreach (var k in row) k.Name(); quiltKey.Say(Controls.Key(Act.Quilt)); } if (size.x == W && size.y == H && edge == e && touchMode == t && lefty == l) return;
            size = new Vector2(W, H); edge = e; touchMode = t; lefty = l; safe.style.left = e.x; safe.style.top = e.y; safe.style.right = e.z; safe.style.bottom = e.w; float w = W - e.x - e.z; bool slim = w < 1400; float band = slim ? 290 : 322;
            // in a narrow window the goal has no room beside the ribbon and hangs below it
            float beside = (w - band) / 2 - 44; left.At(24, beside < 200 ? 112 : 22); goal.Room(beside < 200 ? Mathf.Clamp(w - 300, 240, 430) : Mathf.Min(430, beside)); ribbon.At((w - band) / 2, 12); ribbonAt = new Vector2(e.x + (w - band) / 2, e.y + 12); ribbon.Width = band; stage.Top = e.y + 118; right.At(null, 20, t ? 116 : 26);
            stack.style.alignItems = t ? Align.Center : Align.FlexStart; stack.At(t ? 0 : 24, null, null, t ? 12 : 16); stack.style.right = t ? new StyleLength(0f) : StyleKeyword.Auto; steam.style.alignSelf = t ? Align.Center : Align.FlexStart;
            // the bags stay between the stick (its edge is 256 away from the side) and the jump button (357 from the other): they move over on a narrow screen and shrink when that is not enough
            float part = t ? Mathf.Min(1, (w - 268 - 369) / 400) : 1, over = t ? Mathf.Min(0, w / 2 - 369 - 200 * part) : 0; stack.style.transformOrigin = new TransformOrigin(Length.Percent(50), Length.Percent(100)); stack.Zoom(part); stack.Move(l ? -over : over, 0);
            // and what is said stays beside the buttons, in the middle if that leaves enough for a sentence
            float far = t ? 336 : 0, near = w - far * 2 < 520 ? 20 : far; line.parent.style.left = t ? (l ? far : near) + e.x : slim ? 420 : 0; line.parent.style.right = t ? (l ? near : far) + e.z : 0; line.parent.style.bottom = t ? 210 + e.w : 134 + e.w; lineWide = Mathf.Min(900, (t ? w - near - far : slim ? w - 440 : w - 40) - 48); lineRoom = t || slim ? lineWide : w - 430 * 2 - 48; lineText.style.maxWidth = lineWide;
            tricks.Show(!t); tricks.At(slim ? 420 : 0, null, 0, 46); tricks.Zoom(1); if (!t) touch.Release(); touch.Show(t); touch.Lay(W, H, e, l); pops.Clear_();
        }
    }

    // ---- left and right: what Coalby has -------------------------------------------------------------------

    /// <summary>The warmth in Coalby's belly: a tray of coals that burn down one after the other, from the right.</summary>
    public class Embers : VisualElement
    {
        class Coal { public VisualElement Box, Glow, Hot; public Spring Pop; public bool Lit; public float Heat; }
        readonly List<Coal> coals = new List<Coal>(); readonly VisualElement row = Kit.Box().Fill(); readonly Drawing flame, ice; int n; float step = 48, time, cold, at; const float Tall = 66;

        public Embers()
        {
            pickingMode = PickingMode.Ignore; this.Size(160, Tall); style.flexShrink = 0; Add(new Drawing(Box).Fill()); ice = new Drawing(Icicles).Fill(); Add(ice); Add(row);
            flame = new Drawing((p, r) => { Drop(p, r, 0, More.Hex("ff6a2a"), Kit.Ink); Drop(p, r, .24f, Kit.Honey, default); Drop(p, r, .5f, More.Hex("fff6c4"), default); }).Size(24, 34); flame.style.position = Position.Absolute; flame.style.transformOrigin = new TransformOrigin(Length.Percent(50), Length.Percent(92));
        }
        public void Reset() { row.Clear(); coals.Clear(); n = 0; cold = 0; }

        // the firebox: dark cloth that is warm at the bottom
        static void Box(Painter2D p, Rect r)
        {
            Trim.Slab(p, r, 24, 5, Kit.Night, More.Hex("5a2440")); Kit.Stitch(p, new Rect(6, 6, r.width - 12, r.height - 12), 18, new Color(1, .76f, .40f, .6f));
        }
        // a flame: a drop with a bent tip. small: how much is cut off all around
        static void Drop(Painter2D p, Rect r, float small, Color c, Color edge)
        {
            float w = r.width * (1 - small) * .5f, x = r.center.x, b = r.yMax - 2 - small * 3, h = (r.height - 4) * (1 - small); p.BeginPath(); p.MoveTo(new Vector2(x + w * .15f, b - h)); p.BezierCurveTo(new Vector2(x + w * .35f, b - h * .62f), new Vector2(x + w, b - h * .60f), new Vector2(x + w, b - h * .30f)); p.BezierCurveTo(new Vector2(x + w, b), new Vector2(x - w, b), new Vector2(x - w, b - h * .30f)); p.BezierCurveTo(new Vector2(x - w, b - h * .55f), new Vector2(x - w * .2f, b - h * .62f), new Vector2(x + w * .15f, b - h)); p.ClosePath(); if (edge.a > 0) { p.strokeColor = edge; p.lineWidth = 5; p.lineJoin = LineJoin.Round; p.Stroke(); } p.fillColor = c; p.Fill();
        }

        // hang below the tray when it gets cold
        static void Icicles(Painter2D p, Rect r)
        {
            p.strokeColor = More.Hex("bfeaff"); p.lineWidth = 3.5f; Kit.Round(p, new Rect(1, 1, r.width - 2, r.height + 2), 24); p.Stroke(); var rnd = new Rnd(9); for (float x = 22; x < r.width - 24; x += rnd.Range(11f, 24f)) { float w = rnd.Range(4f, 6.5f), l = rnd.Range(8f, 20f), y = r.height + 2; p.BeginPath(); p.MoveTo(new Vector2(x - w, y)); p.LineTo(new Vector2(x - w * .45f, y + l * .45f)); p.LineTo(new Vector2(x, y + l)); p.LineTo(new Vector2(x + w * .45f, y + l * .45f)); p.LineTo(new Vector2(x + w, y)); p.ClosePath(); p.fillColor = More.Hex("d9f4ff"); p.Fill(); }
        }

        // three lumps, each once cold and once glowing
        static readonly Vector2[][] Lumps = { new Vector2[] { new(.10f, .52f), new(.22f, .20f), new(.52f, .08f), new(.84f, .20f), new(.94f, .54f), new(.76f, .88f), new(.30f, .90f) }, new Vector2[] { new(.08f, .42f), new(.34f, .12f), new(.70f, .10f), new(.93f, .38f), new(.88f, .76f), new(.52f, .93f), new(.16f, .80f) }, new Vector2[] { new(.06f, .60f), new(.16f, .26f), new(.46f, .14f), new(.78f, .10f), new(.95f, .46f), new(.82f, .84f), new(.40f, .92f) } };
        static readonly Vector2[][] Crust = { new Vector2[] { new(.15f, .47f), new(.25f, .24f), new(.50f, .13f), new(.55f, .31f), new(.37f, .45f) }, new Vector2[] { new(.55f, .64f), new(.87f, .48f), new(.84f, .70f), new(.68f, .85f), new(.47f, .84f) }, new Vector2[] { new(.68f, .20f), new(.80f, .27f), new(.86f, .38f), new(.74f, .42f), new(.66f, .32f) } };
        static readonly Vector2[] turned = new Vector2[5];
        static void Lump(Painter2D p, Rect r, int kind, bool hot)
        {
            var l = Lumps[kind % 3]; float s = r.width; Vector2 At(float x, float y) => new Vector2(x * s, y * s); Trim.Blob(p, l, s, s * .13f); p.strokeColor = Kit.Ink; p.lineWidth = hot ? 4.5f : 5; p.lineJoin = LineJoin.Round; if (!hot) { p.strokeColor = More.Hex("0f0d2b"); } p.Stroke(); Trim.Blob(p, l, s, s * .13f);
            p.fillGradient = hot ? FillGradient.MakeRadialGradient(Trim.Ember, At(.5f, .56f), s * .52f, At(.5f, .56f), AddressMode.Clamp) : FillGradient.MakeLinearGradient(More.Hex("4a4372"), More.Hex("2c2652"), At(.3f, 0), At(.7f, 1), AddressMode.Clamp); p.Fill(); p.lineCap = LineCap.Round;
            p.fillColor = hot ? Trim.Alpha(More.Hex("8e2233"), .86f) : More.Hex("5b5484"); float a = kind * 2.2f, ca = Mathf.Cos(a), sa = Mathf.Sin(a); foreach (var q in Crust) { for (int i = 0; i < 5; i++) { var d = q[i] - new Vector2(.52f, .5f); turned[i] = new Vector2(.51f + d.x * ca - d.y * sa, .51f + d.x * sa + d.y * ca); } Trim.Blob(p, turned, s, s * .045f); p.Fill(); } p.strokeColor = hot ? Trim.Alpha(More.Hex("ffb27a"), .8f) : Trim.Alpha(Color.white, .30f); p.lineWidth = s * .05f; p.BeginPath(); p.MoveTo(At(.27f, .33f)); p.LineTo(At(.38f, .24f)); p.MoveTo(At(.64f, .23f)); p.LineTo(At(.75f, .29f)); p.Stroke();
        }

        void Set(int count)
        {
            bool first = n == 0; n = count; step = Mathf.Min(47, 356f / n); float s = step + 4; style.width = 28 + n * step; while (coals.Count < n) { int k = coals.Count; var c = new Coal { Box = Kit.Box(), Glow = Kit.Box(), Hot = new Drawing((p, r) => Lump(p, r, k, true)).Fill() }; c.Glow.style.backgroundImage = Trim.Glow; c.Glow.style.unityBackgroundImageTintColor = More.Hex("ff7a2a"); c.Glow.usageHints = c.Box.usageHints = UsageHints.DynamicTransform; c.Box.With(c.Glow.At(), new Drawing((p, r) => Lump(p, r, k, false)).Fill(), c.Hot); coals.Add(c); row.Add(c.Box); if (!first) c.Pop.V = 9; }
            for (int i = 0; i < n; i++) { var c = coals[i]; c.Box.At(12 + i * step, (Tall - s) / 2).Size(s, s); c.Glow.At(-s * .42f, -s * .42f).Size(s * 1.84f, s * 1.84f); } row.Add(flame);
        }

        /// <param name="warm">how many coals are still glowing, with the part of the last one</param>
        public void Tick(float warm, int count, bool freezing, float dt, bool calm)
        {
            if (count != n) Set(count); time += dt; cold = Mathf.MoveTowards(cold, freezing ? 1 : 0, dt * 1.6f); ice.Fade(cold); int last = Mathf.Min(n - 1, Mathf.CeilToInt(warm) - 1);
            for (int i = 0; i < n; i++)
            {
                var c = coals[i]; float f = Mathf.Clamp01(warm - i); bool lit = f > .002f; if (lit && !c.Lit) c.Pop.V = 10; c.Lit = lit; c.Heat = Mathf.Lerp(c.Heat, f, Ease.Towards(9, dt)); float flick = .93f + .07f * Mathf.Sin(time * (6 + i % 3) + i * 2.1f), k = c.Heat; c.Hot.Fade(k < .01f ? 0 : Mathf.Lerp(.5f, 1, k) * flick); c.Hot.Zoom(Mathf.Lerp(.45f, 1, Mathf.Sqrt(k))); c.Glow.Fade(k * (.50f + .12f * Mathf.Sin(time * 4.3f + i * 1.7f)));
                c.Box.Zoom(1 + c.Pop.Tick(0, 260, 13, dt) * (calm ? .3f : 1) + (lit ? cold * .10f * Mathf.Max(0, Mathf.Sin(time * 8)) : 0)); if (cold > 0 && !calm) c.Box.Move(Mathf.Sin(time * 43 + i) * 1.7f * cold, Mathf.Sin(time * 37 + i * 2) * 1.3f * cold);
            }
            flame.Fade(last >= 0 ? 1 : 0); if (last < 0) return; at = Mathf.Lerp(at, 12 + last * step + (step + 4) / 2 - 12, Ease.Towards(14, dt)); float part = Mathf.Clamp01(warm - last); flame.Move(at, -9 + (calm ? 0 : Mathf.Sin(time * 9))); flame.style.scale = new Scale(new Vector3(.72f + .24f * part + .05f * Mathf.Sin(time * 13), .62f + .38f * part + (calm ? .03f : .12f) * Mathf.Sin(time * 11 + Mathf.Sin(time * 5)), 1));
        }
    }

    /// <summary>Coalby's breath: a bar of steam that is only there while it is not full.</summary>
    public class Steam : VisualElement
    {
        const float Long = 178, Tall = 18; readonly Drawing fill; readonly VisualElement red = Kit.Box().Fill(); float part = 1, open, full;
        public Steam()
        {
            pickingMode = PickingMode.Ignore; this.Size(Long, Tall); style.flexShrink = 0; Trim.Pill(this, Tall / 2, .78f); style.overflow = Overflow.Hidden; fill = new Drawing((p, r) => { p.fillColor = More.Hex("fff8ea"); Kit.Round(p, new Rect(4, 4, r.width - 8, r.height - 8), 5); p.Fill(); Trim.Disc(p, new Vector2(r.width - 9, 9), 6.5f); Trim.Disc(p, new Vector2(r.width - 17, 7.5f), 5); p.fillColor = More.Hex("d8d3f0"); for (float x = 14; x < r.width - 22; x += 17) Trim.Disc(p, new Vector2(x, 13), 2.2f); }).Fill();
            red.style.backgroundColor = Trim.Alpha(Kit.Red, .9f); Add(red); Add(fill);
        }
        public void Tick(float have, bool tired, float dt) { part = Mathf.Lerp(part, have, Ease.Towards(18, dt)); full = have > .985f ? full + dt : 0; open = Mathf.MoveTowards(open, full > .35f ? 0 : 1, dt * 5); style.opacity = open; if (open <= 0) return; fill.Move(-(1 - part) * (Long - 14) - (part < .02f ? 20 : 0), 0); red.Fade(tired ? .55f + .45f * Mathf.Sin(Time.unscaledTime * 14) : 0); }
    }

    /// <summary>The basket or the net: a patch that fills up with what is in it.</summary>
    public class Pouch : VisualElement
    {
        const float Wide = 188, Tall = 60; public readonly VisualElement Picture; readonly Drawing fill, gold; readonly Fat num = new Fat(30, Color.white), room = new Fat(21, Kit.Cream), full = new Fat(30, Color.white, More.Hex("7a1f24"), "Full"); readonly VisualElement count; Spring wob; float part, golden, time; int had = -1, of = -1; bool was; readonly bool creak;
        public Pouch(string icon, Color light, Color dark, bool creak = false)
        {
            this.creak = creak; pickingMode = PickingMode.Ignore; this.Size(Wide, Tall); style.flexShrink = 0; usageHints = UsageHints.DynamicTransform; Add(new Cloth(Kit.Night, 20, 5, null, 6, false).Fill()); var clip = Kit.Box().At(3, 3, 3, 3); clip.style.overflow = Overflow.Hidden; clip.style.backgroundColor = Kit.Night; Trim.Corners(clip, 17); fill = Water(light, dark); gold = Water(Kit.Honey, More.Hex("f0552f")); clip.With(fill, gold); Add(clip); Add(new Drawing((p, r) => Kit.Stitch(p, new Rect(7, 7, r.width - 14, r.height - 14), 14, new Color(1, 1, 1, .5f), 2, 7, 6)).Fill());
            count = Kit.Row(num, room.Gap(1, 5)).At(64, 10); count.style.height = 40; Add(count); Add(full.At(68, 12)); Add(Picture = Kit.Icon(icon, 68).At(-7, -7)); full.Show(false);
        }
        // twice as high as the patch, so that its edge can drift up and down like a wave
        static Drawing Water(Color light, Color dark) => new Drawing((p, r) =>
        {
            float w = r.width - 8, u = Tall / 2; p.BeginPath(); p.MoveTo(new Vector2(-20, 0)); p.LineTo(new Vector2(w, 0)); for (float y = 0; y < r.height; y += u) p.QuadraticCurveTo(new Vector2(w + ((int)(y / u) % 2 == 0 ? 9 : -9), y + u / 2), new Vector2(w, y + u)); p.LineTo(new Vector2(-20, r.height)); p.ClosePath(); p.fillGradient = FillGradient.MakeLinearGradient(dark, light, Vector2.zero, new Vector2(w, 0), AddressMode.Clamp); p.Fill();
            p.strokeColor = new Color(1, 1, 1, .20f); p.lineWidth = 2; p.SetDashPattern(5, 6); p.lineCap = LineCap.Round; p.BeginPath(); for (float x = -r.height; x < w; x += 24) { p.MoveTo(new Vector2(Mathf.Max(0, x), Mathf.Max(0, -x))); float end = Mathf.Min(r.height, w - x - 8); p.LineTo(new Vector2(x + end, end)); } p.Stroke();
        }).At(0, 0).Size(Wide + 4, Tall * 2);
        /// <summary>Something landed in it.</summary>
        public void Kick(float by = 1) { wob.V = Mathf.Min(wob.V + 2.4f * by, 4); }
        public void Tick(int have, int max, float dt, bool calm)
        {
            time += dt; if (have != had) { num.Say(Trim.Num(have)); had = have; } if (max != of) { if (of >= 0) this.Bounce(); of = max; room.Say("/" + Trim.Num(max)); num.style.fontSize = max >= 1000 ? 24 : 30; room.style.fontSize = max >= 1000 ? 18 : 21; }
            bool isFull = have >= max && max > 0; if (isFull != was) { was = isFull; full.Show(isFull); count.Show(!isFull); if (isFull) { Kick(1.6f); if (creak) App.Me.Sound.Play("basket_creak", .4f); } } float want = max > 0 ? Mathf.Clamp01(have / (float)max) : 0; part = Mathf.Lerp(part, want, Ease.Towards(9, dt)); golden = Mathf.MoveTowards(golden, isFull ? 1 : 0, dt * 5);
            float x = part <= .002f ? -Wide - 12 : Mathf.Lerp(-Wide + 52, 14, part), y = calm ? 0 : -(time * 16 % Tall); fill.Move(x, y); gold.Move(x, y); gold.Fade(golden); float k = wob.Tick(0, 240, 12, dt) * (calm ? .3f : 1); style.scale = new Scale(new Vector3(1 + k * .35f, 1 - k * .5f, 1)); Picture.Zoom(1 + Mathf.Abs(k) * 1.3f + (isFull && !calm ? .05f * Mathf.Sin(time * 5) : 0)); Picture.Turn(k * 50);
        }
    }

    /// <summary>One kind of money: a number that counts up and a picture that bounces. Not there until there has been some.</summary>
    public class PurseTag : VisualElement
    {
        readonly Label num = Kit.Text("0", 29, Kit.Ink, true); readonly VisualElement picture; float shown; int told = -1; Spring wob; public bool On { get; private set; }
        public PurseTag(string icon) { pickingMode = PickingMode.Ignore; style.height = 46; style.marginBottom = 12; style.flexShrink = 0; style.minWidth = 108; style.flexDirection = FlexDirection.Row; style.alignItems = Align.Center; style.justifyContent = Justify.FlexEnd; this.Pad(22, 0); style.paddingRight = 60; Add(new Cloth(Kit.Cream, 23, 5, Trim.Alpha(Kit.Orange, .55f), 5).Fill()); Add(num); Add(picture = Kit.Icon(icon, 64).At(null, -9, -8)); this.Show(false); }
        public void Reset(int n, bool on) { shown = n; told = -1; On = on || n > 0; this.Show(On); }
        /// <summary>The first one is on its way.</summary>
        public VisualElement Wake() { if (!On) { On = true; this.Show(true); this.PopIn(); } return picture; }
        public void Kick() => wob.V = Mathf.Min(wob.V + 6, 8);
        public void Tick(int have, float dt) { if (!On) { if (have <= 0) return; Wake(); } shown = Mathf.MoveTowards(shown, have, dt * Mathf.Max(8, Mathf.Abs(have - shown) * 5)); int n = Mathf.RoundToInt(shown); if (n != told) { told = n; num.Say(Trim.Num(n)); } float k = wob.Tick(0, 230, 11, dt); picture.Zoom(1 + k * .9f); picture.Turn(-k * 34); }
    }

    // ---- bottom middle: tricks ----------------------------------------------------------------------------

    /// <summary>A round patch with a picture. A shadow sweeps away while something gets ready again.</summary>
    public class RoundPatch : VisualElement
    {
        readonly float d; readonly Color colour; readonly Drawing sweep, flash, shine; readonly Label badge; readonly Fat wait; readonly VisualElement badgeBox; public readonly VisualElement Picture; float part, longest, glow, press, time; int secs = -1, many = -1; Spring pop; public bool Held;
        public RoundPatch(float d, Color colour, string icon, float picture = .66f)
        {
            this.d = d; this.colour = colour; pickingMode = PickingMode.Ignore; this.Size(d, d); style.flexShrink = 0; usageHints = UsageHints.DynamicTransform; Add(new Drawing(Face).Fill()); var grain = Kit.Box().Fill(); grain.style.backgroundImage = Kit.Weave; grain.style.backgroundRepeat = new BackgroundRepeat(Repeat.Repeat, Repeat.Repeat); grain.style.backgroundSize = new BackgroundSize(48, 48); Trim.Corners(grain, d / 2); Add(grain);
            float s = d * picture; Add(Picture = Kit.Icon(icon, s).At((d - s) / 2, (d - s) / 2)); sweep = new Drawing(Sweep).Fill(); Add(sweep); flash = new Drawing((p, r) => { p.fillColor = Kit.Cream; Trim.Disc(p, r.center, r.width / 2); }).Fill(); Add(flash); flash.Show(false);
            var clip = Kit.Box().Fill(); clip.style.overflow = Overflow.Hidden; Trim.Corners(clip, d / 2); shine = new Drawing((p, r) => { p.fillColor = new Color(1, 1, 1, .55f); p.BeginPath(); p.MoveTo(new Vector2(r.width * .55f, 0)); p.LineTo(new Vector2(r.width, 0)); p.LineTo(new Vector2(r.width * .45f, r.height)); p.LineTo(new Vector2(0, r.height)); p.ClosePath(); p.Fill(); }).At(0, 0).Size(d * .5f, d); clip.Add(shine); shine.Show(false); Add(clip);
            wait = new Fat(Mathf.Max(22, d * .36f), Color.white); Add(Kit.Centre(wait).Fill()); badge = Kit.Text("", 20, Color.white, true).Middle(); badgeBox = Kit.Centre(badge).At(null, -8, -8); badgeBox.style.minWidth = badgeBox.style.height = 30; badgeBox.Pad(5, 0); Trim.Corners(badgeBox, 15); badgeBox.style.backgroundColor = Kit.Red; Trim.Border(badgeBox, Kit.Cream, 2.5f); Add(badgeBox); badgeBox.Show(false);
        }
        void Face(Painter2D p, Rect r)
        {
            var c = r.center; float q = r.width / 2; p.fillColor = new Color(.05f, .03f, .16f, .28f); Trim.Disc(p, c + Vector2.up * 7, q + 2); p.fillColor = Kit.Dark(colour, .34f); Trim.Disc(p, c + Vector2.up * 5, q); p.fillGradient = FillGradient.MakeRadialGradient(Kit.Light(colour, .22f), colour, c - new Vector2(0, q * .55f), q * 1.5f, c - new Vector2(0, q * .55f), AddressMode.Clamp); Trim.Disc(p, c, q);
            p.strokeColor = new Color(1, 1, 1, .75f); p.lineWidth = 2.2f; p.lineCap = LineCap.Round; float ring = q - 6.5f, all = 2 * Mathf.PI * ring, step = all / Mathf.Round(all / 13); p.SetDashPattern(step * .56f, step * .44f); Trim.Ring(p, c, ring);
        }
        void Sweep(Painter2D p, Rect r) { if (part <= 0) return; p.fillColor = new Color(.09f, .07f, .25f, .66f); if (part > .995f) { Trim.Disc(p, r.center, r.width / 2); return; } p.BeginPath(); p.MoveTo(r.center); p.Arc(r.center, r.width / 2, -90f, -90 + 360 * part, ArcDirection.Clockwise); p.ClosePath(); p.Fill(); }

        /// <summary>left: 1 just used, 0 ready. seconds: shown as a number when it takes long.</summary>
        public void Wait(float left, float seconds)
        {
            left = Mathf.Clamp01(left); if (left > part) longest = 0; longest = Mathf.Max(longest, seconds); if (left <= 0 && part > 0 && longest > 3) { pop.V = 8; glow = 1; App.Me.Sound.Play("cup_clink", .30f, 1.25f); } if (left != part && (left <= 0 || Mathf.Abs(left - drawn) > .006f)) { drawn = left; part = left; sweep.Redo(); } int n = seconds > 1.6f ? Mathf.CeilToInt(seconds) : 0; if (n != secs) { secs = n; wait.Say(n > 0 ? Trim.Num(n) : ""); }
        }
        float drawn;
        /// <summary>A number in the corner; with one the patch glints now and then.</summary>
        public void Badge(int n) { if (n == many) return; bool more = n > many && many >= 0; many = n; badgeBox.Show(n > 0); if (n <= 0) return; badge.Say(Trim.Num(n)); if (more) { badgeBox.Bounce(.5f); pop.V = 5; } }
        public void Kick(float by = 6) => pop.V = by;
        public void Tick(float dt, bool calm)
        {
            time += dt; press = Mathf.Lerp(press, Held ? 1 : 0, Ease.Towards(26, dt)); float k = pop.Tick(0, 240, 13, dt) * (calm ? .3f : 1); this.Zoom(1 + k * .8f - press * .07f); this.Move(0, press * 4); if (glow > 0) { glow = Mathf.Max(0, glow - dt * 2.6f); flash.Fade(glow * .8f); }
            float t = many > 0 ? time % 2.8f / .55f : 2; bool on = t < 1; if (on != shine.Shown()) shine.Show(on); if (on) shine.Move(Mathf.Lerp(-d * .6f, d * 1.1f, t), 0);
        }
    }

    /// <summary>A key on the keyboard or a button on the gamepad.</summary>
    public class KeyCap : VisualElement
    {
        readonly Label text; public KeyCap(float tall = 32) { pickingMode = PickingMode.Ignore; text = Kit.Text("", Mathf.Max(20, tall * .58f), Kit.Ink, true).Middle(); style.height = tall; style.minWidth = tall; style.alignItems = Align.Center; style.justifyContent = Justify.Center; style.flexShrink = 0; this.Pad(tall * .22f, 0); style.backgroundColor = Kit.Cream; Trim.Corners(this, tall * .3f); Trim.Border(this, Kit.Ink, 2.5f); style.borderBottomWidth = 6; style.borderBottomColor = More.Hex("8a5a3c"); Add(text); }
        public void Say(string key) => text.Say(key);
    }

    /// <summary>One of Coalby's tricks in the row at the bottom, with its key.</summary>
    public class TrickPatch : VisualElement
    {
        readonly Act act; readonly RoundPatch patch; readonly KeyCap key = new KeyCap(30); readonly VisualElement pips; readonly Func<Valley, bool> own, can; readonly Func<Valley, (float, float)> wait; readonly Func<Valley, int> spare; bool on, known; float dim = 1; int told = -1;
        public TrickPatch(Act act, Color colour, string icon, Func<Valley, bool> own, Func<Valley, (float, float)> wait, Func<Valley, bool> can, Func<Valley, int> spare = null)
        {
            this.act = act; this.own = own; this.wait = wait; this.can = can; this.spare = spare; pickingMode = PickingMode.Ignore; style.alignItems = Align.Center; this.Gap(6, 0, 6); Add(patch = new RoundPatch(74, colour, icon, .68f)); Add(key.At(null, null, null, -20)); pips = Kit.Row().At(null, -10); if (spare != null) { for (int i = 0; i < 3; i++) { var p = Kit.Box().Size(16, 16).Gap(2, 0, 2); Trim.Corners(p, 8); Trim.Border(p, Kit.Ink, 2.5f); pips.Add(p); } Add(pips); } this.Show(false); Name();
        }
        public void Name() => key.Say(Controls.Key(act)); public void Reset() { known = false; on = false; told = -1; }
        public void Tick(Valley v, float dt, bool calm)
        {
            bool mine = own(v); if (mine != on || !known) { this.Show(mine); if (mine && known) { this.PopIn(.4f); patch.Kick(9); } on = mine; known = true; } if (!on) return; var (part, seconds) = wait(v); patch.Wait(part, seconds); patch.Held = Controls.Held(act); patch.Tick(dt, calm); dim = Mathf.Lerp(dim, can(v) ? 1 : .55f, Ease.Towards(10, dt)); patch.Picture.style.opacity = dim;
            if (spare == null) return; int n = spare(v), all = v.G.Hops; if (n * 10 + all == told) return; told = n * 10 + all; for (int i = 0; i < pips.childCount; i++) { pips[i].Show(i < all && all > 1); pips[i].style.backgroundColor = i < n ? Kit.Cream : Kit.Plum; }
        }
    }

    // ---- top: the thaw, the goal and the long night --------------------------------------------------------

    /// <summary>How much of the valley is free: a ribbon that turns from winter to spring while the sun travels along it, with a flag for every season.</summary>
    public class ThawRibbon : VisualElement
    {
        static readonly float[] Seasons = { .15f, .35f, .55f, .75f, .95f }; static readonly Color[] Flags = { Kit.Sky, Kit.Teal, Kit.Mint, Kit.Honey, Kit.Orange };
        readonly Drawing band; readonly VisualElement say, sun = Kit.Icon(null, 62); readonly Fat num = new Fat(24, Color.white); float w = 430, shown = -1, drawn = -1, time; int told = -1, season = -1; string face; Spring hop; const float Top = 24, Tall = 30, In = 34;
        public ThawRibbon() { pickingMode = PickingMode.Ignore; style.height = 92; band = new Drawing(Band).Fill(); Add(band); Add(sun.At(0, Top + Tall / 2 - 31)); var under = Kit.Centre(num).At(-50, Top + Tall + 6).Size(100, 30); Add(under); say = under; sun.usageHints = say.usageHints = usageHints = UsageHints.DynamicTransform; }
        float clear, dim, over, from; /// <summary>The Sun looks out from behind the ribbon: then the ribbon steps back, so that nobody has to look past it into his eyes.</summary>
        public void Behind(Eye eye, SunFace sun, float left, float top, float W, float H)
        {
            var p = Marks.Point(eye, sun.At, W, H); if (p.z < 1) { over = 0; return; } float r = sun.Radius * .5f * H / Mathf.Tan(eye.Cam.fieldOfView * .5f * Mathf.Deg2Rad) / p.z, x = Mathf.Min(p.x + r * .62f, left + w - 14) - Mathf.Max(p.x - r * .62f, left + 14), y = Mathf.Min(p.y - r * .02f, top + 84) - Mathf.Max(p.y - r * .48f, top + Top - 8); over = Mathf.Clamp01(Mathf.Min(x, y) / 22); from = p.x - r * .62f - left;
        }
        public float Width { set { w = value; style.width = value; drawn = -1; } } public void Reset() { shown = drawn = -1; season = told = -1; }
        float X(float part) => In + (w - In * 2) * part;

        void Band(Painter2D p, Rect r)
        {
            float a = In - 14, b = w - In + 14, at = X(Mathf.Max(0, drawn)), y0 = Top, y1 = Top + Tall; Color winter = More.Hex("4f86d9"), spring = More.Hex("46b978");
            // tails, folded behind
            void Tail(float x, float d, Color c) { p.fillColor = Kit.Dark(c, .30f); p.BeginPath(); p.MoveTo(new Vector2(x, y0 + 9)); p.LineTo(new Vector2(x - d * 34, y0 + 9)); p.LineTo(new Vector2(x - d * 22, y0 + 9 + Tall / 2)); p.LineTo(new Vector2(x - d * 34, y1 + 9)); p.LineTo(new Vector2(x, y1 + 9)); p.ClosePath(); p.Fill(); p.fillColor = Kit.Dark(c, .55f); p.BeginPath(); p.MoveTo(new Vector2(x - d * 14, y1)); p.LineTo(new Vector2(x, y1)); p.LineTo(new Vector2(x, y1 + 9)); p.ClosePath(); p.Fill(); }
            p.fillColor = new Color(.05f, .03f, .16f, .25f); Kit.Round(p, new Rect(a - 2, y0 + 4, b - a + 4, Tall + 5), 4); p.Fill(); Tail(a + 14, 1, drawn > .01f ? spring : winter); Tail(b - 14, -1, drawn > .99f ? spring : winter);
            for (int i = 0; i < Seasons.Length; i++) { float x = X(Seasons[i]); bool done = drawn >= Seasons[i]; p.strokeColor = Kit.Ink; p.lineWidth = 6; p.lineCap = LineCap.Round; p.BeginPath(); p.MoveTo(new Vector2(x, y0 + 4)); p.LineTo(new Vector2(x, 4)); p.Stroke(); p.BeginPath(); p.MoveTo(new Vector2(x, 4)); p.LineTo(new Vector2(x + 19, 10)); p.LineTo(new Vector2(x, 17)); p.ClosePath(); p.lineJoin = LineJoin.Round; p.Stroke(); p.fillColor = done ? Flags[i] : More.Hex("a9b4d6"); p.Fill(); p.strokeColor = Kit.Cream; p.lineWidth = 2.5f; p.BeginPath(); p.MoveTo(new Vector2(x, y0 + 4)); p.LineTo(new Vector2(x, 4)); p.Stroke(); }
            p.fillColor = winter; p.BeginPath(); Box(a, b); p.Fill(); if (at > a) { p.fillColor = spring; p.BeginPath(); Box(a, at); p.Fill(); } void Box(float l, float q) { p.MoveTo(new Vector2(l, y0)); p.LineTo(new Vector2(q, y0)); p.LineTo(new Vector2(q, y1)); p.LineTo(new Vector2(l, y1)); p.ClosePath(); }
            p.fillColor = new Color(1, 1, 1, .12f); p.BeginPath(); p.MoveTo(new Vector2(a, y0)); p.LineTo(new Vector2(b, y0)); p.LineTo(new Vector2(b, y0 + 9)); p.LineTo(new Vector2(a, y0 + 9)); p.ClosePath(); p.Fill();
            // embroidery: snow on the right of the sun, flowers on the left
            for (float x = a + 18; x < b - 8; x += 25) { var c = new Vector2(x, y0 + Tall / 2 + ((int)((x - a) / 25) % 2 == 0 ? -3 : 3)); if (x < at) { p.fillColor = (int)((x - a) / 25) % 3 == 0 ? Kit.Rose : Kit.Cream; for (int k = 0; k < 5; k++) { float t = k * 1.2566f + x; Trim.Disc(p, c + new Vector2(Mathf.Cos(t), Mathf.Sin(t)) * 3.6f, 2.7f); } p.fillColor = Kit.Honey; Trim.Disc(p, c, 2.2f); } else { p.strokeColor = new Color(1, 1, 1, .72f); p.lineWidth = 1.8f; p.BeginPath(); for (int k = 0; k < 3; k++) { var q = new Vector2(Mathf.Cos(k * 1.0472f + .5f), Mathf.Sin(k * 1.0472f + .5f)) * 5; p.MoveTo(c - q); p.LineTo(c + q); } p.Stroke(); } }
            p.strokeColor = new Color(1, 1, 1, .7f); p.lineWidth = 2; p.SetDashPattern(7, 6); p.BeginPath(); p.MoveTo(new Vector2(a + 3, y0 + 4)); p.LineTo(new Vector2(b - 3, y0 + 4)); p.MoveTo(new Vector2(a + 3, y1 - 4)); p.LineTo(new Vector2(b - 3, y1 - 4)); p.Stroke();
        }

        public void Tick(float thaw, float dt, bool calm)
        {
            time += dt; clear = Mathf.MoveTowards(clear, over, dt * 2.2f); dim = Mathf.MoveTowards(dim, Mathf.Clamp01((X(thaw) + 31 - from) / 46), dt * 2.2f); this.Fade(Mathf.Lerp(1, .66f, clear)); sun.Fade(Mathf.Lerp(1, .42f, clear * dim)); shown = shown < 0 ? thaw : Mathf.Lerp(shown, thaw, Ease.Towards(4, dt)); if (Mathf.Abs(shown - drawn) > .002f || drawn < 0) { drawn = shown; band.Redo(); } float x = X(shown), k = hop.Tick(0, 160, 9, dt); sun.Move(x - 31, calm ? 0 : Mathf.Sin(time * 1.6f) * 1.6f - Mathf.Abs(k) * 20); sun.Turn(calm ? 0 : Mathf.Sin(time * .9f) * 5 + k * 40); sun.Zoom(1 + Mathf.Abs(k) * .5f); say.Move(x, 0);
            var want = thaw >= .95f ? "sun_awake" : thaw < .35f ? "sun_sleep" : "sun"; if (want != face) { face = want; Kit.Show(sun, Kit.HasIcon(want) ? want : "sun"); } int s = 0; foreach (float f in Seasons) if (thaw >= f) s++; if (s != season) { if (season >= 0 && s > season) hop.V = 9; season = s; }
            int t = Mathf.FloorToInt(thaw * 1000 + .01f); if (t >= 100) t = t / 10 * 10; if (t == told) return; told = t; num.Say(t == 0 ? "0%" : t >= 100 ? Trim.Num(t / 10) + "%" : (t / 10) + "." + (t % 10) + "%");
        }
    }

    /// <summary>What to do next, on a tag that is sewn on anew every time.</summary>
    public class GoalTag : VisualElement
    {
        readonly Cloth cloth = new Cloth(Kit.Cream, 20, 5, null, 7, false); readonly VisualElement picture = Kit.Icon(null, 58), bar = Kit.Box(), fill = Kit.Box(); readonly Label text = Kit.Text("", 23, Kit.Ink); readonly Drawing seam, needle; readonly List<Vector2> line = new List<Vector2>(); string goal, icon; int turn = -1; bool met; float sewn = 1, open, leave = -1, part = -1, width = 400; Vector2 tip; float tipTurn;
        public GoalTag()
        {
            pickingMode = PickingMode.Ignore; usageHints = UsageHints.DynamicTransform; Add(cloth.Fill()); style.flexDirection = FlexDirection.Row; style.alignItems = Align.Center; this.Pad(16, 12); style.paddingRight = 24; style.minHeight = 76; style.transformOrigin = new TransformOrigin(0, 0); text.style.unityTextAlign = TextAnchor.MiddleLeft;
            bar.style.height = 13; bar.style.width = Length.Percent(100); bar.style.minWidth = 150; bar.style.marginTop = 7; bar.style.backgroundColor = More.Hex("dcc79b"); Trim.Corners(bar, 6.5f); bar.style.overflow = Overflow.Hidden; fill.style.height = 13; fill.style.backgroundColor = Kit.Teal; Trim.Corners(fill, 6.5f); bar.Add(fill); Add(picture.Gap(0, 0, 12)); Add(Kit.Column(text, bar)); seam = new Drawing(Seam).Fill(); Add(seam);
            needle = new Drawing((p, r) => { p.lineCap = LineCap.Round; p.strokeColor = Kit.Ink; p.lineWidth = 7; p.BeginPath(); p.MoveTo(new Vector2(4, 8)); p.LineTo(new Vector2(40, 8)); p.Stroke(); p.strokeColor = More.Hex("e9ecff"); p.lineWidth = 3.5f; p.Stroke(); p.strokeColor = Kit.Ink; p.lineWidth = 1.6f; p.BeginPath(); p.MoveTo(new Vector2(6, 8)); p.LineTo(new Vector2(11, 8)); p.Stroke(); }).At(0, 0).Size(44, 16); needle.style.transformOrigin = new TransformOrigin(0, Length.Percent(50)); Add(needle); this.Show(false);
        }
        public void Room(float w) { width = w; text.Wrap(w - 112); } public void Reset() { goal = icon = null; turn = -1; leave = -1; open = 0; this.Show(false); }

        void Seam(Painter2D p, Rect r)
        {
            line.Clear(); const float q = 13, e = 7; void Arc(float cx, float cy, float from) { for (int i = 0; i <= 5; i++) { float a = (from + i * 18) * Mathf.Deg2Rad; line.Add(new Vector2(cx + Mathf.Cos(a) * q, cy + Mathf.Sin(a) * q)); } } Arc(r.width - e - q, e + q, -90); Arc(r.width - e - q, r.height - e - q, 0); Arc(e + q, r.height - e - q, 90); Arc(e + q, e + q, 180); line.Add(line[0]);
            float all = 0; for (int i = 1; i < line.Count; i++) all += (line[i] - line[i - 1]).magnitude; float left = all * sewn, step = all / Mathf.Round(all / 13.5f); p.strokeColor = Kit.Orange; p.lineWidth = 2.6f; p.lineCap = LineCap.Round; p.SetDashPattern(step * .58f, step * .42f); p.BeginPath(); p.MoveTo(line[0]); for (int i = 1; i < line.Count && left > 0; i++) { float l = (line[i] - line[i - 1]).magnitude; var to = l <= left ? line[i] : Vector2.Lerp(line[i - 1], line[i], left / l); p.LineTo(to); tip = to; tipTurn = Mathf.Atan2(line[i].y - line[i - 1].y, line[i].x - line[i - 1].x) * Mathf.Rad2Deg; left -= l; } p.Stroke();
        }

        public void Tick(Guide g, float dt, bool calm, bool hold)
        {
            if (leave < 0 && goal != null)
            {
                // only a goal that has been reached gets its tick and comes off the thread. One that gives way to another slides back to where it came from, and after a scene it is simply gone
                if (g.GoalMet == turn) { leave = 0; met = true; if (Kit.HasIcon("u_check")) Kit.Show(picture, "u_check"); cloth.Colour = More.Hex("c9f2cf"); fill.style.width = Length.Percent(100); picture.Bounce(.4f); }
                else if (g.Goal != null && g.GoalTurn == turn) { if (g.Goal != goal) text.Say(goal = g.Goal); if (g.GoalIcon != icon) Kit.Show(picture, icon = g.GoalIcon); }
                else if (hold) { goal = null; this.Show(false); } else { leave = 0; met = false; needle.Show(false); }
            }
            if (leave >= 0)
            {
                leave += dt; float k = met ? Mathf.Clamp01((leave - .7f) / .4f) : Mathf.Clamp01(leave / .28f); if (met && !calm) { this.Turn(k * k * 26); this.Move(-k * 40, k * k * 120); } else if (!calm) { this.Move(-Ease.InCubic(k) * (width + 60), 0); this.Turn(k * -3); } style.opacity = met || calm ? 1 - k : Mathf.Clamp01((1 - k) * 3); if (k < 1) return; leave = -1; goal = null; this.Show(false);
            }
            if (goal == null) { if (hold || g.Goal == null || g.GoalTurn == turn || g.GoalTurn == g.GoalMet) return; Enter(g); }
            if (open < 1) { open = Mathf.Min(1, open + dt / .5f); style.opacity = Mathf.Clamp01(open * 3); this.Move(calm ? 0 : (Ease.OutBack(open, 1.1f) - 1) * (width + 40), 0); this.Turn(calm ? 0 : (1 - Ease.OutBack(open)) * -5); } else if (sewn < 1) { sewn = Mathf.Min(1, sewn + dt / .85f); seam.Redo(); if (sewn >= 1) picture.Bounce(.3f); } bool sewing = open >= 1 && sewn < 1 && !calm; if (needle.Shown() != sewing) needle.Show(sewing); if (sewing) { needle.Move(tip.x, tip.y - 8 + Mathf.Sin(sewn * 90) * 3); needle.Turn(tipTurn + Mathf.Sin(sewn * 90) * 14); }
            if (g.GoalPart != part) { bool had = part >= 0; part = g.GoalPart; bar.Show(part >= 0); fill.style.width = Length.Percent(Mathf.Clamp01(part) * 100); if (!had) return; }
        }
        void Enter(Guide g) { turn = g.GoalTurn; goal = g.Goal; icon = g.GoalIcon; text.Say(goal); Kit.Show(picture, icon); cloth.Colour = Kit.Cream; open = sewn = 0; part = -2; tip = Vector2.zero; this.Show(true); this.Turn(0); style.opacity = 0; seam.Redo(); }
    }

    /// <summary>The Long Night: a candle that burns down until the hearth wants its fuel.</summary>
    public class Candle : VisualElement
    {
        readonly Label title = Kit.Text("", 25, Kit.Cream, true), time = Kit.Text("", 25, Kit.Honey, true), need = Kit.Text("", 24, Color.white, true), fed = Kit.Text("Fed and happy", 22, Kit.Mint, true); readonly VisualElement coin = Kit.Icon(null, 42), wants, glow = Kit.Box(), flame; readonly Drawing wax; float part = 1, drawn = -1, t; int secs = -1, had = -1, of = -1; Coin kind = (Coin)(-1); const float High = 76;
        public Candle()
        {
            pickingMode = PickingMode.Ignore; style.flexDirection = FlexDirection.Row; this.Pad(18, 10); style.paddingRight = 26; style.minHeight = 108; usageHints = UsageHints.DynamicTransform; Add(new Drawing((p, r) => { Trim.Slab(p, r, 22, 5, More.Hex("2a2560"), More.Hex("4a2440")); Kit.Stitch(p, new Rect(7, 7, r.width - 14, r.height - 14), 15, Trim.Alpha(Kit.Honey, .6f)); }).Fill()); var stand = Kit.Box().Size(62, 96).Gap(0, -4, 12); wax = new Drawing(Wax).Fill(); glow.style.backgroundImage = Trim.Glow; glow.style.unityBackgroundImageTintColor = Kit.Orange;
            flame = new Drawing((p, r) => { p.fillColor = More.Hex("ff8a3c"); Trim.Drop(p, r.center + Vector2.up * 5, 8, 24); p.fillColor = More.Hex("fff2b0"); Trim.Drop(p, r.center + Vector2.up * 7, 4.5f, 13); }).At(16, 0).Size(30, 34); flame.style.transformOrigin = new TransformOrigin(Length.Percent(50), Length.Percent(85)); stand.With(glow.At(-29, -42).Size(120, 120), wax, flame); wants = Kit.Row(coin.Gap(-4, 0, 6), need); Add(stand); var side = Kit.Column(Kit.Row(title, time.Gap(14)), wants.Gap(0, 4), fed.Gap(0, 8)); side.style.justifyContent = Justify.Center; Add(side); this.Show(false);
        }
        void Wax(Painter2D p, Rect r)
        {
            float b = r.height - 8, h = 12 + (High - 34) * part, y = b - h, x = r.center.x, w = 13; p.lineJoin = LineJoin.Round; p.strokeColor = Kit.Ink; p.lineWidth = 5; p.fillColor = Kit.Brown; Kit.Round(p, new Rect(x - 25, b - 5, 50, 11), 5); p.Stroke(); p.Fill(); p.BeginPath(); p.MoveTo(new Vector2(x, y + 3)); p.LineTo(new Vector2(x, y - 5)); p.lineCap = LineCap.Round; p.lineWidth = 3; p.Stroke(); p.lineWidth = 5; Kit.Round(p, new Rect(x - w, y, w * 2, h), 5); p.Stroke(); p.fillColor = More.Hex("fff1d2"); p.Fill();
            p.fillColor = More.Hex("ffd9a0"); Kit.Round(p, new Rect(x + 3, y + 2, w - 4, h - 3), 4); p.Fill(); p.fillColor = Color.white; Kit.Round(p, new Rect(x - w - 2, y + 1, 8, Mathf.Min(h * .7f, 20)), 4); p.Fill(); Kit.Round(p, new Rect(x - 3, y, 7, Mathf.Min(h * .5f, 12)), 3.5f); p.Fill();
        }
        public void Tick(Night n, Game g, float dt, bool calm)
        {
            if (this.Shown() != n.On) this.Show(n.On); if (!n.On) return; t += dt; title.Say(n.Title); part = Mathf.Clamp01(n.Left / Mathf.Max(1, n.Length)); if (Mathf.Abs(part - drawn) > .012f) { drawn = part; wax.Redo(); } int s = Mathf.Max(0, Mathf.CeilToInt(n.Left)); if (s != secs) { secs = s; time.Say(More.Clock(s)); }
            bool hurry = s <= 60 && !n.Fed; time.style.color = hurry ? More.Hex("ff7a6b") : Kit.Honey; float beat = hurry ? Mathf.Max(0, Mathf.Sin(t * (s <= 10 ? 12 : 6.3f))) : 0; this.Zoom(1 + beat * (calm ? .015f : .05f)); float y = 88 - 12 - (High - 34) * part; flame.Move(0, y - 34 + 1); flame.style.scale = new Scale(new Vector3(1 + .08f * Mathf.Sin(t * 13), 1 + .12f * Mathf.Sin(t * 9 + Mathf.Sin(t * 4)), 1)); glow.Move(0, y - 10); glow.style.opacity = .55f + .1f * Mathf.Sin(t * 7) + beat * .3f;
            wants.Show(!n.Fed && n.Need > 0); fed.Show(n.Fed); if (n.Fed || n.Need <= 0) return; if (n.Wants != kind) { kind = n.Wants; Kit.Show(coin, kind == Coin.Seed ? "seed" : kind == Coin.Button ? "button" : "spool"); } int have = g.Purse(n.Wants); if (have == had && n.Need == of) return; had = have; of = n.Need; need.Say(Mathf.Min(have, n.Need) + " of " + n.Need); need.style.color = have >= n.Need ? Kit.Mint : Color.white;
        }
    }

    // ---- big moments ---------------------------------------------------------------------------------------

    /// <summary>The place below the ribbon for big moments, one after the other: banners that unroll, and cards for found keepsakes.</summary>
    public class Moments : VisualElement
    {
        readonly List<(string title, string text, K? keep, int n)> waiting = new List<(string, string, K?, int)>(); readonly VisualElement banner = Kit.Box(), clip = Kit.Box(), words = Kit.Centre(), rollA, rollB, card = Kit.Box(), face = Kit.Box(), burst; readonly Fat title = new Fat(48, Color.white, More.Hex("7a1f3a")), called = new Fat(40, Color.white); public bool On => t >= 0; public bool Waits => waiting.Count > 0; readonly Label text = Kit.Text("", 27, Kit.Cream), kind = Kit.Text("", 21, Kit.Honey, true), does = Kit.Text("", 23, Kit.Cream); readonly Drawing cloth;
        float t = -1, hold, wide, time; bool isCard; public float Top = 118; const float Tall = 118, CardW = 590, CardH = 196;

        public Moments()
        {
            pickingMode = PickingMode.Ignore; this.Fill(); cloth = new Drawing(Band); clip.style.overflow = Overflow.Hidden; clip.With(cloth.At(0, 0), words.With(title, text.Gap(0, -2)).At(0, 4)); banner.With(clip.At(0, 0), rollA = new Drawing(Roll).At(0, -13).Size(34, Tall + 26), rollB = new Drawing(Roll).At(0, -13).Size(34, Tall + 26)); Add(banner.At(0, 0)); banner.Show(false);
            burst = Kit.Box().Size(620, 620); burst.style.backgroundImage = Trim.Rays; burst.usageHints = UsageHints.DynamicTransform;
            var halo = Kit.Box().Size(230, 230); halo.style.backgroundImage = Trim.Glow; halo.style.unityBackgroundImageTintColor = Trim.Alpha(Kit.Honey, .8f); var strings = new Drawing((p, r) => { p.strokeColor = Trim.Alpha(Kit.Cream, .9f); p.lineWidth = 3; p.BeginPath(); foreach (float x in new[] { 60f, CardW - 60 }) { p.MoveTo(new Vector2(x, 0)); p.LineTo(new Vector2(x, r.height)); } p.Stroke(); }).At(0, -300).Size(CardW, 318);
            var pins = new Drawing((p, r) => { foreach (float x in new[] { 60f, CardW - 60 }) { var c = new Vector2(x, 20); p.fillColor = Kit.Ink; Trim.Disc(p, c, 11); p.fillColor = Kit.Red; Trim.Disc(p, c, 8.5f); p.fillColor = Kit.Ink; Trim.Disc(p, c + new Vector2(-2.6f, 0), 1.7f); Trim.Disc(p, c + new Vector2(2.6f, 0), 1.7f); } }).Fill();
            card.Size(CardW, CardH); card.With(burst.At(115 - 310, CardH / 2 - 310), strings, new Drawing((p, r) => { Trim.Slab(p, r, 30, 8, More.Hex("6a44a0"), More.Hex("40286a")); Kit.Stitch(p, new Rect(9, 9, r.width - 18, r.height - 18), 22, Trim.Alpha(Kit.Honey, .85f), 2.4f); }).Fill(), pins, halo.At(0, CardH / 2 - 115), face.At(34, CardH / 2 - 84).Size(162, 162), Kit.Column(kind, Left(called.Gap(0, 1, 0, 6)), does.Wrap(330)).At(214, 32)); card.style.transformOrigin = new TransformOrigin(Length.Percent(50), -300); Add(card.At(0, 0)); card.Show(false);
        }
        static VisualElement Left(VisualElement e) { e.style.alignSelf = Align.FlexStart; return e; }
        public void Clear_() { waiting.Clear(); t = -1; banner.Show(false); card.Show(false); } public void Banner(string title, string text, bool first) => waiting.Insert(first ? 0 : waiting.Count, (title ?? "", text ?? "", null, 0)); public void Keepsake(K id, int n) => waiting.Add((null, null, id, n));

        void Band(Painter2D p, Rect r)
        {
            float w = r.width, h = Tall; void Strip(float a, float b, Color c) { p.fillColor = c; p.BeginPath(); p.MoveTo(new Vector2(0, a)); p.LineTo(new Vector2(w, a)); p.LineTo(new Vector2(w, b)); p.LineTo(new Vector2(0, b)); p.ClosePath(); p.Fill(); } Strip(0, h, Kit.Red); Strip(0, 13, Kit.Honey); Strip(h - 13, h, Kit.Honey); Strip(h - 2.5f, h, Kit.Dark(Kit.Honey, .3f)); Strip(13, 16, Kit.Dark(Kit.Red, .25f)); Strip(h * .5f, h - 13, new Color(0, 0, 0, .06f));
            p.fillColor = More.Hex("d8394a"); for (float x = 20; x < w; x += 40) for (int k = 0; k < 2; k++) { var c = new Vector2(x + k * 20, 40 + k * 38); p.BeginPath(); p.MoveTo(c + Vector2.up * 11); p.LineTo(c + Vector2.right * 11); p.LineTo(c + Vector2.down * 11); p.LineTo(c + Vector2.left * 11); p.ClosePath(); p.Fill(); } p.strokeColor = new Color(1, 1, 1, .8f); p.lineWidth = 2.2f; p.lineCap = LineCap.Round; p.SetDashPattern(9, 6); p.BeginPath(); p.MoveTo(new Vector2(0, 21)); p.LineTo(new Vector2(w, 21)); p.MoveTo(new Vector2(0, h - 21)); p.LineTo(new Vector2(w, h - 21)); p.Stroke();
        }
        // the rest of the cloth on its rod
        static void Roll(Painter2D p, Rect r) { float x = r.center.x, h = r.height; p.lineJoin = LineJoin.Round; p.strokeColor = Kit.Ink; p.lineWidth = 5; p.fillColor = Kit.Brown; foreach (float y in new[] { 7f, h - 7 }) { Trim.Disc(p, new Vector2(x, y), 7); p.BeginPath(); p.Arc(new Vector2(x, y), 7, 0f, 360f); p.Stroke(); p.Fill(); } var b = new Rect(x - 13, 12, 26, h - 24); Kit.Round(p, b, 6); p.Stroke(); p.fillGradient = FillGradient.MakeLinearGradient(More.Hex("f2676b"), More.Hex("a8283b"), new Vector2(b.x, 0), new Vector2(b.xMax, 0), AddressMode.Clamp); p.Fill(); p.fillColor = Kit.Honey; foreach (float y in new[] { 12f, h - 25 }) { Kit.Round(p, new Rect(b.x, y, 26, 13), 4); p.Fill(); } p.strokeColor = Trim.Alpha(Kit.Ink, .35f); p.lineWidth = 2; p.BeginPath(); p.MoveTo(new Vector2(x + 5, 16)); p.LineTo(new Vector2(x + 5, h - 16)); p.Stroke(); }

        /// <param name="hold">somebody else is speaking</param>
        public void Tick(float W, float dt, bool calm, bool hold)
        {
            time += dt; if (t < 0) { if (waiting.Count > 0 && !hold) Open(W); return; } t += dt; if (isCard) Card(W, calm); else Unroll(W, calm);
        }
        void Open(float W)
        {
            var (a, b, keep, n) = waiting[0]; waiting.RemoveAt(0); t = 0; isCard = keep != null; if (isCard) { var k = Keepsakes.All[(int)keep.Value]; Kit.Show(face, Kit.HasIcon("k_" + k.Model) ? "k_" + k.Model : "keepsake"); kind.Say($"Keepsake {n} of {Keepsakes.All.Length}"); called.Say(k.Name); called.style.fontSize = k.Name.Length > 14 ? 34 : 40; does.Say(k.Told); hold = 4.5f; card.Show(true); return; }
            title.Say(a); text.Say(b); text.Show(b.Length > 0); float Long(Label l) => l.MeasureTextSize(l.text, 0, MeasureMode.Undefined, 0, MeasureMode.Undefined).x; wide = Mathf.Clamp(Mathf.Max(Long(title.Front), b.Length > 0 ? Long(text) : 0) + 130, 460, W - 160); cloth.Size(wide, Tall); words.Size(wide, Tall - 8); clip.Size(wide, Tall); hold = waiting.Count > 1 ? 1.6f : 3.2f; banner.Show(true); App.Me.Sound.Play("quilt_open", .35f, 1.15f);
        }
        void Unroll(float W, bool calm)
        {
            float k = t < .55f ? Ease.OutBack(t / .55f, .9f) : t > hold ? 1 - Ease.InOut((t - hold) / .38f) : 1; banner.style.opacity = Mathf.Clamp01(t * 8) * Mathf.Clamp01((hold + .55f - t) * 7); if (calm) k = 1; float w = Mathf.Max(6, wide * k), x = (W - w) / 2; clip.style.width = Mathf.Min(w, wide); clip.Move(x, 0); cloth.Move((Mathf.Min(w, wide) - wide) / 2, 0); words.Move((Mathf.Min(w, wide) - wide) / 2, 0); rollA.Move(x - 17, 0); rollB.Move(x + w - 17, 0); banner.Move(0, Top + 14); if (t > hold + .55f) { t = -1; banner.Show(false); }
        }
        void Card(float W, bool calm)
        {
            float k = t < .55f ? Ease.OutBack(t / .55f, 1.3f) : t > hold ? 1 - Ease.InCubic((t - hold) / .35f) : 1; card.Move((W - CardW) / 2, Top + 12 - (calm ? 0 : (1 - k) * 380)); card.style.opacity = calm ? Mathf.Clamp01(t * 5) * Mathf.Clamp01((hold + .35f - t) * 5) : 1; if (!calm) card.Turn(Mathf.Sin(t * 3.1f) * 2.6f * Mathf.Exp(-t * .9f)); burst.Turn(time * (calm ? 4 : 16)); float s = Ease.OutElastic(Mathf.Clamp01((t - .25f) / .9f)); face.Zoom(calm ? 1 : Mathf.Max(.01f, s)); burst.Zoom(Mathf.Clamp01((t - .2f) * 2.5f) * (1 + .03f * Mathf.Sin(time * 3))); if (t > hold + .36f) { t = -1; card.Show(false); }
        }
    }

    /// <summary>"+12": what was picked up flies from Coalby to where it is kept. Many at once become one number.</summary>
    public class Pops : VisualElement
    {
        class One { public string Icon; public int N; public VisualElement Box, To, Picture; public Fat Text; public float Age, Rest, Fly = -1; public Vector2 At, From; public Vector3 World; public bool Going; }
        readonly List<One> all = new List<One>(), over = new List<One>(); static readonly string[] Places = { "chip", "puff", "seed", "button", "spool" };
        readonly Action<string> landed; /* what floats in the valley stays behind the banners */ public readonly VisualElement Low = Kit.Box().Fill();
        public Pops(Action<string> landed) { this.landed = landed; pickingMode = PickingMode.Ignore; this.Fill(); }
        /// <summary>"+92" over a place in the valley: it rises and is gone. For what happens without Coalby.</summary>
        public void Over(Vector3 at, string icon, int n)
        {
            One o = null; float wait = 0; foreach (var q in over) if (!q.Going) o = q; else if (q.Age < .3f) wait = .4f; if (o == null) { o = new One { Picture = Kit.Icon(icon, 44), Text = new Fat(31, Color.white) }; o.Box = Kit.Row(o.Picture.Gap(0, 0, 4), o.Text); o.Box.style.position = Position.Absolute; o.Box.usageHints = UsageHints.DynamicTransform; over.Add(o); Low.Add(o.Box); }
            Kit.Show(o.Picture, icon); o.World = at; o.Going = true; o.Age = -wait; o.Text.Say("+" + More.Short(n)); o.Box.Show(true); o.Box.style.opacity = 0;
        }
        void Rise(One o, Valley v, float W, float H, float dt)
        {
            o.Age += dt; if (o.Age > 1.9f) { o.Going = false; o.Box.Show(false); return; } var p = Marks.Point(v.Eye, o.World, W, H); float a = o.Age < 0 || p.z < 1 || p.z > 70 ? 0 : Mathf.Clamp01(o.Age * 8) * Mathf.Clamp01((1.9f - o.Age) * 2.2f); o.Box.style.opacity = a; if (a <= 0) return;
            float s = Mathf.Clamp(16 / p.z, .55f, 1), w = o.Box.resolvedStyle.width * .5f; if (!(w > 0)) w = 50; o.Box.Zoom(s * Ease.OutBack(o.Age / .25f, 2.2f)); o.Box.Move(p.x - w, p.y - 24 - 70 * s * Ease.OutCubic(o.Age / 1.9f));
        }
        public void Clear_() { foreach (var o in over) { o.Going = false; o.Box.Show(false); } foreach (var o in all) { o.Fly = -1; o.Age = -1; o.Box.Show(false); } }
        public void Add(string icon, int n, VisualElement to)
        {
            One o = null; foreach (var q in all) if (q.Icon == icon) o = q; if (o == null) { o = new One { Icon = icon, Age = -1, Picture = Kit.Icon(icon, 48), Text = new Fat(34, Color.white) }; o.Box = Kit.Row(o.Picture.Gap(0, 0, 4), o.Text); o.Box.style.position = Position.Absolute; o.Box.usageHints = UsageHints.DynamicTransform; all.Add(o); Add(o.Box); o.Box.Show(false); }
            o.To = to; if (o.Age < 0 || o.Fly >= 0) { o.N = 0; o.Age = 0; o.Fly = -1; o.Box.style.opacity = 0; o.Box.Show(true); } else o.Box.Bounce(.16f); o.N += n; o.Rest = .30f; o.Text.Say("+" + More.Short(o.N));
        }
        public void Tick(Valley v, float W, float H, float dt, VisualElement panel)
        {
            foreach (var o in over) if (o.Going) Rise(o, v, W, H, dt);
            foreach (var o in all)
            {
                if (o.Age < 0) continue; o.Age += dt; o.Rest -= dt; float w = o.Box.resolvedStyle.width * .5f; if (!(w > 0)) w = 50;
                if (o.Fly < 0) { var p = Marks.Point(v.Eye, v.Hero.Chest + Vector3.up * .9f, W, H); int k = Array.IndexOf(Places, o.Icon); var at = p.z > .5f ? new Vector2(p.x, p.y) : new Vector2(W, H) / 2; at += new Vector2(k == 0 ? -120 : k == 1 ? 118 : k == 2 ? 78 : k == 3 ? -78 : 0, k < 2 ? -6 : -70) + Vector2.down * 46 * Ease.OutCubic(o.Age / .5f); o.At = at; float s = Ease.OutBack(o.Age / .2f, 2.2f); o.Box.Zoom(s); o.Box.style.opacity = Mathf.Clamp01(o.Age * 10); if (o.Rest < 0 || o.Age > 1.0f) { o.Fly = 0; o.From = at; } }
                else { o.Fly += dt / .38f; var to = o.To != null && o.To.panel != null && o.To.worldBound.width > 1 ? o.To.worldBound.center - panel.worldBound.position : new Vector2(W / 2, 60); float k = Ease.InCubic(o.Fly), u = Mathf.Clamp01(o.Fly); o.At = Vector2.Lerp(o.From, to, k) + Vector2.down * 60 * Mathf.Sin(u * Mathf.PI); o.Box.Zoom(Mathf.Lerp(1, .55f, k)); o.Box.style.opacity = 1 - Mathf.Clamp01((u - .8f) * 5); if (o.Fly >= 1) { o.Age = -1; o.Fly = -1; o.Box.Show(false); landed(o.Icon); continue; } }
                o.Box.Move(o.At.x - w, o.At.y - 24);
            }
        }
    }

    // ---- haberdashery --------------------------------------------------------------------------------------

    /// <summary>One drawing on the panel. It is drawn again only when Redo is called or its size changes.</summary>
    public class Drawing : VisualElement
    {
        public Drawing(Action<Painter2D, Rect> draw) { pickingMode = PickingMode.Ignore; usageHints = UsageHints.DynamicTransform; generateVisualContent += c => { var r = new Rect(0, 0, resolvedStyle.width, resolvedStyle.height); if (r.width > 1 && r.height > 1) draw(c.painter2D, r); }; }
        public void Redo() => MarkDirtyRepaint();
    }

    /// <summary>Fat letters with a dark rim all around, like a sticker: one text on top of another.</summary>
    public class Fat : VisualElement
    {
        readonly Label back; public readonly Label Front;
        public Fat(float size, Color colour, Color? rim = null, string text = "") { pickingMode = PickingMode.Ignore; style.flexShrink = 0; style.fontSize = size; back = Kit.Text(text, size, rim ?? Kit.Ink, true, 5.5f, rim ?? Kit.Ink); Front = Kit.Text(text, size, colour, true); back.style.fontSize = Front.style.fontSize = StyleKeyword.Null; Add(back); Add(Front.Middle().Fill()); back.Middle(); }
        public void Say(string text) { back.Say(text); Front.Say(text); }
    }

    /// <summary>Small things the display needs everywhere: numbers as text without garbage, quick ways to move things, a soft glow and a few shapes.</summary>
    public static class Trim
    {
        static readonly string[] nums = new string[1000], metres = new string[400]; static Texture2D glow, rays; static Gradient ember;
        public static string Num(int n) => n < 0 || n >= nums.Length ? More.Short(n) : nums[n] ??= n.ToString();
        public static string Metres(float d) { int n = Mathf.Clamp(Mathf.RoundToInt(d), 0, metres.Length - 1); return metres[n] ??= n + " m"; }

        public static void Move(this VisualElement e, float x, float y) => e.style.translate = new Translate(x, y);
        public static void Zoom(this VisualElement e, float s) => e.style.scale = new Scale(new Vector3(s, s, 1));
        public static void Turn(this VisualElement e, float degrees) => e.style.rotate = new Rotate(degrees);
        /// <summary>Sets how solid something is; at 0 it is not drawn at all.</summary>
        public static void Fade(this VisualElement e, float a) { bool on = a > .01f; e.Show(on); if (on) e.style.opacity = a; }
        public static void Corners(VisualElement e, float r) => e.style.borderTopLeftRadius = e.style.borderTopRightRadius = e.style.borderBottomLeftRadius = e.style.borderBottomRightRadius = r;
        public static void Border(VisualElement e, Color c, float w) { e.style.borderLeftColor = e.style.borderRightColor = e.style.borderTopColor = e.style.borderBottomColor = c; e.style.borderLeftWidth = e.style.borderRightWidth = e.style.borderTopWidth = e.style.borderBottomWidth = w; }
        /// <summary>A dark see-through background with round ends, for text on top of the world.</summary>
        public static void Pill(VisualElement e, float r, float a) { Corners(e, r); e.style.backgroundColor = new Color(.11f, .09f, .27f, a); e.usageHints = UsageHints.DynamicTransform; }
        public static Color Alpha(Color c, float a) => new Color(c.r, c.g, c.b, a);

        /// <summary>A soft white spot, to be tinted.</summary>
        public static Texture2D Glow
        {
            get
            {
                if (glow) return glow; const int n = 64; glow = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "glow", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave }; var px = new Color32[n * n]; for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float d = new Vector2(x - n / 2 + .5f, y - n / 2 + .5f).magnitude / (n / 2), a = Mathf.Clamp01(1 - d); px[y * n + x] = new Color32(255, 255, 255, (byte)(a * a * (3 - 2 * a) * 255)); }
                glow.SetPixels32(px); glow.Apply(false, true); return glow;
            }
        }
        /// <summary>From white-hot to red.</summary>
        public static Gradient Ember { get { if (ember != null) return ember; ember = new Gradient(); ember.SetKeys(new[] { new GradientColorKey(More.Hex("fff3a6"), 0), new GradientColorKey(More.Hex("ffc145"), .32f), new GradientColorKey(More.Hex("ff7a2e"), .62f), new GradientColorKey(More.Hex("cf3038"), 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 1) }); return ember; } }

        /// <summary>Rays of warm light that fade towards the outside.</summary>
        public static Texture2D Rays
        {
            get
            {
                if (rays) return rays; const int n = 192; rays = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "rays", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave }; var px = new Color32[n * n];
                for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { var d = new Vector2(x - n / 2 + .5f, y - n / 2 + .5f) / (n / 2); float m = d.magnitude, a = Mathf.Atan2(d.y, d.x), wave = Mathf.Cos(a * 7) + .45f * Mathf.Cos(a * 14 + .8f), edge = .02f + .05f / Mathf.Max(.1f, m); px[y * n + x] = new Color32(255, (byte)Mathf.Lerp(240, 190, m), (byte)Mathf.Lerp(170, 70, m), (byte)(Mathf.Clamp01((wave - .05f) / (edge * 4) + .5f) * Mathf.Pow(Mathf.Clamp01(1 - m), 1.3f) * 230)); }
                rays.SetPixels32(px); rays.Apply(false, true); return rays;
            }
        }

        /// <summary>A thick dark patch that goes from one colour at the top to another at the bottom.</summary>
        public static void Slab(Painter2D p, Rect r, float round, float depth, Color top, Color bottom) { p.fillColor = new Color(.05f, .03f, .16f, .28f); Kit.Round(p, new Rect(-2, depth * .9f, r.width + 4, r.height + 4), round + 2); p.Fill(); p.fillColor = Kit.Dark(top, .45f); Kit.Round(p, new Rect(0, depth, r.width, r.height), round); p.Fill(); p.fillGradient = FillGradient.MakeLinearGradient(top, bottom, new Vector2(0, r.height * .2f), new Vector2(0, r.height), AddressMode.Clamp); Kit.Round(p, r, round); p.Fill(); }

        public static void Disc(Painter2D p, Vector2 c, float r) { p.BeginPath(); p.Arc(c, r, 0f, 360f); p.ClosePath(); p.Fill(); }
        public static void Ring(Painter2D p, Vector2 c, float r) { p.BeginPath(); p.Arc(c, r, 0f, 360f); p.Stroke(); }
        /// <summary>A drop with its point up.</summary>
        public static void Drop(Painter2D p, Vector2 c, float w, float h) { p.BeginPath(); p.MoveTo(c + new Vector2(0, -h * .62f)); p.BezierCurveTo(c + new Vector2(w * .3f, -h * .2f), c + new Vector2(w, -h * .1f), c + new Vector2(w, h * .12f)); p.BezierCurveTo(c + new Vector2(w, h * .48f), c + new Vector2(-w, h * .48f), c + new Vector2(-w, h * .12f)); p.BezierCurveTo(c + new Vector2(-w, -h * .1f), c + new Vector2(-w * .3f, -h * .2f), c + new Vector2(0, -h * .62f)); p.ClosePath(); p.Fill(); }
        /// <summary>The path of a many-cornered shape with rounded corners; its points go from 0 to 1.</summary>
        public static void Blob(Painter2D p, Vector2[] at, float size, float round) { int n = at.Length; p.BeginPath(); p.MoveTo((at[n - 1] + at[0]) * .5f * size); for (int i = 0; i < n; i++) p.ArcTo(at[i] * size, (at[i] + at[(i + 1) % n]) * .5f * size, round); p.ClosePath(); }
    }
}
