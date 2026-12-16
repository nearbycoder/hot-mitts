using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using static HotMitts.Crayon;

namespace HotMitts
{
    /// <summary>Chimney pipes on a quilt. Turn them until the smoke of the little stove reaches whoever sits frozen on the other side.</summary>
    public class PipeDream : Toy
    {
        public override string Name => "Pipe Dream";
        public override string Rule => "{press} to turn a pipe. Lead the warm smoke over to your neighbour.";
        // openings: 1 right, 2 down, 4 left, 8 up, and then turned clockwise by so many quarters
        static readonly int[] Shape = { 5, 3, 7, 0 }; static readonly Vector2[] Ways = { new Vector2(1, 0), new Vector2(0, 1), new Vector2(-1, 0), new Vector2(0, -1) }; const int None = 3;
        int cols, rows, from, to; float s, left, top; int[] kind, turn, dist, came, need; float[] fill, warm, kick; Spring[] lag; Sheet[] pipes; Sheet flow, ring, stove, guest, ends; VisualElement glow; readonly List<int> path = new List<int>(), queue = new List<int>(); Vector2Int cursor; Vector2 ringAt; Spring pop; int reached, hover = -1; bool arrived, home; float thaw, puffs, idle, time, hint, blink = 2, nod, guestHop;

        int At(int x, int y) => x + y * cols; int Mask(int i) { int m = Shape[kind[i]], k = turn[i] & 3; return (m << k | m >> (4 - k)) & 15; }
        static int Back(int way) => (way + 2) & 3; Vector2 Middle(int i) => new Vector2(left + (i % cols + .5f) * s, top + (i / cols + .5f) * s);
        int Next(int i, int way) { int x = i % cols + (int)Ways[way].x, y = i / cols + (int)Ways[way].y; return x < 0 || y < 0 || x >= cols || y >= rows ? -1 : At(x, y); }
        /// <summary>The first pipe on the way that still points somewhere else, or -1. For the hint and the robot.</summary>
        public int Wrong { get { for (int n = 0; n < path.Count; n++) if ((Mask(path[n]) & need[n]) != need[n]) return path[n]; return -1; } }
        public Vector2Int Cursor => cursor; public Vector2Int Cell(int i) => new Vector2Int(i % cols, i / cols); public Vector2 Point(int i) => Middle(i);

        // ---- laying the pipes --------------------------------------------------------------------------

        protected override void Build()
        {
            (cols, rows, s) = Hard > 0 ? (6, 4, 100f) : (5, 3, 118f); left = (W - cols * s) * .5f; top = (H - rows * s) * .5f; int n = cols * rows; kind = new int[n]; turn = new int[n]; dist = new int[n]; came = new int[n]; fill = new float[n]; warm = new float[n]; lag = new Spring[n]; kick = new float[n]; pipes = new Sheet[n]; Lay(); Flow();
            Add(new Sheet(Wall)); Add(glow = Glow(40, Row(from), 150, Alpha(Kit.Orange, .7f))); Add(ends = new Sheet(Stubs)); Add(stove = new Sheet(Stove, 84, 130).Pivot(42, 116)); stove.Pose(0, Row(from) - 65); Add(guest = new Sheet(Guest, 100, 150).Pivot(50, 128));
            for (int i = 0; i < n; i++) { int c = i; var e = pipes[i] = new Sheet(p => Pipe(p, c), s, s).Pivot(s * .5f, s * .5f); e.usageHints = UsageHints.DynamicTransform; Add(e); Place(i); }
            Add(flow = new Sheet(Smoke)); Add(ring = new Sheet(p => { Kit.Stitch(p, new Rect(5, 5, s - 10, s - 10), 20, Alpha(Kit.Ink, .6f), 9, 13, 9); Kit.Stitch(p, new Rect(5, 5, s - 10, s - 10), 20, Kit.Honey, 5, 13, 9); }, s, s).Pivot(s * .5f, s * .5f)); Add(Grain(.8f)); cursor = Cell(path[1]); ringAt = Middle(path[1]);
        }
        float Row(int y) => top + (y + .5f) * s;

        void Lay()
        {
            int min = Hard > 0 ? 10 : 7, max = Hard > 0 ? 13 : 9; var used = new bool[cols * rows]; int tries = 0;
            // a walk from left to right that likes to stroll; start again until it has a good length
            do { if (++tries > 400) min = cols; path.Clear(); System.Array.Clear(used, 0, used.Length); from = Rnd.Range(0, rows); to = Rnd.Range(0, rows); int i = At(0, from); while (true) { path.Add(i); used[i] = true; if (i == At(cols - 1, to) && path.Count >= min) break; int way = -1, seen = 0; for (int w = 0; w < 4; w++) { int j = Next(i, w); if (j >= 0 && !used[j] && Rnd.Range(0, ++seen) == 0) way = w; } if (way < 0) break; i = Next(i, way); } } while (path.Count < min || path.Count > max || path[path.Count - 1] != At(cols - 1, to));
            for (int i = 0; i < kind.Length; i++) { kind[i] = Rnd.Chance(.12f) ? None : Rnd.Chance(.5f) ? 1 : Rnd.Chance(.6f) ? 0 : 2; turn[i] = kind[i] == None ? 0 : Rnd.Range(0, 4); } need = new int[path.Count]; int bad = 0;
            for (int n = 0; n < path.Count; n++)
            {
                int i = path[n], a = n == 0 ? 2 : Way(i, path[n - 1]), b = n == path.Count - 1 ? 0 : Way(i, path[n + 1]); need[n] = 1 << a | 1 << b; kind[i] = Rnd.Chance(Hard > 0 ? .22f : .12f) ? 2 : Back(a) == b ? 0 : 1;
                // the first pipe is right, so that one can see the smoke pushing; most others are not
                bool right = n == 0 || n > 1 && bad >= n * 2 / 3 && Rnd.Chance(.35f); for (int k = Rnd.Range(0, 4), t = 0; t < 4; t++) { turn[i] = k + t & 3; if ((Mask(i) & need[n]) == need[n] == right) break; } if (!right) bad++;
            }
        }
        int Way(int a, int b) { for (int w = 0; w < 4; w++) if (Next(a, w) == b) return w; return 0; }

        /// <summary>Follows the smoke from the stove through everything that is joined.</summary>
        void Flow()
        {
            for (int i = 0; i < dist.Length; i++) dist[i] = -1; queue.Clear(); reached = 0; int first = At(0, from); if ((Mask(first) & 4) != 0) { dist[first] = 0; came[first] = 2; queue.Add(first); }
            for (int q = 0; q < queue.Count; q++) { int i = queue[q], m = Mask(i); reached++; for (int w = 0; w < 4; w++) { if ((m >> w & 1) == 0) continue; int j = Next(i, w); if (j < 0 || dist[j] >= 0 || (Mask(j) >> Back(w) & 1) == 0) continue; dist[j] = dist[i] + 1; came[j] = Back(w); queue.Add(j); } }
            int last = At(cols - 1, to); arrived = dist[last] >= 0 && (Mask(last) & 1) != 0;
        }

        // ---- playing -----------------------------------------------------------------------------------

        void Turn(int i, int by)
        {
            if (arrived) return; idle = 0; kick[i] = 1; if (kind[i] == None) { Noise("cup_clink", .25f, 1.4f); return; } int before = reached; turn[i] = turn[i] + by & 3; lag[i].X -= by * 90; fill[i] = 0; Flow(); Noise("pipe_turn", .55f, .95f + .1f * Rnd.Value); if (reached > before) Noise("puff_pick", .4f, .8f + Mathf.Min(reached, 14) * .06f); if (arrived) Noise("good", .6f);
            Progress((reached - 1f) / path.Count * .8f);
        }
        protected override void Down(Vector2 at, int button) { int i = Under(at); if (i < 0) return; cursor = Cell(i); ringAt = Middle(i); Turn(i, button == 1 ? -1 : 1); }
        protected override void Over(Vector2 at) => hover = Under(at);
        int Under(Vector2 at) { int x = Mathf.FloorToInt((at.x - left) / s), y = Mathf.FloorToInt((at.y - top) / s); return x < 0 || y < 0 || x >= cols || y >= rows ? -1 : At(x, y); }

        protected override void Play(float dt)
        {
            idle += dt; time += dt; if (Step != default && !Finger) { var to_ = new Vector2Int(Mathf.Clamp(cursor.x + Step.x, 0, cols - 1), Mathf.Clamp(cursor.y - Step.y, 0, rows - 1)); if (to_ != cursor) { cursor = to_; Noise("ui_move", .35f); } else pop.V = 6; } if (KeyPressed) Turn(At(cursor.x, cursor.y), 1);
            // the smoke runs through one pipe after the other
            for (int i = 0; i < fill.Length; i++) { float want = dist[i] < 0 ? 0 : 1; if (fill[i] == want) continue; if (want > 0) { int b = came[i] == 2 && dist[i] == 0 ? -1 : Next(i, came[i]); if (b >= 0 && fill[b] < 1) continue; } fill[i] = Mathf.MoveTowards(fill[i], want, dt * (want > 0 ? 13 : 5)); pipes[i].MarkDirtyRepaint(); }
            if (!arrived || fill[At(cols - 1, to)] < 1) return; if (!home) { home = true; ends.MarkDirtyRepaint(); } thaw += dt; if (thaw < .25f) return; guestHop = 1; guest.MarkDirtyRepaint(); Vector2 g = new Vector2(W - 44, Row(to)); Sparks.Burst(Sparks.Kind.Shard, g, 16, 300, .9f, 17, Alpha(More.Hex("d5f1ff"), .95f), 620); Sparks.Burst(Sparks.Kind.Puff, g, 7, 260, .7f, 18, Alpha(Color.white, .7f)); Sparks.Burst(Sparks.Kind.Heart, g, 7, 190, 1.3f, 12, Kit.Rose, -60); Win();
        }

        // ---- moving ------------------------------------------------------------------------------------

        void Place(int i) { float k = kick[i], z = 1 + .16f * Mathf.Sin(k * 9) * k; pipes[i].Pose(left + i % cols * s, top + i / cols * s, z, z, turn[i] * 90 + lag[i].X); }

        protected override void Live(float dt)
        {
            for (int i = 0; i < pipes.Length; i++)
            {
                // the picture lags behind the pipe and swings a little over
                bool move = kick[i] > 0; if (lag[i].X != 0) { lag[i].Tick(0, 620, 32, dt); if (Mathf.Abs(lag[i].X) < .2f && Mathf.Abs(lag[i].V) < 8) lag[i] = default; move = true; }
                kick[i] = Mathf.Max(0, kick[i] - dt * 3.2f); if (move) Place(i); float w = Mathf.MoveTowards(warm[i], fill[i] >= .5f ? 1 : 0, dt * (fill[i] >= .5f ? 5 : 2.2f)); if (w != warm[i]) { warm[i] = w; pipes[i].MarkDirtyRepaint(); }
            }
            flow.MarkDirtyRepaint(); glow.style.opacity = .75f + .25f * Mathf.Sin(Clock * 5); stove.style.scale = new Scale(new Vector3(1 + .02f * Mathf.Sin(Clock * 5) * Sway, 1 - .03f * Mathf.Sin(Clock * 5) * Sway, 1)); blink -= dt; if (blink < 0) { if (blink < -.12f) blink = 2.6f; } stove.MarkDirtyRepaint();
            bool show = !ByHand || hover >= 0 && !ByFinger; var aim = ByHand && hover >= 0 ? Middle(hover) : Middle(At(cursor.x, cursor.y)); ringAt = Vector2.Lerp(ringAt, aim, Ease.Towards(26, dt)); float z = 1 + .02f * Mathf.Sin(Clock * 6) * Sway + pop.Tick(0, 400, 18, dt) * .2f; ring.style.opacity = show && guestHop == 0 ? 1 : 0; ring.Pose(ringAt.x - s * .5f, ringAt.y - s * .5f, z, z);
            // smoke leaks out wherever a pipe ends in nothing
            puffs -= dt; if (puffs < 0 && !arrived) { puffs = .09f; int i = Mathf.Min((int)(Random.value * queue.Count), queue.Count - 1); if (i >= 0 && fill[queue[i]] >= 1) { int c = queue[i], m = Mask(c), w = (int)(Random.value * 4); if ((m >> w & 1) != 0 && Open(c, w)) Sparks.Throw(Sparks.Kind.Puff, Middle(c) + Ways[w] * s * .47f, Ways[w] * 95 + Random.insideUnitCircle * 26, .7f, s * .10f, Color.Lerp(Kit.Cream, Kit.Orange, .12f)); } }
            hint = Mathf.MoveTowards(hint, idle > (time > 50 ? 4 : 14) && Wrong >= 0 && !arrived ? 1 : 0, dt); if (hint > 0 && Wrong >= 0 && Mathf.Repeat(Clock, 1.6f) < dt) { var at = Middle(Wrong); for (int i = 0; i < 4; i++) Sparks.Throw(Sparks.Kind.Star, at + Ways[i] * s * .3f, Ways[i] * 24, .8f, 13, Kit.Honey, 0, 120); }
            float shiver = guestHop > 0 ? 0 : Mathf.Sin(Clock * 47) * (Mathf.Repeat(Clock, 2.4f) < .7f ? 1.8f : .3f) * Sway; if (guestHop > 0) nod += dt; float hop = guestHop > 0 ? Mathf.Abs(Mathf.Sin(nod * 8)) * 20 * Mathf.Clamp01(1.6f - nod) * Sway : 0; guest.Pose(W - 101 + shiver, Row(to) - 78 - hop, 1, 1, guestHop > 0 ? Mathf.Sin(nod * 8) * 6 * Sway : 0);
        }
        // is there nothing to take the smoke on this side?
        bool Open(int i, int way) { if (way == 0 && i == At(cols - 1, to) || way == 2 && i == At(0, from)) return false; int j = Next(i, way); return j < 0 || (Mask(j) >> Back(way) & 1) == 0; }

        // ---- pictures ----------------------------------------------------------------------------------

        static readonly Color Iron = More.Hex("8697cf"), Copper = More.Hex("e07a45"), Dark = More.Hex("1b1740"), Glowing = Color.Lerp(Kit.Orange, Kit.Honey, .35f);

        void Wall(Painter2D p)
        {
            Sky(p, More.Hex("2c2a63"), More.Hex("4a2f73")); Slab(p, left - 9, top - 9, cols * s + 18, rows * s + 18, 24, More.Hex("35357a"), 7);
            for (int i = 0; i < kind.Length; i++) { float x = left + i % cols * s, y = top + i / cols * s; bool odd = (i % cols + i / cols) % 2 == 0; Box(p, x + 2, y + 2, s - 4, s - 4, 15, odd ? More.Hex("3f3f8c") : More.Hex("47397f")); Kit.Stitch(p, new Rect(x + 8, y + 8, s - 16, s - 16), 11, new Color(1, 1, 1, .16f), 2, 7, 6); }
        }

        // where the stove and the neighbour join the quilt
        void Stubs(Painter2D p)
        {
            float w = s * .34f; Stub(p, 40, Row(from), left + 3, w, true); Stub(p, left + cols * s - 3, Row(to), W - 60, w, home);
        }
        static void Stub(Painter2D p, float x0, float y, float x1, float w, bool hot) { var c = hot ? Copper : Iron; void Layer(float h, Color k) => Box(p, x0, y - h * .5f, x1 - x0, h, 0, k); Layer(w + 9, Kit.Dark(c, .5f)); Layer(w, c); Layer(w * .80f, Kit.Light(c, .16f)); Layer(w * .54f, Kit.Dark(c, .5f)); Layer(w * .42f, hot ? Glowing : Dark); }

        void Pipe(Painter2D p, int i)
        {
            float h = s * .5f, w = s * .34f; int m = Shape[kind[i]]; if (m == 0) { Crayon.Heart(p, h, h + 2, s * .17f, Kit.Dark(Kit.Rose, .42f)); Crayon.Heart(p, h, h - 2, s * .17f, Kit.Rose); return; } var iron = Color.Lerp(Iron, Copper, warm[i]); var edge = Kit.Dark(iron, .5f);
            Legs(p, m, h, w + 9, edge); Legs(p, m, h, w, iron); Legs(p, m, h, w * .80f, Kit.Light(iron, .16f)); Legs(p, m, h, w * .54f, edge); Legs(p, m, h, w * .42f, Dark);
            float f = fill[i]; if (f > 0)
            {
                int entry = came[i] - (turn[i] & 3) & 3; p.strokeColor = Glowing; p.lineWidth = w * .42f; p.lineCap = LineCap.Butt; p.lineJoin = LineJoin.Round; if (dist[i] < 0) { p.strokeColor = Alpha(Glowing, f); Run(p, m, h); }
                else if (m == 3) { p.BeginPath(); var a = Edge(h, entry); var b = Edge(h, entry == 0 ? 1 : 0); var c = new Vector2(h, h); var q = Vector2.Lerp(a, c, f); p.MoveTo(a); p.QuadraticCurveTo(q, Vector2.Lerp(q, Vector2.Lerp(c, b, f), f)); p.Stroke(); }
                else { p.BeginPath(); var a = Edge(h, entry); var c = new Vector2(h, h); p.MoveTo(a); p.LineTo(Vector2.Lerp(a, c, f * 2)); p.Stroke(); if (f > .5f) for (int d = 0; d < 4; d++) if ((m >> d & 1) != 0 && d != entry) { p.BeginPath(); p.MoveTo(c - Ways[d] * w * .2f); p.LineTo(Vector2.Lerp(c, Edge(h, d), f * 2 - 1)); p.Stroke(); } }
            }
            for (int d = 0; d < 4; d++) if ((m >> d & 1) != 0) { var v = Ways[d]; var u = new Vector2(-v.y, v.x); var e = Edge(h, d) - v * 8; float o = w * .5f + 7; Line(p, e.x - u.x * o, e.y - u.y * o, e.x + u.x * o, e.y + u.y * o, 13, edge); Line(p, e.x - u.x * o, e.y - u.y * o, e.x + u.x * o, e.y + u.y * o, 8.5f, Kit.Light(iron, .3f)); }
        }
        static Vector2 Edge(float h, int d) => new Vector2(h, h) + Ways[d] * h;
        static void Legs(Painter2D p, int m, float h, float width, Color c) { p.strokeColor = c; p.lineWidth = width; p.lineCap = LineCap.Butt; p.lineJoin = LineJoin.Round; Run(p, m, h); }
        static void Run(Painter2D p, int m, float h) { p.BeginPath(); if (m == 3) { p.MoveTo(Edge(h, 0)); p.QuadraticCurveTo(new Vector2(h, h), Edge(h, 1)); } else { p.MoveTo(Edge(h, 0)); p.LineTo(Edge(h, 2)); if (m == 7) { p.MoveTo(new Vector2(h, h)); p.LineTo(Edge(h, 1)); } } p.Stroke(); }

        // little clouds that wander through the pipes that are warm
        void Smoke(Painter2D p)
        {
            float w = s * .34f, go = Clock * 1.5f; for (int n = 0; n < 3; n++) { float x = Mathf.Lerp(74, left, (go + n / 3f) % 1); Disc(p, x, Row(from), w * .15f, Alpha(Kit.Cream, .9f)); }
            for (int q = 0; q < queue.Count; q++)
            {
                int i = queue[q]; if (fill[i] < 1 || Mathf.Abs(lag[i].X) > 3) continue; int m = Mask(i); var c = Middle(i); var a = c + Ways[came[i]] * s * .5f;
                for (int d = 0; d < 4; d++) { if ((m >> d & 1) == 0 || d == came[i]) continue; var b = c + Ways[d] * s * .5f; for (int n = 0; n < 2; n++) { float t = (go + n * .5f) % 1; Vector2 at = kind[i] == 1 ? Vector2.Lerp(Vector2.Lerp(a, c, t), Vector2.Lerp(c, b, t), t) : t < .5f ? Vector2.Lerp(a, c, t * 2) : Vector2.Lerp(c, b, t * 2 - 1); Disc(p, at.x, at.y, w * (.15f + .04f * Mathf.Sin(Clock * 6 + i + n * 3)), Alpha(Kit.Cream, .9f)); } }
            }
            if (arrived && fill[At(cols - 1, to)] >= 1) for (int n = 0; n < 2; n++) Disc(p, Mathf.Lerp(left + cols * s, W - 78, (go + n * .5f) % 1), Row(to), w * .15f, Alpha(Kit.Cream, .9f));
        }

        // a small potbelly stove, standing on y = 116 of its own sheet of 84 x 130
        void Stove(Painter2D p)
        {
            var iron = More.Hex("5a5490"); var dark = Kit.Dark(iron, .45f); Egg(p, 40, 120, 34, 7, new Color(.04f, .02f, .14f, .3f)); Egg(p, 26, 114, 9, 8, Kit.Dark(Kit.Honey, .2f)); Egg(p, 54, 114, 9, 8, Kit.Dark(Kit.Honey, .2f)); Box(p, 28, 4, 22, 32, 4, dark); Box(p, 30, 4, 18, 32, 4, iron); Box(p, 22, 2, 34, 9, 4, Kit.Honey); Egg(p, 40, 72, 38, 42, dark); Egg(p, 40, 69, 36, 40, iron); Egg(p, 24, 52, 7, 12, Alpha(Color.white, .2f), 25); Box(p, 2, 30, 76, 12, 6, dark); Box(p, 2, 28, 76, 11, 5, Kit.Light(iron, .15f)); Box(p, 6, 36, 68, 4, 2, Kit.Honey);
            float o = blink < 0 ? .1f : 1; var look = arrived ? new Vector2(.6f, 0) : new Vector2(.7f, Mathf.Sin(Clock * .8f) * .4f); if (arrived) { Glad(p, 29, 58, 8); Glad(p, 53, 58, 8); } else { if (o > .5f) { Egg(p, 28, 57, 10, 11, Color.white); Egg(p, 53, 57, 10, 11, Color.white); } Eye(p, 28, 57, 6.5f, o, look); Eye(p, 53, 57, 6.5f, o, look); }
            float lit = .8f + .2f * Mathf.Sin(Clock * 9); p.fillColor = Color.Lerp(Kit.Orange, Kit.Honey, lit); p.BeginPath(); p.Arc(new Vector2(40, 76), 21, 0, 180); p.ClosePath(); p.Fill(); for (int i = -1; i <= 1; i++) Line(p, 40 + i * 12, 75, 40 + i * 12, 76 + 21 * Mathf.Sqrt(1 - i * i * .33f), 4, dark); Line(p, 18, 76, 62, 76, 5, dark);
        }

        // somebody in a bobble hat and a long scarf. Who it is, nobody can tell before the ice is gone. 100 x 150, standing on y = 128
        void Guest(Painter2D p)
        {
            bool free = guestHop > 0; Egg(p, 50, 132, 42, 8, new Color(.04f, .02f, .14f, .3f)); var fur = More.Hex("b9805a"); Egg(p, 50, 100, 30, 30, Kit.Dark(fur, .3f)); Egg(p, 50, 98, 29, 29, fur); Egg(p, 50, 66, 31, 28, fur); for (int e = -1; e <= 1; e += 2) { if (free) Glad(p, 50 + e * 13, 70, 7); else { Eye(p, 50 + e * 13, 69, 5.5f, 0); Egg(p, 50 + e * 21, 78, 5, 3, Alpha(Kit.Rose, .8f)); } }
            Egg(p, 50, 78, 5, 3.6f, Kit.Ink); Box(p, 18, 84, 64, 18, 9, Kit.Dark(Kit.Red, .3f)); Box(p, 18, 81, 64, 18, 9, Kit.Red); Box(p, 60, 90, 17, 34, 6, Kit.Dark(Kit.Red, .15f)); for (int i = 0; i < 4; i++) Box(p, 27 + i * 14, 81, 5, 18, 2, Kit.Cream); Seam(p, new Vector2(62, 117), new Vector2(76, 117), Kit.Cream, 3, 4, 3);
            p.fillColor = Kit.Teal; p.BeginPath(); p.MoveTo(new Vector2(19, 58)); p.BezierCurveTo(new Vector2(20, 14), new Vector2(80, 14), new Vector2(81, 58)); p.ClosePath(); p.Fill(); for (int i = -1; i <= 1; i++) Bow(p, new Vector2(50 + i * 18, 54), new Vector2(50 + i * 17, 36), new Vector2(50 + i * 7, 27), 3, Kit.Dark(Kit.Teal, .22f)); Box(p, 15, 48, 70, 15, 7, Kit.Dark(Kit.Cream, .2f)); Box(p, 15, 46, 70, 14, 7, Kit.Cream); Puff(p, 50, 20, 13, Kit.Cream);
            if (free) return; Box(p, 5, 10, 90, 122, 18, Alpha(More.Hex("9fd8ff"), .36f)); Frame(p, 5, 10, 90, 122); Line(p, 18, 52, 38, 26, 7, Alpha(Color.white, .7f)); Line(p, 18, 70, 28, 57, 7, Alpha(Color.white, .55f)); Line(p, 82, 96, 70, 114, 5, Alpha(Color.white, .4f));
        }
        static void Frame(Painter2D p, float x, float y, float w, float h) { p.strokeColor = Alpha(Color.white, .85f); p.lineWidth = 4; Kit.Round(p, new Rect(x, y, w, h), 18); p.Stroke(); }
    }
}
