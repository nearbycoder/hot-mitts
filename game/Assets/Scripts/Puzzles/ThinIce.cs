using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using static HotMitts.Crayon;

namespace HotMitts
{
    /// <summary>A puff on skates. Every tile of the pond holds it exactly once, then it is gone, so all of them have to be crossed in one go.</summary>
    public class ThinIce : Toy
    {
        public override string Name => "Thin Ice";
        public override string Rule => Controls.Now switch { Controls.Kind.Touch => "<color=#FFD36B>Swipe</color> to skate over every tile once. The curly arrow takes a step back.", Controls.Kind.Pad => "<color=#FFD36B>Use the stick</color> to skate over every tile once. <color=#FFD36B>A</color> takes a step back.", _ => "Skate over every tile once, with the <color=#FFD36B>arrow keys</color> or the <color=#FFD36B>mouse</color>. <color=#FFD36B>Space</color> takes a step back." };
        static readonly Vector2Int[] Ways = { Vector2Int.right, Vector2Int.up, Vector2Int.left, Vector2Int.down }; const float Slide = .15f;
        readonly List<Vector2Int> tiles = new List<Vector2Int>(); int[,] next; Sheet[] ice; float[] up, wet; readonly List<int> trail = new List<int>(); uint gone; float s, left, top; Sheet skater, fish, marks; Press back; float slide = 1, stuck, bloom, hint, time, again, lean, fishX = -80, start; int backs, want = -1, wanted = -2; Vector2 fromAt, grip; Vector2Int queued, facing = Vector2Int.right; bool drawing, tracing, over, done, plead; readonly HashSet<uint> dead = new HashSet<uint>();

        int Here => trail[trail.Count - 1]; bool Gone(int i) => (gone >> i & 1) != 0; Vector2 Middle(int i) => new Vector2(left + (tiles[i].x + .5f) * s, top + (tiles[i].y + .5f) * s);
        /// <summary>For the robot: the way to go (y up), zero for a step back.</summary>
        public Vector2Int Right { get { int n = Solve(); return n < 0 ? default : Flip(tiles[n] - tiles[Here]); } } public bool Sliding => slide < 1; public int Left => tiles.Count - trail.Count; public bool Can(Vector2Int way) { int n = Find(tiles[Here] + Flip(way)); return n >= 0 && !Gone(n); }
        static Vector2Int Flip(Vector2Int v) => new Vector2Int(v.x, -v.y);

        // ---- the pond ----------------------------------------------------------------------------------

        /// <summary>Walks over the pond at random, many times, and keeps the walk that leaves the prettiest shape: tidy, even on both sides, and with some choices on the way.</summary>
        void Grow(int cols, int rows, int n)
        {
            var best = new List<Vector2Int>(); float top_ = -99; var walk = new List<Vector2Int>(); var used = new bool[cols, rows]; bool In(Vector2Int c) => c.x >= 0 && c.y >= 0 && c.x < cols && c.y < rows; bool Free(Vector2Int c) => In(c) && !used[c.x, c.y];
            for (int go = 0; go < 900; go++)
            {
                walk.Clear(); System.Array.Clear(used, 0, used.Length); var c = new Vector2Int(Rnd.Range(0, cols), Rnd.Range(0, rows)); int turns = 0; var last = -1; while (true) { walk.Add(c); used[c.x, c.y] = true; if (walk.Count == n) break; int way = -1; float most = -1; for (int w = 0; w < 4; w++) { var d = c + Ways[w]; if (!Free(d)) continue; float q = Rnd.Value * 2.2f; for (int v = 0; v < 4; v++) if (!Free(d + Ways[v])) q += .5f; if (q > most) { most = q; way = w; } } if (way < 0) break; if (way != last && last >= 0) turns++; last = way; c += Ways[way]; }
                if (walk.Count < n) continue; Vector2Int lo = walk[0], hi = walk[0]; foreach (var v in walk) { lo = Vector2Int.Min(lo, v); hi = Vector2Int.Max(hi, v); }
                int lr = 0, ud = 0, rot = 0, ties = 0; foreach (var v in walk) { bool Has(int x, int y) => In(new Vector2Int(x, y)) && used[x, y]; if (Has(lo.x + hi.x - v.x, v.y)) lr++; if (Has(v.x, lo.y + hi.y - v.y)) ud++; if (Has(lo.x + hi.x - v.x, lo.y + hi.y - v.y)) rot++; if (Has(v.x + 1, v.y)) ties++; if (Has(v.x, v.y + 1)) ties++; }
                float full = (hi.x - lo.x + 1) * (hi.y - lo.y + 1), score = 4f * Mathf.Max(lr, ud, rot) / n + 1.1f * ties / n + .06f * Mathf.Min(turns, 9) + .03f * (hi.x - lo.x) - (full == n ? .7f : 0); if (score > top_) { top_ = score; best.Clear(); foreach (var v in walk) best.Add(v - lo); }
            }
            tiles.AddRange(best);
        }
        int Find(Vector2Int c) { for (int i = 0; i < tiles.Count; i++) if (tiles[i] == c) return i; return -1; }

        protected override void Build()
        {
            if (Hard > 0) Grow(7, 4, Rnd.Range(18, 21)); else Grow(5, 4, 12); int n = tiles.Count, cols = 0, rows = 0; foreach (var t in tiles) { cols = Mathf.Max(cols, t.x + 1); rows = Mathf.Max(rows, t.y + 1); } s = Mathf.Min(Hard > 0 ? 92 : 104, 636f / cols, 414f / rows); left = 106 + (640 - cols * s) * .5f; top = (H - rows * s) * .5f - 4; ice = new Sheet[n]; up = new float[n]; wet = new float[n]; next = new int[n, 4]; for (int i = 0; i < n; i++) for (int w = 0; w < 4; w++) next[i, w] = Find(tiles[i] + Ways[w]); trail.Add(0);
            Add(new Sheet(Pond)); Add(fish = new Sheet(Fish, 120, 60).Pivot(60, 30)); fish.style.opacity = .55f; Add(new Sheet(Bank)); Add(Grain(.6f)); for (int i = 0; i < n; i++) { int c = i; up[i] = -.35f - .05f * i; ice[i] = new Sheet(p => Tile(p, c), s, s + 16).Pivot(s * .5f, s * .5f); ice[i].usageHints = UsageHints.DynamicTransform; } for (int y = 0; y < rows; y++) for (int i = 0; i < n; i++) if (tiles[i].y == y) Add(ice[i]); Add(marks = new Sheet(Marks)); Add(skater = new Sheet(Skater, 110, 130).Pivot(55, 108));
            back = new Press(Kit.Plum, Undo, 20, 7) { Noise = "", focusable = false }; back.Size(78, 78); back.Add(new Sheet(p => { Arc(p, 41, 42, 16, 190, 400, 8, Color.white); p.fillColor = p.strokeColor = Color.white; p.lineWidth = 5; p.lineJoin = LineJoin.Round; p.BeginPath(); p.MoveTo(new Vector2(13, 37)); p.LineTo(new Vector2(35, 35)); p.LineTo(new Vector2(23, 53)); p.ClosePath(); p.Fill(); p.Stroke(); }, 78, 78)); Add(back.At(18, H - 104));
        }

        /// <summary>The next right tile from here, or -1 if this way leads nowhere.</summary>
        int Solve() { if (wanted == trail.Count) return want; wanted = trail.Count; want = -1; dead.Clear(); for (int w = 0; w < 4 && want < 0; w++) { int j = next[Here, w]; if (j >= 0 && !Gone(j) && Deep(j, gone | 1u << Here, Left - 1)) want = j; } return want; }
        bool Deep(int i, uint used, int left) { if (left == 0) return true; used |= 1u << i; uint key = used | (uint)i << 25; if (dead.Contains(key)) return false; for (int w = 0; w < 4; w++) { int j = next[i, w]; if (j >= 0 && (used >> j & 1) == 0 && Deep(j, used, left - 1)) return true; } dead.Add(key); return false; }

        // ---- playing -----------------------------------------------------------------------------------

        protected override void Play(float dt)
        {
            start += dt; time += dt; if (!Finger) drawing = false; if (slide < 1) { slide = Mathf.Min(1, slide + dt / Slide); if (slide >= 1) Land(); } if (over) { if (slide >= 1 && !done) { done = true; Vector2 m = Middle(Here); Sparks.Burst(Sparks.Kind.Star, m, 12, 320, 1.1f, 16, Kit.Honey, 60); Sparks.Burst(Sparks.Kind.Heart, m - new Vector2(0, 40), 7, 180, 1.3f, 12, Kit.Rose, -60); Sparks.Throw(Sparks.Kind.Ring, m, default, .7f, 120, Color.white); Noise("good", .6f); Win(); } return; }
            if (Step != default && !Finger) queued = Flip(Step); if (queued != default && slide >= .55f) { var q = queued; queued = default; Go(q); }
            if (KeyPressed) { Undo(); again = .42f; } else if (Held && !Finger) { again -= dt; if (again < 0) { again = .13f; Undo(); } }
            hint = time > (Hard > 0 ? 34 : 20) || backs >= 8 ? hint + dt : 0;
        }

        void Go(Vector2Int way)
        {
            int w = System.Array.IndexOf(Ways, way), j = w < 0 ? -1 : next[Here, w]; if (way.x != 0) facing = way; if (j < 0 || Gone(j)) { if (slide >= 1) { lean = way.x != 0 ? way.x : lean; Noise("ui_no", .3f, 1.2f); skater.Wiggle(6); } return; }
            if (slide < 1) Land(); int i = Here; fromAt = Middle(i); gone |= 1u << i; trail.Add(j); slide = 0; ice[j].MarkDirtyRepaint(); Noise("tile", .5f, .85f + .035f * trail.Count); Noise("crack", .16f, 1.5f); var m = Middle(i); Sparks.Burst(Sparks.Kind.Shard, m, 6, 120, .7f, 13, More.Hex("c9ecff"), 160); Sparks.Throw(Sparks.Kind.Ring, m, default, .7f, s * .34f, Alpha(Color.white, .55f)); Progress((trail.Count - 1f) / (tiles.Count - 1)); if (Left == 0) over = true;
        }
        void Land() { slide = 1; stuck = 0; if (over) return; for (int w = 0; w < 4; w++) { int j = next[Here, w]; if (j >= 0 && !Gone(j)) return; } stuck = 1; Noise("bad", .35f, 1.1f); back.Bounce(.2f); }
        void Undo() { if (over || trail.Count < 2) { if (!over) Noise("ui_no", .25f); return; } fromAt = Middle(Here); int was = Here; trail.RemoveAt(trail.Count - 1); gone &= ~(1u << Here); slide = 0; stuck = 0; queued = default; backs++; wanted = -2; ice[was].MarkDirtyRepaint(); ice[Here].MarkDirtyRepaint(); Noise("tile", .4f, .7f); }

        // a finger or the mouse: touch a tile next to the puff, or draw the way
        protected override void Down(Vector2 at, int button) { if (button == 1) { Undo(); return; } grip = at; drawing = true; int i = Under(at); tracing = i >= 0 && (i == Here || Near(i)) || i >= 0 && i == Before; if (i >= 0 && i != Here) Towards(i); }
        protected override void Over(Vector2 at)
        {
            // a finger that went down on the arrow back does not draw
            if (!Finger || !drawing) return; if (tracing) { int i = Under(at); if (i >= 0 && i != Here) Towards(i); return; }
            var d = at - grip; if (d.magnitude < s * .55f) return; queued = Mathf.Abs(d.x) > Mathf.Abs(d.y) ? new Vector2Int(d.x > 0 ? 1 : -1, 0) : new Vector2Int(0, d.y > 0 ? 1 : -1); grip = at + (Vector2)queued * s * .45f;
        }
        int Before => trail.Count > 1 ? trail[trail.Count - 2] : -1;
        bool Near(int i) { var d = tiles[i] - tiles[Here]; return Mathf.Abs(d.x) + Mathf.Abs(d.y) == 1; }
        void Towards(int i) { if (over) return; if (i == Before) Undo(); else if (Near(i) && !Gone(i)) Go(tiles[i] - tiles[Here]); }
        int Under(Vector2 at) => Find(new Vector2Int(Mathf.FloorToInt((at.x - left) / s), Mathf.FloorToInt((at.y - top) / s)));

        // ---- moving ------------------------------------------------------------------------------------

        protected override void Live(float dt)
        {
            for (int i = 0; i < ice.Length; i++)
            {
                // up: 1 afloat, 0 under water; in the beginning the tiles surface one after the other
                float goal = Gone(i) ? 0 : 1; if (up[i] != goal) up[i] = up[i] < goal ? Mathf.Min(goal, up[i] + dt * 3.4f) : Mathf.Max(goal, up[i] - dt * 2.8f); float k = up[i], z = k <= 0 ? 0 : goal > 0 ? Ease.OutBack(k, 2.2f) : .55f + .45f * k, bob = Mathf.Sin(Clock * 1.6f + tiles[i].x * .9f + tiles[i].y * 1.3f) * 1.6f * Sway; if (i == Here && slide >= 1) bob += 3; wet[i] = Mathf.Lerp(wet[i], bob, Ease.Towards(10, dt));
                ice[i].style.opacity = goal > 0 ? Mathf.Clamp01(k * 4) : k * k; ice[i].Pose(left + tiles[i].x * s, top + tiles[i].y * s + wet[i] + (goal > 0 ? 0 : (1 - k) * 14), z, z, goal > 0 ? 0 : (1 - k) * (i % 2 == 0 ? 18 : -18));
            }
            float g = Ease.InOut(slide); var at = Vector2.Lerp(slide < 1 ? fromAt : Middle(Here), Middle(Here), g); var go = slide < 1 ? Middle(Here) - fromAt : default; lean = Mathf.Lerp(lean, Mathf.Clamp(go.x / s, -1, 1), Ease.Towards(14, dt)); float hop = done ? Mathf.Abs(Mathf.Sin(Clock * 9)) * 22 * Sway : 0, breathe = Mathf.Sin(Clock * 3) * .025f, size = Ease.OutBack(start * 3 - .6f);
            skater.Pose(at.x - 55, at.y - 108 + s * .16f + wet[Here] - hop, size * (1 + breathe + .06f * Mathf.Abs(lean)), size * (1 - breathe), lean * 13 * Sway + (done ? Mathf.Sin(Clock * 9) * 10 * Sway : 0) + (stuck > 0 ? Mathf.Sin(Clock * 30) * 1.5f * Sway : 0)); skater.MarkDirtyRepaint(); marks.MarkDirtyRepaint();
            if (done) bloom += dt; fishX += dt * 34; if (fishX > W + 60) fishX = -160; fish.Pose(fishX - 60, 250 + Mathf.Sin(fishX * .012f) * 130, 1, 1, Mathf.Cos(fishX * .012f) * 20); back.style.opacity = trail.Count > 1 && !over ? 1 : .4f; if (stuck > 0 && !over) { back.style.scale = new Scale(Vector3.one * (1 + .07f * Mathf.Sin(Clock * 8))); back.Colour = Color.Lerp(Kit.Plum, Kit.Orange, .6f + .4f * Mathf.Sin(Clock * 8)); plead = true; } else if (plead) { plead = false; back.style.scale = new Scale(Vector3.one); back.Colour = Kit.Plum; }
            // the gentle hint: the next right tile glints, or the arrow back if there is none
            if (hint > 0 && slide >= 1 && !over && Mathf.Repeat(Clock, 1.5f) < dt) { int n = Solve(); var h = n >= 0 ? Middle(n) : new Vector2(57, H - 65); for (int i = 0; i < 4; i++) Sparks.Throw(Sparks.Kind.Star, Polar(h.x, h.y, s * .28f, 45 + i * 90), Polar(0, 0, 18, 45 + i * 90), .9f, 14, Kit.Honey, 0, 130); }
        }

        // ---- pictures ----------------------------------------------------------------------------------

        static void Pond(Painter2D p) { Sky(p, More.Hex("1d4f83"), More.Hex("1b3268")); for (int i = 0; i < 9; i++) { float x = 60 + i * 173 % 690, y = 50 + i * 97 % 390; Bow(p, new Vector2(x, y), new Vector2(x + 22, y - 9), new Vector2(x + 46, y), 5, new Color(1, 1, 1, .07f)); } for (int i = 0; i < Floes.Length; i++) { var f = Floes[i]; Egg(p, f.x, f.y + 5, f.z, f.z * .52f, More.Hex("2d6aa8")); Egg(p, f.x, f.y, f.z, f.z * .52f, More.Hex("9ccdf0")); Egg(p, f.x - f.z * .2f, f.y - f.z * .12f, f.z * .5f, f.z * .2f, More.Hex("cbe9fb")); } }
        static readonly Vector3[] Floes = { new Vector3(112, 168, 22), new Vector3(86, 206, 11), new Vector3(150, 330, 13), new Vector3(728, 178, 17), new Vector3(716, 214, 9), new Vector3(690, 410, 20), new Vector3(728, 392, 10), new Vector3(236, 52, 12) };
        static void Bank(Painter2D p)
        {
            void Snow(float o, Color c) { p.fillColor = c; p.BeginPath(); p.MoveTo(new Vector2(-5, -5)); p.LineTo(new Vector2(W + 5, -5)); p.LineTo(new Vector2(W + 5, 46 + o)); p.BezierCurveTo(new Vector2(W - 60, 16 + o), new Vector2(W - 160, 30 + o), new Vector2(W - 250, 14 + o)); p.BezierCurveTo(new Vector2(400, 2 + o), new Vector2(300, 26 + o), new Vector2(190, 18 + o)); p.BezierCurveTo(new Vector2(110, 12 + o), new Vector2(66, 60 + o), new Vector2(30 + o, 120)); p.BezierCurveTo(new Vector2(4 + o, 190), new Vector2(34 + o, 260), new Vector2(18 + o, 320)); p.BezierCurveTo(new Vector2(16 + o, 380), new Vector2(120, 352 - o), new Vector2(128 + o, 430)); p.BezierCurveTo(new Vector2(150, 452 - o), new Vector2(300, 462 - o), new Vector2(420, 468 - o)); p.BezierCurveTo(new Vector2(560, 472 - o), new Vector2(690, 452 - o), new Vector2(W + 5, 440 - o)); p.LineTo(new Vector2(W + 5, H + 5)); p.LineTo(new Vector2(-5, H + 5)); p.ClosePath(); p.Fill(); }
            Snow(22, Alpha(More.Hex("5fb4e0"), .22f)); Snow(11, Alpha(More.Hex("7fd0f0"), .25f)); Snow(4, More.Hex("9fb4ea")); Snow(0, More.Hex("eef3ff")); for (int i = 0; i < 3; i++) { float x = 22 + i * 13; Bow(p, new Vector2(x, 92 - i * 14), new Vector2(x + 2, 60), new Vector2(x + 9, 30 + i * 6 - 14), 3.5f, More.Hex("7a5a45")); Egg(p, x + 9, 24 + i * 6 - 14, 4.5f, 11, More.Hex("5d3a35"), 12); }
        }
        static void Fish(Painter2D p) { var c = More.Hex("5aa9d8"); p.fillColor = c; p.BeginPath(); p.MoveTo(new Vector2(36, 30)); p.LineTo(new Vector2(12, 14)); p.QuadraticCurveTo(new Vector2(20, 30), new Vector2(12, 46)); p.ClosePath(); p.Fill(); Egg(p, 64, 30, 34, 17, c); Egg(p, 60, 13, 12, 6, c, -14); Disc(p, 83, 25, 5.5f, Color.white); Disc(p, 84.5f, 25, 3, Kit.Ink); Bow(p, new Vector2(86, 36), new Vector2(91, 37), new Vector2(94, 34), 2.5f, Kit.Ink); }

        void Tile(Painter2D p, int i)
        {
            float a = 3, w = s - 6; bool here = i == Here; Box(p, a - 2, a + 8, w + 4, w + 4, 20, Alpha(More.Hex("0c2350"), .4f)); Box(p, a, a + 9, w, w, 18, More.Hex("4f93cf")); Box(p, a, a, w, w, 18, More.Hex("bfe5fb")); Box(p, a + 4, a + 3, w - 8, w - 11, 15, More.Hex("dff4ff")); int v = (tiles[i].x * 3 + tiles[i].y * 5) % 4; Line(p, a + w * .20f, a + w * .36f, a + w * .36f, a + w * .20f, 6, Color.white); if (v % 2 == 0) Line(p, a + w * .22f, a + w * .52f, a + w * .30f, a + w * .44f, 5, Alpha(Color.white, .9f)); if (v == 1) Bow(p, new Vector2(a + w * .5f, a + w * .78f), new Vector2(a + w * .7f, a + w * .74f), new Vector2(a + w * .82f, a + w * .56f), 3, Alpha(More.Hex("8cc7ec"), .8f)); if (v == 3) Flake(p, a + w * .72f, a + w * .70f, w * .10f, 2.6f, Alpha(More.Hex("8cc7ec"), .9f));
            if (here) { p.strokeColor = More.Hex("5aa3d8"); p.lineWidth = 3.4f; p.lineCap = LineCap.Round; p.lineJoin = LineJoin.Round; p.BeginPath(); for (int k = 0; k < 5; k++) { float d = k * 72 + i * 31; var m = new Vector2(s * .5f, s * .58f); p.MoveTo(m); p.LineTo(Polar(m.x, m.y, w * .2f, d)); p.LineTo(Polar(m.x, m.y, w * .38f, d + 17)); p.MoveTo(Polar(m.x, m.y, w * .2f, d)); p.LineTo(Polar(m.x, m.y, w * .34f, d - 22)); } p.Stroke(); }
        }

        // small arrows on the tiles one can go to
        void Marks(Painter2D p)
        {
            if (done) { for (int k = 0; k < trail.Count - 1; k++) { float z = Ease.OutBack((bloom - .55f * k / trail.Count) * 3.5f, 2.4f); if (z > 0) Lily(p, Middle(trail[k]), z * s * .01f, k); } return; }
            if (slide < 1 || over || start < 1.1f) return; for (int w = 0; w < 4; w++) { int j = next[Here, w]; if (j < 0 || Gone(j)) continue; float a = w * 90, push = (Mathf.Repeat(Clock * 1.3f, 1) - .5f) * 8 * Sway; var m = Middle(j) - (Vector2)Ways[w] * (s * .06f - push); p.strokeColor = Alpha(Kit.Orange, .9f); p.lineWidth = 7; p.lineCap = LineCap.Round; p.lineJoin = LineJoin.Round; p.BeginPath(); p.MoveTo(Polar(m.x, m.y, 15, a + 135)); p.LineTo(Polar(m.x, m.y, 8, a)); p.LineTo(Polar(m.x, m.y, 15, a - 135)); p.Stroke(); }
        }

        static void Lily(Painter2D p, Vector2 at, float z, int i)
        {
            float x = at.x + (i * 7 % 5 - 2) * 3, y = at.y + (i * 5 % 3 - 1) * 4, turn = i * 67; Egg(p, x, y + 4 * z, 35 * z, 21 * z, More.Hex("1d5e57")); Egg(p, x, y, 35 * z, 21 * z, More.Hex("3fae72")); Egg(p, x - 4 * z, y - 2 * z, 25 * z, 13 * z, More.Hex("5cc786")); Line(p, x, y, x + 31 * z * Mathf.Cos(turn), y + 18 * z * Mathf.Sin(turn), 4 * z, More.Hex("1d5e57")); if (i % 3 == 2) return;
            var c = i % 3 == 0 ? Kit.Rose : Kit.Cream; for (int k = 0; k < 6; k++) { var q = Polar(0, 0, 1, k * 60 + turn); Egg(p, x + q.x * 11 * z, y - 8 * z + q.y * 8 * z, 9 * z, 6.5f * z, k % 2 == 0 ? c : Kit.Light(c, .3f), k * 60 + turn); } Disc(p, x, y - 9 * z, 5.5f * z, Kit.Honey);
        }

        // the puff stands on y = 108 in the middle of its own sheet of 110 x 130
        void Skater(Painter2D p)
        {
            float x = 55, y = 58, f = facing.x; Egg(p, x, 109, 27, 7, Alpha(Kit.Ink, .22f)); for (int e = -1; e <= 1; e += 2) { float bx = x + e * 12; var steel = More.Hex("61709f"); Bow(p, new Vector2(bx - 11 * f, 108), new Vector2(bx + 10 * f, 109), new Vector2(bx + 15 * f, 103), 3.6f, steel); Line(p, bx - 6 * f, 101, bx - 6 * f, 107, 3, steel); Line(p, bx + 6 * f, 101, bx + 6 * f, 107, 3, steel); Box(p, bx - 7, 84, 14, 18, 5, Kit.Red); Egg(p, bx + 4 * f, 97.5f, 10.5f, 6, Kit.Red); Box(p, bx - 9, 81, 18, 8, 4, Kit.Cream); }
            float flap = Mathf.Sin(Clock * 9) * 4 - lean * 22; Bow(p, new Vector2(x - f * 14, y + 16), new Vector2(x - f * 30, y + 20 + flap * .3f), new Vector2(x - f * 40 - lean * 8, y + 12 + flap * .5f), 10, Kit.Dark(Kit.Teal, .15f));
            Puff(p, x, y + 2, 35.5f, More.Hex("7d74bd")); Puff(p, x, y + 4, 33, More.Hex("d9c8ee")); Puff(p, x, y, 33, Color.white); Bow(p, new Vector2(x - 23, y + 15), new Vector2(x, y + 27), new Vector2(x + 23, y + 15), 12, Kit.Dark(Kit.Teal, .25f)); Bow(p, new Vector2(x - 23, y + 13), new Vector2(x, y + 25), new Vector2(x + 23, y + 13), 11, Kit.Teal); Seam(p, new Vector2(x - 14, y + 18), new Vector2(x + 14, y + 18), Alpha(Color.white, .85f), 2.2f, 5, 5);
            float q = x + f * 5; for (int e = -1; e <= 1; e += 2) { Egg(p, q + e * 17, y + 2, 5.5f, 3.5f, Alpha(Kit.Rose, .9f)); if (done) Glad(p, q + e * 10, y - 5, 6); else if (stuck > 0) { Eye(p, q + e * 10, y - 5, 5); Line(p, q + e * 6, y - 17, q + e * 14, y - 14, 3, Kit.Ink); } else { Eye(p, q + e * 10, y - 5, 5, Mathf.Repeat(Clock, 3.1f) < .12f ? 0 : slide < 1 ? 1 : .8f, new Vector2(f, 0)); } } if (done) { p.fillColor = Kit.Ink; p.BeginPath(); p.Arc(new Vector2(q, y + 2), 6, 0, 180); p.ClosePath(); p.Fill(); } else Smile(p, q, y + (stuck > 0 ? 7 : 4), 9, stuck > 0 ? -3 : 3, 3);
        }
    }
}
