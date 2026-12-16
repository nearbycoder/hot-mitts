using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace HotMitts
{
    /// <summary>Collects corners and hands them to the panel, one picture at a time.</summary>
    public class Loom
    {
        const int Room = 16000; readonly Vertex[] v = new Vertex[Room]; readonly ushort[] ix = new ushort[Room * 3]; int nv, ni; Texture on; MeshGenerationContext c;
        public void Start(MeshGenerationContext c) { this.c = c; nv = ni = 0; on = null; }
        /// <summary>From here on with this picture.</summary>
        public void With(Texture t) { if (on == t) return; Cut(); on = t; }
        public void Cut() { if (ni > 0) { c.AllocateTempMesh(nv, ni, out var a, out var b); for (int i = 0; i < nv; i++) a[i] = v[i]; for (int i = 0; i < ni; i++) b[i] = ix[i]; c.DrawMesh(a, b, on, TextureOptions.SkipDynamicAtlas); } nv = ni = 0; }
        void Need(int n) { if (nv + n > Room) Cut(); }
        /// <summary>A net of w by h corners follows; fill it row by row with Dot.</summary>
        public void Net(int w, int h) { Need(w * h); for (int y = 0; y < h - 1; y++) for (int x = 0; x < w - 1; x++) { int a = nv + y * w + x; ix[ni++] = (ushort)a; ix[ni++] = (ushort)(a + 1); ix[ni++] = (ushort)(a + w + 1); ix[ni++] = (ushort)(a + w + 1); ix[ni++] = (ushort)(a + w); ix[ni++] = (ushort)a; } }
        public void Dot(Vector2 p, float u, float w, Color32 tint) { v[nv].position = new Vector3(p.x, p.y, Vertex.nearZ); v[nv].tint = tint; v[nv].uv = new Vector2(u, w); nv++; }
        /// <summary>A picture that is turned, straight on the screen.</summary>
        public void Spin(Vector2 at, float w, float h, float degrees, Rect uv, Color32 tint) { float a = degrees * Mathf.Deg2Rad; Vector2 x = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (w * .5f), y = new Vector2(-Mathf.Sin(a), Mathf.Cos(a)) * (h * .5f); Net(2, 2); Dot(at - x - y, uv.x, uv.y, tint); Dot(at + x - y, uv.x + uv.width, uv.y, tint); Dot(at - x + y, uv.x, uv.y + uv.height, tint); Dot(at + x + y, uv.x + uv.width, uv.y + uv.height, tint); }
        static readonly Dictionary<string, Texture2D> icons = new Dictionary<string, Texture2D>();
        /// <summary>An icon as a picture, or null while nobody has drawn it.</summary>
        public static Texture2D Icon(string name) { if (!icons.TryGetValue(name, out var t)) icons[name] = t = Resources.Load<Texture2D>("Icons/" + name); return t; }
    }

    /// <summary>
    /// The quilt on its rail. It is one piece of cloth that sways: every corner goes through Put. Measured in units: a patch is 100 wide.
    /// It only shows and moves things; what they mean is QuiltScreen's business.
    /// </summary>
    public class QuiltCloth : VisualElement
    {
        // ---- the plan of the quilt ---------------------------------------------------------------------

        const float Pitch = 106, Pad = 10, Head = 34, Ring = 11, Hem = 5; static readonly Rect[] Panels = { new Rect(0, 0, 544, 260), new Rect(556, 0, 650, 260), new Rect(0, 272, 650, 260), new Rect(662, 272, 438, 260), new Rect(0, 544, 1206, 190) }; static readonly Rect Tall = new Rect(1112, 272, 94, 260);
        static readonly Color[] Grounds = { More.Hex("9c3242"), More.Hex("3f3a8c"), More.Hex("1f7a72"), More.Hex("8a5528"), Color.white }; static readonly string[] Titles = { "Mitts", "Tricks", "Helpers", "Contraptions", "Masterworks" };
        static readonly Vector2[] mids = new Vector2[(int)P.Count]; static Rect Inner(int size) => size <= 1 ? Panels[0] : size < Game.MaxSize ? new Rect(0, 0, 1206, 532) : new Rect(0, 0, 1206, 734);
        static QuiltCloth() { foreach (var p in Patches.All) { var r = Panels[(int)p.Square]; mids[(int)p.Id] = p.Square == Square.Masterworks ? new Vector2(603 + (p.X - 1.5f) * 176, r.y + Head + 12 + 64) : new Vector2(r.x + Pad + 50 + p.X * Pitch, r.y + Head + Pad + 50 + p.Y * Pitch); } }
        static float Half(P p) => p >= P.EndlessSummer ? 64 : 50;

        readonly Ui ui; Game g; readonly Loom loom = new Loom(), dustLoom = new Loom(); readonly VisualElement over = Kit.Box(), dust = Kit.Box().Fill(); readonly Label[] heads = new Label[5], prices = new Label[(int)P.Count], news = new Label[(int)P.Count]; readonly Label share; float clock;
        public P Sel = P.Stuffing; public bool Marked = true; int hover = -1; readonly bool[] fresh = new bool[(int)P.Count]; readonly Spring[] pop = new Spring[(int)P.Count]; readonly float[] sew = new float[(int)P.Count], born = new float[(int)P.Count], lift = new float[(int)P.Count], flash = new float[(int)P.Count]; readonly Game.Can[] can = new Game.Can[(int)P.Count];
        /// <summary>The part of the screen that is free for the quilt.</summary>
        public Rect Free; public bool Busy => grow >= 0; public Action<P> Pick, Again, Done; public Action Grew;

        public QuiltCloth(Ui ui)
        {
            this.ui = ui; this.Fill().Solid(); generateVisualContent += Draw; dust.generateVisualContent += DrawDust; over.style.position = Position.Absolute; over.style.left = over.style.top = 0; over.style.transformOrigin = new TransformOrigin(0, 0); over.usageHints = UsageHints.DynamicTransform; Add(over); Add(dust);
            for (int i = 0; i < 5; i++) { over.Add(heads[i] = Kit.Text(Titles[i], 28, i == 4 ? Kit.Honey : Kit.Cream, true, 1.5f, new Color(.12f, .06f, .2f, 1))); heads[i].style.position = Position.Absolute; heads[i].usageHints = UsageHints.DynamicTransform; } heads[4].Middle().style.width = 400; over.Add(share = Kit.Text("", 27, Kit.Cream, true, 1.5f, new Color(.1f, .2f, .15f, 1)).Middle()); share.style.position = Position.Absolute; share.style.width = 94;
            RegisterCallback<PointerDownEvent>(Down); RegisterCallback<PointerMoveEvent>(Drag); RegisterCallback<PointerUpEvent>(Up); RegisterCallback<PointerLeaveEvent>(_ => hover = -1); RegisterCallback<PointerCancelEvent>(e => { if (e.pointerId == held) finger = dragging = false; }); RegisterCallback<WheelEvent>(e => { pan -= new Vector2(e.delta.x, e.delta.y) * 26; e.StopPropagation(); });
        }

        public void Enter(Game g) { this.g = g; for (int i = 0; i < (int)P.Count; i++) { fresh[i] = false; sew[i] = -1; born[i] = 1; pop[i] = default; pop[i].X = 1; lift[i] = flash[i] = 0; } grow = -1; size = g.S.size; Look(); }
        /// <summary>Reads again from the rules what every patch looks like.</summary>
        public void Look() { if (grow < 0) size = g.S.size; int own = 0, all = 0; for (int i = 0; i < (int)P.Count; i++) { can[i] = g.Ask((P)i); own += g.Level((P)i); all += Patches.All[i].Levels; } part = own / (float)all; share.Say(Mathf.FloorToInt(part * 100) + "%"); } float part;
        public void Seen(P p) => fresh[(int)p] = false;

        // ---- where everything is on the screen -----------------------------------------------------------

        Rect inner; int size = 1; float rings, zoom = 1, shown = 9999; Vector2 from, pan, panTo; bool snap = true; float gust, sway = 1; float unroll = -1, dir = 1, sheen = -1; bool touch;
        Rect Outer { get { float m = Pad + rings * Ring + Hem; return new Rect(inner.x - m, inner.y - m, inner.width + m * 2, inner.height + m * 2); } }
        public bool Rolling => unroll >= 0;

        void Aim(float dt)
        {
            touch = Controls.Now == Controls.Kind.Touch; var want = Inner(size); float ringWant = size - 1; if (grow >= 0) { float k = Ease.InOut(grow / .6f); want = new Rect(0, 0, Mathf.Lerp(growFrom.width, want.width, k), Mathf.Lerp(growFrom.height, want.height, k)); ringWant = size - 2 + k; } inner = want; rings = ringWant; var o = Outer; const float top = 46, rim = 12;
            float fit = Mathf.Min(Free.width / (o.width + 30), (Free.height - top - rim) / o.height, 1.62f), z = Mathf.Max(fit, touch ? .88f : .74f); if (snap) zoom = z; else zoom = Mathf.Lerp(zoom, z, Ease.Towards(7, dt)); float w = o.width * zoom, h = o.height * zoom;
            float room = Mathf.Max(0, (w - Free.width + 40) / 2), drop = Mathf.Max(0, h + top + rim - Free.height); if (finger && dragging) panTo = pan; else { if (!dragging) panTo = new Vector2(Mathf.Clamp(panTo.x, -room, room), Mathf.Clamp(panTo.y, -drop, 0)); pan = Vector2.Lerp(pan, new Vector2(Mathf.Clamp(panTo.x, -room, room), Mathf.Clamp(panTo.y, -drop, 0)), snap ? 1 : Ease.Towards(10, dt)); }
            from = new Vector2(Free.x + Free.width / 2 - (o.x + o.width / 2) * zoom + pan.x, Free.y + top + Mathf.Max(0, Free.height - top - rim - h) * .36f - o.y * zoom + pan.y); snap = false;
        }
        /// <summary>Moves the quilt so that the chosen patch can be seen.</summary>
        void Follow() { var m = from + mids[(int)Sel] * zoom; float r = (Half(Sel) + 26) * zoom; if (m.x - r < Free.x) panTo.x = pan.x + Free.x - m.x + r; else if (m.x + r > Free.xMax) panTo.x = pan.x - (m.x + r - Free.xMax); else panTo.x = pan.x; if (m.y - r < Free.y + 30) panTo.y = pan.y + Free.y + 30 - m.y + r; else if (m.y + r > Free.yMax) panTo.y = pan.y - (m.y + r - Free.yMax); else panTo.y = pan.y; }

        float light;
        /// <summary>From the cloth to the screen: hanging, swaying, and not yet unrolled below the roll. Also leaves behind how much light falls there.</summary>
        Vector2 Put(float x, float y)
        {
            if (y > shown) y = shown; float k = Mathf.Clamp01((y + 60) * .0016f) * sway, a = x * .0056f + y * .0047f - clock * 1.15f, b = y * .0081f - x * .0023f + clock * .83f; light = .955f + .045f * Mathf.Cos(a) * (.4f + k); return new Vector2(from.x + (x + Mathf.Sin(b) * 3.4f * k) * zoom, from.y + (y + Mathf.Sin(a) * 2.9f * k) * zoom);
        }
        public Vector2 Where(P p) => Put(mids[(int)p].x, mids[(int)p].y);

        // ---- opening, closing, growing, sewing -----------------------------------------------------------

        float grow = -1; Rect growFrom; int ticks; float calm; int streak;
        public void Open() { finger = dragging = false; size = g.S.size; grow = -1; snap = true; Look(); panTo = pan = Vector2.zero; Aim(0); Follow(); snap = true; Aim(0); unroll = 0; dir = 1; shown = -9999; gust = 0; sheen = -1; for (int i = 0; i < grains.Length; i++) grains[i].Left = 0; for (int i = 0; i < sew.Length; i++) { sew[i] = -1; born[i] = 1; pop[i].X = 1; pop[i].V = 0; } }
        public void Roll() { if (unroll < 0) unroll = 1; dir = -1; if (grow >= 0) { grow = -1; born.AsSpan().Fill(1); } }

        /// <summary>The thread goes round a patch. first: the cloth itself is new.</summary>
        public void Stitch(P p, Vector2 purse, string coin, int price)
        {
            int i = (int)p; sew[i] = 0; firstSewn[i] = g.Level(p) == 1; streak = calm > 0 ? Mathf.Min(streak + 1, 14) : 0; calm = 2.2f; ui.App.Sound.Play("patch_sew", .75f, .92f * Mathf.Pow(1.0595f, streak), 0); pop[i].V -= 3.2f; gust = Mathf.Min(1.6f, gust + .5f); fresh[i] = false; Look();
            int n = Mathf.Clamp(price, 1, 7); var t = Loom.Icon(coin); for (int c = 0; c < n; c++) Pay(purse + Rand(16), p, t, c * .045f);
        }
        readonly bool[] firstSewn = new bool[(int)P.Count];
        /// <summary>The next border runs round. The rules have grown already.</summary>
        public void Grow() { growFrom = Inner(size); size = g.S.size; grow = 0; ticks = 0; gust = 1.2f; panTo = Vector2.zero; foreach (var p in Patches.All) if (p.Size[0] == size || size == 2 && p.Square != Square.Mitts || p.Square == Square.Masterworks && size == Game.MaxSize) { born[(int)p.Id] = -1; if (p.Size[0] == size) fresh[(int)p.Id] = true; } Look(); ui.App.Sound.Play("quilt_open", .7f, 1.1f); }
        const float RunFrom = .45f, RunFor = 1.5f, PopFrom = 1.75f;

        void Grow(float dt)
        {
            float before = grow; grow += dt; float k = Mathf.Clamp01((grow - RunFrom) / RunFor); int t = (int)(k * 14); if (t > ticks && k < 1) { ticks = t; ui.App.Sound.Play("tick", .5f, .8f + t * .06f, 0); }
            if (k > 0 && k < 1) { var head = RingAt(Ease.InOut(k), out _); for (int n = 0; n < 2; n++) Grain(head + Rand(10), Rand(90), QuiltArt.Star, n == 0 ? Kit.Honey : Color.white, 16, .6f); }
            if (before < RunFrom + RunFor && grow >= RunFrom + RunFor) { ui.App.Sound.Play("rank_up", .8f); sheen = 0; gust = 1.6f; var o = Outer; for (int n = 0; n < 40; n++) { float a = UnityEngine.Random.value; Grain(Put(o.x + o.width * UnityEngine.Random.value, UnityEngine.Random.value < .5f ? o.y : o.yMax), Rand(160), QuiltArt.Star, n % 3 == 0 ? Kit.Rose : Kit.Honey, 22, .9f); } }
            int m = 0; foreach (var p in Patches.All) { int i = (int)p.Id; if (born[i] >= 0) continue; float at = PopFrom + m++ * .045f; if (grow > at) { born[i] = 0; ui.App.Sound.Play(fresh[i] ? "tile" : "tick", fresh[i] ? .5f : .2f, 1 + (m % 9) * .07f, 0); if (fresh[i]) for (int n = 0; n < 7; n++) Grain(Where(p.Id) + Rand(30), Rand(120), QuiltArt.Star, Kit.Cream, 18, .6f); } }
            if (m == 0 && grow > PopFrom + .3f) { grow = -1; Grew?.Invoke(); }
        }

        public void Tick(float dt)
        {
            clock += dt; calm -= dt; Aim(dt); var o = Outer; gust = Mathf.Lerp(gust, 0, Ease.Towards(2.2f, dt)); sway = ui.LessMotion ? 0 : 1 + gust * 2.2f; if (grow >= 0) Grow(dt); if (sheen >= 0) { sheen += dt / 1.1f; if (sheen > 1) sheen = -1; }
            if (unroll >= 0) { unroll += dt * dir / (dir > 0 ? ui.LessMotion ? .2f : .58f : .30f); if (dir > 0 && unroll >= 1) { unroll = -1; shown = 9999; gust = 1.5f; sheen = 0; } else if (dir < 0 && unroll <= 0) { unroll = 0; shown = o.y; } else shown = o.y + o.height * (dir > 0 ? Ease.OutCubic(unroll) * .35f + Ease.InOut(unroll) * .65f : Ease.InOut(unroll)); } else shown = 9999;
            for (int i = 0; i < (int)P.Count; i++)
            {
                if (born[i] >= 0 && born[i] < 1) born[i] = Mathf.Min(1, born[i] + dt / .34f); lift[i] = Mathf.MoveTowards(lift[i], Marked && (int)Sel == i ? 1 : hover == i ? .5f : 0, dt * 8); pop[i].Tick(1, 260, 13, dt); flash[i] = Mathf.Max(0, flash[i] - dt / .42f); if (sew[i] < 0) continue; float before = sew[i]; sew[i] += dt / .72f; var head = SeamAt((P)i, SewK(i), out _); if (SewK(i) > 0) Grain(head + Rand(5), Rand(60), QuiltArt.Star, Kit.Honey, 14, .5f);
                if (sew[i] >= 1) { sew[i] = -1; flash[i] = 1; pop[i].V += 7f; ui.App.Sound.Play("button_get", .4f, 1.1f + streak * .03f, 0); for (int n = 0; n < 20; n++) { float a = n / 20f * 6.2832f; var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); Grain(Where((P)i) + d * Half((P)i) * zoom * .9f, d * UnityEngine.Random.Range(90f, 260f), QuiltArt.Star, n % 2 == 0 ? Kit.Honey : Kit.Light(QuiltArt.Tone((P)i), .5f), UnityEngine.Random.Range(18f, 38f), .8f); } Done?.Invoke((P)i); }
            }
            Labels(o); Dust(dt); MarkDirtyRepaint();
        }
        float SewK(int i) => Mathf.Clamp01((sew[i] - (firstSewn[i] ? .22f : .04f)) / (firstSewn[i] ? .74f : .92f));
        Vector2 SeamAt(P p, float k, out float turn) { float s = Half(p) / 50; var q = QuiltArt.Walk(k * QuiltArt.Round(43, 9), 43, 9, out turn) * s * Puffed((int)p) + mids[(int)p]; return Put(q.x, q.y); }
        float Puffed(int i) => pop[i].X * (1 + lift[i] * .07f) * (born[i] < 0 ? 0 : born[i] < 1 ? Ease.OutBack(born[i], 2.4f) : 1);

        // ---- words on the cloth ------------------------------------------------------------------------

        void Labels(Rect o)
        {
            over.style.scale = new Scale(new Vector3(zoom, zoom, 1)); over.style.translate = new Translate(from.x, from.y); void Set(Label l, float x, float y) { var q = (Put(x, y) - from) / zoom; l.style.translate = new Translate(q.x, q.y); }
            for (int i = 0; i < 5; i++) { var r = Panels[i]; bool on = r.yMax <= inner.yMax + 1 && r.xMax <= inner.xMax + 1 && r.y + 34 < shown; heads[i].Show(on); if (on) Set(heads[i], i == 4 ? 403 : r.x + 14, r.y + 4); } share.Show(Tall.xMax <= inner.xMax && Tall.yMax < shown); Set(share, Tall.x, Tall.yMax - 40);
            foreach (var p in Patches.All)
            {
                int i = (int)p.Id; bool seen = g.Visible(p.Id) && mids[i].y + 60 < shown && born[i] >= 1 && Inner(size).Contains(mids[i]), tag = seen && !fresh[i] && sew[i] < 0 && g.Level(p.Id) < p.Levels && can[i] is Game.Can.Yes or Game.Can.Poor; float h = Half(p.Id) * Puffed(i);
                if (tag && prices[i] == null) { over.Add(prices[i] = Kit.Text("", 25, Kit.Ink, true).Middle()); prices[i].style.position = Position.Absolute; prices[i].Size(80, 31); prices[i].usageHints = UsageHints.DynamicTransform; } if (prices[i] != null) prices[i].Show(tag);
                if (tag) { var l = prices[i]; int n = p.Price[g.Level(p.Id)]; if (tagged[i] != n) { tagged[i] = n; l.Say(n.ToString()); } l.style.color = can[i] == Game.Can.Yes ? Kit.Ink : new Color(.35f, .27f, .30f, .85f); float w = TagWide(n); Set(l, mids[i].x + h + 8 - (w - 30) / 2 - 43, mids[i].y - h - 10 - lift[i] * 3); }
                bool ribbon = seen && fresh[i]; if (ribbon && news[i] == null) { over.Add(news[i] = Kit.Text("new", 25, Color.white, true, 1, More.Hex("8c1f38")).Middle()); news[i].style.position = Position.Absolute; news[i].Size(74, 30); news[i].style.rotate = new Rotate(-5); news[i].usageHints = UsageHints.DynamicTransform; } if (news[i] != null) news[i].Show(ribbon); if (ribbon) Set(news[i], mids[i].x - 37, mids[i].y - h - 11);
            }
        }
        readonly int[] tagged = new int[(int)P.Count]; static float TagWide(int n) => 44 + (n >= 100 ? 45 : n >= 10 ? 31 : 17);

        // ---- pointer -----------------------------------------------------------------------------------

        bool finger, dragging; int held; Vector2 downAt, last; float tapAt; int tapOn = -1;
        int Hit(Vector2 at) { var q = (at - from) / zoom; foreach (var p in Patches.All) { var d = q - mids[(int)p.Id]; float h = Half(p.Id) + 3; if (Mathf.Abs(d.x) < h && Mathf.Abs(d.y) < h && Inner(size).Contains(mids[(int)p.Id])) return (int)p.Id; } return -1; }
        // only the first finger counts: with two the quilt would jump back and forth between them
        void Down(PointerDownEvent e) { if (finger && e.pointerId != held || e.button > 0) return; finger = true; held = e.pointerId; dragging = false; downAt = last = e.localPosition; this.CapturePointer(e.pointerId); }
        void Drag(PointerMoveEvent e) { var at = (Vector2)e.localPosition; if (!finger) { int h = e.pointerType == UnityEngine.UIElements.PointerType.mouse ? Hit(at) : -1; if (h != hover) { hover = h; if (h >= 0) ui.App.Sound.Play("ui_move", .22f); } return; } if (e.pointerId != held) return; if (!dragging && (at - downAt).magnitude > 14) { dragging = true; last = at; } if (dragging) { pan += at - last; last = at; } }
        void Up(PointerUpEvent e)
        {
            this.ReleasePointer(e.pointerId); if (!finger || e.pointerId != held) return; finger = false; if (dragging) { dragging = false; panTo = pan; return; } int h = Hit(e.localPosition); if (h < 0 || Busy || dir < 0) { tapOn = -1; return; } float now = Time.unscaledTime; bool again = tapOn == h && now - tapAt < .45f; tapOn = h; tapAt = now; if (again) Again?.Invoke((P)h); else { Choose((P)h); Pick?.Invoke((P)h); }
        }
        public void Choose(P p) { Sel = p; Marked = true; Follow(); }

        /// <summary>The nearest patch in a direction, or false if there is none.</summary>
        public bool Step(int dx, int dy)
        {
            var at = mids[(int)Sel]; int best = -1; float bd = 1e9f; foreach (var p in Patches.All) { if (p.Id == Sel || !Inner(size).Contains(mids[(int)p.Id])) continue; var d = mids[(int)p.Id] - at; float along = d.x * dx + d.y * dy, side = Mathf.Abs(d.x * dy) + Mathf.Abs(d.y * dx); if (along < 30 || side > along * 1.4f + 60 && dx != 0 || dx != 0 && side > 70) continue; float q = along + side * 1.7f; if (q < bd) { bd = q; best = (int)p.Id; } } if (best < 0) return false; Choose((P)best); return true;
        }

        // ---- drawing -----------------------------------------------------------------------------------

        static Color32 C(Color c, float k = 1, float a = 1) => new Color32((byte)Mathf.Min(255, c.r * k * 255), (byte)Mathf.Min(255, c.g * k * 255), (byte)Mathf.Min(255, c.b * k * 255), (byte)(c.a * a * 255));
        /// <summary>A piece of cloth as a net that follows the sway. uv: the part of the picture that covers it.</summary>
        void Sheet(Rect q, Rect uv, Color tint, int nx, int ny) { if (q.y >= shown || q.width <= 0 || q.height <= 0) return; loom.Net(nx + 1, ny + 1); for (int j = 0; j <= ny; j++) for (int i = 0; i <= nx; i++) { float s = i / (float)nx, t = j / (float)ny; var at = Put(q.x + q.width * s, q.y + q.height * t); loom.Dot(at, uv.x + uv.width * s, uv.y + uv.height * t, C(tint, light)); } }
        /// <summary>Something small on the cloth, in units, turned by so many degrees.</summary>
        void Pin(float x, float y, float w, float h, float degrees, Rect uv, Color tint, float a = 1) { if (y > shown) return; var at = Put(x, y); loom.Spin(at, w * zoom, h * zoom, degrees, uv, C(tint, 1, a)); }
        void Pic(string icon, float x, float y, float s, Color tint, int n = 2) { var t = Loom.Icon(icon); if (!t || y - s / 2 > shown) return; loom.With(t); Sheet(new Rect(x - s / 2, y - s / 2, s, s), new Rect(0, 1, 1, -1), tint, n, n); }

        void Draw(MeshGenerationContext c)
        {
            if (g == null || !QuiltArt.Sheet) return; loom.Start(c); var o = Outer; Rail(o); Ground(o); for (int part = 0; part < 3; part++) for (int i = 0; i < (int)P.Count; i++) if (lift[i] <= 0 && sew[i] < 0) One(i, part); for (int i = 0; i < (int)P.Count; i++) if (lift[i] > 0 && (int)Sel != i || sew[i] >= 0 && lift[i] <= 0) Whole(i); if (lift[(int)Sel] > 0) Whole((int)Sel); for (int part = 0; part < 4; part++) for (int i = 0; i < (int)P.Count; i++) Tags(i, part); Sweep(o); if (unroll >= 0) Rolled(o); loom.Cut();
        }

        void Rail(Rect o)
        {
            loom.With(QuiltArt.Sheet); float x0 = from.x + o.x * zoom, x1 = from.x + o.xMax * zoom, y = from.y + o.y * zoom - 24, ext = Mathf.Clamp((Free.width - o.width * zoom) / 2 - 8, 10, 34); var white = new Color32(255, 255, 255, 255); for (int s = -1; s <= 1; s += 2) loom.Spin(new Vector2(s < 0 ? x0 + 26 : x1 - 26, y / 2 - 40), y + 80, 7, 90, QuiltArt.Thread, C(More.Hex("d9b98a"), .85f));
            float w = x1 - x0 + ext * 2, piece = 230; int n = Mathf.Max(1, Mathf.RoundToInt(w / piece)); piece = w / n; for (int i = 0; i < n; i++) loom.Spin(new Vector2(x0 - ext + piece * (i + .5f), y), piece + .6f, 22, 0, QuiltArt.Wood, white); loom.Spin(new Vector2(x0 - ext, y), 38, 38, 0, QuiltArt.Knob, white); loom.Spin(new Vector2(x1 + ext, y), 38, 38, 0, QuiltArt.Knob, white);
            int loops = Mathf.Max(4, Mathf.RoundToInt(o.width / 190)); for (int i = 0; i <= loops; i++) { float x = Mathf.Lerp(x0 + 30, x1 - 30, i / (float)loops); loom.Spin(new Vector2(x, y + 5), 34, 46, 0, QuiltArt.Loop, C(i % 2 == 0 ? Kit.Honey : Kit.Red)); }
        }

        static readonly Color Green = More.Hex("2f6a4a"); static readonly Rect Flat = new Rect(QuiltArt.White.x, QuiltArt.White.y, 0, 0);
        void Ground(Rect o)
        {
            // a soft shadow on the winter behind it
            if (unroll < 0) { loom.With(QuiltArt.Sheet); Shadow(o.x + 8, o.yMax - 3, o.xMax + 3, o.yMax + 26, false); Shadow(o.xMax - 3, o.y + 12, o.xMax + 15, o.yMax + 3, true); }
            loom.With(QuiltArt.Plain); Sheet(o, new Rect(0, 0, o.width / 32, o.height / 32), Kit.Cream, 22, 14); Sheet(new Rect(inner.x - Pad, inner.y - Pad, inner.width + Pad * 2, inner.height + Pad * 2), new Rect(0, 0, inner.width / 32, inner.height / 32), More.Hex("f4dfb4"), 20, 12);
            loom.With(QuiltArt.Sheet); Soft(o, Kit.Cream, 22, 14); for (int i = 0; i < 4; i++) Soft(Trimmed(Panels[i]), Grounds[i], 12, 6); if (inner.height > 560) Soft(Trimmed(Panels[4]), More.Hex("8a2740"), 20, 4); Soft(Trimmed(Tall), Green, 2, 6); loom.With(QuiltArt.Plain);
            for (int i = 0; i < 4; i++) { var r = Trimmed(Panels[i]); Sheet(r, new Rect(0, 0, r.width / 32, r.height / 32), Grounds[i], 12, 6); } { var r = Trimmed(Tall); Sheet(r, new Rect(0, 0, r.width / 32, r.height / 32), Green, 2, 6); } if (inner.height > 560) { loom.With(QuiltArt.Velvet); var r = Trimmed(Panels[4]); Sheet(r, new Rect(0, 0, 1, r.height / Panels[4].height), Color.white, 20, 4); }
            for (int i = 0; i < size - 1; i++) { float m = Pad + (i + 1) * Ring, k = 1; if (grow >= 0 && i == size - 2) { k = Ease.InOut((grow - RunFrom) / RunFor); if (k <= 0) continue; } loom.With(QuiltArt.Trim[i % 6]); Border(new Rect(inner.x - m, inner.y - m, inner.width + m * 2, inner.height + m * 2), k); }
            loom.With(QuiltArt.Sheet); if (size > 1 && grow < 0) { float m = Hem + Ring / 2; for (int i = 0; i < 4; i++) Pin(i % 2 == 0 ? o.x + m : o.xMax - m, i < 2 ? o.y + m : o.yMax - m, 23, 23, i * 20, QuiltArt.Button, Kit.Honey); } Corners(); if (size > 1 && inner.width > 1200) Flower();
        }
        Rect Trimmed(Rect r) { float x = Mathf.Min(r.xMax, inner.xMax), y = Mathf.Min(r.yMax, inner.yMax); return new Rect(r.x, r.y, Mathf.Max(0, x - r.x), Mathf.Max(0, y - r.y)); }
        void Shadow(float x0, float y0, float x1, float y1, bool side) { Color a = new Color(.04f, .02f, .12f, .42f), b = new Color(.04f, .02f, .12f, 0); const int n = 10; loom.Net(side ? 2 : n + 1, side ? n + 1 : 2); for (int j = 0; j <= (side ? n : 1); j++) for (int i = 0; i <= (side ? 1 : n); i++) { int l = side ? j : i; loom.Dot(Put(Mathf.Lerp(x0, x1, side ? i : i / (float)n), Mathf.Lerp(y0, y1, side ? j / (float)n : j)), Flat.x, Flat.y, C((side ? i : j) == 0 && l > 0 && l < n ? a : b)); } }
        /// <summary>Cloth has no stairs in its edge: a hair of it fades out all round.</summary>
        void Soft(Rect r, Color tint, int nx, int ny)
        {
            if (r.width < 2 || r.height < 2 || r.y > shown) return; float f = 1.5f / zoom; for (int s = 0; s < 4; s++) { int n = s % 2 == 0 ? nx : ny; loom.Net(n + 1, 2); for (int j = 0; j < 2; j++) for (int i = 0; i <= n; i++) { float q = i / (float)n, e = j == 0 ? f : 0; var p = s == 0 ? new Vector2(r.x + r.width * q, r.y - e) : s == 1 ? new Vector2(r.xMax + e, r.y + r.height * q) : s == 2 ? new Vector2(r.xMax - r.width * q, r.yMax + e) : new Vector2(r.x - e, r.yMax - r.height * q); var at = Put(p.x, p.y); loom.Dot(at, Flat.x, Flat.y, C(tint, light * .95f, j == 0 ? 0 : 1)); } }
        }

        /// <summary>A printed border, clockwise from the top left corner; k: how much of it is sewn on.</summary>
        void Border(Rect r, float k)
        {
            float all = (r.width + r.height) * 2 - Ring * 4, left = all * Mathf.Clamp01(k), along = 0; for (int s = 0; s < 4 && left > .5f; s++)
            {
                bool flat = s % 2 == 0; float len = (flat ? r.width : r.height) - Ring, run = Mathf.Min(left, len); left -= run; int n = flat ? 20 : 12; loom.Net(n + 1, 2); for (int j = 0; j < 2; j++) for (int i = 0; i <= n; i++) { float q = run * i / n, e = j == 0 ? -1 : Ring + 1; var p = s == 0 ? new Vector2(r.x + q, r.y + e) : s == 1 ? new Vector2(r.xMax - e, r.y + q) : s == 2 ? new Vector2(r.xMax - q, r.yMax - e) : new Vector2(r.x + e, r.yMax - q); var at = Put(p.x, p.y); loom.Dot(at, (along + q) / 44, j == 0 ? 1 : 0, C(Color.white, light)); } along += len;
            }
        }
        Vector2 RingAt(float k, out float turn) { float m = Pad + (size - 1) * Ring - Ring / 2; var r = new Rect(inner.x - m, inner.y - m, inner.width + m * 2, inner.height + m * 2); float s = k * (r.width + r.height) * 2; if (s < r.width) { turn = 0; return Put(r.x + s, r.y); } s -= r.width; if (s < r.height) { turn = 90; return Put(r.xMax, r.y + s); } s -= r.height; if (s < r.width) { turn = 180; return Put(r.xMax - s, r.yMax); } turn = 270; return Put(r.x, r.yMax - s + r.width); }

        // two places have no patch: they get a picture in red thread
        void Corners() { loom.With(QuiltArt.Sheet); Corner(new Vector2(Panels[0].x + Pad + 4 * Pitch, Head + Pad + Pitch), QuiltArt.Mitten); if (inner.width > 1100 && inner.height > 500) Corner(new Vector2(Panels[3].x + Pad + 3 * Pitch, Panels[3].y + Head + Pad + Pitch), QuiltArt.House, size > 2 || grow < 0 ? 1 : Ease.OutBack((grow - PopFrom - 1.2f) / .34f)); }
        void Corner(Vector2 p, Rect uv, float k = 1) { p += Vector2.one * 50; float h = 50 * k; Sheet(new Rect(p.x - h * 1.3f, p.y - h * 1.3f + 3, h * 2.6f, h * 2.6f), QuiltArt.Shade, Color.white, 2, 2); Sheet(new Rect(p.x - h, p.y - h, h * 2, h * 2), uv, Color.white, 3, 3); }

        /// <summary>A flower in thread: it grows with the share of the quilt that is sewn on.</summary>
        void Flower()
        {
            loom.With(QuiltArt.Sheet); float x = Tall.x + 47, foot = Tall.yMax - 46, high = 168; int n = 22; Color chalk = new Color(.75f, .9f, .85f, .34f), green = More.Hex("a6dc5c"); Vector2 Stem(float t) => new Vector2(x + Mathf.Sin(t * 6.3f) * 9, foot - t * high); void Sew(Vector2 a, Vector2 b, bool on, Color col) { var d = b - a; Pin((a.x + b.x) / 2, (a.y + b.y) / 2, d.magnitude * 1.15f, on ? 8 : 5, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, QuiltArt.Dash, on ? col : chalk); }
            for (int i = 0; i < n; i++) { float t = i / (float)n; Sew(Stem(t), Stem(t + .62f / n), part > t * .86f && part > 0, green); }
            for (int l = 0; l < 4; l++) { float t = .16f + l * .18f; var a = Stem(t); int s = l % 2 == 0 ? 1 : -1; bool on = part > t * .86f + .02f; for (int e = 0; e < 2; e++) for (int i = 0; i < 3; i++) { Vector2 At(float q) => a + new Vector2(s * q * 30, -q * 15 + Mathf.Sin(q * Mathf.PI) * (e == 0 ? -9 : 7)); Sew(At(i / 3f + .03f), At(i / 3f + .26f), on, More.Hex("7cc650")); } }
            var top = Stem(1) + new Vector2(0, -6); float open = Mathf.Clamp01((part - .86f) / .14f); for (int i = 0; i < 12; i++) { float a = i / 12f * 6.2832f; var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); Sew(top + d * 13, top + d * 24, open * 12 > i || part >= 1, Kit.Honey); } Pin(top.x, top.y, 21, 21, 0, QuiltArt.Button, part >= 1 ? Kit.Orange : new Color(.6f, .75f, .62f, 1));
        }

        void Whole(int i) { for (int part = 0; part < 3; part++) One(i, part); }
        /// <summary>One patch: 0 the cloth, 1 the picture, 2 what is sewn on top. Going through all patches part by part saves changing pictures all the time.</summary>
        void One(int i, int part)
        {
            var p = Patches.All[i]; var m = mids[i]; if (!Inner(size).Contains(m) || born[i] < 0) return; int level = g.Level(p.Id); bool gold = p.Square == Square.Masterworks, guess = !g.Visible(p.Id) && level == 0; float s = Puffed(i), h = Half(p.Id) * s, u = Half(p.Id) / 50 * s, up = lift[i]; if (m.y - h > shown) return; var y = m.y - up * 3; int n = up > 0 || gold ? 4 : 3; bool coming = sew[i] >= 0 && firstSewn[i];
            void Cloth(Rect uv, float k, float a, float more = 1) { float w = h * k * more; Sheet(new Rect(m.x - w, y - w, w * 2, w * 2), uv, new Color(1, 1, 1, a), n, n); }
            if (part == 0)
            {
                loom.With(QuiltArt.Sheet); bool yes = can[i] == Game.Can.Yes && sew[i] < 0; float drop = 3 + 5 * up; Sheet(new Rect(m.x - h * 1.3f, y - h * 1.3f + drop, h * 2.6f, h * 2.6f), QuiltArt.Shade, new Color(1, 1, 1, level > 0 ? 1 : guess ? .35f : .7f), 2, 2);
                if (yes) { float b = .72f + .28f * Mathf.Sin(clock * 3.4f + i * .7f), w = h * 1.3f * (1.02f + .05f * b); Sheet(new Rect(m.x - w, y - w, w * 2, w * 2), QuiltArt.Glow, new Color(1, gold ? .9f : .84f, gold ? .5f : .36f, .62f + .38f * b), 2, 2); } if (up > 0 && Marked && (int)Sel == i) Cloth(QuiltArt.Frame, 1.3f, up);
                if (level == 0 || coming && sew[i] < .3f) Cloth(guess ? gold ? QuiltArt.GoldGuess : QuiltArt.Guess : gold ? QuiltArt.GoldLinen : QuiltArt.Linen, 1, 1); if (level > 0) { float k = coming ? Mathf.Clamp01(sew[i] / .24f) : 1; Cloth(QuiltArt.Of(p.Id), 1, k, coming ? Mathf.Lerp(1.5f, 1, Ease.InOut(k)) : 1); }
            }
            else if (guess) return; else if (part == 1) { if (level > 0 || coming) Pic(p.Icon, m.x, y - 3.5f * u, 63 * u, new Color(1, 1, 1, coming ? Mathf.Clamp01(sew[i] * 4 - .6f) : 1), 2); else Pic(p.Icon, m.x, y - 3 * u, 56 * u, can[i] == Game.Can.Locked ? new Color(.62f, .66f, .80f, .30f) : gold ? new Color(1, .96f, .86f, .66f) : new Color(.80f, .84f, 1, .50f)); }
            else { loom.With(QuiltArt.Sheet); if (gold && level > 0) Gleam(m.x, y, h, Mathf.Repeat(clock * .34f - i * .13f, 1.6f)); if (sew[i] >= 0) Trail(p.Id, SewK(i)); Buttons(p, level, m.x, y + 36.5f * u, u, coming); }
        }

        /// <summary>Price, needle and ribbon lie on top of all the cloth. Something new wears its ribbon where the price goes, until somebody has looked at it.</summary>
        void Tags(int i, int part)
        {
            var p = Patches.All[i]; var m = mids[i]; int level = g.Level(p.Id); if (sew[i] >= 0 || born[i] < 1 || !Inner(size).Contains(m) || !g.Visible(p.Id)) return; float h = Half(p.Id) * Puffed(i), y = m.y - lift[i] * 3 - h; if (y > shown) return; bool yes = can[i] == Game.Can.Yes && level < p.Levels;
            if (!fresh[i] && level < p.Levels && can[i] is Game.Can.Yes or Game.Can.Poor) Price(p, level, m.x + h + 8, y - 9, yes, part); if (part < 3) return; loom.With(QuiltArt.Sheet); if (yes) { float a = 48 * Mathf.Deg2Rad, bob = Mathf.Max(0, Mathf.Sin(clock * 2.6f + i * 1.3f)) * 3.5f; Pin(m.x + h + (fresh[i] ? -8 : 5 - TagWide(p.Price[level])) - Mathf.Cos(a) * bob, y + 3 - Mathf.Sin(a) * bob, 48, 9.5f, 48, QuiltArt.Needle, Color.white); } if (fresh[i]) Pin(m.x, y + 5, 78, 33, -5, QuiltArt.Ribbon, Color.white);
        }

        void Buttons(Patch p, int level, float x, float y, float u, bool coming)
        {
            int n = p.Levels; if (level >= n && !coming && sew[(int)p.Id] < 0) { Pin(x, y, 27 * u, 27 * u, Mathf.Sin(clock * 1.4f + x) * 5, QuiltArt.Rosette, Color.white); return; } float step = Mathf.Min(14.6f, 88f / n) * u, big = Mathf.Min(15.6f, 108f / n) * u; if (level > 0) Pin(x, y, (n * step + 5 * u) * 1.165f, 34 * u, 0, QuiltArt.Dash, new Color(.14f, .08f, .27f, .62f)); for (int i = 0; i < n; i++) { float at = x + (i - (n - 1) / 2f) * step; bool on = i < level, last = on && i == level - 1 && sew[(int)p.Id] >= 0; if (last && sew[(int)p.Id] < .7f) on = false; float s = last ? 1 + .9f * Ease.Hump((sew[(int)p.Id] - .7f) / .3f) : 1; if (on) Pin(at, y, big * s, big * s, i * 37, QuiltArt.Button, Kit.Honey); else Pin(at, y, big * 1.1f, big * 1.1f, i * 50, QuiltArt.Hole, level > 0 ? new Color(1, .93f, .80f, .62f) : new Color(.32f, .50f, .84f, .9f)); }
        }

        /// <summary>A swing tag with the price; x and y are its top right corner. Part 0 is the tag, 1 and 2 are the two kinds of coin.</summary>
        void Price(Patch p, int level, float x, float y, bool yes, int part)
        {
            float w = TagWide(p.Price[level]), cap = 18; if (part > 0) { if (part == 1 + (int)p.Coin) Pic(p.Coin == Coin.Seed ? "seed" : "button", x - w + 17, y + 14, 25, yes ? Color.white : new Color(.85f, .82f, .85f, .8f), 1); return; } var tint = yes ? new Color(1, .83f, .38f) : new Color(.90f, .83f, .74f, .92f); var t = QuiltArt.Tag; float cu = t.width * .3125f; loom.With(QuiltArt.Sheet); Sheet(new Rect(x - w, y, cap, 31), new Rect(t.x, t.y, cu, t.height), tint, 1, 1); Sheet(new Rect(x - w + cap, y, w - cap * 2, 31), new Rect(t.x + cu, t.y, t.width - cu * 2, t.height), tint, 1, 1); Sheet(new Rect(x - cap, y, cap, 31), new Rect(t.x + t.width - cu, t.y, cu, t.height), tint, 1, 1);
        }

        // gold thread glows behind the needle
        void Trail(P p, float k) { int n = QuiltArt.Stitches, till = Mathf.FloorToInt(k * n); float s = Half(p) / 50 * Puffed((int)p), fade = Mathf.Clamp01((1 - sew[(int)p]) * 8); for (int i = 0; i < till; i++) { var q = QuiltArt.Walk((i + .5f) / n * QuiltArt.Round(43, 9), 43, 9, out float turn) * s + mids[(int)p]; float hot = Mathf.Clamp01(1 - (till - i) / 9f); Pin(q.x, q.y, 13 * s, 8.4f * s, turn, QuiltArt.Dash, Color.Lerp(More.Hex("ffb52e"), Color.white, hot), fade); } }
        /// <summary>A band of light that slides over gold.</summary>
        void Gleam(float x, float y, float h, float k) { if (k > 1) return; float b = h - 5, at = Mathf.Lerp(-b * 2, b * 2, k); for (int j = 0; j < 2; j++) { loom.Net(2, 2); for (int r = 0; r < 2; r++) for (int i = 0; i < 2; i++) { float q = Mathf.Clamp(at + (j + i - 1) * 16 + (r == 0 ? 16 : -16), -b, b); loom.Dot(Put(x + q, y + (r == 0 ? -b : b)), Flat.x, Flat.y, new Color32(255, 255, 255, (byte)(j + i == 1 ? 120 : 0))); } } }
        void Sweep(Rect o) { if (sheen < 0 || unroll >= 0) return; loom.With(QuiltArt.Sheet); float at = Mathf.Lerp(-300, o.width + 500, sheen); for (int j = 0; j < 2; j++) { loom.Net(2, 9); for (int r = 0; r < 9; r++) for (int i = 0; i < 2; i++) { float q = Mathf.Clamp(at + (j + i - 1) * 120 - r * 26, 0, o.width); loom.Dot(Put(o.x + q, o.y + o.height * r / 8), Flat.x, Flat.y, new Color32(255, 250, 225, (byte)(j + i == 1 ? 62 : 0))); } } }

        /// <summary>What is still rolled up.</summary>
        void Rolled(Rect o)
        {
            float left = Mathf.Clamp01((o.yMax - shown) / o.height), r = (9 + 34 * Mathf.Sqrt(left)), y = Mathf.Min(shown, o.yMax); loom.With(QuiltArt.Sheet); { var keep = shown; shown = 9999; Shadow(o.x, y + r * .6f, o.xMax, y + r * .6f + 34, false); shown = keep; }
            loom.With(QuiltArt.Back); const int rows = 9; float turn = (o.yMax - y) / 88; loom.Net(2, rows); for (int j = 0; j < rows; j++) { float a = j / (rows - 1f) * Mathf.PI, k = .62f + .42f * Mathf.Sin(Mathf.Clamp01(a / Mathf.PI * 1.15f) * Mathf.PI * .85f + .25f) - .18f * j / rows; for (int i = 0; i < 2; i++) { var at = from + new Vector2(i == 0 ? o.x - 4 : o.xMax + 4, y - Mathf.Cos(a) * r) * zoom; loom.Dot(at, i * (o.width + 8) / 40, a * r / 40 + turn * 2.2f, C(Color.white, Mathf.Min(1, k))); } }
            loom.With(QuiltArt.Sheet); for (int i = 0; i < 2; i++) loom.Spin(from + new Vector2(i == 0 ? o.x - 4 : o.xMax + 4, y) * zoom, r * 2.06f * zoom, r * 2.06f * zoom, (i == 0 ? -1 : 1) * turn * 400, QuiltArt.Curl, new Color32(255, 255, 255, 255));
        }

        // ---- dust: glints, coins on their way, the needle ------------------------------------------------

        struct Bit_ { public Vector2 At, V; public float Left, Full, Size, Spin; public Rect Look; public Color Tint; } struct Coin_ { public Vector2 A, B; public P To; public float T; public Texture2D Look; } readonly Bit_[] grains = new Bit_[220]; int nextGrain; readonly List<Coin_> coins = new List<Coin_>(); bool dusty;
        static Vector2 Rand(float r) => UnityEngine.Random.insideUnitCircle * r;
        public void Grain(Vector2 at, Vector2 v, Rect look, Color tint, float size, float seconds) { if (ui.LessMotion && UnityEngine.Random.value < .6f) return; grains[nextGrain] = new Bit_ { At = at, V = v, Left = seconds, Full = seconds, Size = size, Spin = UnityEngine.Random.Range(0f, 360f), Look = look, Tint = tint }; nextGrain = (nextGrain + 1) % grains.Length; }
        void Pay(Vector2 from, P to, Texture2D look, float wait) { if (look) coins.Add(new Coin_ { A = from, B = Rand(90) + new Vector2(0, -60), To = to, T = -wait / .42f, Look = look }); }

        void Dust(float dt)
        {
            bool any = false; for (int i = 0; i < grains.Length; i++) { ref var q = ref grains[i]; if (q.Left <= 0) continue; any = true; q.Left -= dt; q.V = q.V * (1 - 2.4f * dt) + new Vector2(0, 130) * dt; q.At += q.V * dt; q.Spin += 120 * dt; } for (int i = coins.Count - 1; i >= 0; i--) { var q = coins[i]; q.T += dt / .42f; coins[i] = q; any = true; if (q.T >= 1) { Grain(Where(q.To), Rand(90), QuiltArt.Star, Kit.Honey, 16, .4f); coins.RemoveAt(i); } } for (int i = 0; i < sew.Length; i++) any |= sew[i] >= 0 || flash[i] > 0; any |= grow >= 0; if (any || dusty) dust.MarkDirtyRepaint(); dusty = any;
        }

        void DrawDust(MeshGenerationContext c)
        {
            if (!dusty || !QuiltArt.Sheet) return; dustLoom.Start(c); dustLoom.With(QuiltArt.Sheet); for (int i = 0; i < grains.Length; i++) { ref var q = ref grains[i]; if (q.Left <= 0) continue; float k = q.Left / q.Full, s = q.Size * Mathf.Min(1, (1 - k) * 8) * Mathf.Sqrt(k); dustLoom.Spin(q.At, s, s, q.Spin, q.Look, C(q.Tint)); }
            for (int i = 0; i < flash.Length; i++) if (flash[i] > 0) { float s = Half((P)i) * 2.6f * zoom * (1.45f - .45f * flash[i] * flash[i]); dustLoom.Spin(Where((P)i), s, s, 0, QuiltArt.Glow, C(new Color(1, .86f, .45f), 1, flash[i] * .8f)); }
            for (int i = 0; i < sew.Length; i++) if (sew[i] >= 0 && SewK(i) > 0) { var at = SeamAt((P)i, SewK(i), out float turn); Sting(at, turn, zoom * 1.25f); } if (grow > RunFrom && grow < RunFrom + RunFor) { var at = RingAt(Ease.InOut((grow - RunFrom) / RunFor), out float turn); Sting(at, turn, 1.6f); }
            foreach (var q in coins) { if (q.T < 0) continue; dustLoom.With(q.Look); var to = Where(q.To); float k = Ease.InOut(q.T); var at = Vector2.Lerp(Vector2.Lerp(q.A, (q.A + to) / 2 + q.B, k), Vector2.Lerp((q.A + to) / 2 + q.B, to, k), k); dustLoom.Spin(at, 34 * (1 - .4f * k), 34 * (1 - .4f * k), k * 300, new Rect(0, 1, 1, -1), new Color32(255, 255, 255, 255)); } dustLoom.Cut();
        }
        // the needle dives in and out as it runs
        void Sting(Vector2 at, float turn, float z) { float a = (turn + Mathf.Sin(clock * 30) * 14) * Mathf.Deg2Rad; var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); dustLoom.With(QuiltArt.Sheet); dustLoom.Spin(at, 60 * z, 60 * z, 0, QuiltArt.Blob, new Color32(255, 214, 110, 150)); dustLoom.Spin(at + d * 26 * z, 64 * z, 11 * z, a * Mathf.Rad2Deg, QuiltArt.Needle, new Color32(255, 255, 255, 255)); }
    }
}
