
using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace HotMitts
{
    /// <summary>One kind of puzzle. It draws on a stage of 760 x 480 points, in front of the frozen neighbour. Nothing is ever lost: a mistake only costs a moment.</summary>
    public abstract class Puzzle : VisualElement
    {
        public const float W = 760, H = 480; protected Table Table; protected int Hard; protected Rnd Rnd; public abstract string Name { get; }
        /// <summary>One line that says what to do. Use {press}, {hold}, {move} for the names of the keys.</summary>
        public abstract string Rule { get; }
        /// <summary>hard: 0 the first time, 1 the second time.</summary>
        public void Lay(Table table, int hard, int seed) { Table = table; Hard = hard; Rnd = new Rnd(seed); this.Size(W, H); pickingMode = PickingMode.Position; Begin(); }
        protected abstract void Begin();
        public abstract void Tick(float dt);
        /// <summary>Runs instead of Tick while the card celebrates: no input, only movement.</summary>
        public virtual void After(float dt) { }
        /// <summary>Solved.</summary>
        protected void Win() => Table.Won();
        /// <summary>How much is done, from 0 to 1: the ice around the neighbour on the card melts with it.</summary>
        protected void Progress(float share) => Table.Progress(share);
        protected static void Noise(string name, float volume = .6f, float pitch = 1) => App.Me.Sound.Play(name, volume, pitch);
        /// <summary>Button held: space, enter, mouse, gamepad A or a finger anywhere on the stage.</summary>
        protected bool Held => Table.Held; protected bool Pressed => Table.Pressed; protected bool Released => Table.Released;
        /// <summary>Like Pressed, but only from a key or a pad: for puzzles whose pieces take the clicks themselves.</summary>
        protected bool KeyPressed => Table.KeyPressed;
        /// <summary>A finger or the mouse button is down on the stage.</summary>
        protected bool Finger => Table.Finger;
        /// <summary>One step in a direction: arrows, WASD, stick, d-pad or a swipe. Y is up. Zero if nothing was pressed this frame.</summary>
        protected Vector2Int Step => Table.Step;
        /// <summary>The player asked for less movement.</summary>
        protected bool Calm => Table.Calm;
    }

    /// <summary>The card a puzzle is played on: a quilted pot holder with a window, and the neighbour in a block of ice that melts as the puzzle gets solved.</summary>
    public class Table : VisualElement
    {
        const float CardW = 848, CardH = 654; readonly Ui ui; Valley v; public bool Open { get; private set; } public bool Held, Pressed, Released, KeyPressed, Finger; public Vector2Int Step; public bool Calm => ui.LessMotion;
        Neighbour who; Puzzle puzzle; Controls.Kind told; bool was, keyWas, won, tap; int finger; float end, shut, share, clock; Vector2 swipe, stickWas; Vector2Int swiped; readonly VisualElement stage, fit, pot; readonly Label title, rule, freed; readonly Cloth ribbon; readonly Frozen face; readonly Sketch back, front, rays; readonly Flurry bits; Color cloth, edge;
        static readonly Func<Puzzle>[] Kinds = { () => new Simmer(), () => new PipeDream(), () => new BirdsOnAWire(), () => new ThinIce(), () => new MittenPairs(), () => new Slide(), () => new WhistleStop(), () => new LogStack() };
        // who brings which puzzle, the easy ones first
        static readonly int[] Order = { 0, 4, 2, 6, 5, 1, 3, 7, 2, 0, 6, 4, 1, 5, 7, 3 };
        // every kind has its own pot holder: cloth and binding
        static readonly (Color cloth, Color edge)[] Cloths = { (More.Hex("d9503f"), Kit.Honey), (More.Hex("2f8f8a"), Kit.Orange), (More.Hex("4a6fd0"), Kit.Honey), (More.Hex("2c8fb8"), Kit.Rose), (More.Hex("6b4aa8"), Kit.Rose), (More.Hex("2b8d86"), Kit.Honey), (More.Hex("c2476b"), Kit.Mint), (More.Hex("3f7d5a"), Kit.Orange) };
        static readonly string[] Cheers = { "{0} is free", "{0} has thawed", "Out pops {0}", "{0} is warm again" };

        public Table(Ui ui)
        {
            this.ui = ui; this.Fill().Solid(); style.alignItems = Align.Center; style.justifyContent = Justify.Center; style.backgroundColor = new Color(.07f, .05f, .2f, .55f);
            Add(rays = new Sketch(1500, 1500, Rays)); fit = Kit.Box().Size(CardW, CardH); fit.style.flexShrink = 0; Add(fit); pot = Kit.Box().Fill(); fit.Add(pot); pot.Add(back = new Sketch(CardW + 80, CardH + 80, Behind).Pose(CardW * .5f, CardH * .5f)); pot.Add(front = new Sketch(CardW, CardH + 16, Front, .5f, 0).Pose(CardW * .5f, 0)); var grain = Kit.Box().Fill(); grain.style.backgroundImage = Kit.Weave; grain.style.backgroundRepeat = new BackgroundRepeat(Repeat.Repeat, Repeat.Repeat); grain.style.backgroundSize = new BackgroundSize(48, 48); grain.style.borderTopLeftRadius = grain.style.borderTopRightRadius = grain.style.borderBottomLeftRadius = grain.style.borderBottomRightRadius = 46; pot.Add(grain);
            title = Kit.Text("", 42, Color.white, true, 2.5f); rule = Kit.Text("", 23, Kit.Cream).Wrap(540); rule.style.minHeight = 56; pot.Add(Kit.Column(title, rule.Gap(2, 0)).At(176, 26)); pot.Add((face = new Frozen()).At(26, -40));
            var leave = new Press(Kit.Red, Leave, 18, 7) { Noise = "ui_back", focusable = false }; leave.Size(78, 74); leave.Add(new Sketch(78, 74, p => { p.Line(new Vector2(27, 25), new Vector2(51, 49), 8, Color.white); p.Line(new Vector2(51, 25), new Vector2(27, 49), 8, Color.white); })); pot.Add(leave.At(null, 28, 30));
            var window = Kit.Box().Size(Puzzle.W + 16, Puzzle.H + 16).At((CardW - Puzzle.W) * .5f - 8, 128); pot.Add(window); window.Add(new Sketch(Puzzle.W + 16, Puzzle.H + 16, p => { p.Slab(new Rect(-3, -3, 782, 504), 32, new Color(.05f, .03f, .16f, .35f)); p.Slab(new Rect(0, 4, 776, 494), 30, Kit.Light(edge, .3f)); p.Slab(new Rect(0, 0, 776, 494), 30, edge); }));
            stage = new VisualElement { pickingMode = PickingMode.Position }.Size(Puzzle.W, Puzzle.H).At(8, 8); stage.style.backgroundColor = Kit.Night; stage.style.overflow = Overflow.Hidden; stage.style.borderTopLeftRadius = stage.style.borderTopRightRadius = stage.style.borderBottomLeftRadius = stage.style.borderBottomRightRadius = 24; window.Add(stage);
            window.Add(new Sketch(Puzzle.W + 16, Puzzle.H + 16, p => { for (int i = 0; i < 3; i++) { p.strokeColor = new Color(.05f, .03f, .16f, .16f); p.lineWidth = 3 + i * 4; Kit.Round(p, new Rect(8, 8, Puzzle.W, Puzzle.H), 24); p.Stroke(); } Kit.Stitch(p, new Rect(3.5f, 3.5f, 769, 489), 27, Kit.Cream.Fade(.9f), 2.2f, 9, 7); }));
            ribbon = new Cloth(Kit.Orange, 18, 9, Kit.Cream, 8); ribbon.Pad(44, 14); freed = Kit.Text("", 40, Color.white, true, 2.5f); ribbon.Add(freed); var low = Kit.Centre(ribbon).At(0, null, 0, -26); window.Add(low); fit.Add(bits = new Flurry());
            RegisterCallback<GeometryChangedEvent>(e => { float k = Mathf.Clamp(Mathf.Min((layout.width - 40) / CardW, (layout.height - 34) / (CardH + 64)), .5f, 1.32f); fit.style.scale = new Scale(new Vector3(k, k, 1)); fit.style.translate = new Translate(0, 14 * k); }); Show(false);
            stage.RegisterCallback<PointerDownEvent>(e => { if (Finger && e.pointerId != finger) return; finger = e.pointerId; Finger = tap = true; was = false; swipe = e.position; }, TrickleDown.TrickleDown);
            RegisterCallback<PointerMoveEvent>(e => { if (!Finger || e.pointerId != finger) return; var d = (Vector2)e.position - swipe; if (d.magnitude < 46) return; swiped = Mathf.Abs(d.x) > Mathf.Abs(d.y) ? new Vector2Int(d.x > 0 ? 1 : -1, 0) : new Vector2Int(0, d.y > 0 ? -1 : 1); swipe = e.position; }, TrickleDown.TrickleDown);
            RegisterCallback<PointerUpEvent>(e => { if (e.pointerId == finger) Finger = false; }, TrickleDown.TrickleDown); RegisterCallback<PointerCancelEvent>(e => { if (e.pointerId == finger) Finger = false; }, TrickleDown.TrickleDown);
        }

        // ---- the card ----------------------------------------------------------------------------------

        /// <summary>A second layer of cloth that peeps out, and the loop to hang the pot holder up.</summary>
        void Behind(Painter2D p)
        {
            var c = new Vector2(CardW + 18, 58); p.Ring(c + new Vector2(0, 7), 34, 17, Kit.Dark(edge, .4f)); p.Ring(c, 34, 17, edge); p.strokeColor = Kit.Cream.Fade(.8f); p.lineWidth = 2; p.BeginPath(); p.Arc(c, 34, 0, 360); p.Sew(Kit.Cream.Fade(.8f), 2, 7, 6);
            var m = new Vector2(CardW * .5f + 40, CardH * .5f + 40); var r = new Vector2(CardW * .5f + 5, CardH * .5f + 3); void Sheet(float turn, float down, Color col) { float a = turn * Mathf.Deg2Rad; Vector2 V(float x, float y) => m + new Vector2(x * Mathf.Cos(a) - y * Mathf.Sin(a), x * Mathf.Sin(a) + y * Mathf.Cos(a) + down); p.fillColor = p.strokeColor = col; p.lineWidth = 60; p.lineJoin = LineJoin.Round; p.BeginPath(); p.MoveTo(V(-r.x + 30, -r.y + 30)); p.LineTo(V(r.x - 30, -r.y + 30)); p.LineTo(V(r.x - 30, r.y - 30)); p.LineTo(V(-r.x + 30, r.y - 30)); p.ClosePath(); p.Fill(); p.Stroke(); }
            Sheet(-1.7f, 20, new Color(.05f, .03f, .16f, .35f)); Sheet(-1.7f, 10, Kit.Dark(edge, .5f)); Sheet(-1.7f, 0, Kit.Dark(edge, .22f));
        }

        /// <summary>The pot holder itself: a binding all around, and the middle sewn down in diamonds.</summary>
        void Front(Painter2D p)
        {
            p.Slab(new Rect(-2, 8, CardW + 4, CardH + 8), 48, new Color(.05f, .03f, .16f, .3f)); p.Slab(new Rect(0, 11, CardW, CardH), 46, Kit.Dark(edge, .36f)); p.Slab(new Rect(0, 0, CardW, CardH), 46, Kit.Light(edge, .12f), Kit.Dark(edge, .06f)); Kit.Stitch(p, new Rect(8, 8, CardW - 16, CardH - 16), 39, Kit.Cream.Fade(.9f), 2.4f, 9, 7);
            var r = new Rect(16, 16, CardW - 32, CardH - 32); p.Slab(new Rect(r.x - 2, r.y - 2, r.width + 4, r.height + 5), 34, Kit.Dark(cloth, .3f)); p.Slab(r, 32, Kit.Light(cloth, .08f), Kit.Dark(cloth, .12f));
            Kit.Round(p, r, 32); p.PushClip(); for (int i = -14; i < 30; i++) { float x = i * 62; p.BeginPath(); p.MoveTo(new Vector2(x, 0)); p.LineTo(new Vector2(x + CardH, CardH)); p.MoveTo(new Vector2(x, 0)); p.LineTo(new Vector2(x - CardH, CardH)); p.strokeColor = Kit.Dark(cloth, .22f).Fade(.5f); p.lineWidth = 4; p.Stroke(); } p.PopClip();
        }

        void Rays(Painter2D p)
        {
            var m = new Vector2(750, 750); p.Glow(m, 745, Kit.Honey.Fade(.9f)); p.BeginPath(); for (int i = 0; i < 14; i++) { float a = i * Mathf.PI / 7, w = .12f; p.MoveTo(m); p.LineTo(m + new Vector2(Mathf.Cos(a - w), Mathf.Sin(a - w)) * 760); p.LineTo(m + new Vector2(Mathf.Cos(a + w), Mathf.Sin(a + w)) * 760); p.ClosePath(); } p.Shine(m, 745, Kit.Cream.Fade(.8f));
        }

        // ---- from the game -----------------------------------------------------------------------------

        void Show(bool on) => Kit.Show(this, on);
        public void Enter(Valley v) { this.v = v; Open = false; Show(false); stage.Clear(); puzzle = null; }
        public void Play(Neighbour n) { int kind = Order[n.Index]; int hard = 0; for (int i = 0; i < n.Index; i++) if (Order[i] == kind) hard = 1; who = n; Begin(kind, hard, n.Index * 7 + 3, n.Index); }
        /// <summary>For trying one out: Dev.Puzzle.</summary>
        public void Try(int kind, int hard) { who = null; Begin(kind, hard, 5, (kind * 5 + hard * 3) % 16); }

        void Begin(int kind, int hard, int seed, int guest)
        {
            (cloth, edge) = Cloths[kind]; back.Again(); front.Again(); stage.parent[0].MarkDirtyRepaint(); puzzle = Kinds[kind](); won = Finger = tap = Held = false; was = keyWas = true; swiped = Vector2Int.zero; end = shut = share = 0; Open = true; panel?.focusController.focusedElement?.Blur(); Show(true); style.opacity = 1;
            var all = Neighbour.All[guest]; bits.Sweep(); face.Show(all.model); freed.Say(string.Format(Cheers[seed % Cheers.Length], all.name)); ribbon.Show(false); rays.style.opacity = 0; stage.Clear(); stage.Add(puzzle); puzzle.Lay(this, hard, seed); title.Say(puzzle.Name); told = Controls.Now; Tell(); pot.PopIn(); ui.App.Music.Set("puzzle"); ui.App.Sound.Play("quilt_open", .5f);
        }

        /// <summary>Writes the rule, with the keys of whatever is in the player's hands.</summary>
        void Tell()
        {
            bool t = told == Controls.Kind.Touch, g = told == Controls.Kind.Pad; string K(string s) => "<color=#FFD36B>" + s + "</color>"; rule.Say(puzzle.Rule.Replace("{press}", K(t ? "Tap" : g ? "Press A" : "Click or press Space")).Replace("{hold}", K(t ? "Hold a finger down" : g ? "Hold A" : "Hold the mouse or Space")).Replace("{move}", K(t ? "Swipe" : g ? "Use the stick" : "Use the arrow keys")));
        }

        public void Leave() { if (!Open || won || shut > 0) return; shut = .16f; ui.App.Sound.Play("ui_back", .5f); }
        /// <summary>The card goes away: 1 is there, 0 is gone.</summary>
        void Sink(float k) { k = Mathf.Clamp01(k); pot.style.scale = new Scale(new Vector3(.8f + .2f * k, .8f + .2f * k, 1)); style.opacity = k; }
        void Shut() { Open = false; Show(false); stage.Clear(); puzzle = null; ui.App.Music.Set(v.G.S.mode == Mode.LongNight ? "night" : "valley", v.Thaw); Controls.Quiet(); }
        public void Progress(float k) { k = Mathf.Clamp01(k); if (k > share + .01f) face.Knock(); share = k; }

        public void Won()
        {
            if (won) return; won = true; share = 1; end = 1.9f; ui.App.Sound.Play("win", .8f); ui.App.Sound.Play("ice_break", .5f, 1.15f); if (!Calm) pot.Bounce(.06f); face.Free(); ribbon.Show(true); ribbon.PopIn(.4f); int n = Calm ? 14 : 44;
            for (int i = 0; i < n; i++) { float side = i % 2 == 0 ? -1 : 1; var at = new Vector2(CardW * .5f + side * (CardW * .5f - 10), CardH - 60); bits.Add(i % 7 == 0 ? Flurry.Kind.Button : i % 3 == 0 ? Flurry.Kind.Heart : Flurry.Kind.Felt, at, new Vector2(-side * UnityEngine.Random.Range(60f, 620f), UnityEngine.Random.Range(-1250f, -700f)), UnityEngine.Random.Range(9f, 16f), Party[i % Party.Length], UnityEngine.Random.Range(1.3f, 2f), 1150, .5f, UnityEngine.Random.Range(-240f, 240f)); }
        }
        static readonly Color[] Party = { Kit.Honey, Kit.Rose, Kit.Mint, Kit.Sky, Kit.Orange, Kit.Cream };

        public void Tick(float dt)
        {
            var k = UnityEngine.InputSystem.Keyboard.current; var g = UnityEngine.InputSystem.Gamepad.current; bool key = false, out_ = false; Step = swiped; swiped = Vector2Int.zero;
            if (k != null) { key |= k.spaceKey.isPressed || k.enterKey.isPressed; if (k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame) Step = Vector2Int.up; if (k.downArrowKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame) Step = Vector2Int.down; if (k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame) Step = Vector2Int.left; if (k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame) Step = Vector2Int.right; out_ |= k.escapeKey.wasPressedThisFrame; }
            if (g != null) { key |= g.buttonSouth.isPressed; var s = g.leftStick.ReadValue(); if (s.magnitude > .6f && stickWas.magnitude <= .6f) Step = Mathf.Abs(s.x) > Mathf.Abs(s.y) ? new Vector2Int((int)Mathf.Sign(s.x), 0) : new Vector2Int(0, (int)Mathf.Sign(s.y)); stickWas = s; if (g.dpad.up.wasPressedThisFrame) Step = Vector2Int.up; if (g.dpad.down.wasPressedThisFrame) Step = Vector2Int.down; if (g.dpad.left.wasPressedThisFrame) Step = Vector2Int.left; if (g.dpad.right.wasPressedThisFrame) Step = Vector2Int.right; out_ |= g.buttonEast.wasPressedThisFrame; }
            if (Robot != null) { key = Robot.Value.hold; Step = Robot.Value.step; }
            // a tap that came and went between two frames still counts; a button that was down when the card opened does not
            bool now = key || Finger || tap; tap = false; KeyPressed = key && !keyWas; keyWas = key; Pressed = now && !was; Released = !now && Held; Held = now && (Held || Pressed); was = now; if (told != Controls.Now) { told = Controls.Now; Tell(); }
            clock += dt; face.Tick(dt, share, Calm); bits.Tick(dt);
            if (shut > 0) { shut -= dt; Sink(shut / .16f); if (shut <= 0) Shut(); return; }
            if (won) { end -= dt; rays.Pose(layout.width * .5f, layout.height * .5f, Calm ? 0 : clock * 14, 1, 1); rays.style.opacity = Mathf.Clamp01((1.9f - end) * 3) * Mathf.Clamp01(end * 4); puzzle?.After(dt); if (end < .16f) Sink(end / .16f); if (end <= 0) { var n = who; Shut(); n?.Thaw(); } return; }
            puzzle?.Tick(dt); if (out_) Leave();
        }
        /// <summary>For tests: plays instead of a person.</summary>
        public (bool hold, Vector2Int step)? Robot;
    }

    /// <summary>The face of a neighbour in a block of ice. The ice melts from the top, and at the end the rest of it flies apart.</summary>
    public class Frozen : VisualElement
    {
        const float S = 140; readonly VisualElement pic = Kit.Icon(null, 112), body; readonly Sketch ice; readonly Flurry bits = new Flurry(); float k, clock, knock, free = -1, drip = 1;
        public Frozen()
        {
            pickingMode = PickingMode.Ignore; this.Size(S, S); Add(new Sketch(S, S, p => { p.Disc(new Vector2(70, 78), 66, new Color(.05f, .03f, .16f, .3f)); p.Disc(new Vector2(70, 76), 66, Kit.Dark(Kit.Cream, .35f)); p.Disc(new Vector2(70, 70), 66, Kit.Cream); p.Disc(new Vector2(70, 70), 56, More.Hex("7fb6e8")); p.Glow(new Vector2(70, 60), 52, Color.white.Fade(.5f)); p.BeginPath(); p.Arc(new Vector2(70, 70), 61, 0, 360); p.Sew(Kit.Red, 2.4f, 7, 6.5f); }));
            Add(body = Kit.Box().Fill()); body.Add(pic.At(14, 12)); body.Add(ice = new Sketch(S, S, Ice)); Add(bits);
        }
        public void Show(string model) { Kit.Show(pic, "n_" + model); bits.Sweep(); k = 0; knock = 0; free = -1; ice.Show(true); ice.Again(); pic.style.scale = new Scale(Vector3.one); pic.style.rotate = new Rotate(0); }
        /// <summary>A bit of the ice gives way.</summary>
        public void Knock() { knock = 1; bits.Burst(Flurry.Kind.Drop, new Vector2(70, 40), 7, 150, 5, More.Hex("bfe6ff"), .7f, 500, 60); }
        public void Free() { free = 0; ice.Show(false); bits.Burst(Flurry.Kind.Chip, new Vector2(70, 80), 20, 420, 13, More.Hex("c9ecff").Fade(.9f), .9f, 700, 120); bits.Burst(Flurry.Kind.Star, new Vector2(70, 70), 8, 320, 13, Kit.Honey, .8f, 200); }

        /// <summary>The block: what is left of it stands at the bottom.</summary>
        void Ice(Painter2D p)
        {
            float top = Mathf.Lerp(6, 92, k), l = 12 + 6 * k, r = 128 - 6 * k, b = 132; var light = More.Hex("e9f8ff"); p.Oval(new Vector2(70, b - 2), 56 + 14 * k, 8 + 3 * k, More.Hex("a9dcff").Fade(.7f));
            void Block(float inset) { float x0 = l + inset, x1 = r - inset, y0 = top + inset, y1 = b - inset; p.BeginPath(); p.MoveTo(new Vector2(x0 + 12, y1)); p.LineTo(new Vector2(x1 - 12, y1)); p.BezierCurveTo(new Vector2(x1 - 4, y1), new Vector2(x1, y1 - 4), new Vector2(x1, y1 - 12)); p.LineTo(new Vector2(x1, y0 + 16)); p.BezierCurveTo(new Vector2(x1, y0 + 6), new Vector2(x1 - 6, y0 + 4 * k), new Vector2(x1 - 16, y0 + 4 * k)); p.BezierCurveTo(new Vector2(x1 - 42, y0 - 9 * k), new Vector2(x0 + 36, y0 + 12 * k), new Vector2(x0 + 16, y0 + 3 * k)); p.BezierCurveTo(new Vector2(x0 + 6, y0), new Vector2(x0, y0 + 6), new Vector2(x0, y0 + 16)); p.LineTo(new Vector2(x0, y1 - 12)); p.BezierCurveTo(new Vector2(x0, y1 - 4), new Vector2(x0 + 4, y1), new Vector2(x0 + 12, y1)); p.ClosePath(); }
            Block(0); p.Blend(top, b, More.Hex("d6f1ff").Fade(.45f), More.Hex("6fb9f0").Fade(.62f)); Block(0); p.strokeColor = light.Fade(.95f); p.lineWidth = 3.5f; p.lineJoin = LineJoin.Round; p.Stroke(); Block(9); p.strokeColor = light.Fade(.4f); p.lineWidth = 2.5f; p.Stroke();
            float h = b - top; p.Line(new Vector2(l + 20, top + h * .42f), new Vector2(l + 44, top + h * .16f), 6, Color.white.Fade(.75f)); p.Line(new Vector2(l + 22, top + h * .62f), new Vector2(l + 34, top + h * .49f), 6, Color.white.Fade(.6f));
            if (k > .2f) { p.strokeColor = Color.white.Fade(.9f); p.lineWidth = 2.5f; p.BeginPath(); p.MoveTo(new Vector2(r - 2, top + h * .3f)); p.LineTo(new Vector2(r - 18, top + h * .42f)); p.LineTo(new Vector2(r - 22, top + h * .6f)); p.LineTo(new Vector2(r - 38, top + h * .7f)); p.MoveTo(new Vector2(r - 18, top + h * .42f)); p.LineTo(new Vector2(r - 30, top + h * .36f)); p.Stroke(); }
            if (k < .5f) for (int i = 0; i < 5; i++) { float x = l + 14 + i * 22, q = (9 + i * 7 % 5 * 3) * (1 - k * 2); p.fillColor = light.Fade(.95f); p.BeginPath(); p.MoveTo(new Vector2(x - 5, top + 1)); p.LineTo(new Vector2(x + 5, top + 1)); p.LineTo(new Vector2(x, top + 1 + q)); p.ClosePath(); p.Fill(); }
        }

        public void Tick(float dt, float want, bool calm)
        {
            clock += dt; knock = Mathf.Max(0, knock - dt * 2.4f); bits.Tick(dt); pic.style.unityBackgroundImageTintColor = Color.Lerp(new Color(.68f, .84f, 1), Color.white, free >= 0 ? 1 : k * .8f);
            if (free >= 0) { free += dt; float q = Ease.OutElastic(free * 1.1f), hop = calm ? 0 : Mathf.Abs(Mathf.Sin(free * 7)) * Mathf.Clamp01(1.9f - free) * 12; pic.style.scale = new Scale(new Vector3(1 + .22f * q, 1 + .22f * q, 1)); pic.style.translate = new Translate(0, -hop); pic.style.rotate = new Rotate(calm ? 0 : Mathf.Sin(free * 7) * 7); body.style.translate = new Translate(0, 0); return; }
            float go = Mathf.MoveTowards(k, want * .92f, dt * .8f); if (go != k) { k = go; ice.Again(); } drip -= dt; if (k > .05f && drip < 0) { drip = 1.3f - k * .8f; bits.Add(Flurry.Kind.Drop, new Vector2(UnityEngine.Random.Range(30f, 112f), 130), Vector2.zero, 4.5f, More.Hex("bfe6ff"), .6f, 420, 0); }
            // a shiver now and then, less the warmer it gets
            float cold = clock % 2.6f < .7f ? 1 - k : 0; body.style.translate = new Translate(calm ? 0 : Mathf.Sin(clock * 46) * 1.6f * cold + Mathf.Sin(knock * 30) * knock * 4, 0); pic.style.translate = new Translate(0, 0);
        }
    }
}
