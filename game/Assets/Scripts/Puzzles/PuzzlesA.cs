using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace HotMitts
{
    /// <summary>A puzzle that plays like a toy: it keeps moving on its own, also while the win is being celebrated, and a click or a tap never counts as the button as well.</summary>
    public abstract class Toy : Puzzle
    {
        protected float Clock; protected Sparks Sparks;
        /// <summary>The last thing used was a mouse or a finger, so nobody needs to see a cursor.</summary>
        protected bool ByHand { get; private set; }
        /// <summary>That pointer was a finger: it hides what is under it, and it does not hover.</summary>
        protected bool ByFinger { get; private set; }
        /// <summary>How much things may shake and sway: less for people who asked for it.</summary>
        protected float Sway => Calm ? .25f : 1;

        protected sealed override void Begin()
        {
            ByHand = ByFinger = Controls.Now == Controls.Kind.Touch; Build(); Sparks = new Sparks(); Add(Sparks);
            RegisterCallback<PointerDownEvent>(e => { Hand(e.pointerType); Down(e.localPosition, e.button); }); RegisterCallback<PointerMoveEvent>(e => { if (e.deltaPosition.sqrMagnitude < .2f) return; Hand(e.pointerType); Over(e.localPosition); }); RegisterCallback<PointerLeaveEvent>(_ => Over(new Vector2(-99, -99)));
            schedule.Execute(() => { float dt = Mathf.Min(Time.unscaledDeltaTime, .05f); Clock += dt; Live(dt); Sparks.Live(dt); }).Every(0); Live(0);
        }
        void Hand(string type) { ByHand = true; ByFinger = type == UnityEngine.UIElements.PointerType.touch; }
        public sealed override void Tick(float dt) { if (KeyPressed || Step != default && !Finger) ByHand = ByFinger = false; Play(Mathf.Min(dt, .05f)); }

        /// <summary>Lays out everything, once.</summary>
        protected abstract void Build();
        /// <summary>The rules. Stops when the puzzle is solved.</summary>
        protected abstract void Play(float dt);
        /// <summary>Only looks: every frame, until the table is cleared.</summary>
        protected abstract void Live(float dt);
        protected virtual void Down(Vector2 at, int button) { }
        protected virtual void Over(Vector2 at) { }
    }

    /// <summary>A sheet that is drawn with a painter, and again whenever MarkDirtyRepaint is called.</summary>
    public class Sheet : VisualElement
    {
        public Sheet(Action<Painter2D> draw, float w = Puzzle.W, float h = Puzzle.H) { pickingMode = PickingMode.Ignore; this.At(0, 0).Size(w, h); if (draw != null) generateVisualContent += c => draw(c.painter2D); }
        /// <summary>Where it is, how big, and how far it is turned around the point Pivot.</summary>
        public void Pose(float x, float y, float sx = 1, float sy = 1, float turn = 0) { style.translate = new Translate(x, y); style.scale = new Scale(new Vector3(sx, sy, 1)); style.rotate = new Rotate(turn); }
        public Sheet Pivot(float x, float y) { style.transformOrigin = new TransformOrigin(x, y); return this; }
    }

    /// <summary>Puffs, hearts, notes and splinters that fly off and fade. There is a fixed number of them, so playing makes no garbage.</summary>
    public class Sparks : Sheet
    {
        public enum Kind { Puff, Heart, Note, Shard, Star, Ring }
        struct Bit { public Kind Kind; public Vector2 At, Go; public float Age, Life, Size, Turn, Spin, Fall; public Color Colour; }
        readonly Bit[] all = new Bit[70]; int next; bool any; Rnd r = new Rnd(77);
        public Sparks() : base(null) { generateVisualContent += c => Draw(c.painter2D); }
        public void Throw(Kind kind, Vector2 at, Vector2 go, float life, float size, Color colour, float fall = 0, float spin = 0) { all[next] = new Bit { Kind = kind, At = at, Go = go, Life = life, Size = size, Colour = colour, Fall = fall, Spin = spin, Turn = spin == 0 ? 0 : r.Range(0f, 360f) }; next = (next + 1) % all.Length; any = true; }
        /// <summary>Many at once, in all directions.</summary>
        public void Burst(Kind kind, Vector2 at, int n, float speed, float life, float size, Color colour, float fall = 0) { for (int i = 0; i < n; i++) { float a = (i + r.Value) / n * Mathf.PI * 2, s = speed * r.Range(.45f, 1.1f); Throw(kind, at, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * s, life * r.Range(.7f, 1.2f), size * r.Range(.6f, 1.2f), colour, fall, kind is Kind.Shard or Kind.Star ? r.Range(-300f, 300f) : 0); } }
        public void Live(float dt)
        {
            if (!any) return; any = false; for (int i = 0; i < all.Length; i++) { ref var b = ref all[i]; if (b.Life <= 0) continue; b.Age += dt; if (b.Age >= b.Life) { b = default; continue; } any = true; b.Go.y += b.Fall * dt; if (b.Fall == 0) b.Go *= Mathf.Exp(-1.6f * dt); b.At += b.Go * dt; b.Turn += b.Spin * dt; }
            MarkDirtyRepaint();
        }
        void Draw(Painter2D p)
        {
            for (int i = 0; i < all.Length; i++)
            {
                var b = all[i]; if (b.Life <= 0) continue; float k = b.Age / b.Life, s = b.Size * Mathf.Min(1, .4f + k * 5); var c = b.Colour; c.a *= Mathf.Clamp01((1 - k) * 2.4f); float x = b.At.x, y = b.At.y;
                switch (b.Kind)
                {
                    case Kind.Puff: Crayon.Puff(p, x, y, s * (1 + k * .7f), c); break;
                    case Kind.Heart: Crayon.Heart(p, x + Mathf.Sin(k * 9 + i) * 5, y, s, c); break;
                    case Kind.Note: Crayon.Note(p, x + Mathf.Sin(k * 8 + i) * 6, y, s, c); break;
                    case Kind.Shard: Crayon.Shard(p, x, y, s, b.Turn, c); break;
                    case Kind.Star: Crayon.Star(p, x, y, s * (1 - k * .4f), b.Turn, c); break;
                    case Kind.Ring: Crayon.Arc(p, x, y, b.Size * (.3f + 1.2f * Ease.OutCubic(k)), 0, 360, 7 * (1 - k), c); break;
                }
            }
        }
    }

    /// <summary>The shapes the puzzles are drawn from: felt, thread and button eyes.</summary>
    public static class Crayon
    {
        public static Color Alpha(Color c, float a) { c.a *= a; return c; }
        public static Vector2 Polar(float x, float y, float r, float degrees) => new Vector2(x + Mathf.Cos(degrees * Mathf.Deg2Rad) * r, y + Mathf.Sin(degrees * Mathf.Deg2Rad) * r);
        public static void Disc(Painter2D p, float x, float y, float r, Color c) { if (r < .1f) return; p.fillColor = c; p.BeginPath(); p.Arc(new Vector2(x, y), r, 0, 360); p.ClosePath(); p.Fill(); }
        public static void Egg(Painter2D p, float x, float y, float rx, float ry, Color c, float turn = 0)
        {
            const float k = .5523f; float cs = Mathf.Cos(turn * Mathf.Deg2Rad), sn = Mathf.Sin(turn * Mathf.Deg2Rad); Vector2 At(float u, float v) => new Vector2(x + u * rx * cs - v * ry * sn, y + u * rx * sn + v * ry * cs);
            p.fillColor = c; p.BeginPath(); p.MoveTo(At(1, 0)); p.BezierCurveTo(At(1, k), At(k, 1), At(0, 1)); p.BezierCurveTo(At(-k, 1), At(-1, k), At(-1, 0)); p.BezierCurveTo(At(-1, -k), At(-k, -1), At(0, -1)); p.BezierCurveTo(At(k, -1), At(1, -k), At(1, 0)); p.ClosePath(); p.Fill();
        }
        public static void Box(Painter2D p, float x, float y, float w, float h, float round, Color c) { p.fillColor = c; Kit.Round(p, new Rect(x, y, w, h), round); p.Fill(); }
        /// <summary>A piece of thick felt: shadow, darker edge, colour.</summary>
        public static void Slab(Painter2D p, float x, float y, float w, float h, float round, Color c, float depth = 6) { Box(p, x - 2, y + depth, w + 4, h + 4, round + 2, new Color(.04f, .02f, .14f, .3f)); Box(p, x, y + depth, w, h, round, Kit.Dark(c, .34f)); Box(p, x, y, w, h, round, c); }
        public static void Line(Painter2D p, float ax, float ay, float bx, float by, float width, Color c) { Pen(p, width, c); p.BeginPath(); p.MoveTo(new Vector2(ax, ay)); p.LineTo(new Vector2(bx, by)); p.Stroke(); }
        /// <summary>A bent line; m is the point it is pulled towards.</summary>
        public static void Bow(Painter2D p, Vector2 a, Vector2 m, Vector2 b, float width, Color c) { Pen(p, width, c); p.BeginPath(); p.MoveTo(a); p.QuadraticCurveTo(m, b); p.Stroke(); }
        public static void Arc(Painter2D p, float x, float y, float r, float from, float to, float width, Color c, LineCap cap = LineCap.Round) { if (to - from < .05f || width < .1f) return; bool all = to - from >= 359.9f; Pen(p, width, c, cap); p.BeginPath(); p.Arc(new Vector2(x, y), r, all ? 0 : from, all ? 360 : to); if (all) p.ClosePath(); p.Stroke(); }
        /// <summary>A piece of a ring, w wide, with slightly rounded corners: it starts and ends exactly at the two angles.</summary>
        public static void Band(Painter2D p, float x, float y, float r, float from, float to, float w, float round, Color c) { float q = Mathf.Min(round, (to - from) * Mathf.Deg2Rad * r * .45f); if (q < .3f) return; float o = r + w * .5f - q, n = r - w * .5f + q, ao = q / o * Mathf.Rad2Deg, an = q / n * Mathf.Rad2Deg; p.fillColor = c; Pen(p, q * 2, c); p.BeginPath(); p.MoveTo(Polar(x, y, o, from + ao)); p.Arc(new Vector2(x, y), o, from + ao, to - ao); p.LineTo(Polar(x, y, n, to - an)); p.Arc(new Vector2(x, y), n, to - an, from + an, ArcDirection.CounterClockwise); p.ClosePath(); p.Fill(); p.Stroke(); }
        static void Pen(Painter2D p, float width, Color c, LineCap cap = LineCap.Round) { p.strokeColor = c; p.lineWidth = width; p.lineCap = cap; p.lineJoin = LineJoin.Round; }
        /// <summary>Stitches along an arc.</summary>
        public static void Seam(Painter2D p, float x, float y, float r, float from, float to, Color c, float width = 2.4f, float dash = 8, float gap = 8)
        { float len = (to - from) * Mathf.Deg2Rad * r; int n = Mathf.Max(1, Mathf.RoundToInt(len / (dash + gap))); float one = (to - from) / n, on = one * dash / (dash + gap); Pen(p, width, c); p.BeginPath(); for (int i = 0; i < n; i++) { float a = from + one * i + (one - on) * .5f; p.MoveTo(Polar(x, y, r, a)); p.Arc(new Vector2(x, y), r, a, a + on); } p.Stroke(); }
        /// <summary>Stitches along a straight line.</summary>
        public static void Seam(Painter2D p, Vector2 a, Vector2 b, Color c, float width = 2.4f, float dash = 8, float gap = 8) { int n = Mathf.Max(1, Mathf.RoundToInt((b - a).magnitude / (dash + gap))); float on = dash / (dash + gap); Pen(p, width, c); p.BeginPath(); for (int i = 0; i < n; i++) { p.MoveTo(Vector2.Lerp(a, b, (i + (1 - on) * .5f) / n)); p.LineTo(Vector2.Lerp(a, b, (i + (1 + on) * .5f) / n)); } p.Stroke(); }
        /// <summary>A button eye. open: 0 is shut. look: where to, -1 to 1.</summary>
        public static void Eye(Painter2D p, float x, float y, float r, float open = 1, Vector2 look = default)
        { if (open < .18f) { Bow(p, new Vector2(x - r, y), new Vector2(x, y + r * .9f), new Vector2(x + r, y), r * .42f, Kit.Ink); return; } x += look.x * r * .3f; y += look.y * r * .3f; Egg(p, x, y, r, r * 1.16f * open, Kit.Ink); Disc(p, x + r * (.3f + look.x * .2f), y - r * (.42f - look.y * .15f) * open, r * .33f * Mathf.Min(1, open), Color.white); Disc(p, x - r * .32f, y + r * .42f * open, r * .15f * Mathf.Min(1, open), new Color(1, 1, 1, .75f)); }
        /// <summary>An eye shut with joy.</summary>
        public static void Glad(Painter2D p, float x, float y, float r) => Bow(p, new Vector2(x - r, y + r * .35f), new Vector2(x, y - r * 1.25f), new Vector2(x + r, y + r * .35f), r * .45f, Kit.Ink);
        /// <summary>A mouth of width w. bend: up is a smile.</summary>
        public static void Smile(Painter2D p, float x, float y, float w, float bend, float width = 5) => Bow(p, new Vector2(x - w * .5f, y), new Vector2(x, y + bend * 2), new Vector2(x + w * .5f, y), width, Kit.Ink);
        /// <summary>A round cloud of steam.</summary>
        public static void Puff(Painter2D p, float x, float y, float r, Color c)
        { p.fillColor = c; p.BeginPath(); void One(float u, float v, float q) { p.MoveTo(new Vector2(x + (u + q) * r, y + v * r)); p.Arc(new Vector2(x + u * r, y + v * r), q * r, 0, 360); p.ClosePath(); } One(0, -.12f, .72f); One(-.62f, .2f, .46f); One(.62f, .18f, .48f); One(-.3f, -.42f, .42f); One(.1f, .32f, .5f); p.Fill(FillRule.NonZero); }
        public static void Heart(Painter2D p, float x, float y, float r, Color c) { p.fillColor = c; p.BeginPath(); p.MoveTo(new Vector2(x, y + r)); p.BezierCurveTo(new Vector2(x - r * 1.7f, y - r * .1f), new Vector2(x - r * .9f, y - r * 1.25f), new Vector2(x, y - r * .45f)); p.BezierCurveTo(new Vector2(x + r * .9f, y - r * 1.25f), new Vector2(x + r * 1.7f, y - r * .1f), new Vector2(x, y + r)); p.ClosePath(); p.Fill(); }
        public static void Note(Painter2D p, float x, float y, float s, Color c) { Line(p, x + s * .42f, y, x + s * .42f, y - s * 1.7f, s * .22f, c); Bow(p, new Vector2(x + s * .42f, y - s * 1.7f), new Vector2(x + s * .7f, y - s * 1.2f), new Vector2(x + s * 1.1f, y - s * .95f), s * .3f, c); Egg(p, x, y, s * .58f, s * .44f, c, -20); }
        public static void Star(Painter2D p, float x, float y, float r, float turn, Color c) { p.fillColor = c; p.BeginPath(); for (int i = 0; i < 8; i++) { var q = Polar(x, y, i % 2 == 0 ? r : r * .38f, turn + i * 45); if (i == 0) p.MoveTo(q); else p.LineTo(q); } p.ClosePath(); p.Fill(); }
        public static void Shard(Painter2D p, float x, float y, float r, float turn, Color c) { p.fillColor = c; p.BeginPath(); p.MoveTo(Polar(x, y, r, turn)); p.LineTo(Polar(x, y, r * .8f, turn + 130)); p.LineTo(Polar(x, y, r * .7f, turn + 215)); p.ClosePath(); p.Fill(); }
        public static void Flake(Painter2D p, float x, float y, float r, float width, Color c) { Pen(p, width, c); p.BeginPath(); for (int i = 0; i < 6; i++) { float a = i * 60 - 90; p.MoveTo(new Vector2(x, y)); p.LineTo(Polar(x, y, r, a)); var m = Polar(x, y, r * .55f, a); p.MoveTo(Polar(m.x, m.y, r * .38f, a - 48)); p.LineTo(m); p.LineTo(Polar(m.x, m.y, r * .38f, a + 48)); } p.Stroke(); }
        /// <summary>One tongue of fire with its foot at x, y. lean: how far the tip blows to the side.</summary>
        public static void Flame(Painter2D p, float x, float y, float w, float h, float lean, Color c) { p.fillColor = c; p.BeginPath(); p.MoveTo(new Vector2(x - w * .28f, y)); p.BezierCurveTo(new Vector2(x - w * .75f, y - h * .28f), new Vector2(x - w * .22f + lean * .3f, y - h * .55f), new Vector2(x + lean, y - h)); p.BezierCurveTo(new Vector2(x + w * .24f + lean * .5f, y - h * .62f), new Vector2(x + w * .72f, y - h * .3f), new Vector2(x + w * .28f, y)); p.BezierCurveTo(new Vector2(x + w * .16f, y + w * .14f), new Vector2(x - w * .16f, y + w * .14f), new Vector2(x - w * .28f, y)); p.ClosePath(); p.Fill(); }

        static Texture2D soft;
        /// <summary>A soft round light, to be tinted and scaled.</summary>
        public static VisualElement Glow(float x, float y, float r, Color c)
        {
            if (!soft) { const int n = 64; soft = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "glow", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave }; var px = new Color32[n * n]; for (int i = 0; i < px.Length; i++) { float d = Mathf.Clamp01(1 - new Vector2(i % n - 31.5f, i / n - 31.5f).magnitude / 31.5f); px[i] = new Color32(255, 255, 255, (byte)(255 * d * d * (3 - 2 * d))); } soft.SetPixels32(px); soft.Apply(false, true); }
            var e = Kit.Box().Size(r * 2, r * 2).At(x - r, y - r); e.style.backgroundImage = soft; e.style.unityBackgroundImageTintColor = c; return e;
        }
        /// <summary>The woven grain of cloth over the whole stage.</summary>
        public static VisualElement Grain(float strength = 1) { var e = Kit.Box().Fill(); e.style.backgroundImage = Kit.Weave; e.style.backgroundRepeat = new BackgroundRepeat(Repeat.Repeat, Repeat.Repeat); e.style.backgroundSize = new BackgroundSize(56, 56); e.style.opacity = strength; return e; }
        /// <summary>Fills the stage from top to bottom with two colours.</summary>
        public static void Sky(Painter2D p, Color top, Color bottom, float y = 0, float h = Puzzle.H) { p.fillGradient = FillGradient.MakeLinearGradient(top, bottom, new Vector2(0, y), new Vector2(0, y + h), AddressMode.Clamp); p.BeginPath(); p.MoveTo(new Vector2(0, y)); p.LineTo(new Vector2(Puzzle.W, y)); p.LineTo(new Vector2(Puzzle.W, y + h)); p.LineTo(new Vector2(0, y + h)); p.ClosePath(); p.Fill(); p.fillColor = Color.white; }
    }
}
