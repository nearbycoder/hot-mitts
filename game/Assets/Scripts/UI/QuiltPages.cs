using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace HotMitts
{
    /// <summary>A small piece of the quilt for a card: the cloth of a patch with its picture on it.</summary>
    public class Swatch : VisualElement
    {
        readonly Loom loom = new Loom(); Rect uv; string icon; Color tint; float size = .58f;
        public Swatch(float s) { this.Size(s, s); style.flexShrink = 0; pickingMode = PickingMode.Ignore; generateVisualContent += c => { if (!QuiltArt.Sheet || uv.width == 0) return; float w = resolvedStyle.width; var m = new Vector2(w / 2, w / 2); loom.Start(c); loom.With(QuiltArt.Sheet); loom.Spin(m + new Vector2(0, 5), w * 1.3f, w * 1.3f, 0, QuiltArt.Shade, Color.white); loom.Spin(m, w, w, 0, uv, Color.white); var t = icon == null ? null : Loom.Icon(icon); if (t) { loom.With(t); loom.Spin(m - new Vector2(0, w * .03f), w * size, w * size, 0, new Rect(0, 1, 1, -1), tint); } loom.Cut(); }; }
        public void Set(Rect uv, string icon, Color tint, float size = .58f) { this.uv = uv; this.icon = icon; this.tint = tint; this.size = size; MarkDirtyRepaint(); }
    }

    /// <summary>What the two other pages have in common: things to choose from, by pointer or by direction.</summary>
    public abstract class QuiltPage : VisualElement
    {
        protected readonly List<VisualElement> Cells = new List<VisualElement>(); public int Sel { get; private set; } public Action<int> Picked; protected Game G; protected float Wide; readonly List<int> seen = new List<int>();
        /// <summary>Puts everything in its place, for this game and this shape of screen.</summary>
        public void Lay(Game g, Rect free) { G = g; this.At(free.x, free.y).Size(free.width, free.height); Wide = free.width; Clear(); Cells.Clear(); Build(free.height); }
        protected abstract void Build(float high);
        protected T Cell<T>(T e) where T : VisualElement { int i = Cells.Count; Cells.Add(e); e.pickingMode = PickingMode.Position; e.RegisterCallback<PointerDownEvent>(_ => { Choose(i); App.Me.Sound.Play("ui_ok", .4f); }); e.RegisterCallback<PointerEnterEvent>(v => { if (v.pointerType == UnityEngine.UIElements.PointerType.mouse) App.Me.Sound.Play("ui_move", .25f); }); return e; }
        public void Choose(int i) { if (i < 0 || i >= Cells.Count) return; Cells[Mathf.Min(Sel, Cells.Count - 1)].MarkDirtyRepaint(); Sel = i; Cells[i].MarkDirtyRepaint(); Cells[i].Bounce(.12f); Picked?.Invoke(i); }
        public bool Step(int dx, int dy) { if (Cells.Count == 0) return false; var at = Cells[Sel].worldBound.center; int best = -1; float bd = 1e9f; for (int i = 0; i < Cells.Count; i++) { var d = Cells[i].worldBound.center - at; float along = d.x * dx + d.y * dy, side = Mathf.Abs(d.x * dy) + Mathf.Abs(d.y * dx); if (along < 8 || dx != 0 && side > 30) continue; float q = along + side * 1.5f; if (q < bd) { bd = q; best = i; } } if (best < 0) return false; Choose(best); return true; }
        /// <summary>This icon, or a plainer one while nobody has drawn it.</summary>
        public static string Or(string icon, string plain) => Kit.HasIcon(icon) ? icon : plain;
        protected static int Count(bool[] a, int n) { int k = 0; for (int i = 0; i < n && i < a.Length; i++) if (a[i]) k++; return k; }
        protected static VisualElement Heading(string text, string count) { var r = Kit.Row(Kit.Text(text, 38, Kit.Cream, true, 2.5f), Kit.Text(count, 26, Kit.Honey, true, 1.5f).Gap(16, 8)); return r; }
    }

    /// <summary>The mantelpiece: eighteen keepsakes on their shelves, and sixteen neighbours in embroidery hoops.</summary>
    public class QuiltShelf : QuiltPage
    {
        protected override void Build(float high)
        {
            Add(new QuiltBoard(true));
            int cols = Wide > 1000 ? 9 : 6, rows = 18 / cols; float inside = Wide - 76, w = inside / cols, hoop = inside / 8, top = 82, h = Mathf.Min(168, (high - top - 34 - 102 - 12) / (rows + 2));
            Add(Heading("Keepsakes", $"{Count(G.S.keepsakes, 18)} of 18").At(44, top)); top += 50; for (int r = 0; r < rows; r++) { Add(new QuiltPlank().At(26, top + h * (r + 1) - 24).Size(Wide - 52, 26)); for (int i = 0; i < cols; i++) { int k = r * cols + i; Add(Cell(new QuiltKeep(this, k, G.Has((K)k))).At(38 + w * i, top + h * r + 2).Size(w, h - 14)); } } top += rows * h + 12;
            Add(Heading("Neighbours", $"{Count(G.S.neighbours, 16)} of 16").At(44, top)); top += 52; for (int i = 0; i < 16; i++) Add(Cell(new QuiltHoop(this, 18 + i, i, G.S.neighbours[i])).At(38 + hoop * (i % 8), top + h * (i / 8)).Size(hoop, h - 4));
        }
    }

    /// <summary>What the pages are laid out on: a papered wall in a wooden frame with a string of bunting, or a piece of linen with a printed hem.</summary>
    public class QuiltBoard : VisualElement
    {
        readonly Loom loom = new Loom(); static readonly Color32 White = new Color32(255, 255, 255, 255); static readonly Color[] Flags = { Kit.Red, Kit.Honey, Kit.Teal, Kit.Rose, Kit.Sky, Kit.Orange };
        public QuiltBoard(bool wall)
        {
            pickingMode = PickingMode.Ignore; this.Fill(); generateVisualContent += c => { if (!QuiltArt.Sheet) return; var r = new Rect(0, 0, resolvedStyle.width, resolvedStyle.height); loom.Start(c); loom.With(QuiltArt.Sheet); loom.Spin(r.center + new Vector2(0, 14), r.width * 1.16f, r.height * 1.16f, 0, QuiltArt.Shade, White); if (wall) Wall(r); else Linen(r); loom.Cut(); };
        }
        void Cloth(Rect r, Color tint) { loom.With(QuiltArt.Plain); loom.Net(2, 2); for (int j = 0; j < 2; j++) for (int i = 0; i < 2; i++) loom.Dot(new Vector2(r.x + r.width * i, r.y + r.height * j), (r.x + r.width * i) / 38, (r.y + r.height * j) / 38, tint); }
        void Beam(Vector2 a, Vector2 b, float thick) { loom.With(QuiltArt.Sheet); var d = b - a; int n = Mathf.Max(1, Mathf.RoundToInt(d.magnitude / 260)); float l = d.magnitude / n, turn = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg; for (int i = 0; i < n; i++) loom.Spin(a + d * ((i + .5f) / n), l + .8f, thick, turn, QuiltArt.Wood, White); }
        void Ribbon(Rect r, int k) { loom.With(QuiltArt.Trim[k]); loom.Net(2, 2); for (int j = 0; j < 2; j++) for (int i = 0; i < 2; i++) loom.Dot(new Vector2(r.x + r.width * i, r.y + r.height * j), r.width * i / (r.height * 4), 1 - j, White); }

        void Wall(Rect r)
        {
            Cloth(new Rect(14, 14, r.width - 28, r.height - 28), More.Hex("3a4c92")); for (float x = 62; x < r.width - 70; x += 92) Cloth(new Rect(x, 14, 46, r.height - 28), More.Hex("445aa6")); loom.With(QuiltArt.Sheet); int n = 0; for (float y = 60; y < r.height - 30; y += 74) for (float x = 39; x < r.width - 20; x += 46, n++) loom.Spin(new Vector2(x, y + (n % 2) * 37), 13, 13, 0, QuiltArt.Star, new Color32(190, 208, 255, 44));
            loom.Spin(new Vector2(r.width / 2, r.height * .42f), r.width * 1.1f, r.height * 1.2f, 0, QuiltArt.Blob, new Color32(255, 196, 110, 46)); float m = 11; Beam(new Vector2(0, r.height - m), new Vector2(r.width, r.height - m), 24); Beam(new Vector2(m, r.height), new Vector2(m, 0), 24); Beam(new Vector2(r.width - m, 0), new Vector2(r.width - m, r.height), 24); Beam(new Vector2(0, m), new Vector2(r.width, m), 24);
            // three swags of bunting
            for (int s = 0; s < 3; s++)
            {
                float a = 20 + (r.width - 40) / 3 * s, len = (r.width - 40) / 3; int flags = Mathf.RoundToInt(len / 52); Vector2 At(float t) => new Vector2(a + len * t, 20 + 88 * t * (1 - t)); loom.With(QuiltArt.Plain); for (int i = 0; i < flags; i++) { Vector2 p = At((i + .08f) / flags), q = At((i + .92f) / flags), d = q - p, tip = (p + q) / 2 + new Vector2(-d.y, d.x) * .98f; Color32 col = Flags[(i + s * 2) % 6], dark = Kit.Dark(col, .22f); loom.Net(2, 2); loom.Dot(p, 0, 0, col); loom.Dot(q, 1.2f, 0, col); loom.Dot(tip, .6f, 1.2f, dark); loom.Dot(tip, .6f, 1.2f, dark); }
                loom.With(QuiltArt.Sheet); var last = At(0); for (int i = 1; i <= 14; i++) { var p = At(i / 14f); var d = p - last; loom.Spin((p + last) / 2, d.magnitude + 1, 4, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, QuiltArt.White, Kit.Cream); last = p; } loom.Spin(At(0), 26, 26, 20, QuiltArt.Button, Kit.Honey); if (s == 2) loom.Spin(At(1), 26, 26, 50, QuiltArt.Button, Kit.Honey);
            }
        }
        void Linen(Rect r) { Cloth(r, Kit.Cream); Cloth(new Rect(26, 26, r.width - 52, r.height - 52), More.Hex("fbe7bd")); Ribbon(new Rect(6, 6, r.width - 12, 20), 0); Ribbon(new Rect(6, r.height - 26, r.width - 12, 20), 0); loom.With(QuiltArt.Trim[0]); for (int s = 0; s < 2; s++) { float x = s == 0 ? 6 : r.width - 26; loom.Net(2, 2); for (int j = 0; j < 2; j++) for (int i = 0; i < 2; i++) loom.Dot(new Vector2(x + 20 * i, 22 + (r.height - 44) * j), j * (r.height - 44) / 80, i, White); } loom.With(QuiltArt.Sheet); for (int i = 0; i < 4; i++) loom.Spin(new Vector2(i % 2 == 0 ? 16 : r.width - 16, i < 2 ? 16 : r.height - 16), 34, 34, i * 25, QuiltArt.Button, Kit.Honey); }
    }

    /// <summary>One wooden shelf.</summary>
    public class QuiltPlank : VisualElement
    {
        readonly Loom loom = new Loom(); public QuiltPlank() { pickingMode = PickingMode.Ignore; generateVisualContent += c => { if (!QuiltArt.Sheet) return; float w = resolvedStyle.width, h = resolvedStyle.height; loom.Start(c); loom.With(QuiltArt.Sheet); int n = Mathf.Max(1, Mathf.RoundToInt(w / 260)); loom.Spin(new Vector2(w / 2, h + 9), w - 10, 40, 0, new Rect(QuiltArt.Blob.x, QuiltArt.Blob.y, QuiltArt.Blob.width, QuiltArt.Blob.height), new Color32(10, 6, 34, 110)); for (int i = 0; i < n; i++) loom.Spin(new Vector2(w / n * (i + .5f), h / 2), w / n + 1, h, 0, QuiltArt.Wood, Color.white); loom.Cut(); }; }
    }

    /// <summary>A keepsake on the shelf, or something under a dust sheet.</summary>
    public class QuiltKeep : VisualElement
    {
        readonly QuiltPage page; readonly int at; readonly bool mine; readonly VisualElement pic;
        public QuiltKeep(QuiltPage page, int i, bool mine) { this.page = page; at = i; this.mine = mine; generateVisualContent += Draw; if (mine) { pic = Kit.Icon(QuiltPage.Or("k_" + Keepsakes.All[i].Model, "keepsake"), 100); pic.style.position = Position.Absolute; pic.style.bottom = 8; pic.style.left = Length.Percent(50); pic.style.marginLeft = -50; Add(pic); RegisterCallback<GeometryChangedEvent>(_ => { float s = Mathf.Min(contentRect.width - 4, contentRect.height - 8); pic.Size(s, s); pic.style.marginLeft = -s / 2; }); } }
        void Draw(MeshGenerationContext c)
        {
            var p = c.painter2D; var r = contentRect; float x = r.width / 2, y = r.height - 10; if (page.Sel == at) { p.fillColor = new Color(1, .82f, .35f, .30f); Kit.Round(p, new Rect(3, 2, r.width - 6, r.height - 6), 22); p.Fill(); Kit.Stitch(p, new Rect(6, 5, r.width - 12, r.height - 12), 18, Kit.Honey, 3.5f, 11, 7); }
            p.fillColor = new Color(.04f, .02f, .12f, .35f); p.BeginPath(); p.MoveTo(new Vector2(x - 40, y)); p.QuadraticCurveTo(new Vector2(x, y - 12), new Vector2(x + 40, y)); p.QuadraticCurveTo(new Vector2(x, y + 12), new Vector2(x - 40, y)); p.Fill(); if (mine) return;
            // a shape under a cloth: every one is a little different
            var d = new Rnd(at * 31 + 5); float k = Mathf.Min(r.width / 120, r.height / 130), w = d.Range(34f, 44f) * k, h = d.Range(56f, 88f) * k, lean = d.Range(-9f, 9f) * k, knob = d.Range(10f, 20f) * k; var cloth = More.Hex(at % 3 == 0 ? "c9cfe6" : at % 3 == 1 ? "dccfe0" : "c4dbe2"); p.fillColor = cloth; p.BeginPath(); p.MoveTo(new Vector2(x - w, y)); p.BezierCurveTo(new Vector2(x - w * .86f, y - h * .42f), new Vector2(x - w * .78f + lean, y - h * .70f), new Vector2(x - knob + lean, y - h * .86f)); p.BezierCurveTo(new Vector2(x - knob * .7f + lean, y - h * 1.1f), new Vector2(x + knob * .7f + lean, y - h * 1.1f), new Vector2(x + knob + lean, y - h * .86f)); p.BezierCurveTo(new Vector2(x + w * .78f + lean, y - h * .70f), new Vector2(x + w * .86f, y - h * .42f), new Vector2(x + w, y));
            for (int i = 0; i < 5; i++) { float a = x + w - w * 2 * (i + .5f) / 5, b = x + w - w * 2 * (i + 1) / 5; p.QuadraticCurveTo(new Vector2(a, y + (i % 2 == 0 ? 8 : -3) * k), new Vector2(b, y)); } p.ClosePath(); p.Fill(); p.strokeColor = Kit.Dark(cloth, .22f); p.lineWidth = 2.6f * k; p.lineCap = LineCap.Round; for (int i = 0; i < 4; i++) { float q = (i - 1.5f) / 2; p.BeginPath(); p.MoveTo(new Vector2(x + lean + q * knob * 1.2f, y - h * d.Range(.62f, .80f))); p.QuadraticCurveTo(new Vector2(x + q * w * .8f, y - h * .4f), new Vector2(x + q * w * 1.1f, y - 5 * k)); p.Stroke(); }
            p.fillColor = new Color(.20f, .16f, .42f, .13f); p.BeginPath(); p.MoveTo(new Vector2(x + lean + knob * .3f, y - h * 1.02f)); p.BezierCurveTo(new Vector2(x + knob + lean, y - h * 1.02f), new Vector2(x + knob + lean, y - h * .9f), new Vector2(x + knob + lean, y - h * .86f)); p.BezierCurveTo(new Vector2(x + w * .78f + lean, y - h * .70f), new Vector2(x + w * .86f, y - h * .42f), new Vector2(x + w, y)); p.QuadraticCurveTo(new Vector2(x + w * .8f, y + 8 * k), new Vector2(x + w * .6f, y)); p.BezierCurveTo(new Vector2(x + w * .5f, y - h * .4f), new Vector2(x + knob * .9f + lean, y - h * .7f), new Vector2(x + lean + knob * .3f, y - h * 1.02f)); p.Fill();
            p.strokeColor = new Color(1, 1, 1, .6f); p.lineWidth = 3 * k; p.BeginPath(); p.MoveTo(new Vector2(x - knob * .7f + lean, y - h * .90f)); p.QuadraticCurveTo(new Vector2(x - knob * .2f + lean, y - h * 1.03f), new Vector2(x + knob * .4f + lean, y - h * .97f)); p.Stroke();
        }
    }

    /// <summary>A neighbour's portrait in an embroidery hoop, or an empty one.</summary>
    public class QuiltHoop : VisualElement
    {
        readonly QuiltPage page; readonly int at; readonly bool free; readonly VisualElement pic; readonly Label ask;
        public QuiltHoop(QuiltPage page, int at, int who, bool free) { this.page = page; this.at = at; this.free = free; generateVisualContent += Draw; if (free) Add(pic = Kit.Icon(QuiltPage.Or("n_" + Neighbour.All[who].model, "u_hug"), 90)); else Add(ask = Kit.Text("?", 52, new Color(.45f, .60f, .86f, .9f), true)); RegisterCallback<GeometryChangedEvent>(_ => { float R = Radius * 1.62f; var m = Mid; if (free) pic.At(m.x - R / 2, m.y - R / 2).Size(R, R); else { ask.At(m.x - 40, m.y - 34).Size(80, 68); ask.Middle(); } }); }
        float Radius => Mathf.Min(contentRect.width, contentRect.height) * .5f - 9; Vector2 Mid => new Vector2(contentRect.width / 2, contentRect.height / 2 + 4);
        void Draw(MeshGenerationContext c)
        {
            var p = c.painter2D; float R = Radius; if (!(R > 4)) return; var m = Mid; void Disc(Vector2 o, float r, Color k) { p.fillColor = k; p.BeginPath(); p.Arc(o, r, 0, 360); p.Fill(); } bool sel = page.Sel == at; if (sel) { Disc(m, R + 8, new Color(1, .82f, .35f, .55f)); } Disc(m + new Vector2(0, 5), R + 1, new Color(.04f, .02f, .12f, .35f)); Disc(m + new Vector2(0, -R - 1), 7, More.Hex("e3a73a")); Disc(m, R, sel ? Kit.Honey : More.Hex("c98d54")); Disc(m, R - 3.5f, sel ? More.Hex("e8a437") : More.Hex("a8683c")); Disc(m, R - 8, free ? More.Hex("fff0d2") : More.Hex("d9c8a8"));
            p.strokeColor = free ? More.Hex("e5484d") : new Color(.40f, .56f, .86f, .7f); p.lineWidth = 2; int n = 26; for (int i = 0; i < n; i++) { float a = i * 360f / n; p.BeginPath(); p.Arc(m, R - 14, a, a + 8); p.Stroke(); }
        }
    }

    /// <summary>The numbers of this game, stitched on linen.</summary>
    public class QuiltDiary : QuiltPage
    {
        public float Thaw;
        protected override void Build(float high)
        {
            Add(new QuiltBoard(false)); var s = G.S; var t = s.tally; float left = 56, inside = Wide - left * 2; int cols = Wide > 1000 ? 3 : 2; var title = Kit.Text(s.mode switch { Mode.HighSummer => "High Summer, so far", Mode.LongNight => "The Long Night, so far", _ => "Dapplebrook, so far" }, 42, More.Hex("c2303f"), true); Add(title.At(left, 46));
            string thaw = Mathf.FloorToInt(Thaw * 100) + "% of the ice is gone"; Add(Kit.Text(thaw, 27, More.Hex("5a4152")).At(left, 102)); var row = new QuiltButtons(Thaw, cols == 3 ? 24 : 16).At(left - 4, 140).Size(inside + 8, 52); Add(row); float top = 212, step = Mathf.Min(124, (high - top - 40) / (cols == 3 ? 5 : 7)), w = inside / cols; int n = 0;
            void Line(string icon, string number, string what) { if (cols == 2 && n >= 14) return; var num = Kit.Text(number, 39, Kit.Ink, true); var e = Kit.Row(Kit.Icon(icon, Mathf.Min(76, step - 14)), Kit.Column(num, Kit.Text(what, 23, More.Hex("7a5a52"))).Gap(14)); Add(e.At(left + w * (n % cols), top + step * (n / cols)).Size(w, step)); n++; }
            Line("u_clock", More.Clock(s.seconds), "on the clock"); Line("ice", More.Short(t.blocks), More.Of(t.blocks, "block", "blocks") + " of ice broken"); Line("mitt", More.Short(t.punches), More.Of(t.punches, "punch", "punches") + " thrown"); Line("chip", More.Short(t.chips), More.Of(t.chips, "chip") + " carried"); Line("puff", More.Short(t.puffs), More.Of(t.puffs, "puff") + " carried"); Line("seed", More.Short(t.seeds), More.Of(t.seeds, "sunseed") + " found"); Line("quilt", More.Short(G.Owned), More.Of(G.Owned, "piece") + " sewn on"); Line("u_hug", More.Short(t.hugs), More.Of(t.hugs, "hug") + " given"); Line("u_toot", More.Short(t.toots), More.Of(t.toots, "toot")); Line("hamper", $"{Count(s.hampers, Plan.Hampers.Count)} of {Plan.Hampers.Count}", "hampers opened"); Line("geyser", $"{G.GeysersOpen} of {Plan.Geysers.Count}", "geysers unplugged"); Line("u_fire", More.Short(t.bestBlast), More.Of(t.bestBlast, "block") + " in the best blast");
            Line("stalk", Mathf.RoundToInt(t.highest) + " m", "highest climb"); Line("dandelion", Mathf.RoundToInt(t.longestGlide) + " s", "longest glide"); Line("breath", More.Short(t.frozen), More.Of(t.frozen, "time") + " frozen stiff");
        }
        /// <summary>Coalby's view of the matter.</summary>
        public string Remark() { var t = G.S.tally; if (G.S.finished) return "The Sun is up, the kettle is on. I call that a good winter."; if (t.hugs > 60) return $"{t.hugs} hugs. My arms would hurt, if I had arms."; if (t.frozen > 3) return $"Frozen {t.frozen} times. I prefer to call it napping upright."; if (t.punches > 800) return $"{More.Short(t.punches)} punches. The ice started it."; if (t.blocks > 100) return $"{More.Short(t.blocks)} blocks so far. Winter has been told."; return "A fresh page. Let's fill it with broken ice."; }
    }

    /// <summary>A row of buttons that fills up.</summary>
    public class QuiltButtons : VisualElement
    {
        readonly Loom loom = new Loom(); public QuiltButtons(float part, int n) { pickingMode = PickingMode.Ignore; generateVisualContent += c => { if (!QuiltArt.Sheet) return; float w = resolvedStyle.width / n, s = Mathf.Min(w, resolvedStyle.height) * 1.04f; loom.Start(c); loom.With(QuiltArt.Sheet); for (int i = 0; i < n; i++) { bool on = part * n > i + .5f || part >= 1; loom.Spin(new Vector2(w * (i + .5f), resolvedStyle.height / 2), s, s, i * 41, on ? QuiltArt.Button : QuiltArt.Hole, on ? (Color32)Color.Lerp(Kit.Sky, Kit.Honey, i / (n - 1f)) : (Color32)new Color(.42f, .56f, .84f, .8f)); } loom.Cut(); }; }
    }
}
