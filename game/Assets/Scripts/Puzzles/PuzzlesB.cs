
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace HotMitts
{
    // ---- 5. Mitten Pairs ---------------------------------------------------------------------------------

    /// <summary>Two washing lines full of mittens that hang the wrong way round. Turn two; a pair stays, pulls a face and dances.</summary>
    public class MittenPairs : Puzzle
    {
        class Mitten { public int Kind; public float X, Y, Hand, Open, Want, Beat, Dance = -1; public VisualElement Slot; public Sketch Swing, Front, Back, Patch; public Face Face; public Spring Lean, Squash; }
        readonly List<Mitten> all = new List<Mitten>(); readonly Flurry bits = new Flurry(), snow = new Flurry(); Sketch ring; int cols, at, a = -1, b = -1, left, misses, next = -1; float s, pitch, wait, gust, clock, end = -1, flake; bool keys;
        public override string Name => "Mitten Pairs"; public override string Rule => "Turn over two at a time and find every pair. The wind will give you a peek.";
        const float Pin = 59, Top = 12; static readonly float[] Lines = { 26, 254 };
        static float LineY(int row, float x) { float q = (x - 380) / 354; return Lines[row] + 20 * (1 - q * q); }

        protected override void Begin()
        {
            left = 4 + Hard * 2; cols = left; s = Hard == 0 ? 1.1f : .86f; pitch = (W - 92) / cols; Add(new Sketch(W, H, Yard)); Add(snow); float tall = 176 * s + 26; Add(ring = new Sketch(pitch - 2, tall, p => { var r = new Rect(5, 5, pitch - 12, tall - 10); p.Slab(r, 26, Kit.Honey.Fade(.16f)); Kit.Stitch(p, r, 26, Kit.Honey, 5, 14, 10); }, .5f, 0)); ring.Show(false); int[] kinds = new int[Wool.Kinds]; for (int i = 0; i < kinds.Length; i++) kinds[i] = i; Mix(kinds, kinds.Length); var order = new int[left * 2]; for (int i = 0; i < order.Length; i++) order[i] = i; Mix(order, order.Length);
            for (int i = 0; i < order.Length; i++)
            {
                int row = i / cols; var m = new Mitten { Kind = kinds[order[i] / 2], Hand = order[i] % 2 == 0 ? 1 : -1, X = 46 + pitch * (i % cols + .5f), Beat = order[i] / 2 * .7f }; m.Y = LineY(row, m.X); all.Add(m); int me = i;
                m.Slot = new VisualElement { pickingMode = PickingMode.Position }.Size(pitch, 226).At(m.X - pitch * .5f, Lines[row] - 8); m.Slot.RegisterCallback<PointerDownEvent>(e => { keys = false; at = me; Choose(me); }); m.Slot.RegisterCallback<PointerEnterEvent>(e => { if (m.Dance < 0) m.Lean.V += 70 * m.Hand; }); Add(m.Slot);
                float w = 132 * s, h = 172 * s; m.Swing = new Sketch(w, h, null, Pin / 132, Top / 172); m.Swing.Add(m.Back = new Sketch(w, h, p => Wool.Back(p, s, m.Hand), Pin / 132, Top / 172).Pose(Pin * s, Top * s)); m.Swing.Add(m.Front = new Sketch(w, h, p => Wool.Front(p, s, m.Kind), Pin / 132, Top / 172)); m.Front.Show(false);
                m.Patch = new Sketch(78 * s, 58 * s, p => { p.Oval(new Vector2(39, 31) * s, 37 * s, 26 * s, Kit.Dark(Wool.Trim(m.Kind), .35f)); p.Oval(new Vector2(39, 28) * s, 37 * s, 26 * s, Wool.Trim(m.Kind)); }); m.Patch.Add((m.Face = new Face(58 * s, Kit.Ink, Mood.Happy)).On(39 * s, 29 * s)); m.Swing.Add(m.Patch.Pose(Pin * s, 100 * s)); m.Patch.Show(false);
                m.Slot.Add(m.Swing); m.Slot.Add(new Sketch(26, 46, Peg).Pose(pitch * .5f, m.Y - Lines[row] + 12));
            }
            Add(bits); keys = Controls.Now != Controls.Kind.Touch; gust = .01f; wait = -1;
        }
        void Mix(int[] list, int n) { for (int i = n - 1; i > 0; i--) { int j = Rnd.Range(0, i + 1); (list[i], list[j]) = (list[j], list[i]); } }

        /// <summary>Evening in the garden: hills, a cottage with the lamps on, two poles with a line each.</summary>
        static void Yard(Painter2D p)
        {
            p.Slab(new Rect(0, 0, W, H), 0, More.Hex("28306f"), More.Hex("8c7cc4")); p.Glow(new Vector2(610, 250), 240, More.Hex("ffb3a0").Fade(.35f)); var r = new Rnd(4); for (int i = 0; i < 34; i++) p.Disc(new Vector2(r.Range(0, W), r.Range(0, 300f)), r.Range(1f, 2.6f), Color.white.Fade(r.Range(.3f, .8f)));
            void Hill(float y, float up, float x, Color c) { p.fillColor = c; p.BeginPath(); p.MoveTo(new Vector2(0, H)); p.LineTo(new Vector2(0, y)); p.BezierCurveTo(new Vector2(x - 180, y - up), new Vector2(x + 120, y - up), new Vector2(x + 230, y)); p.QuadraticCurveTo(new Vector2(W - 60, y + 26), new Vector2(W, y - 12)); p.LineTo(new Vector2(W, H)); p.ClosePath(); p.Fill(); }
            Hill(400, 70, 250, More.Hex("7f86cf")); for (int i = 0; i < 9; i++) { float x = 40 + i * 88 + i * 37 % 30, y = 398 + i * 13 % 22, h = 34 + i * 17 % 22; p.fillColor = More.Hex("5560a8"); p.BeginPath(); p.MoveTo(new Vector2(x, y - h)); p.LineTo(new Vector2(x + 15, y)); p.LineTo(new Vector2(x - 15, y)); p.ClosePath(); p.Fill(); }
            p.Slab(new Rect(316, 382, 74, 50), 4, More.Hex("5a4a86")); p.fillColor = More.Hex("e9f1ff"); p.BeginPath(); p.MoveTo(new Vector2(304, 386)); p.LineTo(new Vector2(353, 348)); p.LineTo(new Vector2(402, 386)); p.ClosePath(); p.Fill(); p.Glow(new Vector2(353, 408), 46, Kit.Honey.Fade(.6f)); p.Slab(new Rect(330, 396, 18, 18), 3, Kit.Honey); p.Slab(new Rect(358, 396, 18, 18), 3, Kit.Honey); p.Slab(new Rect(374, 350, 11, 24), 2, More.Hex("5a4a86"));
            Hill(446, 34, 420, More.Hex("c9d8fb")); Hill(466, 20, 180, More.Hex("eef4ff"));
            foreach (float x in new[] { 22f, W - 22 }) { p.Slab(new Rect(x - 9, 14, 20, H), 8, Kit.Dark(Kit.Brown, .4f)); p.Slab(new Rect(x - 9, 14, 14, H), 7, Kit.Brown); p.Oval(new Vector2(x, 15), 16, 9, Color.white); p.Oval(new Vector2(x, H - 8), 34, 14, Color.white); }
            foreach (float y in Lines) { p.Curve(new Vector2(22, y + 3), new Vector2(380, y + 43), new Vector2(W - 22, y + 3), 4, new Color(.1f, .06f, .25f, .35f)); p.Curve(new Vector2(22, y), new Vector2(380, y + 40), new Vector2(W - 22, y), 4, Kit.Cream); foreach (float x in new[] { 22f, W - 22 }) p.Disc(new Vector2(x, y), 6, Kit.Cream); }
        }
        static void Peg(Painter2D p) { p.Slab(new Rect(7, 2, 14, 42), 5, More.Hex("8a5a2c")); p.Slab(new Rect(5, 0, 14, 42), 5, More.Hex("e9b872")); p.Slab(new Rect(7, 2, 4, 38), 2, More.Hex("ffd9a0")); p.Line(new Vector2(6, 19), new Vector2(18, 19), 4, Kit.Grey); }

        void Choose(int i)
        {
            var m = all[i]; if (end >= 0) return; if (gust > 0) { next = i; return; } if (m.Dance >= 0) { m.Squash.V += 5; m.Face.Feel(Mood.Wow, .5f); Noise("talk", .35f, 1.3f); return; } if (i == a || i == b || b >= 0 && wait > 1.35f) { m.Lean.V += 160; return; }
            if (b >= 0) { if (all[a].Kind == all[b].Kind) Pair(); else Close(); } Want(m, 1); Noise("tile", .6f, 1.1f); if (a < 0) { a = i; return; } b = i; wait = all[a].Kind == all[b].Kind ? .42f : 1.7f;
        }
        void Want(Mitten m, float open) { if (m.Want == open) return; m.Want = open; m.Squash.V += 3; int i = all.IndexOf(m); if (i % cols > 0) all[i - 1].Lean.V -= 40; if (i % cols < cols - 1) all[i + 1].Lean.V += 40; }
        void Close() { if (a >= 0) Want(all[a], 0); if (b >= 0) Want(all[b], 0); a = b = -1; Noise("tile", .4f, .8f); }

        /// <summary>The wind turns them all round for a moment: at the start, and again when somebody is stuck.</summary>
        void Blow(float dt)
        {
            float before = gust; gust += dt; float show = 1.5f + Hard * .7f; if (before < .45f && gust >= .45f) { Noise("bellows_out", .35f, .8f); for (int i = 0; i < (Calm ? 5 : 16); i++) bits.Add(i % 2 == 0 ? Flurry.Kind.Wind : Flurry.Kind.Snow, new Vector2(-40 - i * 34, 30 + i * 97 % 400), new Vector2(1250, -20), i % 2 == 0 ? 90 : 5, Color.white.Fade(.6f), 1.1f, 0, .1f); }
            for (int i = 0; i < all.Count; i++) { var m = all[i]; if (m.Dance >= 0) continue; float t = gust - .5f - i % cols * .07f; float want = t > 0 && t < show ? 1 : 0; if (want != m.Want) { m.Want = want; m.Lean.V -= 260; if (want > 0 || i % 3 == 0) Noise("tile", .25f, 1 + i % cols * .06f); } } if (gust < show + .8f + cols * .07f) return; gust = 0; if (next >= 0) Choose(next); next = -1;
        }

        public override void Tick(float dt)
        {
            clock += dt; if (gust > 0) Blow(dt);
            if (Step != Vector2Int.zero && !Finger) { keys = true; int row = at / cols, col = at % cols; col = (col + Step.x + cols) % cols; row = (row - Step.y + 2) % 2; at = row * cols + col; Noise("ui_move", .5f); all[at].Lean.V += 60 * (Step.x == 0 ? 1 : Step.x); } if (KeyPressed) { keys = true; Choose(at); }
            if (b >= 0)
            {
                wait -= dt; bool pair = all[a].Kind == all[b].Kind; if (!pair && wait < 1.35f && wait + dt >= 1.35f) { misses++; Noise("bad", .28f, 1.15f); all[a].Lean.V += 210; all[b].Lean.V -= 210; }
                if (wait <= 0) { if (pair) Pair(); else { Close(); if (misses > 4 + Hard * 2) { misses = 0; gust = .2f; } } }
            }
            if (end >= 0 && (end += dt) > 1.1f) { end = -9; Win(); } Move(dt);
        }
        void Pair()
        {
            left--; float n = cols - left; Noise("good", .6f, .85f + n * .09f); foreach (var m in new[] { all[a], all[b] }) { m.Dance = 0; m.Patch.Show(true); m.Squash.V += 6; bits.Burst(Flurry.Kind.Heart, new Vector2(m.X, m.Y + 80 * s), Calm ? 3 : 7, 230, 13, Kit.Rose, .9f, -60, 60); bits.Burst(Flurry.Kind.Star, new Vector2(m.X, m.Y + 80 * s), Calm ? 2 : 5, 260, 12, Kit.Honey, .7f); } a = b = -1; Progress(1 - left / (float)cols); if (left == 0) { end = 0; Noise("hug", .5f, 1.1f); }
        }
        public override void After(float dt) { clock += dt; Move(dt); }

        void Move(float dt)
        {
            float lively = Calm ? .35f : 1; bits.Tick(dt); snow.Snowing(dt, ref flake, Calm); ring.Show(keys && left > 0 && gust <= 0); ring.Pose(all[at].X, all[at].Y - 12, 0, 1 + Mathf.Sin(clock * 5) * .012f, 1 + Mathf.Sin(clock * 5) * .012f);
            for (int i = 0; i < all.Count; i++)
            {
                var m = all[i]; float before = m.Open; m.Open = Mathf.MoveTowards(m.Open, m.Want, dt * 4.4f); if (before < .5f != m.Open < .5f) { m.Front.Show(m.Open >= .5f); m.Back.Show(m.Open < .5f); } float k = Mathf.Abs(Mathf.Cos(Ease.InOut(m.Open) * Mathf.PI)), up = 0, turn = 0; if (k < .04f) k = .04f; m.Front.Pose(Pin * s, Top * s, 0, k * m.Hand); m.Back.Pose(Pin * s, Top * s, 0, -k * m.Hand);
                float lean = m.Lean.Tick(Mathf.Sin(clock * 1.3f + m.X * .02f) * 2.2f, 90, 5, dt), sq = m.Squash.Tick(0, 240, 11, dt) * lively;
                if (m.Dance >= 0) { m.Dance += dt; float go = Mathf.Clamp01(m.Dance * 2) * lively, beat = clock * 5.2f + m.Beat; turn = Mathf.Sin(beat) * 11 * go * m.Hand; up = -Mathf.Abs(Mathf.Sin(beat)) * 4 * go; sq += Mathf.Sin(beat * 2) * .035f * go; float pop = Ease.OutBack(m.Dance * 3); m.Patch.Pose(Pin * s, 100 * s, 0, pop, pop); m.Face.Tick(dt); }
                m.Swing.Pose(pitch * .5f, m.Y - Lines[i / cols] + 8 + 4 + up, (lean * lively + turn), 1 - sq * .5f, 1 + sq);
            }
        }
    }

    /// <summary>How a mitten looks: hanging from its cuff, fingers down, thumb to the right. Drawn 132 x 172 points large, times s.</summary>
    static class Wool
    {
        public const int Kinds = 7;
        static readonly (Color wool, Color trim, Color ink)[] Looks = { (More.Hex("4a3aa8"), Kit.Honey, Kit.Honey), (Kit.Cream, Kit.Red, Kit.Red), (More.Hex("ff9db4"), More.Hex("fff0e0"), More.Hex("c22f4e")), (More.Hex("2fae86"), More.Hex("d6ffe9"), Color.white), (More.Hex("f9802d"), More.Hex("ffd08a"), More.Hex("56264a")), (More.Hex("49a9ea"), Color.white, Color.white), (More.Hex("ffc838"), More.Hex("f6efe0"), More.Hex("3a3560")) };
        /// <summary>The cloth the face is sewn on with. On the fried egg it is the yolk.</summary>
        public static Color Trim(int kind) => kind == 5 ? More.Hex("ffb52e") : Looks[kind].trim;

        static void Hand(Painter2D p, float s, float dy = 0, float inset = 0)
        {
            Vector2 V(float x, float y) => new Vector2(59 + (x - 59) * (1 - inset), 100 + (y - 100) * (1 - inset * .85f) + dy) * s; p.BeginPath(); p.MoveTo(V(29, 38)); p.BezierCurveTo(V(17, 68), V(11, 98), V(16, 128)); p.BezierCurveTo(V(22, 172), V(94, 172), V(100, 128)); p.BezierCurveTo(V(105, 98), V(100, 68), V(89, 38)); p.ClosePath();
        }
        static void Shape(Painter2D p, float s, Color wool, Color trim)
        {
            Vector2 a = new Vector2(91, 78) * s, b = new Vector2(111, 106) * s, d = new Vector2(0, 5) * s; p.Line(a + d, b + d, 31 * s, Kit.Dark(wool, .36f)); Hand(p, s, 5); p.fillColor = Kit.Dark(wool, .36f); p.Fill(); p.Line(a, b, 31 * s, wool); Hand(p, s); p.fillColor = wool; p.Fill();
        }
        static void Finish(Painter2D p, float s, Color wool, Color trim, Color seam)
        {
            if (seam.a > 0) { Hand(p, s, 0, .13f); p.Sew(seam, 2.2f * s, 6 * s, 6 * s); } p.Slab(new Rect(24, 15, 70, 34).By(s), 10 * s, Kit.Dark(trim, .34f)); p.Slab(new Rect(24, 10, 70, 34).By(s), 10 * s, trim); for (int i = 0; i < 6; i++) p.Line(new Vector2(32 + i * 10.8f, 15) * s, new Vector2(32 + i * 10.8f, 39) * s, 3 * s, Kit.Dark(trim, .17f));
        }
        static Rect By(this Rect r, float s) => new Rect(r.x * s, r.y * s, r.width * s, r.height * s);

        /// <summary>The side that gives nothing away.</summary>
        public static void Back(Painter2D p, float s, float hand)
        {
            var wool = More.Hex("8f9be0"); var light = More.Hex("b3bdf3"); Shape(p, s, wool, Kit.Cream); Hand(p, s); p.PushClip(); for (int y = 0; y < 8; y++) for (int x = 0; x < 6; x++) { var c = new Vector2(16 + x * 17, 54 + y * 15) * s; p.strokeColor = light.Fade(.55f); p.lineWidth = 3.2f * s; p.lineCap = LineCap.Round; p.BeginPath(); p.MoveTo(c + new Vector2(-5, -4) * s); p.LineTo(c + new Vector2(0, 3) * s); p.LineTo(c + new Vector2(5, -4) * s); p.Stroke(); } p.PopClip(); Finish(p, s, wool, More.Hex("dfe4ff"), Color.clear);
            // a question mark; on the mittens that hang mirrored it is drawn mirrored too, so that it always reads well
            p.strokeColor = Color.white; p.lineWidth = 10 * s; p.lineCap = LineCap.Round; p.lineJoin = LineJoin.Round; Vector2 V(float x, float y) => new Vector2(59 - (x - 59) * hand, y) * s; p.BeginPath(); p.MoveTo(V(42, 86)); p.BezierCurveTo(V(42, 62), V(77, 62), V(77, 87)); p.BezierCurveTo(V(77, 100), V(59, 98), V(59, 114)); p.Stroke(); p.Disc(V(59, 132), 6.4f * s, Color.white);
        }

        public static void Front(Painter2D p, float s, int kind)
        {
            var (wool, trim, ink) = Looks[kind]; Shape(p, s, wool, trim); Vector2 V(float x, float y) => new Vector2(x, y) * s; Hand(p, s); p.PushClip();
            switch (kind)
            {
                case 0: p.Star(V(60, 104), 22 * s, ink, 8); p.Star(V(33, 72), 12 * s, ink, -12); p.Star(V(86, 70), 11 * s, ink, 20); p.Star(V(32, 138), 12 * s, ink, 15); p.Star(V(86, 138), 13 * s, ink, -8); break;
                case 1: for (int i = 0; i < 4; i++) p.Line(V(0, 62 + i * 27), V(120, 62 + i * 27), 13 * s, ink); break;
                case 2: p.Heart(V(59, 104), 27 * s, ink); p.Heart(V(34, 66), 10 * s, ink, -14); p.Heart(V(84, 66), 10 * s, ink, 14); break;
                case 3: for (int i = 0; i < 11; i++) { int r = i < 3 ? 0 : i < 6 ? 1 : i < 9 ? 2 : 3, c = i < 3 ? i : i < 6 ? i - 3 : i < 9 ? i - 6 : i - 9; p.Disc(V((r % 2 == 0 ? 33 : 20) + c * 26 + (r == 3 ? 26 : 0), 66 + r * 25), 8.5f * s, ink); } break;
                case 4: for (int i = 0; i < 3; i++) { p.strokeColor = ink; p.lineWidth = 10 * s; p.lineJoin = LineJoin.Round; p.BeginPath(); for (int k = 0; k < 8; k++) { var v = V(4 + k * 16, 66 + i * 32 + (k % 2 == 0 ? 8 : -8)); if (k == 0) p.MoveTo(v); else p.LineTo(v); } p.Stroke(); } break;
                case 5: p.fillColor = Color.white; p.BeginPath(); p.MoveTo(V(30, 92)); p.BezierCurveTo(V(32, 64), V(58, 72), V(70, 68)); p.BezierCurveTo(V(96, 66), V(98, 96), V(90, 108)); p.BezierCurveTo(V(84, 120), V(88, 136), V(66, 138)); p.BezierCurveTo(V(46, 142), V(42, 130), V(32, 124)); p.BezierCurveTo(V(20, 116), V(28, 104), V(30, 92)); p.ClosePath(); p.Fill(); p.Disc(V(61, 106), 19 * s, More.Hex("e98a12")); p.Disc(V(61, 103.5f), 19 * s, More.Hex("ffb52e")); p.Oval(V(54, 96), 7 * s, 4.5f * s, More.Hex("ffe29a"), -30); break;
                case 6: for (int y = 0; y < 5; y++) for (int x = 0; x < 5; x++) if ((x + y) % 2 == 0) p.Slab(new Rect(4 + x * 23, 50 + y * 23, 23, 23).By(s), 2, ink); break;
            }
            p.PopClip(); Finish(p, s, wool, trim, kind is 1 or 6 ? Color.clear : Color.white.Fade(.65f));
        }
    }

    // ---- 6. Slide ----------------------------------------------------------------------------------------

    /// <summary>A block of ice on a kitchen tray. One push, and it slides until something stops it. The hot grate wins.</summary>
    public class Slide : Puzzle
    {
        static readonly Vector2Int[] Ways = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };
        class Pot { public int Cell; public Sketch Body; public Face Face; public Spring Squash, Lean; }
        int nx, ny, at, start, goal, way, queued = -1; float cell, clock, still, hintIn, melt = -1, speed, gone, length, wet; Vector2 corner, from, to, pos; bool[] full; int[] far; bool sliding; readonly Flurry bits = new Flurry(), steam = new Flurry(); readonly List<Pot> pots = new List<Pot>(); Sketch tray, ice, shade, glow, hint, streak, arrows; Face face; Spring squash, jolt; Vector2 streakA, streakB, joltWay, tapAt; bool tap, shown;
        public override string Name => "Slide"; public override string Rule => "{move} to push the ice onto the hot grate. It only stops when something stops it.";

        protected override void Begin()
        {
            nx = Hard == 0 ? 7 : 9; ny = Hard == 0 ? 5 : 6; cell = Hard == 0 ? 85 : 73; corner = new Vector2((W - nx * cell) * .5f, (H - ny * cell) * .5f - 1); Invent(); at = start; pos = Middle(at);
            Add(new Sketch(W, H, Cloth)); Add(tray = new Sketch(W, H)); tray.Add(new Sketch(W, H, Sheet)); tray.Add(glow = new Sketch(cell * 2.6f, cell * 2.6f, p => p.Glow(new Vector2(cell * 1.3f, cell * 1.3f), cell * 1.28f, More.Hex("ff8a2a").Fade(.75f)))); tray.Add(new Sketch(cell, cell, Grate).Pose(Middle(goal).x, Middle(goal).y)); tray.Add(streak = new Sketch(W, H, p => { if (wet > 0) { p.Line(streakA, streakB, cell * .62f, Color.white.Fade(.30f * wet)); p.Line(streakA, streakB, cell * .34f, Color.white.Fade(.25f * wet)); } })); tray.Add(steam);
            tray.Add(arrows = new Sketch(cell * 2.4f, cell * 2.4f, Arrows)); int kind = Rnd.Range(0, Pantry.Kinds);
            // from the back row to the front, so that tall things stand in front of what is behind them; the ice comes in between
            for (int y = 0; y < ny; y++) for (int x = 0; x < nx; x++) if (full[y * nx + x]) { int k = kind++ % Pantry.Kinds; var m = Middle(y * nx + x); var q = new Pot { Cell = y * nx + x }; tray.Add(new Sketch(cell, cell * .5f, p => p.Shade(new Vector2(cell * .5f, cell * .25f), cell * .46f, cell * .17f, .5f)).Pose(m.x, m.y + cell * .36f)); tray.Add(q.Body = new Sketch(cell, cell * 1.2f, p => Pantry.Draw(p, k, cell), .5f, 1)); q.Body.Add((q.Face = new Face(cell * .5f, Pantry.Ink(k))).On(cell * .5f, cell * Pantry.FaceAt(k))); pots.Add(q); }
            tray.Add(shade = new Sketch(cell, cell * .5f, p => p.Shade(new Vector2(cell * .5f, cell * .25f), cell * .45f, cell * .18f, .5f))); tray.Add(ice = new Sketch(cell, cell, Block)); ice.Add((face = new Face(cell * .56f, More.Hex("1d3f7a"))).On(cell * .5f, cell * .52f)); tray.Add(hint = new Sketch(cell * 1.1f, cell * .9f, p => Hand(p, cell), 0, .5f)); hint.Show(false); tray.Add(bits);
            RegisterCallback<PointerDownEvent>(e => { tap = true; tapAt = e.localPosition; }); RegisterCallback<PointerUpEvent>(e => { if (!tap || ((Vector2)e.localPosition - tapAt).magnitude > 30) return; tap = false; var d = tapAt - pos; if (d.magnitude > cell * .4f) Push(Mathf.Abs(d.x) > Mathf.Abs(d.y) ? d.x > 0 ? 1 : 3 : d.y > 0 ? 2 : 0); }); hintIn = 16 + Hard * 8; Pose();
        }
        Vector2 Middle(int c) => corner + new Vector2((c % nx + .5f) * cell, (c / nx + .5f) * cell);

        // ---- inventing one -----------------------------------------------------------------------------

        /// <summary>Where the ice ends up when it is pushed from there. The grate holds on to it.</summary>
        int Run(int c, int w) { int x = c % nx, y = c / nx; while (true) { int u = x + Ways[w].x, v = y - Ways[w].y; if (u < 0 || v < 0 || u >= nx || v >= ny || full[v * nx + u]) return y * nx + x; x = u; y = v; if (y * nx + x == goal) return goal; } }

        /// <summary>Fills far: how many pushes the grate is away from every cell, and looks whether every place the ice can get to still leads there, and not by too long a way.</summary>
        bool Measure(int[] list, bool[] seen, out bool open)
        {
            int n = nx * ny; for (int i = 0; i < n; i++) { far[i] = -1; seen[i] = false; } int head = 0, tail = 0; list[tail++] = start; seen[start] = true; while (head < tail) { int c = list[head++]; if (c == goal) continue; for (int w = 0; w < 4; w++) { int d = Run(c, w); if (!seen[d]) { seen[d] = true; list[tail++] = d; } } }
            far[goal] = 0; for (bool more = true; more;) { more = false; for (int i = 0; i < tail; i++) { int c = list[i]; if (c == goal) continue; int best = far[c] < 0 ? 99 : far[c]; for (int w = 0; w < 4; w++) { int d = Run(c, w); if (d != c && far[d] >= 0 && far[d] + 1 < best) best = far[d] + 1; } if (best < 99 && best != far[c]) { far[c] = best; more = true; } } }
            open = true; for (int i = 0; i < tail; i++) if (far[list[i]] < 0 || far[list[i]] > 6 + Hard * 3) open = false; return seen[goal];
        }

        /// <summary>Throws pots on the tray until the way to the grate is neither too short nor too long, and no corner is a trap.</summary>
        void Invent()
        {
            int n = nx * ny, least = Hard == 0 ? 3 : 5, most = Hard == 0 ? 5 : 8, bestFar = 0; full = new bool[n]; far = new int[n]; var list = new int[n]; var seen = new bool[n]; var keep = new bool[n]; int keepStart = 0, keepGoal = 1;
            for (int turn = 0; turn < 6000; turn++)
            {
                for (int i = 0; i < n; i++) full[i] = false; int pots = Rnd.Range(Hard == 0 ? 5 : 8, Hard == 0 ? 9 : 13); for (int i = 0; i < pots; i++) full[Rnd.Range(0, n)] = true; start = Rnd.Range(0, n); goal = Rnd.Range(0, n); if (start == goal || full[start] || full[goal]) continue; if (Mathf.Abs(start % nx - goal % nx) + Mathf.Abs(start / nx - goal / nx) < 3) continue;
                if (!Measure(list, seen, out bool open) || !open) continue; int f = far[start]; if (f > bestFar && f <= most) { bestFar = f; Array.Copy(full, keep, n); keepStart = start; keepGoal = goal; } if (f >= least && f <= most && (f > least || Rnd.Chance(.35f))) break;
            }
            Array.Copy(keep, full, n); start = keepStart; goal = keepGoal; Measure(list, seen, out _);
        }

        // ---- playing -----------------------------------------------------------------------------------

        void Push(int w)
        {
            if (melt >= 0) return; if (sliding) { queued = w; return; } hint.Show(false); still = 0; way = w; int d = Run(at, w); joltWay = new Vector2(Ways[w].x, -Ways[w].y);
            if (d == at) { squash.V += 3; jolt.V += 40; face.Feel(Mood.Ouch, .35f); Noise("ui_no", .35f, 1.2f); Bump(at, w); return; }
            from = pos; to = Middle(d); length = (to - from).magnitude; gone = 0; speed = 240; sliding = true; at = d; streakA = streakB = from; wet = 1; face.Feel(Mood.Wow, 9); Noise("slide", .38f, 1.15f);
        }
        /// <summary>Whoever stands in the way gets a fright.</summary>
        void Bump(int c, int w) { int x = c % nx + Ways[w].x, y = c / nx - Ways[w].y; foreach (var q in pots) if (x >= 0 && x < nx && q.Cell == y * nx + x) { q.Squash.V += 5; q.Lean.V += Ways[w].x * 260; q.Face.Feel(Mood.Ouch, .6f); Noise("cup_clink", .5f, .9f + q.Cell % 5 * .06f); } }

        public override void Tick(float dt)
        {
            clock += dt; if (Step != Vector2Int.zero) { tap = false; Push(Array.IndexOf(Ways, Step)); }
            if (sliding)
            {
                speed = Mathf.Min(1500, speed + 4200 * dt); gone += speed * dt; if (gone >= length) { gone = length; sliding = false; Stop(); } pos = Vector2.Lerp(from, to, length < 1 ? 1 : gone / length); streakB = pos; streak.Again(); if (Hit(dt, 34)) bits.Add(Flurry.Kind.Snow, pos + new Vector2(0, cell * .3f), new Vector2(-Ways[way].x, Ways[way].y) * 120 + UnityEngine.Random.insideUnitCircle * 60, 4, Color.white.Fade(.9f), .4f, 200);
            }
            else if (melt < 0) { still += dt; hintIn -= dt; if (queued >= 0) { int w = queued; queued = -1; Push(w); } else if (hintIn < 0 && still > 3.5f && !hint.Shown()) Hint(); }
            if (!sliding && wet > 0) { wet = Mathf.Max(0, wet - dt * 1.3f); streak.Again(); } if (melt >= 0) Melt(dt); Pose(dt);
        }
        static bool Hit(float dt, float perSecond) => UnityEngine.Random.value < dt * perSecond;

        void Stop()
        {
            if (at == goal) { melt = 0; queued = -1; foreach (var q in pots) { q.Squash.V -= 4 + q.Cell % 4; q.Face.Feel(Mood.Happy, 99); } face.Feel(Mood.Happy, 99); Noise("flash_boil", .55f); Noise("good", .55f, 1.1f); Progress(1); steam.Burst(Flurry.Kind.Puff, pos, Calm ? 5 : 12, 210, cell * .30f, Color.white.Fade(.8f), 1, -260, 60); return; }
            squash.V += 7; jolt.V += 110; face.Feel(Mood.Ouch, .38f); Noise("ice_hit", .5f, .95f); Bump(at, way); var edge = pos + new Vector2(Ways[way].x, -Ways[way].y) * cell * .45f; for (int i = 0; i < (Calm ? 3 : 8); i++) bits.Add(Flurry.Kind.Chip, edge, new Vector2(-Ways[way].x, Ways[way].y) * 160 + UnityEngine.Random.insideUnitCircle * 220, UnityEngine.Random.Range(4f, 9f), More.Hex("d9f3ff"), .6f, 620, 1.5f, 300); if (far[start] > 0) Progress(Mathf.Min(.85f, 1 - far[at] / (float)(far[start] + 1)));
        }
        void Melt(float dt) { melt += dt; if (melt < 1.0f && Hit(dt, 26)) steam.Add(Flurry.Kind.Puff, pos + new Vector2(UnityEngine.Random.Range(-.3f, .3f) * cell, 0), new Vector2(UnityEngine.Random.Range(-30f, 30f), -90), cell * .22f, Color.white.Fade(.75f), 1, -160); if (melt > 1.15f && melt < 50) { melt = 99; Win(); } }
        public override void After(float dt) { clock += dt; Pose(dt); }

        /// <summary>An arrow next to the ice: this way. Only after a good while.</summary>
        void Hint() { int best = -1; for (int w = 0; w < 4; w++) { int d = Run(at, w); if (d != at && far[d] >= 0 && far[d] < far[at]) best = w; } if (best < 0) return; way = best; hint.Show(true); hint.PopIn(); Noise("ui_move", .4f, 1.3f); }

        void Pose(float dt = 0)
        {
            bits.Tick(dt); steam.Tick(dt); face.Tick(dt); float sq = squash.Tick(0, 300, 14, dt), j = jolt.Tick(0, 260, 16, dt) * (Calm ? 0 : 1); tray.Pose(W * .5f + joltWay.x * j, H * .5f + joltWay.y * j); bool flat = way % 2 == 1; float run = sliding ? Mathf.Clamp01(speed / 1500) * .12f : 0, a = 1 + (flat ? run - sq : -run * .5f + sq * .6f), b = 1 + (flat ? -run * .5f + sq * .6f : run - sq);
            if (melt >= 0) { float k = Mathf.Clamp01(melt / 1.05f); a = 1 + k * .28f; b = 1 - k * .62f; } ice.Pose(pos.x, pos.y - (melt < 0 ? Mathf.Abs(Mathf.Sin(clock * 2.2f)) * 1.5f : -cell * .22f * Mathf.Clamp01(melt)), 0, a, b); shade.Pose(pos.x, pos.y + cell * .38f); ice.style.opacity = shade.style.opacity = melt < 0 ? 1 : Mathf.Clamp01(1.6f - melt);
            foreach (var q in pots) { q.Face.Tick(dt); float s = q.Squash.Tick(0, 260, 11, dt), l = q.Lean.Tick(0, 170, 9, dt), idle = Calm ? 0 : Mathf.Sin(clock * 1.7f + q.Cell) * .012f; var m = Middle(q.Cell); q.Body.Pose(m.x, m.y + cell * .42f, l, 1 + s * .7f - idle, 1 - s + idle); }
            float beat = .5f + .5f * Mathf.Sin(clock * 3.4f); glow.Pose(Middle(goal).x, Middle(goal).y, 0, .92f + beat * .12f, .92f + beat * .12f); glow.style.opacity = .65f + beat * .35f; if (melt < 0 && Hit(dt, 2.2f)) steam.Add(Flurry.Kind.Puff, Middle(goal) + new Vector2(UnityEngine.Random.Range(-.3f, .3f) * cell, 0), new Vector2(0, -40), cell * .12f, More.Hex("fff0dc").Fade(.32f), 1.3f, -50);
            bool show = !sliding && melt < 0; arrows.style.opacity = Mathf.MoveTowards(arrows.resolvedStyle.opacity, show ? .55f + .3f * beat : 0, dt * 5); arrows.Pose(pos.x, pos.y, 0, 1 + beat * .04f, 1 + beat * .04f); if (show != shown) { shown = show; if (show) arrows.Again(); }
            if (hint.Shown()) { float go = Mathf.Sin(clock * 5) * 5, turn = way * 90 - 90; hint.Pose(pos.x + Ways[way].x * (cell * .55f + go), pos.y - Ways[way].y * (cell * .55f + go), turn); }
        }

        // ---- drawing -----------------------------------------------------------------------------------

        /// <summary>A checked tablecloth.</summary>
        static void Cloth(Painter2D p) { p.Slab(new Rect(0, 0, W, H), 0, More.Hex("f4e6cf")); for (int i = 0; i < 10; i++) { p.Slab(new Rect(i * 80 + 20, 0, 40, H), 0, More.Hex("e0655f").Fade(.42f)); if (i < 7) p.Slab(new Rect(0, i * 80 + 20, W, 40), 0, More.Hex("e0655f").Fade(.42f)); } }

        void Sheet(Painter2D p)
        {
            var r = new Rect(corner.x - 14, corner.y - 13, nx * cell + 28, ny * cell + 26); foreach (float side in new[] { -1f, 1f }) { float x = side < 0 ? r.x + 2 : r.xMax - 2; for (int i = 0; i < 2; i++) { p.strokeColor = i == 0 ? More.Hex("1d3c66") : More.Hex("3c78b4"); p.lineWidth = 15; p.lineCap = LineCap.Round; float y = H * .5f + (i == 0 ? 6 : 0); p.BeginPath(); p.MoveTo(new Vector2(x, y - 56)); p.BezierCurveTo(new Vector2(x + side * 34, y - 50), new Vector2(x + side * 34, y + 50), new Vector2(x, y + 56)); p.Stroke(); } }
            p.Slab(new Rect(r.x - 4, r.y + 10, r.width + 8, r.height), 34, new Color(.2f, .05f, .1f, .28f)); p.Slab(new Rect(r.x, r.y + 5, r.width, r.height), 30, More.Hex("1d3c66")); p.Slab(r, 30, More.Hex("5a9ad2"), More.Hex("3568a4")); var i1 = new Rect(corner.x - 3, corner.y - 3, nx * cell + 6, ny * cell + 6); p.Slab(i1, 20, More.Hex("2c5c94")); p.Slab(new Rect(corner.x - 3, corner.y + 1, nx * cell + 6, ny * cell + 2), 20, More.Hex("bfe3f7"), More.Hex("8fc4ea"));
            for (int y = 0; y < ny; y++) for (int x = 0; x < nx; x++) if ((x + y) % 2 == 0) p.Slab(new Rect(corner.x + x * cell + 1.5f, corner.y + y * cell + 1.5f, cell - 3, cell - 3), 13, Color.white.Fade(.24f)); Kit.Round(p, i1, 20); p.PushClip(); p.Line(new Vector2(r.x + 60, r.yMax), new Vector2(r.x + 260, r.y), 46, Color.white.Fade(.12f)); p.Line(new Vector2(r.x + 130, r.yMax), new Vector2(r.x + 330, r.y), 14, Color.white.Fade(.12f)); p.PopClip();
        }
        /// <summary>The grate: glowing bars in an iron frame.</summary>
        void Grate(Painter2D p)
        {
            float c = cell; p.Slab(new Rect(c * .05f, c * .08f, c * .9f, c * .9f), c * .2f, More.Hex("1c1838")); p.Slab(new Rect(c * .05f, c * .04f, c * .9f, c * .9f), c * .2f, More.Hex("4a4468")); p.Slab(new Rect(c * .14f, c * .13f, c * .72f, c * .72f), c * .13f, More.Hex("ffcf4a"), More.Hex("f2481d")); for (int i = 0; i < 4; i++) { float y = c * (.215f + i * .18f); p.Line(new Vector2(c * .17f, y + c * .02f), new Vector2(c * .83f, y + c * .02f), c * .075f, More.Hex("7a1d16")); p.Line(new Vector2(c * .17f, y), new Vector2(c * .83f, y), c * .07f, More.Hex("3a3454")); }
        }
        void Block(Painter2D p)
        {
            float c = cell; p.Slab(new Rect(c * .07f, c * .12f, c * .86f, c * .84f), c * .2f, More.Hex("3d8fd6")); p.Slab(new Rect(c * .07f, c * .05f, c * .86f, c * .84f), c * .2f, More.Hex("e6f8ff"), More.Hex("8fd0f7")); p.strokeColor = Color.white.Fade(.9f); p.lineWidth = c * .035f; Kit.Round(p, new Rect(c * .10f, c * .08f, c * .80f, c * .78f), c * .17f); p.Stroke(); p.Line(new Vector2(c * .19f, c * .30f), new Vector2(c * .32f, c * .17f), c * .06f, Color.white); p.Line(new Vector2(c * .70f, c * .78f), new Vector2(c * .82f, c * .66f), c * .05f, Color.white.Fade(.7f));
        }
        /// <summary>Little wedges around the ice where it can go.</summary>
        void Arrows(Painter2D p)
        {
            var m = new Vector2(cell * 1.2f, cell * 1.2f); for (int w = 0; w < 4; w++) { if (Run(at, w) == at) continue; var d = new Vector2(Ways[w].x, -Ways[w].y); var s = new Vector2(-d.y, d.x); var q = m + d * cell * .66f; p.strokeColor = More.Hex("1d3c66"); p.lineWidth = cell * .085f; p.lineCap = LineCap.Round; p.lineJoin = LineJoin.Round; p.BeginPath(); p.MoveTo(q + s * cell * .15f - d * cell * .06f); p.LineTo(q + d * cell * .07f); p.LineTo(q - s * cell * .15f - d * cell * .06f); p.Stroke(); }
        }
        static void Hand(Painter2D p, float c)
        {
            void Arrow(float dy, Color col, float grow) { p.fillColor = p.strokeColor = col; p.lineWidth = c * .10f + grow; p.lineJoin = LineJoin.Round; float y = c * .45f + dy; p.BeginPath(); p.MoveTo(new Vector2(c * .12f, y - c * .10f)); p.LineTo(new Vector2(c * .50f, y - c * .10f)); p.LineTo(new Vector2(c * .50f, y - c * .26f)); p.LineTo(new Vector2(c * .92f, y)); p.LineTo(new Vector2(c * .50f, y + c * .26f)); p.LineTo(new Vector2(c * .50f, y + c * .10f)); p.LineTo(new Vector2(c * .12f, y + c * .10f)); p.ClosePath(); p.Fill(); p.Stroke(); }
            Arrow(c * .05f, Kit.Dark(Kit.Orange, .5f), 8); Arrow(0, Color.white, 8); Arrow(0, Kit.Orange, 0);
        }
    }

    /// <summary>Things that stand on the tray. Drawn one cell wide and 1.2 cells high.</summary>
    static class Pantry
    {
        public const int Kinds = 6; static readonly float[] faces = { .66f, .74f, .70f, .74f, .70f, .78f };
        public static float FaceAt(int kind) => faces[kind]; public static Color Ink(int kind) => Kit.Ink;
        public static void Draw(Painter2D p, int kind, float c)
        {
            Vector2 V(float x, float y) => new Vector2(x, y) * c; Rect R(float x, float y, float w, float h) => new Rect(x * c, y * c, w * c, h * c);
            switch (kind)
            {
                case 0: // a mug of cocoa
                    p.strokeColor = Kit.Dark(Kit.Red, .25f); p.lineWidth = .10f * c; p.BeginPath(); p.Arc(V(.80f, .68f), .14f * c, 0, 360); p.Stroke(); p.Slab(R(.14f, .30f, .66f, .86f), .18f * c, Kit.Dark(Kit.Red, .35f)); p.Slab(R(.14f, .28f, .66f, .84f), .18f * c, Kit.Light(Kit.Red, .18f), Kit.Red); p.Oval(V(.47f, .33f), .33f * c, .12f * c, Kit.Cream); p.Oval(V(.47f, .345f), .26f * c, .085f * c, More.Hex("6b3a24")); p.Disc(V(.40f, .33f), .07f * c, Color.white); p.Disc(V(.53f, .35f), .06f * c, Kit.Rose); p.Slab(R(.14f, .96f, .66f, .05f), 2, Kit.Cream.Fade(.8f)); break;
                case 1: // a jar of plum jam
                    p.Slab(R(.14f, .34f, .72f, .83f), .16f * c, More.Hex("4b1f5e")); p.Slab(R(.14f, .32f, .72f, .81f), .16f * c, More.Hex("b565c9"), More.Hex("8a3fa3")); p.Slab(R(.20f, .54f, .60f, .44f), .08f * c, Kit.Dark(Kit.Cream, .12f)); p.Slab(R(.20f, .52f, .60f, .44f), .08f * c, Kit.Cream); p.Slab(R(.12f, .16f, .76f, .20f), .08f * c, Kit.Dark(Kit.Honey, .4f)); p.Slab(R(.12f, .13f, .76f, .20f), .08f * c, Kit.Honey); for (int i = 0; i < 4; i++) p.Slab(R(.17f + i * .19f, .14f, .08f, .18f), 2, Kit.Cream.Fade(.7f)); p.Line(V(.21f, .42f), V(.21f, .50f), .04f * c, Color.white.Fade(.7f)); break;
                case 2: // a lemon
                    p.Oval(V(.5f, .78f), .40f * c, .37f * c, Kit.Dark(Kit.Honey, .34f)); p.Oval(V(.5f, .74f), .40f * c, .37f * c, More.Hex("ffd83d")); p.Oval(V(.5f, .37f), .09f * c, .07f * c, More.Hex("ffd83d")); p.Curve(V(.50f, .34f), V(.52f, .24f), V(.58f, .20f), .05f * c, Kit.Brown); p.Oval(V(.70f, .24f), .15f * c, .08f * c, Kit.Mint, -24); p.Oval(V(.32f, .56f), .09f * c, .055f * c, Color.white.Fade(.75f), -38); break;
                case 3: // an egg in an egg cup
                    p.Slab(R(.28f, 1.02f, .44f, .14f), .06f * c, Kit.Dark(Kit.Teal, .35f)); p.Oval(V(.5f, .66f), .31f * c, .42f * c, Kit.Dark(Kit.Cream, .10f)); p.Oval(V(.49f, .64f), .30f * c, .40f * c, More.Hex("fffaf0")); p.Disc(V(.33f, .44f), .025f * c, More.Hex("d9b48c")); p.Disc(V(.62f, .36f), .03f * c, More.Hex("d9b48c")); p.Disc(V(.50f, .30f), .02f * c, More.Hex("d9b48c"));
                    foreach (float dy in new[] { .04f, 0f }) { p.fillColor = dy > 0 ? Kit.Dark(Kit.Teal, .35f) : Kit.Teal; p.BeginPath(); p.MoveTo(V(.14f, .88f + dy)); p.LineTo(V(.24f, .83f + dy)); p.LineTo(V(.34f, .90f + dy)); p.LineTo(V(.44f, .85f + dy)); p.LineTo(V(.56f, .90f + dy)); p.LineTo(V(.66f, .85f + dy)); p.LineTo(V(.76f, .90f + dy)); p.LineTo(V(.86f, .85f + dy)); p.BezierCurveTo(V(.84f, 1.10f + dy), V(.66f, 1.10f + dy), V(.5f, 1.10f + dy)); p.BezierCurveTo(V(.34f, 1.10f + dy), V(.16f, 1.10f + dy), V(.14f, .88f + dy)); p.ClosePath(); p.Fill(); } break;
                case 4: // a salt shaker
                    p.Slab(R(.20f, .36f, .60f, .81f), .14f * c, More.Hex("6f86b8")); p.Slab(R(.20f, .34f, .60f, .79f), .14f * c, More.Hex("eaf4ff"), More.Hex("bfd6f2")); p.Slab(R(.26f, .92f, .48f, .15f), .06f * c, Color.white); p.fillColor = More.Hex("56608c"); p.BeginPath(); p.MoveTo(V(.18f, .42f)); p.BezierCurveTo(V(.18f, .06f), V(.82f, .06f), V(.82f, .42f)); p.ClosePath(); p.Fill(); p.Slab(R(.16f, .38f, .68f, .09f), .04f * c, More.Hex("7a86b8")); for (int i = 0; i < 3; i++) p.Disc(V(.38f + i * .12f, .24f + (i == 1 ? -.03f : 0)), .028f * c, More.Hex("2c3358")); break;
                case 5: // a round loaf
                    p.Slab(R(.08f, .52f, .84f, .65f), .30f * c, More.Hex("7a431f")); p.Slab(R(.08f, .48f, .84f, .65f), .30f * c, More.Hex("eeb060"), More.Hex("c97b38")); for (int i = 0; i < 3; i++) p.Curve(V(.28f + i * .20f, .50f), V(.36f + i * .20f, .54f), V(.34f + i * .20f, .63f), .055f * c, More.Hex("ffe2ad")); p.Curve(V(.40f, .34f), V(.34f, .26f), V(.42f, .18f), .045f * c, Color.white.Fade(.55f)); p.Curve(V(.60f, .34f), V(.54f, .26f), V(.62f, .18f), .045f * c, Color.white.Fade(.55f)); break;
            }
        }
    }

    // ---- 7. Whistle Stop -----------------------------------------------------------------------------------

    /// <summary>Hold, and a puff rises in a glass whistle. Let go while it is inside the band: toot. The cat on the windowsill has an opinion about it.</summary>
    public class WhistleStop : Puzzle
    {
        const float Low = 318, High = 92, X = 380; float level, speed, band, size, drift, clock, cool, shown, tick, end = -1, jet, lever; int done, need, misses, taps; bool rising, want, lit, told; Sketch steam, puff, zone, zoneLit, pot, cap, arm, cat, tail; Face face, potFace, catFace; Spring capUp, potSq, puffSq, catUp; Label tip; Cloth tag; readonly Flurry bits = new Flurry(), back = new Flurry(); readonly List<Sketch> bells = new List<Sketch>(), gold = new List<Sketch>(); Spring[] ring;
        public override string Name => "Whistle Stop"; public override string Rule => "{hold} to let the puff rise. Let go inside the green band: toot.";
        static float Y(float l) => Mathf.LerpUnclamped(Low, High, l);

        protected override void Begin()
        {
            need = 3 + Hard; ring = new Spring[need]; Add(new Sketch(W, H, Wall)); Add(tail = new Sketch(70, 70, p => { p.strokeColor = More.Hex("e08a35"); p.lineWidth = 17; p.lineCap = LineCap.Round; p.BeginPath(); p.MoveTo(new Vector2(14, 12)); p.BezierCurveTo(new Vector2(16, 50), new Vector2(52, 60), new Vector2(54, 34)); p.Stroke(); }, .2f, .15f)); Add(cat = new Sketch(170, 112, Cat, .5f, 1)); cat.Add((catFace = new Face(58, More.Hex("4a2412"), Mood.Sleep)).On(56, 62));
            for (int i = 0; i < need; i++) { var tin = new Sketch(54, 74, p => Bell(p, More.Hex("8f8cb0")), .5f, 0); var lamp = new Sketch(54, 74, p => Bell(p, Kit.Honey), .5f, 0); bells.Add(tin); gold.Add(lamp); Add(tin); Add(lamp); lamp.Show(false); }
            Add(new Sketch(W, H, Glass)); Add(steam = new Sketch(W, H, Steam)); Add(back); Add(zone = new Sketch(196, 140, p => Band(p, false))); Add(zoneLit = new Sketch(196, 140, p => Band(p, true))); zoneLit.style.opacity = 0; Add(puff = new Sketch(84, 80, Puff)); puff.Add((face = new Face(50, Kit.Ink, Mood.Sleep)).On(42, 42)); Add(new Sketch(W, H, Shine));
            Add(cap = new Sketch(150, 84, Cap, .5f, 1)); Add(arm = new Sketch(150, 40, p => { p.Line(new Vector2(20, 22), new Vector2(112, 22), 13, More.Hex("5d5980")); p.Line(new Vector2(20, 19), new Vector2(112, 19), 8, More.Hex("a9a6c9")); p.Disc(new Vector2(122, 24), 18, Kit.Dark(Kit.Red, .35f)); p.Disc(new Vector2(122, 20), 18, Kit.Red); p.Disc(new Vector2(116, 14), 5, Color.white.Fade(.7f)); p.Disc(new Vector2(20, 20), 12, More.Hex("5d5980")); p.Disc(new Vector2(20, 20), 6, More.Hex("a9a6c9")); }, .13f, .5f)); Add(pot = new Sketch(300, 130, Pot, .5f, 1)); pot.Add((potFace = new Face(104, Kit.Ink)).On(150, 70)); Add(bits);
            tag = new Cloth(Kit.Cream, 14, 5, Kit.Orange.Fade(.9f), 5); tag.Pad(20, 9); tag.Add(tip = Kit.Text("hold", 30, Kit.Plum, true)); Add(tag.At(0, 0)); tag.style.transformOrigin = new TransformOrigin(0, Length.Percent(50)); Tip("hold", 548, 344); Next(); Pose(0);
        }
        void Next() { float was = band; speed = Hard == 0 ? .38f + done * .07f : .50f + done * .09f; size = Hard == 0 ? .25f - done * .02f : .185f - done * .01f; for (int i = 0; i < 20; i++) { band = Rnd.Range(.36f, .84f); if (Mathf.Abs(band - was) > .16f) break; } drift = done == 0 ? 0 : Hard == 0 ? .035f * done : .05f + .015f * done; zone.Again(); zoneLit.Again(); }
        float Middle => band + Mathf.Sin(clock * (1.9f + Hard * .4f)) * drift;
        bool Inside => Mathf.Abs(level - Middle) < size * .5f + .015f;
        void Tip(string text, float x, float y) { if (text == null) { tag.Show(false); return; } bool news = !tag.Shown() || tip.text != text; tip.Say(text); tag.style.translate = new Translate(x, y); if (news) { tag.Show(true); tag.PopIn(.2f); } }

        public override void Tick(float dt)
        {
            clock += dt; cool -= dt; if (Pressed) want = true; if (!Held) want = false;
            if (end >= 0) { end += dt; if (end > .9f) { end = -9; Win(); } }
            else if (end > -5 && !rising && want && cool <= 0) { rising = true; want = false; tick = .1f; Noise("moka_bubble", .4f, 1.2f); if (tip.text == "hold") Tip(null, 0, 0); }
            else if (rising)
            {
                level += speed * dt * Mathf.Clamp01(.5f + level * 6); if (level > tick) { tick += .085f; Noise("tick", .35f, .75f + level * .9f); } if (done == 0 || misses > 1) Tip(Inside ? "let go" : null, 478, Y(Middle) - 24);
                if (UnityEngine.Random.value < dt * 14) back.Add(Flurry.Kind.Puff, new Vector2(X + UnityEngine.Random.Range(-34f, 34f), Low + 10), new Vector2(0, -120 - level * 160), 9, Color.white.Fade(.5f), .5f); if (level > 1.06f) Judge(); else if (!Held) Judge();
            }
            else if (cool <= 0 && end > -5) level = Mathf.MoveTowards(level, 0, dt * 3); if (!rising && cool <= .42f) level = Mathf.MoveTowards(level, 0, dt * 3.2f); Pose(dt);
        }

        void Judge()
        {
            rising = false; Tip(null, 0, 0); if (Inside) { Toot(); return; }
            if (level < .10f) { cool = .12f; if (++taps > 1) Tip("hold", 548, 344); Noise("moka_bubble", .3f, .8f); return; }
            misses++; cool = .75f; potFace.Feel(Mood.Sad, 1.1f); face.Feel(Mood.Ouch, .7f); catFace.Feel(Mood.Sad, 1.2f); potSq.V -= 4; Noise("toot", .45f, .42f); Noise("bad", .22f, .8f); bool over = level > Middle; for (int i = 0; i < (Calm ? 3 : 8); i++) (over ? bits : back).Add(Flurry.Kind.Puff, over ? new Vector2(X + (i % 2 == 0 ? -60 : 60), 62) : new Vector2(X, Y(level)), new Vector2(over ? (i % 2 == 0 ? -1 : 1) * UnityEngine.Random.Range(30f, 110f) : UnityEngine.Random.Range(-50f, 50f), over ? 60 : -40), 15, More.Hex("cfc6e6").Fade(.8f), .9f, over ? 120 : 0);
        }
        void Toot()
        {
            ring[done].V = 420; gold[done].Show(true); gold[done].Bounce(.4f); bits.Burst(Flurry.Kind.Star, BellAt(done) + new Vector2(0, 40), Calm ? 3 : 9, 260, 12, Kit.Honey, .7f); done++; misses = 0; cool = 1.0f; jet = .45f; capUp.V -= 300; potSq.V += 5; puffSq.V += 6; catUp.V -= done == need ? 900 : 420; face.Feel(Mood.Happy, .9f); potFace.Feel(Mood.Happy, 1.1f); catFace.Feel(Mood.Wow, done == need ? 9 : .8f); Noise("toot", .8f, .82f + done * .14f); Noise("good", .35f, .9f + done * .1f); Progress(done / (float)need);
            for (int i = 0; i < (Calm ? 2 : 6); i++) bits.Add(Flurry.Kind.Note, new Vector2(X + (i % 2 == 0 ? -70 : 70), 46), new Vector2((i % 2 == 0 ? -1 : 1) * (70 + i * 34), -46 + i * 14), 26, new[] { Kit.Honey, Kit.Rose, Kit.Mint }[i % 3], 1.3f, -20, .7f); if (done == need) { end = 0; return; } told = false;
        }
        Vector2 BellAt(int i) => new Vector2(634 + (i - (need - 1) * .5f) * 56, 70);
        public override void After(float dt) { clock += dt; Pose(dt); }

        void Pose(float dt)
        {
            bits.Tick(dt); back.Tick(dt); face.Tick(dt); potFace.Tick(dt); catFace.Tick(dt); if (cool <= .02f && !told && cool > -1 && done > 0 && done < need) { told = true; Next(); } float lively = Calm ? .4f : 1; bool inside = rising && Inside; if (inside != lit) { lit = inside; if (inside) Noise("ui_move", .35f, 1.5f); } zoneLit.style.opacity = Mathf.MoveTowards(zoneLit.resolvedStyle.opacity, lit ? 1 : 0, dt * 14);
            if (jet > 0) { jet -= dt; for (int s = -1; s < 2; s += 2) bits.Add(Flurry.Kind.Puff, new Vector2(X + s * 52, 50), new Vector2(s * UnityEngine.Random.Range(170f, 330f), UnityEngine.Random.Range(-50f, 20f)), 14, Color.white.Fade(.8f), .6f, -60); }
            shown = Mathf.Lerp(shown, level, Ease.Towards(40, dt)); if (end < 0 && end > -5 || end >= 0) face.Rest = !rising ? Mood.Sleep : lit ? Mood.Happy : level > Middle ? Mood.Ouch : Mood.Calm; potFace.Rest = rising ? Mood.Ouch : Mood.Calm; steam.Again(); float y = Y(Middle); zone.Pose(X, y); zoneLit.Pose(X, y); float wob = Mathf.Sin(clock * (rising ? 17 : 2.4f)) * (rising ? .03f : .02f) * lively, q = puffSq.Tick(0, 240, 10, dt); puff.Pose(X + Mathf.Sin(clock * 2.1f) * 3 * lively, Y(shown), Mathf.Sin(clock * 1.7f) * 4 * lively, 1 - q * .4f + wob, 1 + q * .4f - wob);
            float sq = potSq.Tick(0, 220, 10, dt) * lively, shake = rising ? Mathf.Sin(clock * 60) * 1.6f * lively * (.4f + level) : 0; pot.Pose(X + shake, 462, 0, 1 + sq * .4f + (rising ? .03f + level * .03f : 0), 1 - sq * .5f + (rising ? .02f : 0)); float up = capUp.Tick(0, 260, 12, dt) * lively; cap.Pose(X + shake * .6f, 94 + Mathf.Min(0, up), up * .25f, 1, 1); lever = Mathf.MoveTowards(lever, rising || Held && cool <= 0 ? 1 : 0, dt * 9); arm.Pose(504, 404, Mathf.Lerp(-46, 8, Ease.InOut(lever))); float hop = Mathf.Min(0, catUp.Tick(0, 190, 13, dt) * lively); cat.Pose(140, 246 + hop, hop * .06f, 1 + Mathf.Sin(clock * 1.6f) * .008f, 1 + Mathf.Sin(clock * 1.6f) * .018f - hop * .002f); tail.Pose(206, 208 + hop, Mathf.Sin(clock * 1.3f) * 9);
            for (int i = 0; i < need; i++) { float turn = ring[i].Tick(0, 120, 3.2f, dt); var v = BellAt(i); bells[i].Pose(v.x, v.y, turn); if (gold[i].Shown()) { gold[i].style.translate = new Translate(v.x - 27, v.y); gold[i].style.rotate = new Rotate(turn); } }
        }

        // ---- drawing -----------------------------------------------------------------------------------

        /// <summary>A kitchen at night: wallpaper, the window the cat sits in, a rail for the bells, the stove top.</summary>
        static void Wall(Painter2D p)
        {
            p.Slab(new Rect(0, 0, W, H), 0, More.Hex("7a4a8f"), More.Hex("4d3376")); for (int y = 0; y < 8; y++) for (int x = 0; x < 13; x++) { var c = new Vector2(x * 64 + (y % 2) * 32, y * 58 + 16); p.Star(c, 8, More.Hex("9a6bb0").Fade(.45f), 45, 4, .42f); }
            p.Slab(new Rect(44, 36, 194, 204), 18, Kit.Dark(Kit.Brown, .45f)); p.Slab(new Rect(44, 30, 194, 204), 18, More.Hex("a8704a")); var g = new Rect(58, 44, 166, 176); p.Slab(g, 10, More.Hex("20285e"), More.Hex("5d68b4")); Kit.Round(p, g, 10); p.PushClip(); p.Disc(new Vector2(186, 80), 17, More.Hex("fff1c4")); p.Disc(new Vector2(179, 75), 15, More.Hex("2a326c")); p.Oval(new Vector2(90, 226), 90, 42, More.Hex("c9d8fb")); p.Oval(new Vector2(200, 232), 80, 34, More.Hex("eef4ff")); var r = new Rnd(3); for (int i = 0; i < 26; i++) p.Disc(new Vector2(r.Range(60f, 222f), r.Range(46f, 200f)), r.Range(1.2f, 3f), Color.white.Fade(.85f)); p.PopClip(); p.Line(new Vector2(141, 46), new Vector2(141, 218), 9, More.Hex("a8704a")); p.Line(new Vector2(60, 128), new Vector2(222, 128), 9, More.Hex("a8704a")); p.Slab(new Rect(26, 242, 230, 18), 8, Kit.Dark(Kit.Brown, .4f)); p.Slab(new Rect(26, 236, 230, 18), 8, More.Hex("c58a5c"));
            var d = More.Hex("5b3a7c"); var m = More.Hex("8a5fa6"); p.Slab(new Rect(556, 264, 178, 14), 7, Kit.Dark(Kit.Brown, .4f)); p.Slab(new Rect(556, 259, 178, 14), 7, More.Hex("a8704a")); p.Slab(new Rect(572, 208, 40, 52), 10, d); p.Slab(new Rect(568, 200, 48, 14), 6, m); p.Slab(new Rect(578, 224, 28, 22), 4, m); p.Oval(new Vector2(662, 236), 30, 24, d); p.Curve(new Vector2(688, 240), new Vector2(704, 236), new Vector2(706, 218), 9, d); p.Ring(new Vector2(632, 234), 12, 7, d); p.Oval(new Vector2(662, 214), 18, 6, m); p.Disc(new Vector2(662, 206), 5, m); p.Star(new Vector2(662, 238), 8, m); p.Line(new Vector2(516, 70), new Vector2(752, 70), 11, Kit.Dark(Kit.Brown, .4f)); p.Line(new Vector2(516, 66), new Vector2(752, 66), 10, More.Hex("c58a5c")); p.Slab(new Rect(0, 446, W, 60), 0, More.Hex("3a2350")); p.Slab(new Rect(0, 440, W, 12), 0, More.Hex("a8704a")); p.Glow(new Vector2(380, 330), 230, More.Hex("ffc88a").Fade(.28f)); p.Shade(new Vector2(380, 462), 170, 14, .6f);
        }
        static void Cat(Painter2D p)
        {
            var fur = More.Hex("f2a04a"); var dark = More.Hex("c9742a"); p.Shade(new Vector2(86, 108), 78, 7, .5f); p.Slab(new Rect(14, 46, 146, 64), 34, dark); p.Slab(new Rect(14, 42, 146, 64), 34, fur); for (int i = 0; i < 3; i++) p.Curve(new Vector2(106 + i * 16, 43), new Vector2(111 + i * 16, 54), new Vector2(107 + i * 16, 64), 6, dark);
            for (int s = -1; s < 2; s += 2) { p.fillColor = p.strokeColor = fur; p.lineWidth = 7; p.lineJoin = LineJoin.Round; p.BeginPath(); p.MoveTo(new Vector2(56 + s * 34, 44)); p.LineTo(new Vector2(56 + s * 31, 17)); p.LineTo(new Vector2(56 + s * 12, 32)); p.ClosePath(); p.Fill(); p.Stroke(); p.fillColor = Kit.Rose; p.BeginPath(); p.MoveTo(new Vector2(56 + s * 29, 38)); p.LineTo(new Vector2(56 + s * 28, 24)); p.LineTo(new Vector2(56 + s * 18, 33)); p.ClosePath(); p.Fill(); }
            p.Oval(new Vector2(56, 63), 45, 36, dark); p.Oval(new Vector2(56, 60), 45, 35, fur); for (int i = -1; i < 2; i++) p.Line(new Vector2(56 + i * 9, 29), new Vector2(56 + i * 8, 38), 5, dark); p.Oval(new Vector2(56, 70), 17, 12, More.Hex("ffe2bd")); for (int s = -1; s < 2; s += 2) { p.Line(new Vector2(56 + s * 30, 70), new Vector2(56 + s * 50, 66), 2.2f, More.Hex("ffe2bd")); p.Line(new Vector2(56 + s * 30, 75), new Vector2(56 + s * 49, 78), 2.2f, More.Hex("ffe2bd")); } p.Oval(new Vector2(40, 104), 14, 7, More.Hex("ffe2bd")); p.Oval(new Vector2(74, 104), 14, 7, More.Hex("ffe2bd"));
        }
        static void Bell(Painter2D p, Color c)
        {
            p.Line(new Vector2(27, 0), new Vector2(27, 16), 4, Kit.Cream); p.Disc(new Vector2(27, 64), 7, Kit.Dark(c, .45f)); foreach (float dy in new[] { 4f, 0f }) { p.fillColor = dy > 0 ? Kit.Dark(c, .4f) : c; p.BeginPath(); p.MoveTo(new Vector2(5, 56 + dy)); p.BezierCurveTo(new Vector2(14, 46 + dy), new Vector2(8, 15 + dy), new Vector2(27, 15 + dy)); p.BezierCurveTo(new Vector2(46, 15 + dy), new Vector2(40, 46 + dy), new Vector2(49, 56 + dy)); p.QuadraticCurveTo(new Vector2(27, 64 + dy), new Vector2(5, 56 + dy)); p.ClosePath(); p.Fill(); } p.Curve(new Vector2(17, 46), new Vector2(16, 28), new Vector2(24, 22), 4.5f, Color.white.Fade(.7f));
        }
        static void Glass(Painter2D p) { p.Slab(new Rect(316, 70, 128, 300), 30, More.Hex("2a1d4a").Fade(.55f)); p.Slab(new Rect(320, 74, 120, 292), 26, More.Hex("8fb7e8").Fade(.26f), More.Hex("5a6fc0").Fade(.42f)); }
        static void Shine(Painter2D p) { p.strokeColor = More.Hex("dff1ff").Fade(.9f); p.lineWidth = 5; Kit.Round(p, new Rect(319, 72, 122, 296), 27); p.Stroke(); p.Line(new Vector2(335, 116), new Vector2(335, 300), 8, Color.white.Fade(.45f)); p.Line(new Vector2(335, 320), new Vector2(335, 330), 8, Color.white.Fade(.45f)); for (int i = 1; i < 8; i++) p.Line(new Vector2(i % 2 == 0 ? 414 : 422, Y(i / 8f)), new Vector2(432, Y(i / 8f)), 3, Color.white.Fade(.5f)); }
        void Steam(Painter2D p)
        {
            float top = Y(shown) + 14, hot = Mathf.Clamp01((shown - Middle - size * .5f) * 4); var c = Color.Lerp(Color.white, More.Hex("ffc2b0"), rising ? hot : 0).Fade(.82f); Kit.Round(p, new Rect(322, 76, 116, 288), 24); p.PushClip(); p.fillColor = c; p.BeginPath(); p.MoveTo(new Vector2(318, 372)); p.LineTo(new Vector2(318, top)); for (int i = 0; i < 4; i++) { float x0 = 318 + i * 31, w = Mathf.Sin(clock * 5 + i * 1.9f) * 4; p.BezierCurveTo(new Vector2(x0 + 2, top - 20 + w), new Vector2(x0 + 29, top - 20 - w), new Vector2(x0 + 31, top)); } p.LineTo(new Vector2(442, 372)); p.ClosePath(); p.Fill(); p.PopClip();
        }
        void Band(Painter2D p, bool bright)
        {
            float h = size * (Low - High), y = 70 - h * .5f; var c = bright ? More.Hex("6dffc0") : Kit.Mint; if (bright) p.Slab(new Rect(0, y - 8, 196, h + 16), 18, More.Hex("baffde").Fade(.35f)); p.Slab(new Rect(36, y, 124, h), 4, c.Fade(bright ? .62f : .48f)); p.Line(new Vector2(38, y), new Vector2(158, y), 4, c); p.Line(new Vector2(38, y + h), new Vector2(158, y + h), 4, c);
            foreach (float x in new[] { 6f, 156f }) { p.Slab(new Rect(x, y - 2, 34, h + 9), 10, Kit.Dark(Kit.Mint, .42f)); p.Slab(new Rect(x, y - 3, 34, h + 6), 10, c); Kit.Stitch(p, new Rect(x + 5, y + 2, 24, h - 4), 6, Color.white.Fade(.9f), 2, 5, 4.5f); }
        }
        static void Puff(Painter2D p) { var s = More.Hex("c5cdf0"); foreach (var v in new[] { new Vector3(22, 48, 18), new Vector3(62, 48, 18), new Vector3(42, 42, 32), new Vector3(28, 26, 15), new Vector3(54, 24, 16) }) p.Disc(new Vector2(v.x, v.y + 5), v.z, s); foreach (var v in new[] { new Vector3(22, 46, 18), new Vector3(62, 46, 18), new Vector3(42, 40, 32), new Vector3(28, 24, 15), new Vector3(54, 22, 16) }) p.Disc(v, v.z, Color.white); }
        static void Cap(Painter2D p)
        {
            var b = More.Hex("f0b23c"); var d = Kit.Dark(b, .38f); p.Slab(new Rect(38, 30, 74, 34), 6, More.Hex("3a2350")); p.Slab(new Rect(52, 30, 10, 34), 3, d); p.Slab(new Rect(88, 30, 10, 34), 3, d); p.fillColor = d; p.BeginPath(); p.MoveTo(new Vector2(22, 42)); p.BezierCurveTo(new Vector2(24, 2), new Vector2(126, 2), new Vector2(128, 42)); p.ClosePath(); p.Fill(); p.fillColor = b; p.BeginPath(); p.MoveTo(new Vector2(22, 37)); p.BezierCurveTo(new Vector2(24, 0), new Vector2(126, 0), new Vector2(128, 37)); p.ClosePath(); p.Fill(); p.Disc(new Vector2(75, 8), 8, b); p.Curve(new Vector2(38, 30), new Vector2(46, 15), new Vector2(64, 13), 5, Color.white.Fade(.75f)); p.Slab(new Rect(8, 62, 134, 22), 9, d); p.Slab(new Rect(8, 58, 134, 21), 9, b); for (int i = 0; i < 5; i++) p.Disc(new Vector2(25 + i * 25, 68), 4, d);
        }
        static void Pot(Painter2D p)
        {
            var c = More.Hex("e7734a"); var d = Kit.Dark(c, .4f); foreach (float x in new[] { 70f, 230f }) p.Line(new Vector2(x, 112), new Vector2(x + (x - 150) * .16f, 126), 14, More.Hex("3a2350")); p.Slab(new Rect(28, 18, 244, 106), 46, d); p.Slab(new Rect(28, 12, 244, 106), 46, Kit.Light(c, .16f), Kit.Dark(c, .10f)); p.Slab(new Rect(76, 2, 148, 24), 10, Kit.Dark(More.Hex("f0b23c"), .38f)); p.Slab(new Rect(76, 0, 148, 21), 10, More.Hex("f0b23c")); for (int i = 0; i < 5; i++) p.Disc(new Vector2(94 + i * 28, 10), 4, Kit.Dark(More.Hex("f0b23c"), .38f)); p.Curve(new Vector2(50, 66), new Vector2(52, 36), new Vector2(82, 34), 8, Color.white.Fade(.5f)); foreach (float x in new[] { 46f, 254f }) p.Disc(new Vector2(x, 84), 5, d);
        }
    }

    // ---- 8. Log Stack --------------------------------------------------------------------------------------

    /// <summary>Logs swing in on a rope. Drop them so that the pile stays up: where a log's weight is, decides whether it stays, wobbles or rolls off.</summary>
    public class LogStack : Puzzle
    {
        const float Mid = 380, Snow = 452, Rope = 640; enum Is { Swings, Falls, Teeters, Lies, Tips, Flies, Gone }
        class Log { public Sketch Body; public Face Face; public Is State; public float X, Y, VX, VY, Turn, Spin, T, Goal; public int Side; public Spring Squash; }
        readonly List<Log> pile = new List<Log>(), stray = new List<Log>(); Log now; float len, high, floor, swing, clock, come, sway, end = -1, pat = -1, reach, rate, birdT = -1, praise, flake; int need, falls, bark; Spring lean, flagUp; Sketch rope, ghost, shade, flag, robin, mittL, mittR; Label cheer; readonly Flurry bits = new Flurry(), snow = new Flurry(); VisualElement world; readonly List<Sketch> pips = new List<Sketch>();
        public override string Name => "Log Stack"; public override string Rule => "{press} to drop the log. Pile them up to the flag.";

        protected override void Begin()
        {
            need = Hard == 0 ? 5 : 7; len = Hard == 0 ? 222 : 184; high = Hard == 0 ? 55 : 45; floor = 428; reach = Hard == 0 ? 188 : 206; bark = Rnd.Range(0, 4); swing = Rnd.Range(0f, 6f); Add(new Sketch(W, H, Yard)); Add(snow); Add(world = Kit.Box().Fill());
            float top = floor - need * high; world.Add(new Sketch(600, 10, p => { p.BeginPath(); p.MoveTo(new Vector2(6, 5)); p.LineTo(new Vector2(594, 5)); p.Sew(Color.white.Fade(.75f), 4, 12, 13); }).Pose(Mid + 6, top)); world.Add(flag = new Sketch(76, 96, Flag, .12f, 1)); world.Add(new Sketch(len + 90, 52, Sled, .5f, 0).Pose(Mid, floor - 4)); world.Add(ghost = new Sketch(len + 8, high + 8, p => Kit.Stitch(p, new Rect(4, 4, len, high), high * .42f, Color.white.Fade(.8f), 3, 10, 8))); world.Add(rope = new Sketch(len, Rope, Ropes, .5f, 0)); world.Add(shade = new Sketch(len, 22, p => p.Shade(new Vector2(len * .5f, 11), len * .48f, 9, .8f)));
            world.Add(robin = new Sketch(64, 56, Robin, .5f, 1)); robin.Show(false); world.Add(mittL = new Sketch(150, 120, Mitt)); world.Add(mittR = new Sketch(150, 120, Mitt)); mittL.Show(false); mittR.Show(false); Add(bits); for (int i = 0; i < need; i++) { var q = new Sketch(30, 30, Pip); Add(q.Pose(34 + i * 33, 456)); q.style.opacity = .35f; pips.Add(q); } Add((cheer = Kit.Text("", 38, Kit.Honey, true, 3)).At(0, 0)); cheer.Show(false); Hang(); Pose(0);
        }

        /// <summary>The next log comes down on its rope.</summary>
        void Hang()
        {
            int skin = bark++ % 4; now = new Log { State = Is.Swings }; now.Body = new Sketch(len + 8, high + 12, p => Wood(p, skin)); now.Body.Add((now.Face = new Face(high * 1.18f, More.Hex("3a1d12"))).On(len * .45f, high * .56f)); world.Insert(world.IndexOf(robin), now.Body); come = .5f; rate = Mathf.PI * 2 / (Hard == 0 ? 3.3f - pile.Count * .16f : 2.8f - pile.Count * .11f);
        }
        float HangY => Hard == 0 ? 74 : 60;
        (float x, float y) Under => pile.Count == 0 ? (Mid, floor) : (pile[pile.Count - 1].X, floor - pile.Count * high);

        public override void Tick(float dt)
        {
            clock += dt; if (end >= 0) { Finish(dt); Pose(dt); return; } if (pat >= 0) Pat(dt);
            if (now != null && now.State == Is.Swings) { swing += dt * rate; come = Mathf.Max(0, come - dt * 1.4f); now.X = Mid + Mathf.Sin(swing) * reach; now.Y = HangY - Ease.InCubic(come * 2) * 190; if (Pressed && come < .16f && pat < 0) Drop(); }
            if (now != null && now.State == Is.Falls) Fall(dt); if (now != null && now.State == Is.Teeters) Teeter(dt); for (int i = stray.Count - 1; i >= 0; i--) Roll(stray[i], dt); Pose(dt);
        }
        void Drop() { now.State = Is.Falls; now.VY = 60; now.Face.Feel(Mood.Wow, 9); Noise("throw", .35f, 1.2f); }

        void Fall(float dt)
        {
            now.VY += 2500 * dt; now.Y += now.VY * dt; now.Turn = Mathf.MoveTowards(now.Turn, 0, dt * 60); var (x, y) = Under; float d = now.X - x, off = Mathf.Abs(d) / len; if (off < .97f && now.Y + high * .5f >= y) { now.Y = y - high * .5f; Land(d, off); } else if (now.Y + high * .5f > Snow) { now.Y = Snow - high * .5f; Lost(now, d < 0 ? -1 : 1, false); }
        }

        /// <summary>The log touches the pile. Its middle has to be above the log below, and the pile as a whole has to stay in balance.</summary>
        void Land(float d, float off)
        {
            int side = d < 0 ? -1 : 1; now.Squash.V = -6; lean.V += d * 1.1f; float loud = Mathf.Clamp01(now.VY / 1200); foreach (var l in pile) l.Squash.V -= 2.2f; if (off >= .5f || !Balanced(now.X)) { Noise("log_drop", .5f, 1.2f); Lost(now, off >= .5f ? side : Heavy(now.X), true); return; }
            Noise("log_drop", .55f + loud * .2f, .86f + pile.Count * .05f); for (int i = 0; i < (Calm ? 2 : 6); i++) bits.Add(Flurry.Kind.Snow, new Vector2(now.X + UnityEngine.Random.Range(-.45f, .45f) * len, now.Y + high * .45f), new Vector2(UnityEngine.Random.Range(-130f, 130f), UnityEngine.Random.Range(-120f, -20f)), UnityEngine.Random.Range(3f, 6f), Color.white.Fade(.9f), .6f, 420);
            if (off < .075f) { now.X = Under.x; Perfect(); Rest(); return; }
            if (off > .34f) { now.State = Is.Teeters; now.T = 0; now.Side = side; now.Goal = Under.x + side * len * .33f; now.Face.Feel(Mood.Wow, 1.2f); Noise("basket_creak", .6f, 1.1f); return; }
            now.Face.Feel(Mood.Happy, 1); Rest();
        }
        void Perfect() { praise = 1.1f; cheer.Say(pile.Count == 0 ? "Spot on" : pile.Count % 2 == 0 ? "Lovely" : "Dead centre"); cheer.Show(true); Noise("good", .55f, 1 + pile.Count * .08f); now.Face.Feel(Mood.Happy, 1.6f); now.Squash.V = -9; for (int s = -1; s < 2; s += 2) for (int i = 0; i < (Calm ? 2 : 6); i++) bits.Add(Flurry.Kind.Star, new Vector2(now.X + s * len * .5f, now.Y), new Vector2(s * UnityEngine.Random.Range(80f, 330f), UnityEngine.Random.Range(-240f, 60f)), UnityEngine.Random.Range(9f, 15f), i % 2 == 0 ? Kit.Honey : Color.white, .8f, 300, 1.5f, 200); }
        void Rest() { now.State = Is.Lies; now.Turn = 0; now.Y = floor - (pile.Count + .5f) * high; pile.Add(now); now = null; falls = 0; int i = pile.Count - 1; pips[i].style.opacity = 1; pips[i].Bounce(.6f); Progress(pile.Count / (float)need); if (pile.Count == need) { end = 0; return; } Hang(); }

        /// <summary>Would every part of the pile still have the weight of what is above it over itself?</summary>
        bool Balanced(float x) => Heavy(x) == 0;
        /// <summary>0, or the side to which the pile would tip with one more log at x.</summary>
        int Heavy(float x) { float sum = x; int n = 1; for (int i = pile.Count - 1; i >= -1; i--) { float at = i < 0 ? Mid : pile[i].X, d = sum / n - at; if (Mathf.Abs(d) > len * (i < 0 ? .56f : .5f)) return d < 0 ? -1 : 1; if (i >= 0) { sum += pile[i].X; n++; } } return 0; }

        void Teeter(float dt)
        {
            now.T += dt; float t = now.T, tilt = t < .75f ? Mathf.Sin(Mathf.Min(t * 4, 1.2f)) * 8 + Mathf.Sin(t * 22) * 1.6f : Mathf.Lerp(8, 0, Ease.InCubic((t - .75f) / .22f)); now.Turn = now.Side * tilt; if (t > .6f) now.X = Mathf.Lerp(now.X, now.Goal, Ease.Towards(9, dt)); now.Y = floor - (pile.Count + .5f) * high - Mathf.Abs(Mathf.Sin(now.Turn * Mathf.Deg2Rad)) * len * .16f; if (t < .97f) return; now.X = now.Goal; now.Squash.V = -4; Noise("log_drop", .45f, 1.1f); now.Face.Feel(Mood.Calm, .1f); Rest();
        }

        /// <summary>It does not stay. That is all that happens.</summary>
        void Lost(Log l, int side, bool tips) { l.Side = side; l.T = 0; l.State = tips ? Is.Tips : Is.Flies; l.Face.Feel(Mood.Ouch, 9); if (tips) lean.V += side * 90; else Splash(l); stray.Add(l); now = null; falls++; Hang(); if (falls > 1 && pile.Count > 1) { falls = 0; pat = 0; } }
        void Splash(Log l) { Noise("step_snow", .7f, .8f); Noise("bad", .22f, .9f); l.VX = l.Side * 170; l.VY = -330; l.Spin = l.Side * 260; bits.Burst(Flurry.Kind.Snow, new Vector2(l.X, Snow), Calm ? 5 : 14, 260, 8, Color.white.Fade(.95f), .7f, 700, 160); }
        void Roll(Log l, float dt)
        {
            l.T += dt; if (l.State == Is.Tips) { l.Turn += l.Side * (40 + l.T * 420) * dt; l.X += l.Side * (40 + l.T * 300) * dt; l.Y += (20 + l.T * 160) * dt; if (l.T > .28f) { l.State = Is.Falls; l.VX = l.Side * 150; l.VY = 40; l.Spin = l.Side * 230; } return; }
            l.VY += 1900 * dt; l.X += l.VX * dt; l.Y += l.VY * dt; l.Turn += l.Spin * dt; float r = Mathf.Lerp(high * .5f, len * .5f, Mathf.Abs(Mathf.Sin(l.Turn * Mathf.Deg2Rad))) * .9f; if (l.Y + r > Snow + 6 && l.VY > 0) { if (l.State == Is.Falls) { l.State = Is.Flies; l.T = 0; l.Y = Snow + 6 - r; Splash(l); } else { l.Y = Snow + 6 - r; l.VY *= -.35f; l.Spin = l.VX / high * 60; } }
            if (l.X < -len || l.X > W + len || l.T > 2.5f && l.State == Is.Flies) { l.Body.RemoveFromHierarchy(); l.State = Is.Gone; stray.Remove(l); }
        }

        /// <summary>After two misses in a row a pair of mitts comes in and pats the pile straight.</summary>
        void Pat(float dt)
        {
            float before = pat; pat += dt; mittL.Show(true); mittR.Show(true); if (before < .42f && pat >= .42f) { Noise("hug", .6f, 1.15f); foreach (var l in pile) { l.Goal = Mathf.Lerp(l.X, Mid, .6f); l.Squash.V += 4; l.Face.Feel(Mood.Ouch, .5f); } } if (pat >= .42f && pat < .8f) foreach (var l in pile) l.X = Mathf.Lerp(l.X, l.Goal, Ease.Towards(22, dt)); if (pat > 1.15f) { pat = -1; mittL.Show(false); mittR.Show(false); foreach (var l in pile) l.X = l.Goal; }
        }

        /// <summary>A robin finds that this is a very good pile.</summary>
        void Finish(float dt)
        {
            end += dt; if (birdT < 0 && end > .35f) { birdT = 0; robin.Show(true); flagUp.V += 14; foreach (var l in pile) l.Face.Feel(Mood.Happy, 9); } if (birdT >= 0 && birdT < 1) { birdT = Mathf.Min(1, birdT + dt * 1.9f); if (birdT >= 1) { Noise("bird", .7f, 1.1f, 0); pile[need - 1].Squash.V -= 3; lean.V += 60; } } if (end > 1.5f && end < 50) { end = 99; Win(); }
        }
        static void Noise(string name, float volume, float pitch, int variant) => App.Me.Sound.Play(name, volume, pitch, .02f, variant);
        public override void After(float dt) { clock += dt; Pose(dt); }

        void Pose(float dt)
        {
            bits.Tick(dt); snow.Snowing(dt, ref flake, Calm); sway = lean.Tick(0, 95, 7, dt) * (Calm ? .3f : 1); for (int i = 0; i < pile.Count; i++) { var l = pile[i]; float k = (i + 1f) / need; Place(l, dt, sway * k * k, sway * k * .12f); } if (now != null) Place(now, dt, 0, 0); foreach (var l in stray) Place(l, dt, 0, 0);
            bool hangs = now != null && now.State == Is.Swings; float q = hangs ? Mathf.Asin((now.X - Mid) / Rope) * Mathf.Rad2Deg : 0; if (hangs) { now.Turn = -q * .55f; rope.Pose(Mid, now.Y - high * .4f - Rope * Mathf.Cos(q * Mathf.Deg2Rad), -q); now.Body.Pose(now.X, now.Y, now.Turn); } else if (now != null) { var t = rope.resolvedStyle.translate; rope.style.translate = new Translate(t.x, t.y - 900 * dt); }
            var (x, y) = Under; ghost.Show(hangs); ghost.Pose(x, y - high * .5f); ghost.style.opacity = .35f + .2f * Mathf.Sin(clock * 4); bool over = now != null && now.State != Is.Teeters; shade.Show(over && end < 0); if (over) { float l = Mathf.Max(now.X, x) - len * .5f, r = Mathf.Min(now.X, x) + len * .5f, part = (r - l) / len; bool on = part > .03f; shade.Pose(on ? (l + r) * .5f : now.X, on ? y : Snow, 0, on ? part : 1); shade.style.opacity = on ? .95f : .6f; }
            float wind = Mathf.Sin(clock * 3) * 3; flag.Pose(Mid + 306, floor - need * high + 6, wind * .5f, .86f, .86f + flagUp.Tick(0, 160, 8, dt) * .3f); if (praise > 0) { praise -= dt; float k = Mathf.Clamp01((1.1f - praise) * 4), s = Ease.OutBack(k); cheer.style.translate = new Translate(Mid + len * .5f + 26, floor - pile.Count * high - 4 - (1.1f - praise) * 18); cheer.style.scale = new Scale(new Vector3(s, s, 1)); cheer.style.opacity = Mathf.Clamp01(praise * 4); if (praise <= 0) cheer.Show(false); }
            if (birdT >= 0) { var top = pile[need - 1]; float k = birdT, yTop = floor - need * high + 3; var at = Vector2.Lerp(new Vector2(-40, yTop - 10), new Vector2(top.X + sway, yTop), Ease.InOut(k)); at.y -= Mathf.Sin(k * Mathf.PI) * 74; float flap = k < 1 ? Mathf.Sin(clock * 40) * .12f : Mathf.Max(0, Mathf.Sin(clock * 8)) * .07f; robin.Pose(at.x, at.y, k < 1 ? -10 : 0, 1 + flap * .5f, 1 - flap); }
            if (pat >= 0) { float k = pat < .42f ? Ease.InCubic(pat / .42f) : pat < .7f ? 1 : 1 - Ease.InCubic((pat - .7f) / .45f), m = floor - pile.Count * high * .5f; mittL.Pose(Mathf.Lerp(-90, Mid - len * .5f - 52, k), m, 0); mittR.Pose(Mathf.Lerp(W + 90, Mid + len * .5f + 52, k), m, 0, -1); }
        }
        void Place(Log l, float dt, float dx, float turn) { l.Face.Tick(dt); float s = l.Squash.Tick(0, 330, 15, dt) * (Calm ? .5f : 1); l.Body.Pose(l.X + dx, l.Y + (l.State == Is.Lies ? -s * high * .3f : 0), l.Turn + turn, 1 - s * .35f, 1 + s * .8f); }

        // ---- drawing -----------------------------------------------------------------------------------

        static readonly (Color bark, Color dark)[] Skins = { (More.Hex("b87446"), More.Hex("7a4224")), (More.Hex("9c6a52"), More.Hex("633a2c")), (More.Hex("d09a5c"), More.Hex("8e5c2c")), (More.Hex("a8584a"), More.Hex("6b2f2a")) };
        void Wood(Painter2D p, int skin)
        {
            var (c, d) = Skins[skin]; float h = high, l = len; p.Slab(new Rect(4, 8, l - 2, h), h * .42f, Kit.Dark(d, .25f)); p.Slab(new Rect(4, 3, l - 2, h), h * .42f, Kit.Light(c, .12f), Kit.Dark(c, .12f)); p.Curve(new Vector2(22, h * .24f), new Vector2(l * .2f, h * .18f), new Vector2(l * .3f, h * .26f), 4, d.Fade(.7f)); p.Curve(new Vector2(16, h * .62f), new Vector2(l * .12f, h * .70f), new Vector2(l * .24f, h * .62f), 4, d.Fade(.7f)); p.Curve(new Vector2(l * .20f, h * .9f), new Vector2(l * .4f, h * .97f), new Vector2(l * .5f, h * .90f), 4, d.Fade(.6f)); p.Curve(new Vector2(l * .66f, h * .26f), new Vector2(l * .74f, h * .20f), new Vector2(l * .82f, h * .27f), 4, d.Fade(.7f)); p.Curve(new Vector2(l * .62f, h * .78f), new Vector2(l * .72f, h * .86f), new Vector2(l * .80f, h * .78f), 4, d.Fade(.7f)); p.Line(new Vector2(h * .4f, 9), new Vector2(l - h * .6f, 9), 4, Color.white.Fade(.28f));
            var e = new Vector2(l - h * .20f, h * .5f + 3); p.Oval(e + new Vector2(0, 2), h * .31f, h * .5f, d); p.Oval(e, h * .25f, h * .43f, More.Hex("f6d9a5")); p.strokeColor = More.Hex("d3a565"); p.lineWidth = 3; p.OvalPath(e, h * .16f, h * .29f); p.Stroke(); p.OvalPath(e, h * .07f, h * .14f); p.Stroke();
            if (skin == 1) { p.Line(new Vector2(l * .72f, 6), new Vector2(l * .74f, 1), 5, d); p.Oval(new Vector2(l * .77f, 4), 10, 5, Kit.Mint, -18); } if (skin == 3) { p.Oval(new Vector2(l * .15f, 5), 26, 6, Color.white); p.Oval(new Vector2(l * .21f, 8), 16, 6, Color.white); }
        }
        static void Pip(Painter2D p) { var m = new Vector2(15, 14); p.Disc(m + new Vector2(0, 2), 13, More.Hex("5a3222")); p.Disc(m, 13, More.Hex("8e5c3a")); p.Disc(m, 9.5f, More.Hex("f6d9a5")); p.Ring(m, 5, 2, More.Hex("d3a565")); }
        void Ropes(Painter2D p) { var c = More.Hex("f2dcae"); var d = More.Hex("8a6a4a"); float m = len * .5f, a = len * .33f; foreach (float dy in new[] { 3f, 0f }) { var k = dy > 0 ? d : c; p.Line(new Vector2(m, 0), new Vector2(m, Rope - 34 + dy), 6, k); p.Line(new Vector2(m, Rope - 34 + dy), new Vector2(m - a, Rope + dy), 6, k); p.Line(new Vector2(m, Rope - 34 + dy), new Vector2(m + a, Rope + dy), 6, k); } p.Disc(new Vector2(m, Rope - 34), 9, More.Hex("5d5980")); p.Disc(new Vector2(m, Rope - 36), 8, More.Hex("a9a6c9")); }
        void Sled(Painter2D p)
        {
            float w = len + 90; p.Shade(new Vector2(w * .5f, 42), w * .5f, 10, .5f); var c = Kit.Red; var d = Kit.Dark(c, .4f); p.strokeColor = d; p.lineWidth = 9; p.lineCap = LineCap.Round; p.BeginPath(); p.MoveTo(new Vector2(22, 38)); p.LineTo(new Vector2(w - 48, 38)); p.BezierCurveTo(new Vector2(w - 14, 38), new Vector2(w - 8, 8), new Vector2(w - 30, 8)); p.Stroke(); p.strokeColor = c; p.lineWidth = 5; p.BeginPath(); p.MoveTo(new Vector2(22, 36)); p.LineTo(new Vector2(w - 48, 36)); p.BezierCurveTo(new Vector2(w - 14, 36), new Vector2(w - 8, 7), new Vector2(w - 30, 7)); p.Stroke(); foreach (float x in new[] { .24f, .5f, .76f }) p.Line(new Vector2(w * x, 12), new Vector2(w * x, 34), 8, d); p.Slab(new Rect(36, 8, w - 72, 12), 5, More.Hex("7a4224")); p.Slab(new Rect(36, 4, w - 72, 11), 5, More.Hex("c98a56"));
        }
        static void Flag(Painter2D p) { p.Line(new Vector2(9, 92), new Vector2(9, 8), 6, More.Hex("7a4224")); p.Disc(new Vector2(9, 7), 6, Kit.Honey); foreach (float dy in new[] { 3f, 0f }) { p.fillColor = dy > 0 ? Kit.Dark(Kit.Orange, .35f) : Kit.Orange; p.BeginPath(); p.MoveTo(new Vector2(12, 15 + dy)); p.BezierCurveTo(new Vector2(30, 6 + dy), new Vector2(46, 28 + dy), new Vector2(70, 18 + dy)); p.LineTo(new Vector2(60, 34 + dy)); p.LineTo(new Vector2(70, 50 + dy)); p.BezierCurveTo(new Vector2(46, 58 + dy), new Vector2(30, 38 + dy), new Vector2(12, 48 + dy)); p.ClosePath(); p.Fill(); } p.Heart(new Vector2(35, 32), 9, Kit.Cream); }
        static void Robin(Painter2D p) { var c = More.Hex("7c5a4a"); p.Line(new Vector2(27, 44), new Vector2(26, 54), 3, Kit.Orange); p.Line(new Vector2(36, 44), new Vector2(37, 54), 3, Kit.Orange); p.fillColor = Kit.Dark(c, .25f); p.BeginPath(); p.MoveTo(new Vector2(14, 28)); p.LineTo(new Vector2(0, 20)); p.LineTo(new Vector2(6, 36)); p.ClosePath(); p.Fill(); p.Oval(new Vector2(32, 28), 22, 20, c); p.Oval(new Vector2(40, 33), 14, 14, Kit.Red); p.Oval(new Vector2(36, 40), 11, 7, Kit.Cream); p.Oval(new Vector2(22, 30), 11, 7, Kit.Dark(c, .25f), 24); p.Disc(new Vector2(41, 20), 4, Kit.Ink); p.Disc(new Vector2(42.4f, 18.6f), 1.5f, Color.white); p.fillColor = Kit.Honey; p.BeginPath(); p.MoveTo(new Vector2(52, 20)); p.LineTo(new Vector2(63, 24)); p.LineTo(new Vector2(52, 28)); p.ClosePath(); p.Fill(); }
        /// <summary>One of Coalby's, coming in from the left.</summary>
        static void Mitt(Painter2D p)
        {
            var c = Kit.Red; var d = Kit.Dark(c, .36f); p.Line(new Vector2(72, 40), new Vector2(96, 22), 32, d); p.Slab(new Rect(34, 33, 112, 74), 36, d); p.Line(new Vector2(72, 36), new Vector2(96, 18), 32, c); p.Slab(new Rect(34, 27, 112, 74), 36, c); Kit.Stitch(p, new Rect(44, 37, 92, 54), 26, Kit.Cream.Fade(.8f), 2.5f, 8, 7); p.Heart(new Vector2(98, 65), 15, Kit.Cream); p.Slab(new Rect(4, 28, 42, 80), 13, Kit.Dark(Kit.Cream, .3f)); p.Slab(new Rect(4, 23, 42, 80), 13, Kit.Cream); for (int i = 0; i < 4; i++) p.Line(new Vector2(10, 34 + i * 19), new Vector2(40, 34 + i * 19), 3, Kit.Dark(Kit.Cream, .16f));
        }
        /// <summary>Behind the cottage, late in the afternoon.</summary>
        static void Yard(Painter2D p)
        {
            p.Slab(new Rect(0, 0, W, H), 0, More.Hex("4f7fc4"), More.Hex("f7c6a4")); p.Glow(new Vector2(150, 330), 260, More.Hex("fff0b8").Fade(.75f)); p.Disc(new Vector2(150, 330), 42, More.Hex("fff6d8")); void Hill(float y, float up, float x, Color c) { p.fillColor = c; p.BeginPath(); p.MoveTo(new Vector2(0, H)); p.LineTo(new Vector2(0, y)); p.BezierCurveTo(new Vector2(x - 200, y - up), new Vector2(x + 120, y - up), new Vector2(x + 260, y)); p.QuadraticCurveTo(new Vector2(W - 50, y + 20), new Vector2(W, y - 16)); p.LineTo(new Vector2(W, H)); p.ClosePath(); p.Fill(); }
            void Cloud(float x, float y, float s, float a) { var c = Color.Lerp(Color.white, More.Hex("ffe3d2"), .35f).Fade(a); p.fillColor = c; p.BeginPath(); p.MoveTo(new Vector2(x - 78 * s, y)); p.BezierCurveTo(new Vector2(x - 104 * s, y - 2 * s), new Vector2(x - 98 * s, y - 34 * s), new Vector2(x - 62 * s, y - 28 * s)); p.BezierCurveTo(new Vector2(x - 52 * s, y - 62 * s), new Vector2(x + 2 * s, y - 66 * s), new Vector2(x + 14 * s, y - 38 * s)); p.BezierCurveTo(new Vector2(x + 34 * s, y - 54 * s), new Vector2(x + 66 * s, y - 42 * s), new Vector2(x + 62 * s, y - 22 * s)); p.BezierCurveTo(new Vector2(x + 94 * s, y - 24 * s), new Vector2(x + 96 * s, y), new Vector2(x + 74 * s, y)); p.ClosePath(); p.Fill(); }
            Cloud(590, 226, 1.15f, .34f); Cloud(250, 178, .9f, .30f); Cloud(86, 92, .62f, .28f); Cloud(466, 300, .6f, .26f); Hill(372, 60, 300, More.Hex("a9b6e6")); void Pine(float x, float y, float s, Color c) { p.Slab(new Rect(x - 5 * s, y - 14 * s, 10 * s, 18 * s), 2, Kit.Dark(Kit.Brown, .3f)); for (int i = 0; i < 3; i++) { float w = (46 - i * 11) * s, b = y - (10 + i * 30) * s; p.fillColor = p.strokeColor = Kit.Dark(c, .05f * (2 - i)); p.lineWidth = 8 * s; p.lineJoin = LineJoin.Round; p.BeginPath(); p.MoveTo(new Vector2(x - w, b)); p.LineTo(new Vector2(x, b - 46 * s)); p.LineTo(new Vector2(x + w, b)); p.ClosePath(); p.Fill(); p.Stroke(); p.Curve(new Vector2(x - w * .5f, b - 23 * s), new Vector2(x - w * .2f, b - 34 * s), new Vector2(x, b - 46 * s), 9 * s, Color.white.Fade(.92f)); } }
            Pine(640, 412, .72f, More.Hex("5b9c98")); Hill(424, 20, 440, More.Hex("dfe8ff")); Pine(50, 440, .9f, More.Hex("4d8f86")); Pine(706, 446, 1.2f, More.Hex("3f7f7d")); Hill(448, 14, 200, More.Hex("f7faff"));
        }
    }
}
