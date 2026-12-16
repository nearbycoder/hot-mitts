using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace HotMitts
{
    /// <summary>Something that takes left and right for itself instead of passing the focus on.</summary>
    public interface IStep { void Step(int by); }

    /// <summary>One page of the menus. Pages lie on top of each other and only the top one listens.</summary>
    public abstract class Page : VisualElement
    {
        public Menus Menus; public VisualElement Last; protected App App => App.Me; protected Valley V => App.V; protected Profile Profile => App.Profile; protected bool Calm => Menus.Ui.LessMotion;
        /// <summary>How high one line of buttons is: more for fingers.</summary>
        protected float Tall => Menus.Thumbs ? 92 : 74;
        /// <summary>How dark the world behind this page gets.</summary>
        public virtual float Shade => .5f;
        /// <summary>Where the focus starts.</summary>
        public VisualElement First;
        /// <summary>The bottom of the pile: there is nothing to go back to.</summary>
        public virtual bool Root => false;
        public abstract void Lay();
        public virtual void Tick(float dt) { }
        public virtual void Back() { App.Sound.Play("ui_back", .5f); Menus.Close(); }
        /// <summary>Another page is laid on top, or taken away again.</summary>
        public virtual void Cover(bool on) { }
        /// <summary>Starts leaving and says how many seconds that takes.</summary>
        public virtual float Leave() => 0;
        public static VisualElement Grow() { var e = Kit.Box(); e.style.flexGrow = 1; return e; }
    }

    /// <summary>A page that hangs on a washing line: cloths on pegs that drop in and swing.</summary>
    public abstract class LinePage : Page
    {
        class Wash { public Cloth Cloth; public Spring Y, A; public float Wait, High; public bool Still; }
        const float Line = 46; readonly List<Wash> washing = new List<Wash>(); readonly List<VisualElement> extra = new List<VisualElement>(); readonly Rope rope = new Rope(); protected VisualElement Stage { get; private set; } float wide; bool away;

        /// <summary>wide: what the cloths need. Smaller screens shrink the lot.</summary>
        protected void Open(float wide) { this.wide = wide; Add(rope.Fill()); Stage = Kit.Box().Size(wide, 900); Stage.style.position = Position.Absolute; Stage.style.transformOrigin = new TransformOrigin(Length.Percent(50), 0); Add(Stage); RegisterCallback<GeometryChangedEvent>(_ => Fit()); }
        void Fit()
        {
            float w = layout.width, h = layout.height; if (!(w > 10)) return; float k = Mathf.Min(1, Mathf.Min(h / 900, (w - 36) / wide)), top = Mathf.Max(0, (h - 900 * k) * .45f); Stage.style.left = (w - wide) * .5f; Stage.style.top = top; Stage.style.scale = new Scale(new Vector3(k, k, 1));
            rope.Pegs.Clear(); foreach (var c in washing) { float x = c.Cloth.style.left.value.value, cw = c.Cloth.style.width.value.value; rope.Pegs.Add(w * .5f + (x + 46 - wide * .5f) * k); rope.Pegs.Add(w * .5f + (x + cw - 46 - wide * .5f) * k); } rope.Y = top + Line * k; rope.MarkDirtyRepaint();
        }

        /// <summary>Pegs a cloth to the line. Cloths drop in one after the other.</summary>
        protected Cloth Hang(Color colour, float x, float w, float h, float round = 30)
        {
            var c = new Cloth(colour, round, 9, null, 11).At(x, Line - 2).Size(w, h).Solid(); c.style.transformOrigin = new TransformOrigin(Length.Percent(50), 0); Stage.Add(c); c.Add(new Peg().At(46 - 13, -27)); c.Add(new Peg().At(w - 46 - 13, -27)); var one = new Wash { Cloth = c, High = h, Wait = washing.Count * .07f }; washing.Add(one); Drop(one, washing.Count); Fit(); return c;
        }
        /// <summary>Puts something on the page that does not hang on the line.</summary>
        protected void Lay(VisualElement e) { extra.Add(e); Stage.Add(e); }
        void Drop(Wash c, int i) { c.Still = false; if (Calm) { c.Y.X = -30; c.Y.V = 0; c.A = default; } else { c.Y.X = -c.High - 160; c.Y.V = 2600; c.A.X = 0; c.A.V = (i % 2 == 0 ? -1 : 1) * Mathf.Lerp(34, 17, Mathf.InverseLerp(340, 1100, c.Cloth.style.width.value.value)); } Place(c); }
        void Place(Wash c) { c.Cloth.style.translate = new Translate(0, c.Y.X); c.Cloth.style.rotate = new Rotate(c.A.X); if (Calm) c.Cloth.style.opacity = 1 + c.Y.X / 30; }

        public override void Tick(float dt)
        {
            if (away) return; foreach (var c in washing) { if (c.Still || (c.Wait -= dt) > 0) continue; c.Y.Tick(0, 150, Calm ? 24 : 19, dt); if (c.Y.X > -60) c.A.Tick(0, 62, 4.2f, dt); if (Mathf.Abs(c.Y.X) + Mathf.Abs(c.Y.V) * .1f + Mathf.Abs(c.A.X) * 8 + Mathf.Abs(c.A.V) < .4f) { c.Still = true; c.Y = default; c.A = default; } Place(c); }
        }
        public override void Cover(bool on) { rope.Show(!on); if (on) { Leave(); return; } away = false; foreach (var e in extra) e.Tween(.2f, k => { if (!away) e.style.opacity = k; }); int i = 0; foreach (var c in washing) { c.Wait = i * .05f; Drop(c, ++i); } }
        public override float Leave() { away = true; foreach (var e in extra) e.Tween(.15f, k => { if (away) e.style.opacity = 1 - k; }); foreach (var c in washing) { float from = c.Y.X; c.Cloth.Tween(.2f, k => { if (!away) return; if (Calm) c.Cloth.style.opacity = 1 - k; else c.Cloth.style.translate = new Translate(0, Mathf.Lerp(from, -c.High - 160, Ease.InCubic(k))); }); } return .21f; }

        /// <summary>The fat letters at the top of a cloth.</summary>
        protected static Label Head(string text, Color cloth, float size = 46) => Kit.Text(text, size, Kit.Cream, true, 2.6f, Kit.Dark(cloth, .55f));
        protected Press BackButton(string text = "Back") { bool pad = Controls.Now == Controls.Kind.Pad; var b = Press.Make(text, Kit.Plum, Back, 26, 0, pad ? null : "u_back"); if (pad) b.Insert(1, Bits.Cap("B", true).Gap(0, 0, 14)); b.Noise = "ui_back"; b.style.height = Tall; b.Pad(30, 0); return b; }
    }

    // ---- small things drawn by hand --------------------------------------------------------------------

    public static class Bits
    {
        static Texture2D glow, dusk, haze;
        public static Color Alpha(this Color c, float a) => new Color(c.r, c.g, c.b, a);
        static Texture2D Make(int w, int h, Func<float, float, float> alpha) { var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave }; for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) t.SetPixel(x, y, new Color(1, 1, 1, alpha((x + .5f) / w, (y + .5f) / h))); t.Apply(false, true); return t; }
        static VisualElement Veil(Texture2D t, Color c) { var e = Kit.Box(); e.style.backgroundImage = t; e.style.backgroundSize = new BackgroundSize(Length.Percent(100), Length.Percent(100)); e.style.unityBackgroundImageTintColor = c; return e; }
        /// <summary>A soft round light.</summary>
        public static VisualElement Glow(Color c, float size) => Veil(glow ? glow : glow = Make(96, 96, (x, y) => Mathf.Pow(Mathf.Clamp01(1 - new Vector2(x - .5f, y - .5f).magnitude * 2), 1.7f)), c).Size(size, size);
        /// <summary>A key, or a round gamepad button, cut from cloth.</summary>
        public static VisualElement Cap(string t, bool pad)
        {
            bool face = pad && t.Length == 1 && "ABXY".Contains(t); var k = !pad ? Kit.Cream : t switch { "A" => Kit.Mint, "B" => Kit.Red, "X" => Kit.Sky, "Y" => Kit.Honey, _ => Kit.Cream }; var c = new Cloth(k, pad && t.Length == 1 ? 23 : 12, 5, Kit.Ink.Alpha(.28f), 5); c.style.height = 46; c.style.minWidth = 46; if (t.Length > 1) c.Pad(14, 0); c.style.flexShrink = 0; c.style.alignItems = Align.Center; c.style.justifyContent = Justify.Center; c.Add(Kit.Text(t, 22, face ? Color.white : Kit.Ink, true)); return c.Gap(0, 0, 4);
        }
        /// <summary>A shade that is full at the left and gone at the right.</summary>
        public static VisualElement Dusk(Color c) => Veil(dusk ? dusk : dusk = Make(96, 1, (x, _) => 1 - Ease.Smooth(.22f, 1, x)), c);
        /// <summary>The same from the bottom up.</summary>
        public static VisualElement Haze(Color c) => Veil(haze ? haze : haze = Make(1, 96, (_, y) => 1 - Ease.Smooth(.1f, 1, y)), c);
    }

    /// <summary>The washing line. It hangs through between the pegs.</summary>
    public class Rope : VisualElement
    {
        public readonly List<float> Pegs = new List<float>(); public float Y;
        public Rope() { pickingMode = PickingMode.Ignore; generateVisualContent += Draw; }
        void Draw(MeshGenerationContext c)
        {
            float w = layout.width; if (Pegs.Count == 0 || !(w > 10)) return; var p = c.painter2D; void Run(Color colour, float width, float dy) { p.strokeColor = colour; p.lineWidth = width; p.lineCap = LineCap.Round; p.BeginPath(); var a = new Vector2(-30, Y - 34 + dy); p.MoveTo(a); for (int i = 0; i <= Pegs.Count; i++) { var b = i < Pegs.Count ? new Vector2(Pegs[i], Y + dy) : new Vector2(w + 30, Y - 34 + dy); float sag = Mathf.Min(34, (b - a).magnitude * .05f); p.BezierCurveTo(Vector2.Lerp(a, b, .33f) + Vector2.up * sag, Vector2.Lerp(a, b, .67f) + Vector2.up * sag, b); a = b; } p.Stroke(); }
            Run(new Color(.06f, .04f, .18f, .35f), 8, 5); Run(More.Hex("a9825a"), 7, 0); Run(More.Hex("f0d9a8"), 3, -1.2f);
        }
    }

    /// <summary>A wooden clothes peg, 26 x 60.</summary>
    public class Peg : VisualElement
    {
        static readonly Color Wood = More.Hex("e0ac6b");
        public Peg() { pickingMode = PickingMode.Ignore; this.Size(26, 60); generateVisualContent += c => { var p = c.painter2D; p.fillColor = new Color(.06f, .04f, .18f, .3f); Kit.Round(p, new Rect(4, 5, 22, 58), 7); p.Fill(); p.fillColor = Kit.Dark(Wood, .36f); Kit.Round(p, new Rect(1, 1, 24, 58), 7); p.Fill(); p.fillColor = Wood; Kit.Round(p, new Rect(2, 0, 18, 57), 6); p.Fill(); p.fillColor = Kit.Light(Wood, .35f); Kit.Round(p, new Rect(5, 4, 5, 48), 2.5f); p.Fill(); p.strokeColor = More.Hex("7c86a6"); p.lineWidth = 5; p.BeginPath(); p.MoveTo(new Vector2(0, 25)); p.LineTo(new Vector2(25, 25)); p.Stroke(); p.strokeColor = More.Hex("d5dcf0"); p.lineWidth = 1.6f; p.BeginPath(); p.MoveTo(new Vector2(1, 24)); p.LineTo(new Vector2(24, 24)); p.Stroke(); }; }
    }

    /// <summary>A sewing button with four holes and a cross of thread.</summary>
    public class Knob : VisualElement
    {
        Color colour; readonly Color thread; public Color Colour { set { if (colour == value) return; colour = value; MarkDirtyRepaint(); } }
        public Knob(float size, Color colour, Color? thread = null) { this.colour = colour; this.thread = thread ?? Kit.Cream; pickingMode = PickingMode.Ignore; this.Size(size, size); style.flexShrink = 0; generateVisualContent += Draw; }
        void Draw(MeshGenerationContext c)
        {
            var p = c.painter2D; float r = layout.width * .5f; var m = new Vector2(r, r); void Disc(Vector2 at, float q, Color k) { p.fillColor = k; p.BeginPath(); p.Arc(at, q, 0, 360); p.Fill(); }
            Disc(m, r, Kit.Dark(colour, .38f)); Disc(m - Vector2.up * r * .06f, r * .95f, colour); Disc(m, r * .70f, Kit.Dark(colour, .16f)); Disc(m + Vector2.up * r * .04f, r * .66f, Kit.Light(colour, .10f)); p.strokeColor = new Color(1, 1, 1, .5f); p.lineWidth = r * .09f; p.lineCap = LineCap.Round; p.BeginPath(); p.Arc(m, r * .82f, 200, 265); p.Stroke();
            float d = r * .24f; for (int i = 0; i < 4; i++) Disc(m + new Vector2(i % 2 == 0 ? -d : d, i < 2 ? -d : d), r * .125f, Kit.Dark(colour, .62f)); p.strokeColor = thread; p.lineWidth = r * .11f; p.BeginPath(); p.MoveTo(m - new Vector2(d, d)); p.LineTo(m + new Vector2(d, d)); p.MoveTo(m - new Vector2(d, -d)); p.LineTo(m + new Vector2(d, -d)); p.Stroke();
        }
    }

    /// <summary>A round patch with a seam.</summary>
    public class Disc : VisualElement
    {
        public Disc(float size, Color colour, Color thread) { pickingMode = PickingMode.Ignore; this.Size(size, size); style.flexShrink = 0; style.alignItems = Align.Center; style.justifyContent = Justify.Center; generateVisualContent += c => { var p = c.painter2D; float r = size / 2; p.fillColor = colour; p.BeginPath(); p.Arc(new Vector2(r, r), r, 0, 360); p.Fill(); float q = size > 100 ? 9 : 5; Kit.Stitch(p, new Rect(q, q, size - q * 2, size - q * 2), r - q, thread, size > 100 ? 2.4f : 1.8f, size > 100 ? 9 : 6, size > 100 ? 7 : 5); }; }
    }

    /// <summary>Coalby cut out of felt: for the moments when the real one is not there yet. 300 x 320.</summary>
    public class FeltCoalby : VisualElement
    {
        static readonly Color Iron = More.Hex("2f4191"), Brass = More.Hex("f0ae3f"); readonly VisualElement[] eyes = new VisualElement[2], pupils = new VisualElement[2], mitts = new VisualElement[2]; float blink = 1.4f, time; Vector2 gaze; public Vector2 Look;
        static VisualElement Dot(float w, float h, Color c) { var e = Kit.Box().Size(w, h); e.style.backgroundColor = c; e.style.borderTopLeftRadius = e.style.borderTopRightRadius = e.style.borderBottomLeftRadius = e.style.borderBottomRightRadius = Length.Percent(50); return e; }
        public FeltCoalby()
        {
            pickingMode = PickingMode.Ignore; this.Size(300, 320); style.flexShrink = 0; generateVisualContent += Body;
            for (int i = 0; i < 2; i++) { eyes[i] = Dot(50, 54, Color.white).At(i == 0 ? 96 : 154, 146); pupils[i] = Dot(26, 31, More.Hex("161334")).At(12, 12); pupils[i].Add(Dot(9, 9, Color.white).At(14, 5)); eyes[i].Add(pupils[i]); Add(eyes[i]); int side = i == 0 ? -1 : 1; mitts[i] = new VisualElement { pickingMode = PickingMode.Ignore }.Size(96, 130).At(i == 0 ? -10 : 214, 176); mitts[i].generateVisualContent += c => Mitt(c, side); Add(mitts[i]); }
        }
        static void Body(MeshGenerationContext c)
        {
            var p = c.painter2D; void Disc(float x, float y, float r, Color k) { p.fillColor = k; p.BeginPath(); p.Arc(new Vector2(x, y), r, 0, 360); p.Fill(); } void Box(float x, float y, float w, float h, float q, Color k) { p.fillColor = k; Kit.Round(p, new Rect(x, y, w, h), q); p.Fill(); }
            // the chimney with its little hat
            Box(176, 30, 44, 90, 6, Kit.Dark(Iron, .3f)); Box(172, 34, 44, 90, 6, Iron); Box(168, 72, 52, 9, 4, Brass); p.fillColor = Kit.Dark(Brass, .3f); p.BeginPath(); p.MoveTo(new Vector2(154, 30)); p.BezierCurveTo(new Vector2(164, -2), new Vector2(224, -2), new Vector2(234, 30)); p.ClosePath(); p.Fill(); p.fillColor = Brass; p.BeginPath(); p.MoveTo(new Vector2(154, 25)); p.BezierCurveTo(new Vector2(164, -6), new Vector2(224, -6), new Vector2(234, 25)); p.ClosePath(); p.Fill();
            // feet and belly
            Box(92, 290, 50, 26, 13, Brass); Box(158, 290, 50, 26, 13, Brass); Disc(150, 206, 100, Kit.Dark(Iron, .42f)); Disc(150, 200, 99, Iron); Disc(122, 166, 46, new Color(1, 1, 1, .06f)); Disc(114, 158, 28, new Color(1, 1, 1, .06f)); Box(64, 112, 172, 17, 8, Kit.Dark(Brass, .32f)); Box(64, 107, 172, 17, 8, Brass);
            var seam = new Color(1, 1, 1, .5f); Kit.Stitch(p, new Rect(62, 112, 176, 176), 88, seam, 2.4f, 9, 7);
            Disc(84, 218, 14, More.Hex("ff7f8f").Alpha(.75f)); Disc(216, 218, 14, More.Hex("ff7f8f").Alpha(.75f));
            // the fire door is his grin
            void Grin(float grow, Color k) { p.fillColor = k; p.BeginPath(); p.MoveTo(new Vector2(102 - grow, 222 - grow * .6f)); p.BezierCurveTo(new Vector2(122, 232 - grow), new Vector2(178, 232 - grow), new Vector2(198 + grow, 222 - grow * .6f)); p.BezierCurveTo(new Vector2(194 + grow, 278 + grow), new Vector2(106 - grow, 278 + grow), new Vector2(102 - grow, 222 - grow * .6f)); p.ClosePath(); p.Fill(); }
            Grin(7, Kit.Dark(Brass, .12f)); Grin(0, More.Hex("ff6a1f")); Grin(-12, More.Hex("ffd24a")); p.strokeColor = Kit.Dark(Iron, .45f); p.lineWidth = 5; p.lineCap = LineCap.Round; for (int i = 0; i < 4; i++) { float x = 123 + i * 18, q = Mathf.Abs(x - 150) / 48; p.BeginPath(); p.MoveTo(new Vector2(x, 227)); p.LineTo(new Vector2(x, Mathf.Lerp(264, 250, q * q))); p.Stroke(); }
        }
        static void Mitt(MeshGenerationContext c, int side)
        {
            var p = c.painter2D; var red = Kit.Red; float X(float x) => side < 0 ? x : 96 - x;
            void Hand(float dy, Color k) { p.fillColor = k; p.BeginPath(); p.Arc(new Vector2(X(44), 48 + dy), 42, 0, 360); p.Fill(); Kit.Round(p, new Rect(side < 0 ? 6 : 14, 46 + dy, 76, 50), 14); p.Fill(); p.BeginPath(); p.Arc(new Vector2(X(82), 70 + dy), 15, 0, 360); p.Fill(); }
            Hand(5, Kit.Dark(red, .4f)); Hand(0, red); p.strokeColor = new Color(.45f, .05f, .12f, .5f); p.lineWidth = 2; for (int s = -1; s < 2; s += 2) for (int i = -2; i < 3; i++) { float off = i * 15 + 4, half = Mathf.Sqrt(36 * 36 - off * off); var along = new Vector2(s * .5f, .866f); var mid = new Vector2(44, 50) + new Vector2(.866f, -s * .5f) * off; var a = mid - along * half; var b = mid + along * half; p.BeginPath(); p.MoveTo(new Vector2(X(a.x), a.y)); p.LineTo(new Vector2(X(b.x), b.y)); p.Stroke(); }
            p.fillColor = Kit.Dark(Kit.Cream, .25f); Kit.Round(p, new Rect(side < 0 ? 0 : 8, 92, 88, 34), 12); p.Fill(); p.fillColor = Kit.Cream; Kit.Round(p, new Rect(side < 0 ? 0 : 8, 87, 88, 34), 12); p.Fill(); p.fillColor = Kit.Honey; p.BeginPath(); for (int i = 0; i < 10; i++) { float a = (i * 36 - 90) * Mathf.Deg2Rad, r = i % 2 == 0 ? 20 : 9.5f; var q = new Vector2(X(44) + Mathf.Cos(a) * r, 50 + Mathf.Sin(a) * r); if (i == 0) p.MoveTo(q); else p.LineTo(q); } p.ClosePath(); p.Fill();
        }
        public void Tick(float dt)
        {
            time += dt; blink -= dt; if (blink < 0) blink = UnityEngine.Random.Range(1.6f, 4); float open = blink < .13f ? .12f : 1; gaze = Vector2.Lerp(gaze, Vector2.ClampMagnitude(Look, 1), Ease.Towards(10, dt)); for (int i = 0; i < 2; i++) { eyes[i].style.scale = new Scale(new Vector3(1, open, 1)); pupils[i].style.translate = new Translate(gaze.x * 10, gaze.y * 9); mitts[i].style.translate = new Translate(0, Mathf.Sin(time * 2.6f + i * 1.3f) * 6); mitts[i].style.rotate = new Rotate(Mathf.Sin(time * 2.1f + i * 2) * 5); }
        }
    }

    /// <summary>A quilt in night colours that is pulled over everything while a valley is being built.</summary>
    public class Loading : VisualElement
    {
        static Texture2D cloth; readonly VisualElement sheet, light; readonly FeltCoalby face; readonly Label tip, number; readonly Ribbon ribbon; float part, shown, time, lift = 1, wait; bool busy; int line = -1; Action then; readonly Menus menus; public bool On { get; private set; }
        static readonly string[] Tips =
        {
            "Ice is just water that has made up its mind.", "Cold? Walk home. The hearth asks no questions.", "Ten chips make one puff. Nobody knows why it is ten.", "The Kettle is not angry. That is just how kettles look.", "A hug wakes a sleeping toaster. It also works on people.",
            "Hold the mitt button. Your thumb will thank you.", "Crystals with somebody inside are worth a second look.", "The Sunstalk has never turned down a drink.", "Punching winter in the face is considered polite in Dapplebrook.", "The highest leaf has the best view and the worst railing.",
            "If you freeze, a dandelion takes you home. It expects no tip.", "Toot when you are lost. Toot when you are not. It is a good whistle.", "A bigger basket is never a bad idea. Ask any basket.", "The Sun went to bed in autumn and said: five more minutes.", "Blue ice is tougher than white ice. Violet ice knows it.",
            "Every patch on the Quilt was somebody's favourite shirt.", "Puffs are steam with a face. Try not to get attached.", "Geysers have lids for a reason. Take them off anyway.", "The garden gnome saw everything and will say nothing.", "Stoves do not get tired. They get a little less hot.",
        };

        public Loading(Menus menus)
        {
            this.menus = menus; this.Fill().Solid(); this.Show(false); style.overflow = Overflow.Hidden; sheet = Kit.Box().Fill(); sheet.style.alignItems = Align.Center; sheet.style.justifyContent = Justify.Center; sheet.style.backgroundImage = Cloth; sheet.style.backgroundRepeat = new BackgroundRepeat(Repeat.Repeat, Repeat.Repeat); sheet.style.backgroundSize = new BackgroundSize(400, 400); sheet.style.backgroundPositionX = new BackgroundPosition(BackgroundPositionKeyword.Center); Add(sheet);
            sheet.Add(Kit.Box().With(light = Bits.Glow(new Color(1, .52f, .2f, .5f), 900).At(150 - 450, 200 - 450), face = new FeltCoalby())); sheet.Add((ribbon = new Ribbon()).Size(660, 92).Gap(0, 34)); // a label of plain linen, sewn on over the seams of the quilt, so that they do not run through the words
            var label = new Cloth(Kit.Linen, 20, 6, Kit.Brown.Alpha(.5f), 8); label.style.alignItems = Align.Center; label.style.justifyContent = Justify.Center; label.Pad(38, 17); label.Add((tip = Kit.Text("", 27, Kit.Ink).Middle().Wrap(860))); label.Add((number = Kit.Text("", 21, Kit.Dark(Kit.Orange, .28f), true)).Gap(0, 3)); var place = Kit.Box(); place.style.height = 138; place.style.alignItems = Align.Center; place.style.justifyContent = Justify.FlexStart; place.Add(label); sheet.Add(place.Gap(30, 26, 30));
        }

        /// <summary>Four puffed squares with stitches, painted once.</summary>
        static Texture2D Cloth
        {
            get
            {
                if (cloth) return cloth; const int n = 400, s = 200; cloth = new Texture2D(n, n, TextureFormat.RGB24, true) { name = "night quilt", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, hideFlags = HideFlags.DontSave }; var px = new Color[n * n]; var tone = new[] { More.Hex("241f57"), More.Hex("33296b"), More.Hex("2b2a68"), More.Hex("1f2358") }; var r = new Rnd(8);
                for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                    {
                        int q = x / s + y / s * 2; float u = x % s / (float)s, v = y % s / (float)s, puff = Mathf.Pow(Mathf.Sin(u * Mathf.PI) * Mathf.Sin(v * Mathf.PI), .35f); bool over = (x / 3 + y / 3) % 2 == 0; float grain = (over ? Mathf.Sin(x % 3 * 1.5f) : Mathf.Sin(y % 3 * 1.5f)) * .03f + r.Value * .03f, k = .52f + .52f * puff + (v - u) * .07f + grain;
                        float ex = Mathf.Min(x % s, s - 1 - x % s), ey = Mathf.Min(y % s, s - 1 - y % s); bool dash = Mathf.Abs(Mathf.Min(ex, ey) - 14) < 1.6f && Mathf.Max(ex, ey) > 12 && (ex < ey ? y : x) % 20 is > 3 and < 14; px[y * n + x] = (dash ? Color.Lerp(tone[q] * k, Kit.Honey, .55f) : tone[q] * k).Alpha(1);
                    }
                cloth.SetPixels(px); cloth.Apply(true, true); return cloth;
            }
        }

        void Tip() { int n; do n = UnityEngine.Random.Range(0, Tips.Length); while (n == line); line = n; tip.Say(Tips[n]); wait = 0; }
        /// <summary>Pulls the quilt down first and does something behind it.</summary>
        public void Drop(Action then) { this.then = then; busy = true; part = shown = 0; lift = menus.Ui.LessMotion ? 0 : 1; Open(); App.Me.Sound.Play("quilt_close", .6f); }
        void Open() { On = true; this.Show(true); Tip(); Place(); }
        public void Part(float k) { if (k < 0) { busy = false; part = 1; return; } if (!On || !busy) { busy = true; part = shown = 0; lift = 0; if (!On) Open(); } part = Mathf.Max(part, k); }
        void Place() { sheet.style.translate = new Translate(0, Length.Percent(-104 * lift)); }

        public void Tick(float dt)
        {
            if (!On) return; time += dt; wait += dt; float speed = busy ? 1.5f : 3.2f; shown = Mathf.MoveTowards(shown, part, dt * speed); ribbon.Set(shown, time); number.Say(Percent(shown)); light.style.opacity = .85f + .1f * Mathf.Sin(time * 5) + .05f * Mathf.Sin(time * 11.3f); face.Look = new Vector2(Mathf.Lerp(-1, 1, shown), .7f); face.Tick(dt); tip.style.opacity = Mathf.Clamp01(wait * 4); if (busy && wait > 5) Tip();
            if (then != null) { lift = Mathf.MoveTowards(lift, 0, dt * 3.4f); Place(); if (lift > 0) return; var t = then; then = null; t(); return; }
            if (busy || shown < 1) return; if (lift == 0) App.Me.Sound.Play("quilt_open", .5f); lift = Mathf.Min(1, lift + dt * Mathf.Lerp(.5f, 5.5f, lift)); if (menus.Ui.LessMotion) style.opacity = 1 - lift; else Place(); if (lift < 1) return; On = false; this.Show(false); style.opacity = 1;
        }
        static readonly string[] percent = new string[101]; static string Percent(float k) { int n = Mathf.Clamp(Mathf.RoundToInt(k * 100), 0, 100); return percent[n] ??= n + "%"; }
    }

    /// <summary>A ribbon and a needle that sews a seam along it.</summary>
    public class Ribbon : VisualElement
    {
        float part, time; public Ribbon() { pickingMode = PickingMode.Ignore; style.flexShrink = 0; generateVisualContent += Draw; }
        public void Set(float part, float time) { this.part = part; this.time = time; MarkDirtyRepaint(); }
        void Draw(MeshGenerationContext c)
        {
            var p = c.painter2D; float w = layout.width, y = 26, h = 44; if (!(w > 10)) return; void Band(float dy, Color k) { p.fillColor = k; p.BeginPath(); p.MoveTo(new Vector2(0, y + dy)); p.LineTo(new Vector2(w, y + dy)); p.LineTo(new Vector2(w - 24, y + h / 2 + dy)); p.LineTo(new Vector2(w, y + h + dy)); p.LineTo(new Vector2(0, y + h + dy)); p.LineTo(new Vector2(24, y + h / 2 + dy)); p.ClosePath(); p.Fill(); }
            Band(6, new Color(.05f, .03f, .16f, .4f)); Band(4, Kit.Dark(Kit.Red, .42f)); Band(0, Kit.Red); p.strokeColor = new Color(1, 1, 1, .35f); p.lineWidth = 2; foreach (float q in new[] { 5f, h - 5 }) { p.BeginPath(); p.MoveTo(new Vector2(12, y + q)); p.LineTo(new Vector2(w - 12, y + q)); p.Stroke(); }
            float from = 40, to = w - 40, at = Mathf.Lerp(from, to, part), my = y + h / 2; const float step = 20, dash = 13; p.lineCap = LineCap.Round; p.strokeColor = Kit.Cream; p.lineWidth = 5; p.BeginPath(); for (float x = from; x < at - 1; x += step) { p.MoveTo(new Vector2(x, my)); p.LineTo(new Vector2(Mathf.Min(x + dash, at), my)); } p.Stroke();
            // the needle bobs through the cloth and pulls its thread along
            float bob = Mathf.Sin(time * 13) * 9 * (part < 1 ? 1 : .2f); var tip = new Vector2(at + 8, my + 5 + bob * .5f); var eye = tip + new Vector2(70, -34 - bob); p.strokeColor = Kit.Cream; p.lineWidth = 3; p.BeginPath(); p.MoveTo(new Vector2(Mathf.Max(from, at - 4), my)); p.BezierCurveTo(new Vector2(at + 4, my - 34 + bob), new Vector2(at + 46, my - 58), eye); p.Stroke(); var along = (eye - tip).normalized; var side = new Vector2(-along.y, along.x); p.fillColor = More.Hex("8f9cc4"); p.BeginPath(); p.MoveTo(tip); p.LineTo(eye + side * 5 + along * 2); p.LineTo(eye + along * 10); p.LineTo(eye - side * 5 + along * 2); p.ClosePath(); p.Fill(); p.fillColor = More.Hex("e8eefc"); p.BeginPath(); p.MoveTo(tip); p.LineTo(eye + side * 5 + along * 2); p.LineTo(eye + along * 10); p.LineTo(eye + along * 2); p.ClosePath(); p.Fill();
        }
    }

    /// <summary>Shows which thing the keys or the gamepad will press: a honey seam that glides from one to the next.</summary>
    public class Halo : VisualElement
    {
        Rect now; Vector2 size; float pulse, round = 22; public Halo() { pickingMode = PickingMode.Ignore; style.position = Position.Absolute; style.left = style.top = 0; generateVisualContent += c => Kit.Stitch(c.painter2D, new Rect(3, 3, layout.width - 6, layout.height - 6), round, Kit.Honey, 4.5f, 13, 9); this.Show(false); }
        public void Follow(VisualElement e, float dt, bool calm)
        {
            if (e == null) { if (this.Shown()) this.Show(false); return; } var b = e.worldBound; if (!(b.width > 4)) return; b = new Rect(b.x - 9, b.y - 9, b.width + 18, b.height + 22); if (!this.Shown()) { this.Show(true); now = b; } pulse += dt; float k = Ease.Towards(26, dt); now = new Rect(Vector2.Lerp(now.position, b.position, k), Vector2.Lerp(now.size, b.size, k)); if ((now.size - b.size).sqrMagnitude < 1) now.size = b.size;
            if ((size - now.size).sqrMagnitude > .2f) { size = now.size; this.Size(size.x, size.y); MarkDirtyRepaint(); } float s = calm ? 1 : 1 + .007f * Mathf.Sin(pulse * 6); style.translate = new Translate(now.x, now.y); style.scale = new Scale(new Vector3(s, 1 + (s - 1) * 2, 1)); style.opacity = .92f + .08f * Mathf.Sin(pulse * 6);
        }
    }

    /// <summary>Loading, title, pause, settings, badges and the credits: a pile of pages, and the keys that walk around on them.</summary>
    public class Menus : VisualElement
    {
        public readonly Ui Ui; Valley v; readonly List<Page> pages = new List<Page>(); readonly VisualElement shade, pile, glass, corner, guard = new VisualElement().Fill(); readonly Halo halo = new Halo(); readonly Loading loading; readonly Queue<string> badges = new Queue<string>(); readonly List<VisualElement> all = new List<VisualElement>(); TitleView view;
        float dark, age, again, toast, glassLeft; Vector2Int was; int calm; bool pointer;
        /// <summary>Any page needs the pointer.</summary>
        public bool Open => pages.Count > 0 || loading.On;
        /// <summary>The quilt still hangs in front of everything.</summary>
        public bool Veiled => loading.On;
        public Page Top => pages.Count > 0 ? pages[^1] : null;
        /// <summary>Fingers on glass: everything gets bigger.</summary>
        public bool Thumbs => Ui.App.Phone || Controls.Now == Controls.Kind.Touch;
        /// <summary>For tests: plays the keys instead of a person.</summary>
        public (Vector2Int dir, bool yes, bool no)? Robot;

        public Menus(Ui ui)
        {
            Ui = ui; this.Fill(); pickingMode = PickingMode.Ignore; shade = new VisualElement().Fill(); shade.style.backgroundColor = More.Hex("120d33"); shade.style.opacity = 0; shade.Show(false); Add(shade); Add(pile = Kit.Box().Fill()); Add(halo); Add(corner = Kit.Box().Fill()); Add(glass = new VisualElement().Fill()); glass.Show(false); Add(loading = new Loading(this));
            // the pages are steered from here, so the panel's own navigation stays out of it
            void Mute<T>() where T : EventBase<T>, new() => RegisterCallback<T>(e => { if (pages.Count == 0) return; e.StopImmediatePropagation(); focusController?.IgnoreEvent(e); }, TrickleDown.TrickleDown); Mute<NavigationMoveEvent>(); Mute<NavigationSubmitEvent>(); Mute<NavigationCancelEvent>();
            RegisterCallback<PointerMoveEvent>(e => { if (pointer || e.deltaPosition.sqrMagnitude < 4) return; pointer = true; if (Top != null) Focused?.Blur(); }, TrickleDown.TrickleDown); RegisterCallback<PointerDownEvent>(_ => pointer = true, TrickleDown.TrickleDown);
            RegisterCallback<PointerOverEvent>(e => { if (e.pointerType != UnityEngine.UIElements.PointerType.mouse) return; for (var x = e.target as VisualElement; x != null && x != this; x = x.parent) if (x.focusable) { x.Focus(); break; } }, TrickleDown.TrickleDown); RegisterCallback<PointerOutEvent>(e => { if (e.pointerType == UnityEngine.UIElements.PointerType.mouse) Focused?.Blur(); }, TrickleDown.TrickleDown);
            RegisterCallback<PointerUpEvent>(e => { if (e.pointerType != UnityEngine.UIElements.PointerType.mouse) schedule.Execute(() => Focused?.Blur()).StartingIn(120); }, TrickleDown.TrickleDown);
        }

        public void Enter(Valley v) { this.v = v; view = new TitleView(v); }
        /// <summary>The loading screen. part: 0..1, or -1 when done.</summary>
        public void Wait(float part) { if (part == 0) Empty(); loading.Part(part); }
        public void Title() { Empty(); view.Begin(!v.Eye.Borrowed && loading.On); Push(new TitlePage()); }
        public void Play() { Empty(); view.End(); calm = 0; }
        public void Pause(bool on) { if (on) { if (pages.Count == 0) { pointer = false; Push(new PausePage()); Ui.App.Sound.Play("quilt_open", .35f, 1.2f); } } else { Empty(); calm = 0; } }
        /// <summary>The valley is free, or the hearth went out. Lines, credits, a summary, then done.</summary>
        public void Ending(string title, string[] lines, Action done) { Empty(); Push(new EndingPage(title, lines, done)); }
        public void NewBadge(string id) => badges.Enqueue(id);

        // ---- the pile ----------------------------------------------------------------------------------

        // the guard lies right below the top page: a covered page may only have faded, but a click beside the top one must not reach it
        public void Push(Page p) { var below = Top; if (below != null) { below.Last = Focused; below.Cover(true); } pages.Add(p); p.Menus = this; pile.Add(guard); pile.Add(p.Fill()); p.pickingMode = PickingMode.Ignore; p.Lay(); age = 0; Glass(.16f); }
        /// <summary>Takes the top page away.</summary>
        public void Close() { if (pages.Count == 0) return; Drop(Top); pages.RemoveAt(pages.Count - 1); age = 0; Glass(.16f); var p = Top; if (p == null) { guard.RemoveFromHierarchy(); return; } guard.PlaceBehind(p); p.Cover(false); if (!Thumbs && p.Last != null) p.Last.Focus(); }
        void Empty() { if (pages.Count == 0) return; for (int i = 0; i < pages.Count - 1; i++) pages[i].RemoveFromHierarchy(); guard.RemoveFromHierarchy(); Drop(Top); pages.Clear(); age = 0; Glass(.22f); }
        void Drop(Page p) { Focused?.Blur(); float s = p.Leave(); if (s <= 0 || loading.On) { p.RemoveFromHierarchy(); return; } p.schedule.Execute(p.RemoveFromHierarchy).StartingIn((long)(s * 1000)); }
        // for a moment nothing can be pressed: no double taps while pages change
        void Glass(float s) { glassLeft = s; glass.Show(true); }

        /// <summary>Pulls the quilt over the screen and starts another valley behind it.</summary>
        public void Start(Mode m, bool fresh)
        {
            var a = Ui.App; if (a.Loading || loading.On) return; bool here = !fresh && v && v.Ready && v.G.S.mode == m; if (!here) { loading.Drop(() => a.Begin(m, fresh)); return; }
            // the same valley: the camera flies to Coalby, or everything goes white if he is far away
            if (view.Near) a.Begin(m, false); else { Glass(.9f); Ui.Blink(.9f, () => a.Begin(m, false)); }
        }

        // ---- keys and gamepad --------------------------------------------------------------------------

        VisualElement Focused { get { var f = panel?.focusController?.focusedElement as VisualElement; return f != null && Top != null && Top.Contains(f) ? f : null; } }
        static bool Seen(VisualElement e) => e.resolvedStyle.display != DisplayStyle.None && e.resolvedStyle.visibility == Visibility.Visible;
        void Gather(VisualElement e) { if (!Seen(e)) return; if (e.focusable && e is Press or IStep) { all.Add(e); return; } foreach (var c in e.Children()) Gather(c); }

        void Move(Vector2Int d)
        {
            var from = Focused; if (from == null) { (Top.Last is { panel: not null } l ? l : Top.First)?.Focus(); Ui.App.Sound.Play("ui_move", .35f); return; } if (d.x != 0 && from is IStep s) { s.Step(d.x); return; }
            all.Clear(); Gather(Top); var a = from.worldBound; VisualElement best = null, far = null; float score = 1e9f, farthest = 0;
            foreach (var e in all)
            {
                if (e == from) continue; var b = e.worldBound; float along = d.x != 0 ? (b.center.x - a.center.x) * d.x : (a.center.y - b.center.y) * d.y; float across = d.x != 0 ? Mathf.Abs(b.center.y - a.center.y) : Mathf.Abs(b.center.x - a.center.x), gap = d.x != 0 ? Mathf.Max(0, Mathf.Max(a.yMin - b.yMax, b.yMin - a.yMax)) : Mathf.Max(0, Mathf.Max(a.xMin - b.xMax, b.xMin - a.xMax));
                if (along > 8) { float q = along + gap * 4 + across * .35f; if (d.x != 0 && gap > 0) q += 4000; if (q < score) { score = q; best = e; } } else if (d.y != 0 && -along - gap * 2 - across * .1f > farthest) { farthest = -along - gap * 2 - across * .1f; far = e; }
            }
            if (d.x != 0 && score > 4000) best = null; best ??= far; if (best == null) return; best.Focus(); Ui.App.Sound.Play("ui_move", .35f);
        }

        void Steer(float dt)
        {
            var k = Keyboard.current; var g = Gamepad.current; var dir = Vector2Int.zero; bool yes = false, no = false, start = false;
            if (k != null) { dir.x = (k.rightArrowKey.isPressed || k.dKey.isPressed ? 1 : 0) - (k.leftArrowKey.isPressed || k.aKey.isPressed ? 1 : 0); dir.y = (k.upArrowKey.isPressed || k.wKey.isPressed ? 1 : 0) - (k.downArrowKey.isPressed || k.sKey.isPressed ? 1 : 0); yes = k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame; no = k.escapeKey.wasPressedThisFrame || k.backspaceKey.wasPressedThisFrame; }
            if (g != null) { var s = g.leftStick.ReadValue(); if (s.magnitude > .55f) dir = Mathf.Abs(s.x) > Mathf.Abs(s.y) ? new Vector2Int((int)Mathf.Sign(s.x), 0) : new Vector2Int(0, (int)Mathf.Sign(s.y)); var q = g.dpad.ReadValue(); if (q.sqrMagnitude > .2f) dir = Mathf.Abs(q.x) > Mathf.Abs(q.y) ? new Vector2Int((int)Mathf.Sign(q.x), 0) : new Vector2Int(0, (int)Mathf.Sign(q.y)); yes |= g.buttonSouth.wasPressedThisFrame; no |= g.buttonEast.wasPressedThisFrame; start = g.startButton.wasPressedThisFrame; }
            if (Robot is { } r) { dir = r.dir; yes = r.yes; no = r.no; Robot = null; was = Vector2Int.zero; }
            if (dir.y != 0) dir.x = 0; bool step = false; if (dir == Vector2Int.zero) again = 0; else if (dir != was) { step = true; again = .36f; } else if ((again -= dt) < 0) { step = true; again = .09f; } was = dir; if (start) { if (Top.Root) yes = true; else no = true; } if (age < .12f) return;
            if (step) { pointer = false; Move(dir); } else if (no) { if (!Top.Root) { pointer = false; Top.Back(); } } else if (yes) { pointer = false; var f = Focused; if (f is Press p) p.Go(); else if (f == null) Top.First?.Focus(); }
        }

        // ---- every frame -------------------------------------------------------------------------------

        /// <summary>The same buttons as in the game also open the pause, when nothing else is open.</summary>
        void Knock() { if (Ui.Busy || !Ui.App.Playing || v.Paused || Ui.App.Loading) { calm = 0; return; } if (++calm > 3 && Controls.Down(Act.Pause)) Ui.App.Pause(true); }

        public void Tick(float dt)
        {
            age += dt; if (glassLeft > 0 && (glassLeft -= dt) <= 0) glass.Show(false); if (!loading.On && Top != null) Steer(dt); Knock(); if (v && v.Ready) view?.Tick(dt); Top?.Tick(dt);
            float want = Top?.Shade ?? 0; dark = Mathf.MoveTowards(dark, want, dt * 2.6f); if (shade.Shown() != (dark > 0 || Top != null)) shade.Show(dark > 0 || Top != null); if (shade.Shown()) shade.style.opacity = dark; loading.Tick(dt); if (!Thumbs && !pointer && Top != null && Focused == null && age > .12f) (Top.Last is { panel: not null } l ? l : Top.First)?.Focus();
            halo.Follow(pointer || Thumbs || loading.On || age < .12f ? null : Focused, dt, Ui.LessMotion); Toasts(dt);
        }

        // ---- new badges --------------------------------------------------------------------------------

        Cloth up; bool going;
        /// <summary>A new badge is on show.</summary>
        public bool Toasting => up != null;
        void Toasts(float dt)
        {
            if (up != null) { toast += dt; if (going || toast < (App.Me.Playing && Ui.Hud.Waits ? 2.2f : 3.7f)) return; going = true; var old = up; bool calm = Ui.LessMotion; old.Tween(.35f, k => { old.style.translate = new Translate(calm ? 0 : 560 * Ease.InCubic(k), 0); if (calm) old.style.opacity = 1 - k; }, () => { old.RemoveFromHierarchy(); up = null; toast = .3f; }); return; }
            if ((toast -= dt) > 0 || badges.Count == 0 || loading.On || Ui.Quilt.Open || Ui.Table.Open || Ui.V && Ui.V.Guide && Ui.V.Guide.Acting || App.Me.Playing && !Ui.Busy && Ui.Hud.Talks) return; string id = badges.Dequeue(); var b = Array.Find(Badges.All, x => x.Id == id); if (b == null) return; toast = 0; going = false; bool play = App.Me.Playing; var c = new Cloth(Kit.Night, 24, 8, Kit.Honey, 9).At(null, !play ? 22 : Thumbs ? 272 : Mathf.Max(272, Ui.Hud.Under + 30), (play && Thumbs ? 160 : 26) + Edge().y); c.Pad(24, 16); c.style.flexDirection = FlexDirection.Row; c.style.alignItems = Align.Center; c.style.minWidth = 330; var pic = new Cloth(BadgesPage.Colours[Array.IndexOf(Badges.All, b) % BadgesPage.Colours.Length], 18, 4, null, 6).Size(92, 92); pic.style.alignItems = Align.Center; pic.style.justifyContent = Justify.Center; pic.Add(Kit.Icon("b_" + id, 70));
            c.Add(pic); c.Add(Kit.Column(Kit.Text("New badge", 21, Kit.Honey), Kit.Text(b.Name, 31, Color.white, true, 2)).Gap(20, 0, 12)); corner.Add(up = c); bool still = Ui.LessMotion; c.Tween(.5f, k => { if (still) c.style.opacity = k; else { c.style.translate = new Translate(Mathf.LerpUnclamped(520, 0, Ease.OutBack(k, 1.2f)), 0); c.style.rotate = new Rotate((1 - k) * 9); } }, () => pic.Bounce(.35f));
        }

        /// <summary>What a notch takes away at the left and the right, in points.</summary>
        public Vector2 Edge() { float w = Screen.width, k = layout.width / Mathf.Max(1, w); var s = App.Safe; return new Vector2(Mathf.Max(0, s.xMin) * k + Hud.Notch.x, Mathf.Max(0, w - s.xMax) * k + Hud.Notch.z); }
        /// <summary>1 h 12 min.</summary>
        public static string Span(double seconds) { int m = (int)(seconds / 60); return m >= 60 ? m / 60 + " h " + m % 60 + " min" : m > 0 ? m + " min" : Mathf.Max(1, (int)seconds) + " s"; }
    }
}
