using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace HotMitts
{
    /// <summary>Short ways to draw the soft, thick shapes the puzzles are made of.</summary>
    public static class Pen
    {
        static Vector2 At(Vector2 c, float x, float y, float cos, float sin) => new Vector2(c.x + x * cos - y * sin, c.y + x * sin + y * cos);

        public static void Disc(this Painter2D p, Vector2 c, float r, Color col) { p.fillColor = col; p.BeginPath(); p.Arc(c, r, 0, 360); p.ClosePath(); p.Fill(); }
        /// <summary>The outline of an egg shape, to fill, stroke or clip.</summary>
        public static void OvalPath(this Painter2D p, Vector2 c, float rx, float ry, float turn = 0)
        {
            const float k = .5523f; float q = turn * Mathf.Deg2Rad, s = Mathf.Sin(q), o = Mathf.Cos(q); p.BeginPath(); p.MoveTo(At(c, rx, 0, o, s)); p.BezierCurveTo(At(c, rx, ry * k, o, s), At(c, rx * k, ry, o, s), At(c, 0, ry, o, s)); p.BezierCurveTo(At(c, -rx * k, ry, o, s), At(c, -rx, ry * k, o, s), At(c, -rx, 0, o, s)); p.BezierCurveTo(At(c, -rx, -ry * k, o, s), At(c, -rx * k, -ry, o, s), At(c, 0, -ry, o, s)); p.BezierCurveTo(At(c, rx * k, -ry, o, s), At(c, rx, -ry * k, o, s), At(c, rx, 0, o, s)); p.ClosePath();
        }
        public static void Oval(this Painter2D p, Vector2 c, float rx, float ry, Color col, float turn = 0) { p.fillColor = col; OvalPath(p, c, rx, ry, turn); p.Fill(); }
        public static void Slab(this Painter2D p, Rect r, float round, Color col) { p.fillColor = col; Kit.Round(p, r, round); p.Fill(); }
        /// <summary>A rounded box that goes from one colour at the top to another at the bottom.</summary>
        public static void Slab(this Painter2D p, Rect r, float round, Color top, Color bottom) { Kit.Round(p, r, round); p.Blend(r.y, r.yMax, top, bottom); }
        static Gradient Mix(Color a, Color b) { var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(a, 0), new GradientColorKey(b, 1) }, new[] { new GradientAlphaKey(a.a, 0), new GradientAlphaKey(b.a, 1) }); return g; }
        /// <summary>Fills the path that has just been laid, from one colour at the top to another at the bottom.</summary>
        public static void Blend(this Painter2D p, float y0, float y1, Color top, Color bottom) { p.fillGradient = FillGradient.MakeLinearGradient(Mix(top, bottom), new Vector2(0, y0), new Vector2(0, y1), AddressMode.Clamp); p.Fill(); p.fillColor = bottom; }
        static Gradient Halo(Color c) { var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(c, 0), new GradientColorKey(c, 1) }, new[] { new GradientAlphaKey(c.a, 0), new GradientAlphaKey(c.a * .84f, .16f), new GradientAlphaKey(c.a * .55f, .36f), new GradientAlphaKey(c.a * .27f, .56f), new GradientAlphaKey(c.a * .10f, .75f), new GradientAlphaKey(c.a * .022f, .90f), new GradientAlphaKey(0, 1) }); return g; }
        /// <summary>Light that fades out towards the edge.</summary>
        public static void Glow(this Painter2D p, Vector2 c, float r, Color col) { p.BeginPath(); p.Arc(c, r, 0, 360); p.ClosePath(); Shine(p, c, r, col); }
        /// <summary>Fills the path that has just been laid with light that comes from c.</summary>
        public static void Shine(this Painter2D p, Vector2 c, float r, Color col) { p.fillGradient = FillGradient.MakeRadialGradient(Halo(col), c, r, c, AddressMode.Clamp); p.Fill(); p.fillColor = col; }
        /// <summary>A soft shadow on the ground.</summary>
        public static void Shade(this Painter2D p, Vector2 c, float rx, float ry, float dark = .3f) { for (int i = 0; i < 4; i++) Oval(p, c, rx * (1 - i * .13f), ry * (1 - i * .13f), new Color(.06f, .03f, .16f, dark * .32f)); }
        public static void Line(this Painter2D p, Vector2 a, Vector2 b, float w, Color c) { p.strokeColor = c; p.lineWidth = w; p.lineCap = LineCap.Round; p.BeginPath(); p.MoveTo(a); p.LineTo(b); p.Stroke(); }
        public static void Curve(this Painter2D p, Vector2 a, Vector2 bend, Vector2 b, float w, Color c) { p.strokeColor = c; p.lineWidth = w; p.lineCap = LineCap.Round; p.BeginPath(); p.MoveTo(a); p.QuadraticCurveTo(bend, b); p.Stroke(); }
        public static void Ring(this Painter2D p, Vector2 c, float r, float w, Color col) { p.strokeColor = col; p.lineWidth = w; p.BeginPath(); p.Arc(c, r, 0, 360); p.ClosePath(); p.Stroke(); }
        /// <summary>Strokes the path that has just been laid as a row of stitches.</summary>
        public static void Sew(this Painter2D p, Color c, float w = 2, float dash = 7, float gap = 6) { p.strokeColor = c; p.lineWidth = w; p.lineCap = LineCap.Round; p.SetDashPattern(dash, gap); p.Stroke(); p.SetDashPattern(ReadOnlySpan<float>.Empty); }
        /// <summary>A star with soft points.</summary>
        public static void Star(this Painter2D p, Vector2 c, float r, Color col, float turn = 0, int points = 5, float waist = .5f)
        {
            p.fillColor = p.strokeColor = col; p.lineWidth = r * .24f; p.lineJoin = LineJoin.Round; p.BeginPath(); for (int i = 0; i < points * 2; i++) { float a = (turn - 90 + i * 180f / points) * Mathf.Deg2Rad, q = i % 2 == 0 ? r * .88f : r * waist; var v = new Vector2(c.x + Mathf.Cos(a) * q, c.y + Mathf.Sin(a) * q); if (i == 0) p.MoveTo(v); else p.LineTo(v); } p.ClosePath(); p.Fill(); p.Stroke();
        }
        public static void Heart(this Painter2D p, Vector2 c, float r, Color col, float turn = 0)
        {
            float q = turn * Mathf.Deg2Rad, s = Mathf.Sin(q), o = Mathf.Cos(q); Vector2 V(float x, float y) => At(c, x * r, y * r, o, s); p.fillColor = col; p.BeginPath(); p.MoveTo(V(0, .95f)); p.BezierCurveTo(V(-.55f, .55f), V(-1.15f, .1f), V(-1, -.42f)); p.BezierCurveTo(V(-.86f, -.95f), V(-.2f, -.98f), V(0, -.42f)); p.BezierCurveTo(V(.2f, -.98f), V(.86f, -.95f), V(1, -.42f)); p.BezierCurveTo(V(1.15f, .1f), V(.55f, .55f), V(0, .95f)); p.ClosePath(); p.Fill();
        }
        /// <summary>A sewing button with four holes.</summary>
        public static void Button(this Painter2D p, Vector2 c, float r, Color col, Color thread) { Disc(p, c + new Vector2(0, r * .18f), r, Kit.Dark(col, .4f)); Disc(p, c, r, col); Ring(p, c, r * .76f, r * .1f, Kit.Dark(col, .16f)); float h = r * .24f; for (int i = 0; i < 4; i++) Disc(p, c + new Vector2(i % 2 == 0 ? -h : h, i < 2 ? -h : h), r * .12f, Kit.Dark(col, .55f)); Line(p, c + new Vector2(-h, -h), c + new Vector2(h, h), r * .13f, thread); Line(p, c + new Vector2(h, -h), c + new Vector2(-h, h), r * .13f, thread); }
        public static Color Fade(this Color c, float a) => new Color(c.r, c.g, c.b, a);
    }

    /// <summary>One drawing. It is drawn once; after that it is only moved, turned and squashed around its pivot, which costs next to nothing.</summary>
    public class Sketch : VisualElement
    {
        readonly float px, py, w, h;
        /// <param name="px">The pivot, from 0 (left) to 1 (right), and py from 0 (top) to 1.</param>
        public Sketch(float w, float h, Action<Painter2D> draw = null, float px = .5f, float py = .5f)
        {
            this.w = w; this.h = h; this.px = px; this.py = py; pickingMode = PickingMode.Ignore; usageHints = UsageHints.DynamicTransform; this.Size(w, h).At(0, 0); style.transformOrigin = new TransformOrigin(Length.Percent(px * 100), Length.Percent(py * 100)); if (draw != null) generateVisualContent += c => draw(c.painter2D);
        }
        /// <summary>Puts the pivot there.</summary>
        public Sketch Pose(float x, float y, float turn = 0, float sx = 1, float sy = 1) { style.translate = new Translate(x - w * px, y - h * py); style.rotate = new Rotate(turn); style.scale = new Scale(new Vector3(sx, sy, 1)); return this; }
        public void Again() => MarkDirtyRepaint();
    }

    public enum Mood { Calm, Sleep, Happy, Wow, Ouch, Sad }

    /// <summary>Two eyes and a mouth, for things that should not have any. It blinks by itself.</summary>
    public class Face : VisualElement
    {
        readonly float s; readonly Color ink; readonly bool blush; Mood mood, rest; float hold, blink; bool shut;
        /// <summary>What it looks like when nothing is going on.</summary>
        public Mood Rest { set { if (rest == value) return; rest = value; if (hold <= 0) Set(value); } }
        public Face(float size, Color ink, Mood mood = Mood.Calm, bool blush = true) { s = size; this.ink = ink; this.blush = blush; this.mood = rest = mood; blink = 1 + size % 3; pickingMode = PickingMode.Ignore; this.Size(s, s * .8f).At(0, 0); generateVisualContent += Draw; }
        /// <summary>Puts the middle of the face there, in its parent.</summary>
        public Face On(float x, float y) => this.At(x - s * .5f, y - s * .4f);
        void Set(Mood m) { if (mood == m) return; mood = m; MarkDirtyRepaint(); }
        /// <summary>Pulls a face for so long.</summary>
        public void Feel(Mood m, float seconds) { hold = seconds; Set(m); }
        public void Tick(float dt) { if (hold > 0 && (hold -= dt) <= 0) Set(rest); blink -= dt; if (blink < 0) { shut = !shut; blink = shut ? .11f : UnityEngine.Random.Range(1.6f, 4.5f); if (Blinks) MarkDirtyRepaint(); } }
        bool Blinks => mood is Mood.Calm or Mood.Wow or Mood.Sad;

        void Draw(MeshGenerationContext c)
        {
            var p = c.painter2D; float w = s * .075f; Vector2 l = new Vector2(s * .25f, s * .30f), r = new Vector2(s * .75f, s * .30f), m = new Vector2(s * .5f, s * .52f); void Both(Action<Vector2, float> eye) { eye(l, -1); eye(r, 1); }
            if (blush && mood != Mood.Wow) Both((e, q) => p.Oval(e + new Vector2(q * s * .10f, s * .20f), s * .105f, s * .068f, Kit.Rose.Fade(mood == Mood.Happy ? .95f : .6f)));
            if (shut && Blinks) Both((e, q) => p.Line(e + new Vector2(-s * .08f, 0), e + new Vector2(s * .08f, 0), w, ink));
            else switch (mood)
            {
                case Mood.Calm: case Mood.Sad: Both((e, q) => { p.Oval(e, s * .082f, s * .108f, ink); p.Disc(e + new Vector2(s * .026f, -s * .04f), s * .032f, Color.white); }); break;
                case Mood.Sleep: Both((e, q) => p.Curve(e + new Vector2(-s * .10f, -s * .01f), e + new Vector2(0, s * .12f), e + new Vector2(s * .10f, -s * .01f), w, ink)); break;
                case Mood.Happy: Both((e, q) => p.Curve(e + new Vector2(-s * .10f, s * .05f), e + new Vector2(0, -s * .14f), e + new Vector2(s * .10f, s * .05f), w, ink)); break;
                case Mood.Wow: Both((e, q) => { p.Disc(e, s * .15f, ink); p.Disc(e, s * .115f, Color.white); p.Disc(e, s * .058f, ink); }); break;
                case Mood.Ouch: Both((e, q) => { p.Line(e + new Vector2(q * s * .08f, -s * .08f), e + new Vector2(-q * s * .08f, 0), w, ink); p.Line(e + new Vector2(-q * s * .08f, 0), e + new Vector2(q * s * .08f, s * .08f), w, ink); }); break;
            }
            if (mood == Mood.Sad) Both((e, q) => p.Line(e + new Vector2(-q * s * .10f, -s * .20f), e + new Vector2(q * s * .10f, -s * .14f), w * .9f, ink));
            switch (mood)
            {
                case Mood.Calm: case Mood.Sleep: p.Curve(m + new Vector2(-s * .075f, -s * .02f), m + new Vector2(0, s * .07f), m + new Vector2(s * .075f, -s * .02f), w * .85f, ink); break;
                case Mood.Happy: p.fillColor = ink; p.BeginPath(); p.MoveTo(m + new Vector2(-s * .13f, -s * .05f)); p.LineTo(m + new Vector2(s * .13f, -s * .05f)); p.BezierCurveTo(m + new Vector2(s * .12f, s * .16f), m + new Vector2(-s * .12f, s * .16f), m + new Vector2(-s * .13f, -s * .05f)); p.ClosePath(); p.Fill(); p.Oval(m + new Vector2(0, s * .055f), s * .055f, s * .032f, Kit.Red); break;
                case Mood.Wow: p.Oval(m + new Vector2(0, s * .06f), s * .06f, s * .08f, ink); break;
                case Mood.Ouch: p.Curve(m + new Vector2(-s * .09f, s * .04f), m + new Vector2(-s * .04f, -s * .05f), m + new Vector2(0, s * .02f), w * .85f, ink); p.Curve(m + new Vector2(0, s * .02f), m + new Vector2(s * .04f, s * .08f), m + new Vector2(s * .09f, 0), w * .85f, ink); break;
                case Mood.Sad: p.Curve(m + new Vector2(-s * .09f, s * .06f), m + new Vector2(0, -s * .05f), m + new Vector2(s * .09f, s * .06f), w * .85f, ink); break;
            }
        }
    }

    /// <summary>Little things that fly: steam, stars, hearts, splinters, notes, drops, snow and bits of felt.</summary>
    public class Flurry : VisualElement
    {
        public enum Kind { Puff, Star, Heart, Chip, Note, Drop, Snow, Felt, Button, Wind }
        struct Bit { public Kind Kind; public Vector2 At, V; public float Size, Turn, Spin, Age, Life, Fall, Drag; public Color C; }
        readonly Bit[] all = new Bit[120]; int n;
        public Flurry() { pickingMode = PickingMode.Ignore; this.Fill(); usageHints = UsageHints.DynamicTransform; generateVisualContent += Draw; }
        /// <param name="fall">Gravity in points a second, squared; below 0 it rises.</param>
        public void Add(Kind kind, Vector2 at, Vector2 v, float size, Color c, float life = .8f, float fall = 0, float drag = 1.5f, float spin = 0) { if (n < all.Length) all[n++] = new Bit { Kind = kind, At = at, V = v, Size = size, C = c, Life = life, Fall = fall, Drag = drag, Spin = spin, Turn = spin == 0 ? 0 : UnityEngine.Random.value * 360 }; }
        public void Sweep() { n = 0; MarkDirtyRepaint(); }
        /// <summary>A handful, in all directions.</summary>
        public void Burst(Kind kind, Vector2 at, int count, float speed, float size, Color c, float life = .8f, float fall = 0, float up = 0) { for (int i = 0; i < count; i++) { float a = (i + UnityEngine.Random.value) / count * Mathf.PI * 2, s = speed * UnityEngine.Random.Range(.45f, 1f); Add(kind, at, new Vector2(Mathf.Cos(a) * s, Mathf.Sin(a) * s - up), size * UnityEngine.Random.Range(.7f, 1.2f), c, life * UnityEngine.Random.Range(.7f, 1.15f), fall, 1.5f, kind is Kind.Puff or Kind.Snow or Kind.Drop ? 0 : UnityEngine.Random.Range(-260f, 260f)); } }
        /// <summary>A few quiet flakes that never stop falling. wait: a number to keep between frames.</summary>
        public void Snowing(float dt, ref float wait, bool calm) { if (!calm && (wait -= dt) < 0) { wait = .34f; Add(Kind.Snow, new Vector2(UnityEngine.Random.Range(-40f, Puzzle.W), -8), new Vector2(UnityEngine.Random.Range(4f, 22f), UnityEngine.Random.Range(38f, 66f)), UnityEngine.Random.Range(1.8f, 4.2f), Color.white.Fade(.75f), 9, 0, 0); } Tick(dt); }
        public void Tick(float dt) { if (n == 0) return; for (int i = n - 1; i >= 0; i--) { ref var b = ref all[i]; b.Age += dt; if (b.Age >= b.Life) { all[i] = all[--n]; continue; } b.V.y += b.Fall * dt; b.V *= Mathf.Exp(-b.Drag * dt); b.At += b.V * dt; b.Turn += b.Spin * dt; } MarkDirtyRepaint(); }

        void Draw(MeshGenerationContext mc)
        {
            var p = mc.painter2D; for (int i = 0; i < n; i++)
            {
                ref var b = ref all[i]; float k = b.Age / b.Life, a = Mathf.Clamp01((1 - k) * 3) * b.C.a, s = b.Size; var c = b.C.Fade(a); float t = b.Turn * Mathf.Deg2Rad; var x = new Vector2(Mathf.Cos(t), Mathf.Sin(t)) * s; var y = new Vector2(-x.y, x.x);
                switch (b.Kind)
                {
                    case Kind.Puff: s *= Mathf.Lerp(.5f, 1.35f, Ease.OutCubic(k)); p.Disc(b.At, s, c.Fade(b.C.a * (1 - k) * .75f)); p.Disc(b.At + new Vector2(-s * .25f, -s * .3f), s * .55f, Color.white.Fade(b.C.a * (1 - k) * .4f)); break;
                    case Kind.Star: p.Star(b.At, s * (1 - k * k), c, b.Turn); break;
                    case Kind.Heart: p.Heart(b.At, s * Ease.OutBack(k * 4), c, Mathf.Sin(k * 9 + b.Size) * 14); break;
                    case Kind.Chip: p.fillColor = c; p.BeginPath(); p.MoveTo(b.At + x); p.LineTo(b.At + y * .7f); p.LineTo(b.At - x * .8f); p.LineTo(b.At - y * .6f); p.ClosePath(); p.Fill(); break;
                    case Kind.Note: { var o = b.At; float q = Mathf.Sin(k * 8 + s) * 5; o.x += q; p.Oval(o, s * .42f, s * .32f, c, -20); p.Line(o + new Vector2(s * .36f, -s * .05f), o + new Vector2(s * .36f, -s * 1.1f), s * .13f, c); p.Curve(o + new Vector2(s * .36f, -s * 1.1f), o + new Vector2(s * .5f, -s * .75f), o + new Vector2(s * .85f, -s * .7f), s * .17f, c); break; }
                    case Kind.Drop: p.Oval(b.At, s * .6f, s * .85f, c); break;
                    case Kind.Snow: p.Disc(b.At, s, c); break;
                    case Kind.Felt: { float f = Mathf.Cos(b.Age * 7 + s); p.fillColor = f > 0 ? c : Kit.Dark(c, .2f); y *= Mathf.Max(.15f, Mathf.Abs(f)); p.BeginPath(); p.MoveTo(b.At + x + y); p.LineTo(b.At - x + y); p.LineTo(b.At - x - y); p.LineTo(b.At + x - y); p.ClosePath(); p.Fill(); break; }
                    case Kind.Button: p.Button(b.At, s, c, Kit.Cream.Fade(a)); break;
                    case Kind.Wind: p.Curve(b.At, b.At + new Vector2(-s * .5f, -6), b.At - new Vector2(s, 0), 4, c); break;
                }
            }
        }
    }
}
