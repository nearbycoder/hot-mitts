using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

namespace HotMitts
{
    /// <summary>
    /// The pieces the interface is sewn from. Everything looks like quilted cloth: thick patches with a darker edge, a soft woven grain and dashed stitches.
    /// Sizes are in panel points: the panel is always 900 points high.
    /// </summary>
    public static class Kit
    {
        // ---- colours -------------------------------------------------------------------------------
        public static readonly Color Cream = More.Hex("fff3da"), Linen = More.Hex("f3dfba"), Ink = More.Hex("2b2350"), Plum = More.Hex("4a2f73"), Night = More.Hex("1c1a45"), Red = More.Hex("e5484d"), Orange = More.Hex("ff8a3c"), Honey = More.Hex("ffc145"), Mint = More.Hex("4fcf9d"), Teal = More.Hex("1fa5a0"), Sky = More.Hex("55b7f2"), Blue = More.Hex("3f6fd8"), Rose = More.Hex("ff8fa8"), Brown = More.Hex("8a5a3c"), Grey = More.Hex("8e8aa8");
        static FontDefinition head, body; static Texture2D weave;

        static FontDefinition Font(string path)
        {
            var f = FontAsset.CreateFontAsset(Resources.Load<Font>(path), 72, 11, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true); f.hideFlags = HideFlags.DontSave; f.TryAddCharacters("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 .,:;!?'\"()+-×%/&·…–’“”"); return FontDefinition.FromSDFFont(f);
        }

        /// <summary>The panel everything is drawn on. Call once.</summary>
        public static VisualElement Root(GameObject host)
        {
            if (head == default) { head = Font("Fonts/Grandstander-Heavy"); body = Font("Fonts/Fredoka-Body"); } var p = Resources.Load<PanelSettings>("UI/Panel"); var d = host.AddComponent<UIDocument>(); d.panelSettings = p; var r = d.rootVisualElement; r.pickingMode = PickingMode.Ignore; r.style.position = Position.Absolute; r.style.left = r.style.right = r.style.top = r.style.bottom = 0; r.style.unityFontDefinition = body; r.style.color = Ink; return r;
        }

        // ---- short ways to place things --------------------------------------------------------------
        public static T At<T>(this T e, float? left = null, float? top = null, float? right = null, float? bottom = null) where T : VisualElement { e.style.position = Position.Absolute; if (left != null) e.style.left = left.Value; if (top != null) e.style.top = top.Value; if (right != null) e.style.right = right.Value; if (bottom != null) e.style.bottom = bottom.Value; return e; }
        public static T Size<T>(this T e, float w, float h) where T : VisualElement { e.style.width = w; e.style.height = h; return e; }
        public static T Pad<T>(this T e, float x, float y) where T : VisualElement { e.style.paddingLeft = e.style.paddingRight = x; e.style.paddingTop = e.style.paddingBottom = y; return e; }
        public static T Gap<T>(this T e, float left = 0, float top = 0, float right = 0, float bottom = 0) where T : VisualElement { e.style.marginLeft = left; e.style.marginTop = top; e.style.marginRight = right; e.style.marginBottom = bottom; return e; }
        public static T With<T>(this T e, params VisualElement[] inside) where T : VisualElement { foreach (var c in inside) if (c != null) e.Add(c); return e; }
        public static T Fill<T>(this T e) where T : VisualElement { e.style.position = Position.Absolute; e.style.left = e.style.right = e.style.top = e.style.bottom = 0; return e; }
        public static T Solid<T>(this T e) where T : VisualElement { e.pickingMode = PickingMode.Position; return e; }
        public static void Show(this VisualElement e, bool on) { var d = on ? DisplayStyle.Flex : DisplayStyle.None; if (e.style.display != d) e.style.display = d; }
        public static bool Shown(this VisualElement e) => e.style.display != DisplayStyle.None;
        public static VisualElement Box() => new VisualElement { pickingMode = PickingMode.Ignore };
        public static VisualElement Row(params VisualElement[] inside) { var e = Box().With(inside); e.style.flexDirection = FlexDirection.Row; e.style.alignItems = Align.Center; return e; }
        public static VisualElement Column(params VisualElement[] inside) { var e = Box().With(inside); e.style.flexDirection = FlexDirection.Column; return e; }
        public static VisualElement Centre(params VisualElement[] inside) { var e = Box().With(inside); e.style.alignItems = Align.Center; e.style.justifyContent = Justify.Center; return e; }

        /// <summary>A line of text. title: the fat hand-drawn letters.</summary>
        public static Label Text(string text, float size, Color colour, bool title = false, float outline = 0, Color? edge = null)
        {
            var l = new Label(text) { pickingMode = PickingMode.Ignore }; l.style.fontSize = size; l.style.color = colour; l.style.paddingLeft = l.style.paddingRight = l.style.paddingTop = l.style.paddingBottom = 0; l.style.marginLeft = l.style.marginRight = l.style.marginTop = l.style.marginBottom = 0; if (title) l.style.unityFontDefinition = head; if (outline > 0) { l.style.unityTextOutlineWidth = outline; l.style.unityTextOutlineColor = edge ?? Ink; } return l;
        }
        public static Label Wrap(this Label l, float width) { l.style.whiteSpace = WhiteSpace.Normal; l.style.maxWidth = width; return l; }
        public static Label Middle(this Label l) { l.style.unityTextAlign = TextAnchor.MiddleCenter; return l; }
        /// <summary>Changes a text only when it is different: laying out text is the expensive part.</summary>
        public static void Say(this Label l, string text) { if (l.text != text) l.text = text; }

        /// <summary>A picture from Resources/Icons.</summary>
        public static VisualElement Icon(string name, float size) { var e = Box().Size(size, size); e.style.flexShrink = 0; Show(e, name); return e; }
        static readonly Dictionary<string, Texture2D> icons = new Dictionary<string, Texture2D>();
        public static bool HasIcon(string name) => Find(name) != null;
        static Texture2D Find(string name) { if (!icons.TryGetValue(name, out var t)) icons[name] = t = Resources.Load<Texture2D>("Icons/" + name); return t; }
        public static void Show(VisualElement e, string name) { var t = name == null ? null : Find(name); e.style.backgroundImage = t ? new StyleBackground(t) : StyleKeyword.None; e.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain); e.style.backgroundRepeat = new BackgroundRepeat(Repeat.NoRepeat, Repeat.NoRepeat); e.style.backgroundPositionX = new BackgroundPosition(BackgroundPositionKeyword.Center); e.style.backgroundPositionY = new BackgroundPosition(BackgroundPositionKeyword.Center); }

        /// <summary>A woven grain that multiplies into cloth.</summary>
        public static Texture2D Weave
        {
            get
            {
                if (weave) return weave; const int n = 64; weave = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "weave", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave }; var r = new Rnd(5); var px = new Color32[n * n];
                for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { bool over = ((x / 4) + (y / 4)) % 2 == 0; float u = (over ? y : x) % 4 / 3f, k = Mathf.Sin(u * Mathf.PI) * .5f + r.Value * .5f; px[y * n + x] = k > .5f ? new Color32(255, 255, 255, (byte)((k - .5f) * 34)) : new Color32(0, 0, 0, (byte)((.5f - k) * 40)); }
                weave.SetPixels32(px); weave.Apply(false, true); return weave;
            }
        }

        // ---- moving --------------------------------------------------------------------------------

        /// <summary>Runs something for so many seconds, on time that does not stop in menus. k goes from 0 to 1.</summary>
        public static IVisualElementScheduledItem Tween(this VisualElement e, float seconds, Action<float> step, Action end = null)
        { float t = 0; IVisualElementScheduledItem job = null; step(0); job = e.schedule.Execute(() => { t += Mathf.Min(Time.unscaledDeltaTime, .05f); float k = Mathf.Clamp01(t / seconds); step(k); if (k >= 1) { job.Pause(); end?.Invoke(); } }).Every(0); return job; }
        /// <summary>Jumps up a little.</summary>
        public static void Bounce(this VisualElement e, float by = .22f) => e.Tween(.34f, k => { float s = 1 + by * Mathf.Sin(k * Mathf.PI * 2.2f) * (1 - k) * (1 - k) * 1.6f; e.style.scale = new Scale(new Vector3(s, s, 1)); }, () => e.style.scale = new Scale(Vector3.one));
        public static void Wiggle(this VisualElement e, float by = 7) => e.Tween(.36f, k => e.style.rotate = new Rotate(Mathf.Sin(k * 22) * by * (1 - k)), () => e.style.rotate = new Rotate(0));
        public static void PopIn(this VisualElement e, float seconds = .28f) => e.Tween(seconds, k => { float s = Mathf.Lerp(.6f, 1, Ease.OutBack(k)); e.style.scale = new Scale(new Vector3(s, s, 1)); e.style.opacity = Mathf.Clamp01(k * 3); }, () => { e.style.scale = new Scale(Vector3.one); e.style.opacity = 1; });

        // ---- drawing -------------------------------------------------------------------------------

        public static void Round(Painter2D p, Rect r, float q) { q = Mathf.Min(q, Mathf.Min(r.width, r.height) * .5f); p.BeginPath(); p.MoveTo(new Vector2(r.x + q, r.y)); p.LineTo(new Vector2(r.xMax - q, r.y)); p.ArcTo(new Vector2(r.xMax, r.y), new Vector2(r.xMax, r.y + q), q); p.LineTo(new Vector2(r.xMax, r.yMax - q)); p.ArcTo(new Vector2(r.xMax, r.yMax), new Vector2(r.xMax - q, r.yMax), q); p.LineTo(new Vector2(r.x + q, r.yMax)); p.ArcTo(new Vector2(r.x, r.yMax), new Vector2(r.x, r.yMax - q), q); p.LineTo(new Vector2(r.x, r.y + q)); p.ArcTo(new Vector2(r.x, r.y), new Vector2(r.x + q, r.y), q); p.ClosePath(); }
        /// <summary>A dashed seam along a rounded rectangle.</summary>
        public static void Stitch(Painter2D p, Rect r, float q, Color c, float width = 2, float dash = 8, float gap = 5.5f)
        {
            q = Mathf.Clamp(q, .5f, Mathf.Min(r.width, r.height) * .5f); if (r.width < 8 || r.height < 8) return; var line = new List<Vector2>(); void Arc(float cx, float cy, float from) { for (int i = 0; i <= 5; i++) { float a = (from + i * 18) * Mathf.Deg2Rad; line.Add(new Vector2(cx + Mathf.Cos(a) * q, cy + Mathf.Sin(a) * q)); } } Arc(r.xMax - q, r.y + q, -90); Arc(r.xMax - q, r.yMax - q, 0); Arc(r.x + q, r.yMax - q, 90); Arc(r.x + q, r.y + q, 180); line.Add(line[0]); float all = 0; for (int i = 1; i < line.Count; i++) all += (line[i] - line[i - 1]).magnitude; int n = Mathf.Max(4, Mathf.RoundToInt(all / (dash + gap))); float step = all / n, on = step * dash / (dash + gap);
            p.strokeColor = c; p.lineWidth = width; p.lineCap = LineCap.Round; p.BeginPath(); float at = 0; int s = 1; float sAt = 0; Vector2 Point(float d) { while (s < line.Count - 1 && d > sAt + (line[s] - line[s - 1]).magnitude) { sAt += (line[s] - line[s - 1]).magnitude; s++; } float l = (line[s] - line[s - 1]).magnitude; return Vector2.Lerp(line[s - 1], line[s], l < 1e-4f ? 0 : (d - sAt) / l); } for (int i = 0; i < n; i++) { var a = Point(at); var b = Point(at + on * .5f); var d = Point(at + on); p.MoveTo(a); p.LineTo(b); p.LineTo(d); at += step; } p.Stroke();
        }
        public static Color Dark(Color c, float k) => new Color(c.r * (1 - k), c.g * (1 - k), c.b * (1 - k), c.a);
        public static Color Light(Color c, float k) => new Color(Mathf.Lerp(c.r, 1, k), Mathf.Lerp(c.g, 1, k), Mathf.Lerp(c.b, 1, k), c.a);
    }

    /// <summary>A patch of cloth: the background of every card, tag and button.</summary>
    public class Cloth : VisualElement
    {
        Color colour, thread; float round, depth, inset; bool seam; public Color Colour { get => colour; set { if (colour == value) return; colour = value; MarkDirtyRepaint(); } } public Color Thread { get => thread; set { if (thread == value) return; thread = value; MarkDirtyRepaint(); } } public float Depth { get => depth; set { if (depth == value) return; depth = value; MarkDirtyRepaint(); } } public float RoundBy { set { round = value; MarkDirtyRepaint(); } } public bool Seam { set { seam = value; MarkDirtyRepaint(); } }
        readonly VisualElement grain;
        /// <param name="depth">How thick the patch looks: the darker edge below it.</param>
        public Cloth(Color colour, float round = 18, float depth = 5, Color? thread = null, float inset = 7, bool seam = true)
        {
            this.colour = colour; this.round = round; this.depth = depth; this.inset = inset; this.seam = seam; this.thread = thread ?? new Color(1, 1, 1, .75f); pickingMode = PickingMode.Ignore; generateVisualContent += Draw;
            grain = new VisualElement { pickingMode = PickingMode.Ignore }; grain.style.position = Position.Absolute; grain.style.left = grain.style.right = grain.style.top = grain.style.bottom = 0; grain.style.backgroundImage = Kit.Weave; grain.style.backgroundRepeat = new BackgroundRepeat(Repeat.Repeat, Repeat.Repeat); grain.style.backgroundSize = new BackgroundSize(48, 48); grain.style.borderTopLeftRadius = grain.style.borderTopRightRadius = grain.style.borderBottomLeftRadius = grain.style.borderBottomRightRadius = round; hierarchy.Add(grain);
        }
        void Draw(MeshGenerationContext c)
        {
            var p = c.painter2D; var r = new Rect(0, 0, resolvedStyle.width, resolvedStyle.height); if (!(r.width > 2) || !(r.height > 2)) return;
            if (depth > 0) { p.fillColor = new Color(.05f, .03f, .16f, .28f * colour.a); Kit.Round(p, new Rect(-2, depth * .9f, r.width + 4, r.height + 4), round + 2); p.Fill(); p.fillColor = Kit.Dark(colour, .34f); Kit.Round(p, new Rect(0, depth, r.width, r.height), round); p.Fill(); }
            p.fillColor = colour; Kit.Round(p, r, round); p.Fill(); p.fillColor = new Color(1, 1, 1, .10f * colour.a); Kit.Round(p, new Rect(3, 2, r.width - 6, Mathf.Min(r.height * .45f, 26)), round - 3); p.Fill();
            if (seam) Kit.Stitch(p, new Rect(inset, inset, r.width - inset * 2, r.height - inset * 2), Mathf.Max(2, round - inset), thread);
        }
    }

    /// <summary>A small arrow to the right. It is drawn, as neither of the two fonts has one, and a browser has no others to borrow it from.</summary>
    public class Arrow : VisualElement
    {
        public Arrow(float size, Color colour) { pickingMode = PickingMode.Ignore; style.width = size; style.height = size * .6f; style.flexShrink = 0; generateVisualContent += c => { var p = c.painter2D; float w = size, m = size * .3f, h = size * .24f; p.strokeColor = colour; p.lineWidth = size * .15f; p.lineCap = LineCap.Round; p.lineJoin = LineJoin.Round; p.BeginPath(); p.MoveTo(new Vector2(size * .08f, m)); p.LineTo(new Vector2(w * .9f, m)); p.MoveTo(new Vector2(w * .9f - h, m - h)); p.LineTo(new Vector2(w * .9f, m)); p.LineTo(new Vector2(w * .9f - h, m + h)); p.Stroke(); }; }
    }

    /// <summary>Something to press: a patch that sinks in. Works with pointer, touch, and with Enter or the gamepad when it has the focus.</summary>
    public class Press : Cloth
    {
        public Action Tap; readonly Color normal; readonly float deep; bool over, held, focus, off; public static Action<string> Sound = _ => { }; public string Noise = "ui_ok";
        public bool Off { get => off; set { off = value; style.opacity = value ? .45f : 1; } }
        public Press(Color colour, Action tap, float round = 18, float depth = 6, Color? thread = null) : base(colour, round, depth, thread)
        {
            normal = colour; deep = depth; Tap = tap; pickingMode = PickingMode.Position; focusable = true; style.alignItems = Align.Center; style.justifyContent = Justify.Center; style.flexDirection = FlexDirection.Row;
            RegisterCallback<PointerEnterEvent>(e => { over = true; if (e.pointerType == UnityEngine.UIElements.PointerType.mouse && !off) Sound("ui_move"); Look(); }); RegisterCallback<PointerLeaveEvent>(_ => { over = held = false; Look(); }); RegisterCallback<PointerDownEvent>(e => { if (e.button > 0) return; held = true; this.CapturePointer(e.pointerId); Look(); e.StopPropagation(); }); RegisterCallback<PointerUpEvent>(e => { bool was = held; held = false; this.ReleasePointer(e.pointerId); Look(); if (was && ContainsPoint(this.WorldToLocal(e.position))) Go(); e.StopPropagation(); }); RegisterCallback<PointerCancelEvent>(_ => { held = false; Look(); });
            RegisterCallback<FocusInEvent>(_ => { focus = true; Look(); }); RegisterCallback<FocusOutEvent>(_ => { focus = false; Look(); }); RegisterCallback<NavigationSubmitEvent>(e => { Go(); e.StopPropagation(); });
        }
        public void Go() { if (off) { Sound("ui_no"); this.Wiggle(4); return; } Sound(Noise); this.Bounce(.10f); Tap?.Invoke(); }
        void Look() { bool lit = (over || focus) && !off; Colour = lit ? Kit.Light(normal, .16f) : normal; Depth = held ? 1 : deep; style.translate = new Translate(0, held ? deep - 1 : lit ? -2 : 0); Thread = focus ? Kit.Honey : new Color(1, 1, 1, .75f); }
        public static Press Make(string text, Color colour, Action tap, float size = 26, float width = 0, string icon = null) { var b = new Press(colour, tap); b.Pad(26, 12); if (width > 0) b.style.width = width; if (icon != null) b.Add(Kit.Icon(icon, size * 1.5f).Gap(0, 0, 10)); b.Add(Kit.Text(text, size, Color.white, true, 1.5f, Kit.Dark(colour, .5f))); return b; }
    }
}
