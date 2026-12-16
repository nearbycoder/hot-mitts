using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using static HotMitts.Crayon;

namespace HotMitts
{
    /// <summary>Five birds in woollies sing a tune, the fattest one lowest. Sing it back: it grows by a note each time.</summary>
    public class BirdsOnAWire : Toy
    {
        public override string Name => "Birds on a Wire";
        public override string Rule => Controls.Now switch { Controls.Kind.Touch => "Listen first. Then <color=#FFD36B>tap the birds</color> in the same order.", Controls.Kind.Pad => "Listen first. Then sing it back: pick a bird with the stick, <color=#FFD36B>A</color> lets it sing.", _ => "Listen first. Then sing it back: <color=#FFD36B>click the birds</color> or press <color=#FFD36B>1 to 5</color>." };
        enum Now { Rest, Sing, Yours, Wrong, Right, Done }
        const int Birds = 5; const float Gap = 127, First = 126, SongY = 30; static readonly Color[] Coat = { More.Hex("8a63dc"), More.Hex("3fa3f0"), More.Hex("36c48a"), More.Hex("ffbf3d"), More.Hex("ff5f72") }; static readonly float[] Fat = { 47, 41, 37, 32, 26 }, Tall = { 46, 43, 48, 34, 28 };
        static readonly int[] Keys = { (int)UnityEngine.InputSystem.Key.Digit1, (int)UnityEngine.InputSystem.Key.Numpad1 };
        struct Bird { public Sheet Body, Tag; public VisualElement Halo; public float Sing, Wiggle, Look, Blink; public Spring Dip; public int Face; }
        readonly Bird[] birds = new Bird[Birds]; readonly int[] tune = new int[6]; readonly float[] heard = new float[6]; Sheet wire, song, arrow; Label say; Now now; int round, at, chosen = 2, missed, oops = -1, hover = -1; float t, idle, arrowX; Rnd chance = new Rnd(3);

        int Long => 3 + Hard + round; float Beat => (Hard > 0 ? .42f : .48f) + Mathf.Min(missed, 3) * .06f;
        /// <summary>For the robot: the bird whose turn it is, or -1 while the birds are singing themselves.</summary>
        public int Want => now == Now.Yours ? tune[at] : -1; public int Chosen => chosen; public int Count => at;

        protected override void Build()
        {
            // a tune wanders up and down; a note is sung twice in a row at most, and the first three are all different
            for (int i = 0; i < tune.Length; i++) { do { tune[i] = i == 0 ? Rnd.Range(0, Birds) : Mathf.Clamp(tune[i - 1] + Rnd.Range(-3, 4), 0, Birds - 1); } while (i > 0 && tune[i] == tune[i - 1] && (i < 3 || tune[i - 1] == tune[i - 2]) || i == 2 && tune[2] == tune[0]); }
            Add(new Sheet(Dusk)); for (int i = 0; i < Birds; i++) Add(birds[i].Halo = Glow(First + i * Gap, 232, 105, Coat[i])); Add(Grain(.7f)); Add(new Sheet(Paper)); Add(song = new Sheet(Song)); say = Kit.Text("", 27, Color.white, true, 1.6f).Middle(); say.At(W * .5f - 160, 124).style.width = 320; Add(say); Add(wire = new Sheet(Wire));
            for (int i = 0; i < Birds; i++) { int c = i; birds[i].Blink = chance.Range(.5f, 3f); birds[i].Face = -1; Add(birds[i].Tag = new Sheet(p => Label(p, c), 60, 84).Pivot(30, 0)); var n = Kit.Text(Numbers[i], 25, Color.white, true, 1.5f, Kit.Dark(Coat[i], .5f)).Middle(); n.At(0, 37).style.width = 60; birds[i].Tag.Add(n); Add(birds[i].Body = new Sheet(p => Draw(p, c), 140, 170).Pivot(70, 140)); }
            Add(arrow = new Sheet(p => { for (int i = 0; i < 2; i++) { p.fillColor = p.strokeColor = i == 0 ? Kit.Ink : Kit.Honey; p.lineWidth = i == 0 ? 16 : 7; p.lineJoin = LineJoin.Round; p.BeginPath(); p.MoveTo(new Vector2(24, 12)); p.LineTo(new Vector2(37, 31)); p.LineTo(new Vector2(11, 31)); p.ClosePath(); p.Fill(); p.Stroke(); } }, 48, 48).Pivot(24, 24)); arrowX = First + chosen * Gap; now = Now.Rest; t = .8f;
        }
        static readonly string[] Numbers = { "1", "2", "3", "4", "5" };

        // ---- the song ----------------------------------------------------------------------------------

        void Sing(int i, float loud) { ref var b = ref birds[i]; b.Sing = 1; b.Dip.V += 190 - i * 22; App.Me.Sound.Play(Notes[i], loud, 1, 0); var p = new Vector2(First + i * Gap, WireY(i) - Tall[i] * 2); Sparks.Throw(Sparks.Kind.Note, p + new Vector2(chance.Range(-8f, 8f), -4), new Vector2(chance.Range(-26f, 26f), -125), 1.1f, 17, Kit.Light(Coat[i], .25f)); }
        static readonly string[] Notes = { "bird_0", "bird_1", "bird_2", "bird_3", "bird_4" };
        void Start(Now next, float wait) { now = next; t = wait; }

        protected override void Play(float dt)
        {
            t -= dt; if (Step.x != 0 && !Finger) { int to = Mathf.Clamp(chosen + Step.x, 0, Birds - 1); if (to != chosen) { chosen = to; Noise("ui_move", .3f); } }
            switch (now)
            {
                case Now.Rest: if (t <= 0) { at = 0; for (int i = 0; i < heard.Length; i++) heard[i] = 0; Start(Now.Sing, 0); } break;
                case Now.Sing: if (t > 0) break; if (at >= Long) { at = 0; idle = 0; Start(Now.Yours, 0); break; } heard[at] = 1; Sing(tune[at++], .6f); t = at == Long ? Beat * .7f : Beat; break;
                // no answer for a while: perhaps somebody was not listening
                case Now.Yours: idle += dt; if (idle > 9) { idle = 0; Start(Now.Rest, .2f); } break;
                case Now.Wrong: if (t <= 0) { oops = -1; Start(Now.Rest, .15f); } break;
                case Now.Right: if (t <= 0) { round++; missed = 0; Start(Now.Rest, .1f); } break;
                case Now.Done: if (t <= 0) { for (int i = 0; i < Birds; i++) Sparks.Throw(Sparks.Kind.Heart, new Vector2(First + i * Gap, 170), new Vector2(0, -90), 1.4f, 14, Coat[i]); Win(); } break;
            }
            if (KeyPressed) Pick(chosen); var k = Keyboard.current; if (k != null) for (int i = 0; i < Birds; i++) if (k[(Key)(Keys[0] + i)].wasPressedThisFrame || k[(Key)(Keys[1] + i)].wasPressedThisFrame) { chosen = i; Pick(i); }
        }
        protected override void Down(Vector2 p, int button) { int i = Under(p); if (i >= 0) { chosen = i; Pick(i); } else if (p.y < 120 && now == Now.Yours) { idle = 0; Start(Now.Rest, 0); } }
        protected override void Over(Vector2 p) => hover = Under(p);
        int Under(Vector2 p) { int i = Mathf.FloorToInt((p.x - First) / Gap + .5f); return p.y < 125 || p.y > 440 || i < 0 || i >= Birds ? -1 : i; }

        void Pick(int i)
        {
            if (now != Now.Yours) { birds[i].Wiggle = 1; return; } idle = 0;
            if (tune[at] != i) { missed++; oops = i; birds[i].Wiggle = 1; Noise("bad", .4f); Start(Now.Wrong, 1.05f); at = 0; return; }
            heard[at++] = 1; Sing(i, .75f); Progress((round + (float)at / Long) / 3); if (at < Long) return; Noise("good", .4f); if (round < 2) Start(Now.Right, .75f); else Start(Now.Done, .5f);
        }

        // ---- moving ------------------------------------------------------------------------------------

        static float Rest(int i) { float k = (First + i * Gap) / W * 2 - 1; return 300 - 22 * k * k; }
        float WireY(int i) => Rest(i) + birds[i].Dip.X;

        protected override void Live(float dt)
        {
            for (int i = 0; i < Birds; i++)
            {
                ref var b = ref birds[i]; b.Dip.Tick(0, 260, 13, dt); b.Sing = Mathf.Max(0, b.Sing - dt * 2.6f); b.Wiggle = Mathf.Max(0, b.Wiggle - dt * 1.6f); b.Blink -= dt; if (b.Blink < -.13f) b.Blink = chance.Range(1.5f, 4.5f);
                // they look at whoever sings; after a wrong note all stare at you, and the one who sang it looks the other way
                float aim = 0; if (now == Now.Wrong) aim = i == oops ? 1 : 0; else { float most = 0; for (int j = 0; j < Birds; j++) if (birds[j].Sing > most && j != i) { most = birds[j].Sing; aim = Mathf.Sign(j - i) * .9f; } } b.Look = Mathf.Lerp(b.Look, aim, Ease.Towards(12, dt));
                float party = now == Now.Done || now == Now.Right ? Mathf.Max(0, Mathf.Sin(Clock * 13 - i * .9f)) : 0, s = Ease.Hump(1 - b.Sing), lift = (Mathf.Sin((1 - b.Sing) * 2.6f) * b.Sing * 30 + party * 16) * (Sway * .7f + .3f), breathe = Mathf.Sin(Clock * 2.1f + i) * .015f, x = First + i * Gap, y = WireY(i), lit = hover == i && !ByFinger || !ByHand && chosen == i ? 1 : 0;
                b.Body.Pose(x - 70, y - 140 - lift, 1 - s * .10f + breathe + lit * .03f, 1 + s * .16f - breathe + lit * .03f, Mathf.Sin(b.Wiggle * 22) * b.Wiggle * 11 * Sway + Mathf.Sin(Clock * 1.7f + i * 2) * 1.4f * Sway); b.Halo.style.opacity = Mathf.Clamp01(b.Sing * 1.5f + party * .5f) * .95f + lit * .22f; b.Tag.Pose(x - 30, y - 2, 1 + lit * .12f, 1 + lit * .12f, Mathf.Sin(Clock * 1.9f + i * 1.3f) * 3 * Sway + b.Dip.X * .5f);
                int face = (b.Sing > .35f || party > .3f ? 1 : 0) | (b.Blink < 0 ? 2 : 0) | (now == Now.Wrong ? 4 : 0) | Mathf.RoundToInt((b.Look + 1) * 6) << 4 | (now is Now.Done or Now.Right ? 8 : 0); if (face != b.Face) { b.Face = face; b.Body.MarkDirtyRepaint(); }
            }
            wire.MarkDirtyRepaint(); song.MarkDirtyRepaint(); arrow.style.opacity = ByHand ? 0 : now == Now.Yours ? 1 : .35f; arrowX = Mathf.Lerp(arrowX, First + chosen * Gap, Ease.Towards(22, dt)); arrow.Pose(arrowX - 24, WireY(chosen) + 88 + Mathf.Sin(Clock * 6) * 4 * Sway);
            for (int i = 0; i < heard.Length; i++) { bool keep = now is Now.Right or Now.Done || now == Now.Yours && i < at || now == Now.Sing && i == at - 1, help = now == Now.Yours && missed >= 2; heard[i] = Mathf.MoveTowards(heard[i], keep ? 1 : help ? .45f : 0, dt * (keep ? 9 : 2.2f)); }
            say.Say(now switch { Now.Rest or Now.Sing => "Listen", Now.Yours => missed > 0 && at == 0 ? "Try again" : "Your turn", Now.Wrong => "Hm", Now.Right => round == 0 ? "Lovely. One more note" : "And one last note", _ => "Bravo" }); say.style.color = now == Now.Yours ? Kit.Honey : Color.white;
        }

        // ---- pictures ----------------------------------------------------------------------------------

        static void Dusk(Painter2D p)
        {
            Sky(p, More.Hex("2a2a6e"), More.Hex("9a5c9c")); Rnd r = new Rnd(12); for (int i = 0; i < 34; i++) Disc(p, r.Range(0f, W), r.Range(0f, 230f), r.Range(1f, 2.6f), new Color(1, 1, 1, r.Range(.25f, .8f)));
            Disc(p, 672, 92, 62, new Color(1, .95f, .8f, .07f)); Disc(p, 672, 92, 48, new Color(1, .95f, .8f, .10f)); Disc(p, 672, 92, 35, More.Hex("ffeec4")); Disc(p, 660, 82, 7, More.Hex("f2d9a6")); Disc(p, 686, 104, 5, More.Hex("f2d9a6")); Disc(p, 680, 78, 3.5f, More.Hex("f2d9a6"));
            Hill(p, 380, 34, .9f, More.Hex("6a4c97")); Hill(p, 414, 26, 2.6f, More.Hex("8e73bd")); for (int i = 0; i < 9; i++) { float x = 40 + i * 88 + (i * 37 % 30), y = 428 + i * 13 % 12, h = 34 + i * 17 % 22; Tree(p, x, y, h); } House(p, 196, 432, Kit.Red); House(p, 560, 436, Kit.Teal); Hill(p, 446, 14, 4.4f, More.Hex("e7ddff")); Hill(p, 458, 10, 1.2f, Color.white);
        }
        static void Hill(Painter2D p, float y, float h, float from, Color c) { p.fillColor = c; p.BeginPath(); p.MoveTo(new Vector2(0, H)); for (int i = 0; i <= 24; i++) { float x = i * W / 24; p.LineTo(new Vector2(x, y - h * Mathf.Sin(from + x * .011f) - h * .4f * Mathf.Sin(from * 2 + x * .027f))); } p.LineTo(new Vector2(W, H)); p.ClosePath(); p.Fill(); }
        static void Tree(Painter2D p, float x, float y, float h) { var c = More.Hex("4b3f86"); for (int i = 0; i < 3; i++) { float b = y - i * h * .42f, w = h * (.62f - i * .14f); p.fillColor = Kit.Light(c, i * .08f); p.BeginPath(); p.MoveTo(new Vector2(x - w, b)); p.LineTo(new Vector2(x, b - h * .8f)); p.LineTo(new Vector2(x + w, b)); p.ClosePath(); p.Fill(); } }
        static void House(Painter2D p, float x, float y, Color c) { c = Color.Lerp(c, More.Hex("5a3f86"), .45f); Box(p, x - 30, y - 34, 60, 40, 4, Kit.Dark(c, .2f)); Box(p, x + 8, y - 66, 10, 24, 2, Kit.Dark(c, .4f)); p.fillColor = Color.white; p.BeginPath(); p.MoveTo(new Vector2(x - 40, y - 32)); p.LineTo(new Vector2(x, y - 66)); p.LineTo(new Vector2(x + 40, y - 32)); p.ClosePath(); p.Fill(); Box(p, x - 18, y - 24, 14, 15, 3, Kit.Honey); Box(p, x + 5, y - 24, 14, 15, 3, Kit.Honey); }

        // the sheet of music, pinned up at the top
        static void Paper(Painter2D p) { float x = 176, w = 408; Box(p, x - 2, SongY + 4, w + 4, 88, 14, new Color(.04f, .02f, .14f, .3f)); Box(p, x, SongY + 5, w, 82, 12, Kit.Dark(Kit.Linen, .3f)); Box(p, x, SongY, w, 82, 12, Kit.Cream); for (int i = 0; i < 5; i++) Line(p, x + 18, SongY + 17 + i * 12, x + w - 18, SongY + 17 + i * 12, 2, Alpha(Kit.Brown, .35f)); for (int s = 0; s < 2; s++) { float u = x + 10 + s * (w - 20); Disc(p, u, SongY + 11, 8, Kit.Dark(Kit.Red, .3f)); Disc(p, u, SongY + 9, 8, Kit.Red); Disc(p, u - 2.5f, SongY + 6.5f, 2.5f, Alpha(Color.white, .6f)); } Heart(p, x + 40, SongY + 41, 15, Kit.Rose); }

        void Song(Painter2D p)
        {
            int n = Long; float room = 300f / n; for (int i = 0; i < n; i++) { float x = 258 + room * (i + .5f), y = SongY + 65 - tune[i] * 12, k = heard[i]; if (k < 1) { bool next = now == Now.Yours && i == at; Arc(p, x, SongY + 41, next ? 9 + Mathf.Sin(Clock * 7) * 1.5f : 7, 0, 360, next ? 4 : 3, Alpha(next ? Kit.Orange : Kit.Brown, (next ? 1 : .45f) * (1 - k))); } if (k > 0) Note(p, x - 3, y, 14 * (.6f + .4f * k), Alpha(Kit.Dark(Coat[tune[i]], .12f), k)); }
        }

        void Wire(Painter2D p)
        {
            for (int s = 0; s < 2; s++) { float x = s == 0 ? 24 : W - 24; Box(p, x - 9, 206, 18, 280, 6, More.Hex("53336b")); Box(p, x - 9, 206, 7, 280, 3, More.Hex("6d4684")); Box(p, x - 25, 226, 50, 12, 5, More.Hex("6d4684")); Box(p, x - 26, 222, 52, 7, 3, Color.white); Disc(p, x, 204, 11, Color.white); Box(p, x - 6, 262, 12, 14, 4, Kit.Cream); }
            for (int pass = 0; pass < 2; pass++)
            {
                p.strokeColor = pass == 0 ? Alpha(Kit.Ink, .35f) : More.Hex("2a1f4d"); p.lineWidth = pass == 0 ? 5 : 6; p.lineCap = LineCap.Round; p.lineJoin = LineJoin.Round; float o = pass == 0 ? 5 : 0; p.BeginPath(); var a = new Vector2(24, 268 + o); p.MoveTo(a); for (int i = 0; i <= Birds; i++) { var b = i < Birds ? new Vector2(First + i * Gap, WireY(i) + o) : new Vector2(W - 24, 268 + o); if (i < Birds) { var c = i < Birds - 1 ? new Vector2(First + (i + 1) * Gap, WireY(i + 1) + o) : new Vector2(W - 24, 268 + o); p.QuadraticCurveTo(b, i < Birds - 1 ? (b + c) * .5f : Vector2.Lerp(b, c, .6f)); } else p.LineTo(b); } p.Stroke();
            }
            for (int i = 0; i < 16; i++) { float y = (Clock * (22 + i % 4 * 7) + i * 97) % 500, x = (i * 171 + Mathf.Sin(Clock * .6f + i) * 22 + Clock * 8) % (W + 20) - 10; Disc(p, x, y, 2 + i % 3, new Color(1, 1, 1, .5f)); }
        }

        // the number hangs on a thread from the wire
        static void Label(Painter2D p, int i) { Line(p, 30, 2, 30, 34, 3, Kit.Cream); Slab(p, 8, 30, 44, 42, 12, Coat[i], 5); Kit.Stitch(p, new Rect(12, 34, 36, 34), 9, Alpha(Color.white, .7f), 2, 5, 4); }

        // a bird sits on y = 140 in the middle of its own sheet of 140 x 170
        void Draw(Painter2D p, int i)
        {
            ref var b = ref birds[i]; float w = Fat[i], h = Tall[i], x = 70, cy = 140 - h - 2; bool open = (b.Face & 1) != 0, shut = (b.Face & 2) != 0, stare = (b.Face & 4) != 0, glad = (b.Face & 8) != 0; var c = Coat[i]; var dark = Kit.Dark(c, .3f); float look = b.Look, up = open ? 1 : 0;
            for (int k = -1; k <= 1; k++) Egg(p, x + k * 7, 148, 6, 15, k == 0 ? c : dark, k * -14); Egg(p, x, cy + 4, w + 1, h, dark); Egg(p, x, cy, w, h, c); Egg(p, x, cy + h * .36f, w * .68f, h * .58f, Kit.Light(c, .62f)); for (int k = 0; k < 3; k++) Bow(p, new Vector2(x - 9 + k * 9 - 4, cy + h * .50f + (k & 1) * 7), new Vector2(x - 9 + k * 9, cy + h * .50f + 6 + (k & 1) * 7), new Vector2(x - 9 + k * 9 + 4, cy + h * .50f + (k & 1) * 7), 2.4f, Alpha(dark, .55f));
            for (int s = -1; s <= 1; s += 2) { float turn = s * (open ? 62 : 14), wx = x + s * w * (open ? 1.08f : .93f), wy = cy + h * (open ? -.02f : .22f); Egg(p, wx, wy + 2, w * .27f, h * .50f, Kit.Dark(c, .42f), turn); Egg(p, wx, wy, w * .25f, h * .47f, Kit.Dark(c, .14f), turn); for (int k = -1; k <= 1; k++) Line(p, x + s * w * .30f + k * 5, 137, x + s * w * .30f + k * 6, 144, 4.5f, Kit.Orange); }
            float ey = cy - h * .24f, ex = w * .36f, r = Mathf.Lerp(5.5f, 8, (w - 26) / 21); for (int s = -1; s <= 1; s += 2) { float px = x + s * ex + look * 4; Egg(p, x + s * w * .60f + look * 3, ey + r * 2.1f, r * .95f, r * .6f, Alpha(i == 4 ? More.Hex("c93650") : Kit.Rose, stare && i == oops ? 1 : .75f)); if (glad) Glad(p, px, ey, r); else if (shut) Eye(p, px, ey, r, 0); else { Disc(p, px, ey, r * 1.55f, Color.white); Eye(p, px, ey, r, 1, new Vector2(look, stare ? i == oops ? -.8f : .15f : 0)); if (stare && i != oops) { p.fillColor = c; p.BeginPath(); p.Arc(new Vector2(px, ey), r * 1.75f, 180, 360); p.ClosePath(); p.Fill(); Line(p, px - r * 1.6f, ey, px + r * 1.6f, ey, 3.5f, dark); } } }
            Woolly(p, i, x, cy, w, h, look); float bx = x + look * 7, by = ey + r * 1.35f, bw = 6.5f + w * .12f, gape = up * (7 + w * .16f); if (open) { Egg(p, bx, by + gape * .55f, bw * .72f, gape * .72f + 3, Kit.Ink); Egg(p, bx, by + gape * .9f, bw * .42f, gape * .3f + 1, Kit.Red); Beak(p, bx, by + gape * 1.15f, bw * .72f, 7, Kit.Dark(Kit.Orange, .22f)); } Beak(p, bx, by, bw, 9 + w * .08f - up * 3, Kit.Orange);
        }
        static void Beak(Painter2D p, float x, float y, float w, float h, Color c) { p.fillColor = p.strokeColor = c; p.lineWidth = 4; p.lineJoin = LineJoin.Round; p.BeginPath(); p.MoveTo(new Vector2(x, y + h)); p.LineTo(new Vector2(x - w, y)); p.QuadraticCurveTo(new Vector2(x, y - h * .7f), new Vector2(x + w, y)); p.ClosePath(); p.Fill(); p.Stroke(); }

        // everybody has been given something knitted
        static void Woolly(Painter2D p, int i, float x, float cy, float w, float h, float look)
        {
            switch (i)
            {
                case 0: float n = cy + h * .46f; Bow(p, new Vector2(x - w * .86f, n - 4), new Vector2(x, n + 20), new Vector2(x + w * .86f, n - 4), 15, Kit.Dark(Kit.Orange, .28f)); Bow(p, new Vector2(x - w * .86f, n - 7), new Vector2(x, n + 17), new Vector2(x + w * .86f, n - 7), 14, Kit.Orange); Line(p, x + 17, n + 8, x + 20, n + 30, 13, Kit.Dark(Kit.Orange, .14f)); Seam(p, new Vector2(x + 14, n + 29), new Vector2(x + 27, n + 28), Kit.Cream, 3, 3, 3); for (int k = 0; k < 4; k++) Line(p, x - 30 + k * 13, n - 3 + (k is 1 or 2 ? 7 : 2), x - 28 + k * 13, n + 7 + (k is 1 or 2 ? 6 : 2), 4, Kit.Cream); Tuft(p, x, cy - h + 4, 11, Coat[0]); break;
                case 1: float top = cy - h * .38f; Arc(p, x, cy - h * .18f, w * .98f, 205, 335, 7, Kit.Plum); for (int s = -1; s <= 1; s += 2) { Disc(p, x + s * w * .95f, top + 8, 14, Kit.Dark(Kit.Red, .3f)); Disc(p, x + s * w * .95f, top + 6, 13.5f, Kit.Red); Disc(p, x + s * w * .95f - 3, top + 2, 4, Alpha(Color.white, .4f)); } break;
                case 2: p.fillColor = Kit.Red; p.BeginPath(); p.MoveTo(new Vector2(x - 27, cy - h * .52f)); p.BezierCurveTo(new Vector2(x - 24, cy - h * 1.35f), new Vector2(x + 24, cy - h * 1.35f), new Vector2(x + 27, cy - h * .52f)); p.ClosePath(); p.Fill(); for (int k = -1; k <= 1; k++) Line(p, x + k * 13, cy - h * .62f, x + k * 8, cy - h * .98f, 3, Kit.Dark(Kit.Red, .2f)); Box(p, x - 31, cy - h * .62f, 62, 12, 6, Kit.Dark(Kit.Cream, .2f)); Box(p, x - 31, cy - h * .65f, 62, 11.5f, 5.5f, Kit.Cream); Puff(p, x, cy - h * 1.18f, 10, Kit.Cream); break;
                case 3: for (int k = -1; k <= 1; k++) Egg(p, x + k * 8, cy - h - 4 + Mathf.Abs(k) * 4, 4.5f, 12, k == 0 ? Kit.Orange : Kit.Dark(Coat[3], .12f), k * 26); float b = cy + h * .42f; for (int s = -1; s <= 1; s += 2) { p.fillColor = p.strokeColor = Kit.Teal; p.lineWidth = 4; p.lineJoin = LineJoin.Round; p.BeginPath(); p.MoveTo(new Vector2(x, b)); p.LineTo(new Vector2(x + s * 15, b - 8)); p.LineTo(new Vector2(x + s * 15, b + 8)); p.ClosePath(); p.Fill(); p.Stroke(); } Disc(p, x, b, 5, Kit.Dark(Kit.Teal, .3f)); break;
                case 4: float q = cy + h * .56f; Bow(p, new Vector2(x - w * .9f, q - 3), new Vector2(x, q + 14), new Vector2(x + w * .9f, q - 3), 14, Kit.Dark(Kit.Sky, .25f)); Bow(p, new Vector2(x - w * .9f, q - 5), new Vector2(x, q + 12), new Vector2(x + w * .9f, q - 5), 13, Kit.Sky); Seam(p, new Vector2(x - 17, q + 1), new Vector2(x + 17, q + 1), Color.white, 2.6f, 5, 5); Tuft(p, x, cy - h + 3, 8, Coat[4]); break;
            }
        }
        static void Tuft(Painter2D p, float x, float y, float s, Color c) { for (int k = -1; k <= 1; k++) Bow(p, new Vector2(x, y), new Vector2(x + k * s * .4f, y - s), new Vector2(x + k * s, y - s * (k == 0 ? 1.5f : 1.1f)), s * .42f, Kit.Dark(c, .1f)); }
    }
}
