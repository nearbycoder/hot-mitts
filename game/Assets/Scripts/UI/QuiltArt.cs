using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace HotMitts
{
    /// <summary>
    /// The cloth shop: every fabric of the quilt is woven here by the program. One big picture (Sheet) holds a printed cloth for each patch, plain linen, buttons, needle and so on;
    /// a few small ones repeat (Plain, Trim). It is made in small steps while the game loads, so nobody has to wait for it.
    /// </summary>
    public static class QuiltArt
    {
        public const int W = 2048, H = 1024; const int C = 160, Edge = 3, Row = 12; const float U = 100f / (C - Edge * 2);   // one cell is 160 pixels wide; a patch is 100 units
        public static Texture2D Sheet, Plain, Back, Velvet; public static readonly Texture2D[] Trim = new Texture2D[6]; public static bool Ready { get; private set; }

        // where things are on the sheet, as (left, top, width, height) with the height going down
        public static Rect Cell(int i) => Px(i % Row * C + Edge, i / Row * C + Edge, C - Edge * 2, C - Edge * 2); static Rect Px(float x, float y, float w, float h) => new Rect(x / W, 1 - y / H, w / W, -h / H);
        public static Rect Of(P p) => Cell((int)p); public static readonly Rect Linen = Cell(44), Guess = Cell(45), GoldLinen = Cell(46), GoldGuess = Cell(47), Glow = Cell(48), Shade = Cell(49), Frame = Cell(50), Mitten = Cell(51), House = Cell(52);
        const int T = 5 * C + 4; public static readonly Rect Button = Px(4, T, 64, 64), Star = Px(72, T, 64, 64), Knob = Px(140, T, 64, 64), Dash = Px(208, T, 48, 24), Blob = Px(260, T, 64, 64), White = Px(332, T + 4, 4, 4), Tag = Px(344, T, 96, 48), Ribbon = Px(444, T, 120, 52), Needle = Px(568, T, 208, 36), Wood = Px(780, T, 256, 48), Loop = Px(1040, T, 56, 80), Curl = Px(1100, T, 96, 96), Hole = Px(1200, T, 64, 64), Rosette = Px(1268, T, 96, 96), Thread = Px(1368, T + 8, 64, 8);

        // ---- which cloth for which patch ---------------------------------------------------------------

        enum Print { Dots, Hearts, Clouds, Flames, Basket, Net, Curls, Zig, Candy, Plaid, Bubbles, Flakes, Scales, Rings, Tri, Suns, Gingham, Popcorn, Waves, Heat, Toast, Checks, Crumbs, Cups, Saucers, Beans, Stripes, Plus, Notes, Argyle, Houses, Gears, Leaves, Drops, Stars, Rays, Moons, Spiral, Studs }
        class Bolt { public Print Print; public Color A, B, C; }
        static readonly Dictionary<P, Bolt> Shelf = new Dictionary<P, Bolt>(); static void Add(P p, Print print, string a, string b, string c) => Shelf[p] = new Bolt { Print = print, A = More.Hex(a), B = More.Hex(b), C = More.Hex(c) };
        /// <summary>The main colour of a patch, for threads and glints that go with it.</summary>
        public static Color Tone(P p) => Shelf[p].A;

        static QuiltArt()
        {
            Add(P.Stuffing, Print.Hearts, "e5484d", "ffd3c4", "ff9a86"); Add(P.Breath, Print.Clouds, "67bdf0", "ffffff", "d4efff"); Add(P.Coal, Print.Flames, "3d2a66", "ff8a3c", "ffd25a"); Add(P.Basket, Print.Basket, "d89a4a", "a8683c", "f3cf8c"); Add(P.Net, Print.Net, "1fa5a0", "e9fff2", "ffc145");
            Add(P.Updraft, Print.Curls, "8fdcb4", "ffffff", "3aa981"); Add(P.Crackle, Print.Zig, "3f6fd8", "dff4ff", "8fd0ff"); Add(P.Quick, Print.Candy, "fff0d2", "e5484d", "ff8a3c"); Add(P.Boots, Print.Plaid, "c23b45", "234a4a", "ffd98a");
            Add(P.FlashBoil, Print.Bubbles, "7d52cf", "ffc4d6", "ffe9a8"); Add(P.FlashCool, Print.Flakes, "4c8fe6", "ffffff", "bfe6ff"); Add(P.SteamHop, Print.Scales, "2f8fb8", "c9f4f4", "66c7dc"); Add(P.HopCool, Print.Dots, "2b3a7a", "ffc145", "ff8fa8"); Add(P.BigToot, Print.Rings, "ff9a3c", "fff3da", "e5484d"); Add(P.HeatWave, Print.Heat, "ff7a4a", "ffc145", "ff5a78");
            Add(P.Backdraft, Print.Flames, "e0483a", "ffc145", "fff0b8"); Add(P.BackCool, Print.Tri, "5a3a8c", "ff8a3c", "ffc9a0"); Add(P.PocketSun, Print.Suns, "2a3f8f", "ffcf4a", "ffe9a8"); Add(P.SecondHelping, Print.Gingham, "fff3c8", "f7b52c", "ff8a3c"); Add(P.BellyFlop, Print.Waves, "3f7fe0", "d6f1ff", "2650a8"); Add(P.Popcorn, Print.Popcorn, "fff3da", "e5484d", "ffe08a");
            Add(P.Toastie, Print.Toast, "2fb0a4", "b8743c", "ffe3ae"); Add(P.Cuppa, Print.Cups, "ffa9bb", "fffaf0", "e0566f"); Add(P.Moka, Print.Beans, "e9c79a", "7a4a30", "c79a68"); Add(P.Picnic, Print.Gingham, "fffaf0", "e5484d", "e5484d"); Add(P.Marching, Print.Notes, "ffcf5c", "3a3f8f", "e5484d"); Add(P.Thermos, Print.Argyle, "2f6f8f", "ff9a5c", "ffe3ae");
            Add(P.Browning, Print.Checks, "f3d3a0", "b4703c", "8a5030"); Add(P.Crumbs, Print.Crumbs, "ffe0a8", "c07a3c", "8a5030"); Add(P.Saucers, Print.Saucers, "9fe0c4", "fffaf0", "2f9f90"); Add(P.Espresso, Print.Stripes, "5a3628", "e9c79a", "ff8fa8"); Add(P.SecondLid, Print.Plus, "6cb852", "fff6d8", "ffd25a"); Add(P.Homeward, Print.Houses, "8fc8ee", "fff3da", "e5484d");
            Add(P.BigKettle, Print.Dots, "e0443c", "fff6e4", "fff6e4"); Add(P.Bellows, Print.Scales, "a8603c", "ffcf8a", "c9814c"); Add(P.BellowsAuto, Print.Leaves, "dff0b8", "4f9f4a", "a3c94a"); Add(P.Clockwork, Print.Gears, "4a6a9c", "ffcf5c", "d6e4f4"); Add(P.Whistling, Print.Waves, "57c9c4", "f2fffb", "ff9a86"); Add(P.BellowsPull, Print.Zig, "e8a437", "8a4a2c", "fff0c4"); Add(P.BellowsCool, Print.Drops, "6a3f7c", "ffcf5c", "ff9ab0");
            Add(P.EndlessSummer, Print.Rays, "ffc93c", "f59a1f", "fff3c0"); Add(P.NeverNap, Print.Moons, "ffcf4a", "e58a1c", "fff3c0"); Add(P.Hurricane, Print.Spiral, "ffc93c", "ef931f", "fff3c0"); Add(P.GoldenMitts, Print.Studs, "ffc633", "e08a1c", "fff6d0");
        }

        // ---- weaving in small steps --------------------------------------------------------------------

        static List<Action> jobs; static int at; static float[][] light; static float[] seam, seamLit, edge; static Color32[] cell;

        /// <summary>Weaves for a few milliseconds every frame until everything is there.</summary>
        public static IEnumerator Weave() { yield return null; while (!Ready) { Work(.004f); yield return null; } }
        /// <summary>The quilt is wanted right now: do what is left at once.</summary>
        public static void Finish() => Work(1e9f);

        static void Work(float seconds)
        {
            if (Ready) return; float from = Time.realtimeSinceStartup; if (jobs == null) Plan(); while (at < jobs.Count && Time.realtimeSinceStartup - from < seconds) jobs[at++](); if (at < jobs.Count) return;
            Ready = true; jobs = null; light = null; seam = seamLit = edge = null; cell = null;
        }

        static void Job(Action a) => jobs.Add(a);
        /// <summary>A picture of so many rows, a few rows at a time; then the end.</summary>
        static void Rows(int rows, Action<int, int> some, Action end) { for (int j = 0; j < rows; j += 16) { int a = j, b = Mathf.Min(rows, j + 16); Job(() => some(a, b)); } Job(end); }
        static void OnCell(int at, Action<int, int> some) => Rows(C, some, () => Put(at));

        static void Plan()
        {
            jobs = new List<Action>(1024); Job(() => { Sheet = New(W, H, true, TextureWrapMode.Clamp); cell = new Color32[C * C]; }); var none = new Color32[W * 64]; for (int y = 0; y < H; y += 64) { int k = y; Job(() => Sheet.SetPixels32(0, k, W, 64, none)); }
            light = new float[3][]; for (int i = 0; i < 3; i++) Puff(i, i * 17 + 3); seam = new float[C * C]; seamLit = new float[C * C]; edge = new float[C * C]; Rows(C, Seams, () => { }); for (int i = 0; i < (int)P.Count; i++) { var p = (P)i; OnCell(i, (a, b) => Patch(p, a, b)); Job(() => Loom.Icon(Patches.Get(p).Icon)); }
            for (int i = 0; i < 4; i++) { int k = i; OnCell(44 + i, (a, b) => Bare(k % 2 == 1, k > 1, a, b)); } Halo(); OnCell(51, (a, b) => Redwork(light[0], MittenLine, true, a, b)); OnCell(52, (a, b) => Redwork(light[1], HouseLine, false, a, b)); Small(); Job(() => Plain = Cloth(false)); Job(() => Back = Cloth(true));
            for (int i = 0; i < 6; i++) { int k = i; Job(() => Trim[k] = Border(k)); } Sunrise(); Job(() => Sheet.Apply(true, true));
        }

        static Texture2D New(int w, int h, bool mips, TextureWrapMode wrap) => new Texture2D(w, h, TextureFormat.RGBA32, mips) { name = "quilt", wrapMode = wrap, filterMode = mips ? FilterMode.Trilinear : FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
        static Color32 To(Color c) => new Color32((byte)(Mathf.Clamp01(c.r) * 255), (byte)(Mathf.Clamp01(c.g) * 255), (byte)(Mathf.Clamp01(c.b) * 255), (byte)(Mathf.Clamp01(c.a) * 255));
        static void Put(int i) => Sheet.SetPixels32(i % Row * C, H - (i / Row + 1) * C, C, C, cell);
        /// <summary>Paints a part of the sheet, pixel by pixel; x and y count from its top left corner.</summary>
        static void Paint(Rect where, Func<float, float, Color> f) => Job(() => { int x0 = Mathf.RoundToInt(where.x * W), y0 = Mathf.RoundToInt((1 - where.y) * H), w = Mathf.RoundToInt(where.width * W), h = Mathf.RoundToInt(-where.height * H); var px = new Color32[w * h]; for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[(h - 1 - y) * w + x] = To(f(x + .5f, y + .5f)); Sheet.SetPixels32(x0, H - y0 - h, w, h, px); });

        // ---- shapes: distance to the edge, below zero inside. y goes down -------------------------------

        static float Cut(float d, float soft = .75f) => Mathf.Clamp01(.5f - d / soft); static float Len(float x, float y) => Mathf.Sqrt(x * x + y * y); static float Frac(float x) => x - Mathf.Floor(x); static Color Mix(Color a, Color b, float k) => new Color(a.r + (b.r - a.r) * k, a.g + (b.g - a.g) * k, a.b + (b.b - a.b) * k, a.a + (b.a - a.a) * k);
        static Color Lit(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a); static int Hash(int x, int y) { uint h = (uint)(x * 374761393 + y * 668265263); h = (h ^ (h >> 13)) * 1274126177; return (int)((h ^ (h >> 16)) & 0x7fffffff); }
        static float Box(float x, float y, float w, float h, float r) { float a = Mathf.Abs(x) - w + r, b = Mathf.Abs(y) - h + r; return Len(Mathf.Max(a, 0), Mathf.Max(b, 0)) + Mathf.Min(Mathf.Max(a, b), 0) - r; }
        static float Line(float x, float y, float ax, float ay, float bx, float by) { float dx = bx - ax, dy = by - ay, t = Mathf.Clamp01(((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy)); return Len(x - ax - dx * t, y - ay - dy * t); }
        static float StarOf(float x, float y, float r, float inner, int n) { float s = Mathf.PI * 2 / n, a = Mathf.Atan2(x, -y); a = Mathf.Abs(Mathf.Repeat(a + s / 2, s) - s / 2); float l = Len(x, y), px = l * Mathf.Cos(a), py = l * Mathf.Sin(a), bx = inner * Mathf.Cos(s / 2), by = inner * Mathf.Sin(s / 2), dx = bx - r, dy = by; return ((px - r) * dy - py * dx) / Len(dx, dy); }
        static float Heart(float x, float y, float s) { x = Mathf.Abs(x) / s; y = .55f - y / s; if (x + y > 1) return (Len(x - .25f, y - .75f) - .35355f) * s; float m = .5f * Mathf.Max(x + y, 0); return Mathf.Min(Len(x, y - 1), Len(x - m, y - m)) * Mathf.Sign(x - y) * s; }
        static float Drop(float x, float y, float r, float h) => y > 0 ? Len(x, y) - r : Mathf.Max(Mathf.Abs(x) - r * Mathf.Pow(Mathf.Clamp01(1 + y / h), .75f), -y - h) * .9f;
        static float Leaf(float x, float y, float l, float w) { float R = (l * l + w * w) / (2 * w); return Len(Mathf.Abs(x) + R - w, y) - R; }
        /// <summary>The pattern's own square: x and y from its middle, n a number that belongs to it.</summary>
        static int Grid(ref float x, ref float y, float s, bool shift = true) { int row = Mathf.FloorToInt(y / s); if (shift && (row & 1) != 0) x += s / 2; int col = Mathf.FloorToInt(x / s); x -= (col + .5f) * s; y -= (row + .5f) * s; return Hash(col, row); }
        static void Turn(ref float x, ref float y, float a) { float c = Mathf.Cos(a), s = Mathf.Sin(a), t = x * c - y * s; y = x * s + y * c; x = t; }

        static Color Ink(Bolt b, float x, float y)
        {
            Color A = b.A, B = b.B, C = b.C; int n; float d, l, a, k;
            switch (b.Print)
            {
                case Print.Dots: n = Grid(ref x, ref y, 20); return Mix(A, n % 4 == 0 ? C : B, Cut(Len(x, y) - 5));
                case Print.Hearts: n = Grid(ref x, ref y, 23); Turn(ref x, ref y, (n % 5 - 2) * .12f); return Mix(A, n % 3 == 0 ? C : B, Cut(Heart(x, y, 14)));
                case Print.Clouds: n = Grid(ref x, ref y, 31); d = Mathf.Min(Len(x, y + 2) - 6.5f, Mathf.Min(Len(x + 7, y - 1.5f) - 4.4f, Mathf.Min(Len(x - 7, y - 1) - 5, Box(x, y - 3.4f, 10, 2.6f, 2.5f)))); return Mix(Mix(A, C, Cut(d - 2) * .5f), B, Cut(d));
                case Print.Flames: n = Grid(ref x, ref y, 25); x += Mathf.Sin(y * .32f) * 1.4f; y -= 4; A = Mix(A, B, Cut(Drop(x, y, 6, 15))); return Mix(A, C, Cut(Drop(x, y - 1.6f, 3.1f, 7)));
                case Print.Basket: { float gx = x / 18, gy = y / 18; bool up = (Mathf.FloorToInt(gx) + Mathf.FloorToInt(gy)) % 2 == 0; float along = up ? Frac(gy) : Frac(gx), across = up ? Frac(gx) : Frac(gy); k = Mathf.Abs(Frac(across * 3) - .5f) * 2; A = Mix(A, C, (1 - k) * .45f); A = Mix(A, B, Mathf.Clamp01((k - .72f) * 5)); return Lit(A, 1 - .34f * Mathf.Pow(Mathf.Abs(along * 2 - 1), 3)); }
                case Print.Net: { float p = (x + y) * .7071f, q = (x - y) * .7071f; p = (Frac(p / 17) - .5f) * 17; q = (Frac(q / 17) - .5f) * 17; A = Mix(A, B, Cut(Mathf.Min(Mathf.Abs(p), Mathf.Abs(q)) - 1)); return Mix(A, C, Cut(Len(p, q) - 2.9f)); }
                case Print.Curls: n = Grid(ref x, ref y, 27); Turn(ref x, ref y, n % 7); l = Len(x, y); a = Mathf.Atan2(y, x) / 6.2832f; d = Mathf.Max(Mathf.Abs(Frac(l / 6.4f - a) - .5f) * 6.4f - 1.5f, l - 10); return Mix(Mix(A, C, Cut(Len(x, y) - 11.2f) * .25f), B, Cut(d));
                case Print.Zig: k = Frac((y + Mathf.Abs(Frac(x / 20) - .5f) * 22) / 25) * 25; return Mix(Mix(A, B, Cut(Mathf.Abs(k - 7) - 3.6f)), C, Cut(Mathf.Abs(k - 18) - 1.5f));
                case Print.Candy: k = Frac((x + y) / 25) * 25 * .7071f; return Mix(Mix(A, B, Cut(Mathf.Abs(k - 5) - 3.4f)), C, Cut(Mathf.Abs(k - 13) - 1.2f));
                case Print.Plaid: { float px = Frac(x / 33.3f) * 33.3f, py = Frac(y / 33.3f) * 33.3f; A = Mix(A, B, .52f * Cut(Mathf.Abs(px - 12) - 7)); A = Mix(A, B, .52f * Cut(Mathf.Abs(py - 12) - 7)); A = Mix(A, C, .85f * Cut(Mathf.Abs(px - 26) - .9f)); return Mix(A, C, .85f * Cut(Mathf.Abs(py - 26) - .9f)); }
                case Print.Bubbles: n = Grid(ref x, ref y, 25); l = Len(x, y); A = Mix(A, B, Cut(l - 7) * .35f); A = Mix(A, B, Cut(Mathf.Abs(l - 6.8f) - 1)); A = Mix(A, Color.white, Cut(Len(x + 2.6f, y + 2.8f) - 1.4f)); return Mix(A, C, Cut(Len(Mathf.Abs(x) - 11, Mathf.Abs(y) - 10) - 2.2f));
                case Print.Flakes: { n = Grid(ref x, ref y, 25); Turn(ref x, ref y, n % 6 * .3f); a = Mathf.Repeat(Mathf.Atan2(y, x), Mathf.PI / 3) - Mathf.PI / 6; l = Len(x, y); float u = l * Mathf.Cos(a), v = Mathf.Abs(l * Mathf.Sin(a)); d = Mathf.Min(Line(u, v, 0, 0, 8.4f, 0), Line(u, v, 4.6f, 0, 7.2f, 2.8f)) - .8f; return Mix(A, n % 3 == 0 ? C : B, Cut(d)); }
                case Print.Scales: { int r = Mathf.FloorToInt(y / 10); float best = 99; for (int i = 0; i < 2; i++) { int q = r - i + 1; float cx = x + (q & 1) * 10; cx -= (Mathf.Floor(cx / 20) + .5f) * 20; l = Len(cx, y - q * 10 + 10); if (l < 10.4f) best = l; } return Mix(Mix(A, C, Mathf.Clamp01(.9f - best / 11)), B, Cut(Mathf.Abs(best - 9) - 1)); }
                case Print.Rings: n = Grid(ref x, ref y, 34); l = Len(x, y); A = Mix(A, B, Cut(Mathf.Max(Mathf.Abs(Frac(l / 5.6f) - .5f) * 5.6f - 1.3f, l - 16))); return Mix(A, C, Cut(l - 3.2f));
                case Print.Tri: n = Grid(ref x, ref y, 20, false); k = (n & 1) == 0 ? y : -y; d = (Mathf.Abs(x) * 1.6f - (k + 6)) * .55f; return Mix(A, n % 3 == 0 ? C : B, Cut(Mathf.Max(d, k - 7)));
                case Print.Suns: n = Grid(ref x, ref y, 31); l = Len(x, y); a = Mathf.Repeat(Mathf.Atan2(y, x) + n % 3 * .2f, Mathf.PI / 4) - Mathf.PI / 8; d = Mathf.Min(l - 5.2f, Line(l * Mathf.Cos(a), l * Mathf.Sin(a), 8, 0, 11, 0) - 1.1f); return Mix(Mix(A, C, Cut(Len(Mathf.Abs(x) - 15.5f, y) - 1.3f)), B, Cut(d));
                case Print.Gingham: { float u = Cut((Mathf.Abs(Frac(x / 20) - .5f) - .25f) * 20), v = Cut((Mathf.Abs(Frac(y / 20) - .5f) - .25f) * 20); return Mix(Mix(A, Mix(B, C, v * .4f), .5f * u + .5f * v), A, .12f * (Frac((x + y) / 1.6f) > .5f ? 1 : 0) * Mathf.Abs(u - v)); }
                case Print.Popcorn: { A = Mix(A, B, Cut((Mathf.Abs(Frac(x / 20) - .5f) - .25f) * 20)); n = Grid(ref x, ref y, 28); d = Mathf.Min(Len(x + 4, y - 1) - 4.6f, Mathf.Min(Len(x - 4.4f, y - 1.6f) - 4.2f, Len(x, y + 3.6f) - 4.8f)); A = Mix(A, Lit(B, .55f), Cut(d - 1.4f)); return Mix(Mix(A, Color.white, Cut(d)), C, Cut(Len(x, y - .6f) - 2.2f)); }
                case Print.Waves: k = Frac((y + Mathf.Sin(x * .2513f) * 3.4f) / 16.6f) * 16.6f; return Mix(Mix(A, B, Cut(Mathf.Abs(k - 4) - 2.4f)), C, Cut(Mathf.Abs(k - 11.5f) - 1.1f));
                case Print.Heat: k = Frac((x + Mathf.Sin(y * .19f) * 4.5f) / 25) * 25; return Mix(Mix(A, B, Cut(Mathf.Abs(k - 6) - 4)), C, Cut(Mathf.Abs(k - 17) - 2.6f));
                case Print.Toast: n = Grid(ref x, ref y, 26); Turn(ref x, ref y, (n % 5 - 2) * .14f); d = Mathf.Min(Box(x, y - 1.4f, 7, 6, 2), Mathf.Min(Len(x + 4, y + 4) - 4, Len(x - 4, y + 4) - 4)); d = Mathf.Min(d, Box(x, y + 4, 4, 4, 1)); return Mix(Mix(A, B, Cut(d)), C, Cut(d + 2.1f));
                case Print.Checks: k = (Mathf.FloorToInt(x / 14.3f) + Mathf.FloorToInt(y / 14.3f)) % 2 == 0 ? 1 : 0; A = Mix(A, B, k); { float cx = (Frac(x / 14.3f) - .5f) * 14.3f, cy = (Frac(y / 14.3f) - .5f) * 14.3f; return Mix(A, k > 0 ? C : B, Cut(Len(cx, cy) - 2.2f)); }
                case Print.Crumbs: n = Grid(ref x, ref y, 10.5f); x += n % 7 - 3; y += n / 7 % 7 - 3; return Mix(A, n % 3 == 0 ? C : B, Cut(Box(x, y, 1 + n % 11 * .17f, 1 + n / 11 % 11 * .15f, .9f)));
                case Print.Cups: n = Grid(ref x, ref y, 30); d = Mathf.Max(Len(x, y + 2) - 8.2f, -y - 2); d = Mathf.Min(d, Mathf.Abs(Len(x - 8.6f, y - .6f) - 3) - 1.1f); d = Mathf.Min(d, Box(x, y - 7.6f, 7.4f, .9f, .8f)); A = Mix(A, B, Cut(d)); return Mix(A, C, Cut(Mathf.Max(Mathf.Abs(Mathf.Abs(x) - 3 + Mathf.Sin(y * .9f) * 1.1f) - .75f, Mathf.Abs(y + 8) - 3.4f)));
                case Print.Saucers: n = Grid(ref x, ref y, 28); l = Len(x, y * 1.45f); A = Mix(A, Lit(C, .8f), .5f * Cut(Len(x, (y - 2) * 1.45f) - 12)); A = Mix(A, B, Cut(l - 12)); return Mix(Mix(A, C, Cut(Mathf.Abs(l - 9.6f) - .8f)), C, Cut(Mathf.Abs(l - 5) - .6f));
                case Print.Beans: n = Grid(ref x, ref y, 20); Turn(ref x, ref y, n % 12 * .52f); d = (Len(x / 7, y / 4.8f) - 1) * 5; return Mix(Mix(A, n % 4 == 0 ? C : B, Cut(d)), Mix(A, B, .2f), Cut(Mathf.Max(Mathf.Abs(y - Mathf.Sin(x * .55f) * 1.1f) - .6f, d + 1)));
                case Print.Stripes: k = Frac(x / 25) * 25; return Mix(Mix(A, B, Cut(Mathf.Abs(k - 8) - 3.4f)), C, Cut(Mathf.Abs(k - 18) - 1.2f));
                case Print.Plus: n = Grid(ref x, ref y, 19); d = Mathf.Min(Box(x, y, 6, 2.1f, .7f), Box(x, y, 2.1f, 6, .7f)); return Mix(A, n % 4 == 0 ? C : B, Cut(d));
                case Print.Notes: { n = Grid(ref x, ref y, 27); Turn(ref x, ref y, (n % 5 - 2) * .13f); float hx = x + 2, hy = y - 5.4f; d = Mathf.Min((Len(hx / 4.2f, (hy + hx * .25f) / 3) - 1) * 3, Mathf.Min(Line(x, y, 1.6f, 5, 1.6f, -7.6f) - .9f, Line(x, y, 1.6f, -7.2f, 6.4f, -3.4f) - 1.3f)); return Mix(A, n % 3 == 0 ? C : B, Cut(d)); }
                case Print.Argyle: { float gx = (Frac(x / 25) - .5f) * 25, gy = (Frac(y / 33.3f) - .5f) * 33.3f; d = (Mathf.Abs(gx) / 12.5f + Mathf.Abs(gy) / 16.6f - 1) * 8; n = Mathf.FloorToInt(x / 25) + Mathf.FloorToInt(y / 33.3f); A = Mix(A, n % 2 == 0 ? B : Lit(A, .74f), Cut(d)); float hx = Mathf.Abs(gx) - 12.5f, hy = Mathf.Abs(gy) - 16.6f; l = Mathf.Abs(Mathf.Abs(hx) / 12.5f - Mathf.Abs(hy) / 16.6f) * 10; return Mix(A, C, Cut(l - .7f) * (Frac(y / 4) < .62f ? 1 : 0)); }
                case Print.Houses: n = Grid(ref x, ref y, 28); A = Mix(A, B, Cut(Box(x, y - 4, 7, 5.4f, .6f))); A = Mix(A, C, Cut(Mathf.Min(Mathf.Max(Mathf.Abs(x) * .75f - (y + 10) * .95f, y + 1.4f), Box(x - 4.6f, y + 6.5f, 1.3f, 3.4f, .3f)))); return Mix(A, n % 2 == 0 ? C : Lit(b.A, .6f), Cut(Box(x, y - 5.6f, 1.9f, 3.8f, .8f)));
                case Print.Gears: n = Grid(ref x, ref y, 32); l = Len(x, y); a = Mathf.Atan2(y, x); k = (n & 1) == 0 ? 1 : .78f; d = l - k * (9.6f + 1.7f * Mathf.Clamp(Mathf.Cos(a * 8) * 2.4f, -1, 1)); d = Mathf.Max(d, 3.6f * k - l); return Mix(A, n % 3 == 0 ? C : B, Cut(d));
                case Print.Leaves: n = Grid(ref x, ref y, 24); Turn(ref x, ref y, n % 12 * .52f); d = Leaf(x, y, 10, 4.6f); return Mix(Mix(A, n % 3 == 0 ? C : B, Cut(d)), A, Cut(Mathf.Max(Mathf.Min(Mathf.Abs(x), Mathf.Abs(Frac((y + Mathf.Abs(x)) / 4) - .5f) * 4 + .25f) - .4f, d + 1)) * .8f);
                case Print.Drops: n = Grid(ref x, ref y, 21); y -= 2.4f; A = Mix(A, n % 3 == 0 ? C : B, Cut(Drop(x, y, 4.8f, 10))); return Mix(A, Color.white, .8f * Cut(Len(x + 1.7f, y - .4f) - 1));
                case Print.Stars: n = Grid(ref x, ref y, 25); Turn(ref x, ref y, n % 5 * .2f); return Mix(A, n % 3 == 0 ? C : B, Cut(StarOf(x, y, 8.4f, 3.7f, 5)));
                case Print.Rays: x -= 50; y -= 46; a = Mathf.Atan2(y, x); l = Len(x, y); k = Mathf.Abs(Mathf.Repeat(a, Mathf.PI / 8) - Mathf.PI / 16) * l; d = Mathf.PI / 32 * l - k; A = Mix(A, B, Cut(d)); return Mix(A, C, Cut(Mathf.Abs(d) - .55f) + .5f * Mathf.Clamp01(1 - l / 46));
                case Print.Moons: n = Grid(ref x, ref y, 26); d = (n & 1) == 0 ? Mathf.Max(Len(x, y) - 8.2f, 7 - Len(x - 3.8f, y + 2)) : StarOf(x, y, 7.4f, 3.2f, 5); return Mix(A, (n & 1) == 0 ? C : B, Cut(d));
                case Print.Spiral: x -= 50; y -= 46; l = Len(x, y); a = Mathf.Atan2(y, x) / 6.2832f; k = Mathf.Abs(Frac(Mathf.Sqrt(l) * .72f - a * 2) - .5f) * 2; A = Mix(A, B, Mathf.Clamp01((k - .5f) * 5 + .5f)); return Mix(A, C, Mathf.Clamp01(1 - Mathf.Abs(k - .5f) * 9) * .9f);
                default: { float p = (x + y) * .7071f, q = (x - y) * .7071f; p = (Frac(p / 17.7f) - .5f) * 17.7f; q = (Frac(q / 17.7f) - .5f) * 17.7f; l = Mathf.Min(8.85f - Mathf.Abs(p), 8.85f - Mathf.Abs(q)); A = Mix(Mix(A, C, .5f * Mathf.Clamp01(l / 9 + (-p - q) * .03f)), B, Mathf.Clamp01(1 - l / 2.4f)); d = Len(Mathf.Abs(p) - 8.85f, Mathf.Abs(q) - 8.85f); A = Mix(A, Lit(B, .7f), Cut(d - 3.7f)); return Mix(A, C, Cut(d - 2.7f)); }
            }
        }

        // ---- a patch: print, stuffing, seam, felt ------------------------------------------------------

        static float In(float x, float y) => -Box(x - 50, y - 50, 50, 50, 15);   // how far inside the patch
        static readonly Vector2 Sun = new Vector2(-.56f, -.83f);

        /// <summary>The light on a stuffed patch: round towards the edge, with little folds where the thread pulls.</summary>
        static void Puff(int at, int seed)
        {
            var h = new float[C * C]; var o = light[at] = new float[C * C]; Rows(C, (from, to) =>
            {
                for (int j = from; j < to; j++) for (int i = 0; i < C; i++)
                    { float x = (i + .5f - Edge) * U, y = (j + .5f - Edge) * U, d = Mathf.Max(0, In(x, y)), a = Mathf.Atan2(y - 50, x - 50), v = d < 7 ? .32f * Mathf.Sin(d / 7 * Mathf.PI) : 1 - Mathf.Exp(-(d - 7) / 10); float fold = Mathf.PerlinNoise(a * 6.5f + seed, seed * 3.1f) - .5f + .6f * (Mathf.PerlinNoise(a * 15 + seed * 2, 4.5f) - .5f); h[j * C + i] = v + fold * .34f * Mathf.Exp(-Mathf.Abs(d - 8.5f) / 8) + .10f * Mathf.PerlinNoise(x * .05f + seed, y * .05f); }
            }, () =>
            {
                for (int j = 0; j < C; j++) for (int i = 0; i < C; i++)
                    {
                        float x = (i + .5f - Edge) * U, y = (j + .5f - Edge) * U, d = Mathf.Max(0, In(x, y)); int l = j * C + Mathf.Max(0, i - 1), r = j * C + Mathf.Min(C - 1, i + 1), t = Mathf.Max(0, j - 1) * C + i, b = Mathf.Min(C - 1, j + 1) * C + i;
                        float s = -(h[r] - h[l]) * Sun.x - (h[b] - h[t]) * Sun.y, weave = ((i + j) % 4 < 2 ? 1 : -1) * (((i / 2) & 1) == ((j / 2) & 1) ? .022f : -.012f); o[j * C + i] = 1 + Mathf.Clamp(s * 2.1f, -.34f, .30f) + weave - .30f * Mathf.Exp(-(d - 7) * (d - 7) / 3.2f) - .12f * Mathf.Clamp01((y - 55) / 45);
                    }
            });
        }

        /// <summary>How far along the seam a point is, going clockwise from the middle of the top; x and y from the middle of the patch.</summary>
        static float Along(float x, float y, float half, float q)
        {
            float L = half - q, A = q * Mathf.PI / 2; if (Mathf.Abs(x) > L && Mathf.Abs(y) > L) { if (x > 0 && y < 0) return L + q * Mathf.Atan2(x - L, -y - L); if (x > 0) return 3 * L + A + q * Mathf.Atan2(y - L, x - L); return y > 0 ? 5 * L + 2 * A + q * Mathf.Atan2(-x - L, y - L) : 7 * L + 3 * A + q * Mathf.Atan2(-y - L, -x - L); }
            if (Mathf.Abs(x) > Mathf.Abs(y)) return x > 0 ? L + A + y + L : 5 * L + 3 * A + L - y; return y > 0 ? 3 * L + 2 * A + L - x : x >= 0 ? x : 8 * L + 4 * A + x;
        }
        public static float Round(float half, float q) => 8 * (half - q) + 2 * Mathf.PI * q;
        /// <summary>The other way: the point that far along the seam, and the way the thread runs there.</summary>
        public static Vector2 Walk(float s, float half, float q, out float turn)
        {
            float L = half - q, A = q * Mathf.PI / 2, all = 8 * L + 4 * A; s = Mathf.Repeat(s, all); if (s < L) { turn = 0; return new Vector2(s, -half); } s -= L;
            for (int side = 0; side < 4; side++)
            {
                Vector2 R(Vector2 v) => side == 0 ? v : side == 1 ? new Vector2(-v.y, v.x) : side == 2 ? -v : new Vector2(v.y, -v.x);
                if (s < A) { float a = s / q; turn = side * 90 + a * Mathf.Rad2Deg; return R(new Vector2(L + Mathf.Sin(a) * q, -L - Mathf.Cos(a) * q)); } s -= A; if (s < 2 * L || side == 3) { turn = side * 90 + 90; return R(new Vector2(half, -L + s)); } s -= 2 * L;
            }
            turn = 0; return Vector2.zero;
        }

        public const float SeamIn = 7, SeamRound = 9; public const int Stitches = 26;
        static void Seams(int from, int to)
        {
            float half = 50 - SeamIn, all = Round(half, SeamRound), step = all / Stitches; for (int j = from; j < to; j++) for (int i = 0; i < C; i++)
                {
                    float x = (i + .5f - Edge) * U, y = (j + .5f - Edge) * U, d = In(x, y); int k = j * C + i; edge[k] = Cut(-d, .9f); float off = Mathf.Abs(d - SeamIn); if (off > 4) { seamLit[k] = 1; continue; } float s = Along(x - 50, y - 50, half, SeamRound), f = (Frac(s / step) - .5f) * step, away = Len(Mathf.Max(0, Mathf.Abs(f) - step * .25f), d - SeamIn);
                    seam[k] = Cut(away - 1.25f); seamLit[k] = 1 - .42f * Cut(away - 2.1f, 2.2f);
                }
        }

        static void Patch(P p, int from, int till)
        {
            var bolt = Shelf[p]; var square = Patches.Get(p).Square; bool gold = square == Square.Masterworks; var L = light[(int)p % 3]; var thread = gold ? More.Hex("fff6d6") : Mix(bolt.A, Color.white, .78f); if (bolt.A.grayscale > .78f && !gold) thread = Mix(bolt.B, bolt.A, .12f); var felt = gold ? More.Hex("a3262f") : More.Hex("fff6e2"); var whip = gold ? More.Hex("ffd25a") : Mix(bolt.A.grayscale > .72f ? bolt.B : bolt.A, Kit.Ink, .25f);
            for (int j = from; j < till; j++) for (int i = 0; i < C; i++)
                {
                    int k = j * C + i, to = (C - 1 - j) * C + i; float x = (i + .5f - Edge) * U, y = (j + .5f - Edge) * U; var c = Ink(bolt, Mathf.Clamp(x, 0, 100), Mathf.Clamp(y, 0, 100)); float lit = L[k];
                    if (gold) { float d = In(x, y); c = Lit(c, 1.05f - .0016f * y + .10f * Mathf.Exp(-Mathf.Pow((x + y - 70) / 13, 2))); if (d < 5.4f) { float s = Along(x - 50, y - 50, 47, 12); c = Mix(More.Hex("ffe184"), More.Hex("c9761a"), Mathf.Clamp01(Mathf.Abs(Frac(s / 6.2f + d * .16f) - .5f) * 3 - .35f)); lit = .80f + .34f * Mathf.Sin(Mathf.Clamp01(d / 5.4f) * Mathf.PI); } }
                    c = Mix(Lit(c, lit * seamLit[k]), Lit(thread, .86f + .14f * lit), seam[k]);
                    // the piece of felt the picture is sewn on: a different shape for every square
                    float fx = x - 50, fy = y - 46, a = Mathf.Atan2(fy, fx), l = Len(fx, fy), R = square switch { Square.Mitts => 33, Square.Tricks => 31.2f + 2.6f * Mathf.Abs(Mathf.Cos(a * 5)), Square.Helpers => 32.5f, Square.Contraptions => 32 + 1.5f * Mathf.Clamp(Mathf.Cos(a * 12) * 2, -1, 1), _ => 31.5f + 3 * Mathf.Cos(a * 16) }; float e = square == Square.Helpers ? Box(fx, fy, 30.5f, 30.5f, 17) : l - R;
                    if (e < 5) { float sh = square == Square.Helpers ? Box(fx - 1.2f, fy - 2.6f, 30.5f, 30.5f, 17) : Len(fx - 1.2f, fy - 2.6f) - R; c = Lit(c, 1 - .34f * Cut(sh - .6f, 5)); float grain = .97f + .05f * ((Hash(i, j) & 255) / 255f) + .05f * Mathf.Clamp01(-fy / 34) - .07f * Mathf.Clamp01(fy / 34); var f = Lit(felt, grain - .10f * Cut(-e - 1.6f, 2.4f)); c = Mix(c, f, Cut(e)); float n = 30, t = Mathf.Abs(Frac(a / 6.2832f * n) - .5f) * 6.2832f * Mathf.Max(l, 1) / n; float tick = Mathf.Max(Mathf.Abs(t - Mathf.PI * Mathf.Max(l, 1) / n) - .75f, Mathf.Abs(e + 1.5f) - 2.5f); c = Mix(c, whip, .85f * Cut(tick)); }
                    c.a = edge[k]; cell[to] = To(c);
                }
        }

        // ---- plain linen with chalk on it --------------------------------------------------------------

        static readonly Vector2[] Ask = Soften(new[] { new Vector2(35, 37), new Vector2(36, 25), new Vector2(46, 17), new Vector2(58, 18), new Vector2(66, 27), new Vector2(63, 39), new Vector2(51, 47), new Vector2(50, 60) }, false, 3);
        static Vector2[] Soften(Vector2[] p, bool loop, int times) { for (; times > 0; times--) { var o = new List<Vector2>(); int n = p.Length; if (!loop) o.Add(p[0]); for (int i = 0; i < (loop ? n : n - 1); i++) { var a = p[i]; var b = p[(i + 1) % n]; o.Add(Vector2.Lerp(a, b, .25f)); o.Add(Vector2.Lerp(a, b, .75f)); } if (!loop) o.Add(p[n - 1]); p = o.ToArray(); } return p; }
        static float Near(Vector2[] line, bool loop, float x, float y, out float along) { float best = 1e9f, s = 0; along = 0; for (int i = 0; i < (loop ? line.Length : line.Length - 1); i++) { var a = line[i]; var b = line[(i + 1) % line.Length]; float dx = b.x - a.x, dy = b.y - a.y, q = dx * dx + dy * dy, t = Mathf.Clamp01(((x - a.x) * dx + (y - a.y) * dy) / q), d = Len(x - a.x - dx * t, y - a.y - dy * t); q = Mathf.Sqrt(q); if (d < best) { best = d; along = s + t * q; } s += q; } return best; }
        static Color Flax(float x, float y, int i, int j, Color c) { float a = Mathf.PerlinNoise(x * .9f, y * .05f + 9), b = Mathf.PerlinNoise(x * .05f + 40, y * .9f); return Lit(c, .93f + (a + b - 1) * .13f + (((i / 2) + (j / 2)) % 2 == 0 ? .018f : -.018f)); }

        static void Bare(bool guess, bool gold, int from, int to)
        {
            var cloth = gold ? guess ? More.Hex("d3a24e") : More.Hex("ffd988") : guess ? More.Hex("c2ab8e") : More.Hex("f2dfba"); var chalk = gold ? More.Hex("fff6d0") : guess ? More.Hex("efe6dc") : More.Hex("5f8fdc"); float half = 43, all = Round(half, 11);
            for (int j = from; j < to; j++) for (int i = 0; i < C; i++)
                {
                    float x = (i + .5f - Edge) * U, y = (j + .5f - Edge) * U, d = In(x, y); var c = Flax(x, y, i, j, cloth); c = Lit(c, 1.02f - .10f * Mathf.Exp(-Mathf.Max(0, d) / 5) - .0006f * y); float rough = Mathf.PerlinNoise(x * .75f, y * .75f), s = Along(x - 50, y - 50, half, 11), k = Cut(Mathf.Abs(d - 7) - 1.3f - (rough - .5f) * 1.1f, 1.2f) * Cut((Mathf.Abs(Frac(s / all * 20) - .5f) - .3f) * 12, 2) * Mathf.Clamp01(.3f + rough * 1.5f);
                    if (guess) { float q = Mathf.Min(Near(Ask, false, x, y, out _) - 4.1f, Len(x - 50, y - 75) - 5.2f); k = Mathf.Max(k * .7f, Cut(q - (rough - .5f) * 1.6f, 1.6f) * Mathf.Clamp01(.35f + rough * 1.5f)); }
                    c = Mix(c, chalk, k * .92f); c.a = Cut(-d, .9f); cell[(C - 1 - j) * C + i] = To(c);
                }
        }

        // ---- redwork: little pictures in red thread for the empty corners -------------------------------

        static readonly Vector2[] MittenLine = Soften(Scale(new float[] { -10, -22, 12, -22, 12, -8, 15, 6, 12, 18, 3, 23, -7, 18, -10, 4, -16, 10, -22, 6, -19, -3, -10, -10 }), true, 2), HouseLine = Scale(new float[] { -16, -20, 16, -20, 16, 2, 22, 2, 10, 13, 10, 22, 3, 22, 3, 19, 0, 22, -22, 2, -16, 2 });
        static Vector2[] Scale(float[] p) { var o = new Vector2[p.Length / 2]; for (int i = 0; i < o.Length; i++) o[i] = new Vector2(50 + p[i * 2] * 1.25f, 50 - p[i * 2 + 1] * 1.25f); return o; }
        static void Redwork(float[] L, Vector2[] line, bool mitten, int from, int to)
        {
            var red = More.Hex("d23b45"); for (int j = from; j < to; j++) for (int i = 0; i < C; i++)
                {
                    int k = j * C + i; float x = (i + .5f - Edge) * U, y = (j + .5f - Edge) * U, d = Near(line, true, x, y, out float s); var c = Lit(Flax(x, y, i, j, More.Hex("fff3dc")), L[k] * seamLit[k]); c = Mix(c, red, seam[k]); float t = Len(Mathf.Max(0, Mathf.Abs(Frac(s / 5) - .5f) * 5 - 1.5f), d); c = Mix(Lit(c, 1 - .25f * Cut(t - 1.7f, 2)), red, Cut(t - 1.1f));
                    float extra = mitten ? Mathf.Min(Mathf.Abs(Heart(x - 52.5f, y - 43, 15)) - .9f, Mathf.Abs(Line(x, y, 39, 69, 65, 69)) - .8f) : Mathf.Min(Mathf.Abs(Box(x - 50, y - 66, 5, 8, 2)) - .9f, Mathf.Abs(Heart(x - 50, y - 46, 9)) - .8f); c = Mix(c, red, Cut(extra) * (Frac((x + y) / 4) < .72f ? 1 : .15f)); c.a = edge[k]; cell[(C - 1 - j) * C + i] = To(c);
                }
        }

        // ---- glow, shadow and the frame of the chosen patch. Here a cell is 130 units wide, with the patch in the middle -------------------

        static void Halo()
        {
            void One(int at, Func<float, Color> f) => OnCell(at, (from, to) => { for (int j = from; j < to; j++) for (int i = 0; i < C; i++) { float x = (i + .5f - Edge) * U * 1.3f - 65, y = (j + .5f - Edge) * U * 1.3f - 65; cell[(C - 1 - j) * C + i] = To(f(Box(x, y, 50, 50, 15))); } });
            One(48, d => new Color(1, 1, 1, d > 0 ? Mathf.Pow(Mathf.Clamp01(1 - d / 15), 1.7f) : Mathf.Clamp01(1 + d / 9) * .8f)); One(49, d => new Color(.06f, .03f, .16f, .85f * Mathf.Pow(Mathf.Clamp01(1 - (d + 8) / 22), 1.5f)));
            One(50, d => { float r = Cut(Mathf.Abs(d - 3.2f) - 3.1f, 1.1f), o = Cut(Mathf.Abs(d - 3.2f) - 4.8f, 1.3f); return new Color(Mathf.Lerp(.17f, 1, r), Mathf.Lerp(.13f, 1, r), Mathf.Lerp(.31f, 1, r), o); });
        }

        // ---- buttons, needle and the rest of the sewing box --------------------------------------------

        static void Small()
        {
            Paint(Button, (x, y) => { x -= 32; y -= 31; float l = Len(x, y); if (l > 27 && y > 0 && Len(x, y - 3) < 28) return new Color(.12f, .06f, .22f, .55f * Cut(Len(x, y - 3) - 27, 2)); float k = .86f - (x * .5f + y * .8f) / 27 * .13f; if (l > 20) k += .16f * Mathf.Sin((l - 20) / 7 * Mathf.PI) * (-(x * .5f + y * .8f) / 24); else k -= .10f * Cut(Mathf.Abs(l - 20) - 1.6f, 3); for (int i = 0; i < 4; i++) { float hx = x - (i % 2 * 2 - 1) * 6, hy = y - (i / 2 * 2 - 1) * 6; k = Mathf.Lerp(k, .30f, Cut(Len(hx, hy) - 3.4f, 1.6f)); } return new Color(k, k, k, Cut(l - 27, 1.6f)); });
            Paint(Hole, (x, y) => { x -= 32; y -= 32; float l = Len(x, y), r = Mathf.PerlinNoise(x * .22f + 9, y * .22f + 9); return new Color(1, 1, 1, Cut(Mathf.Abs(l - 20) - 3.6f - (r - .5f) * 3, 2) * Mathf.Clamp01(.5f + r)); });
            Paint(Star, (x, y) => { x = Mathf.Abs(x - 32); y = Mathf.Abs(y - 32); float d = Mathf.Pow(x / 30, .5f) + Mathf.Pow(y / 30, .5f); return new Color(1, 1, 1, Mathf.Clamp01((1.02f - d) * 4.5f) + .35f * Mathf.Pow(Mathf.Clamp01(1 - Len(x, y) / 24), 2)); });
            Paint(Knob, (x, y) => { x -= 32; y -= 32; float l = Len(x, y) / 28, z = Mathf.Sqrt(Mathf.Max(0, 1 - l * l)), n = Mathf.Clamp01((-x * .5f - y * .75f) / 28 + z * .5f); var c = Mix(More.Hex("9c5a1c"), More.Hex("ffcf5c"), n); c = Mix(c, Color.white, Mathf.Pow(Mathf.Clamp01(1 - Len(x + 9, y + 11) / 9), 1.5f)); c.a = Cut(Len(x, y) - 28, 1.6f); return c; });
            Paint(Dash, (x, y) => { float d = Line(x, y, 10, 11, 38, 11), k = 1 - .26f * Mathf.Clamp01((y - 9) / 8) + .05f * Mathf.Sin((x + y * 1.4f) * 1.1f); return d < 7 ? new Color(k, k, k, Cut(d - 6.6f, 1.6f)) : new Color(.1f, .05f, .2f, .45f * Cut(Line(x, y, 10, 14, 38, 14) - 6.6f, 3)); });
            Paint(Thread, (x, y) => { float k = .92f - Mathf.Abs(y - 3.4f) * .09f; return new Color(k, k, k, 1); });
            Paint(Blob, (x, y) => new Color(1, 1, 1, Mathf.Pow(Mathf.Clamp01(1 - Len(x - 32, y - 32) / 31), 1.8f))); Paint(new Rect(White.x - 4f / W, White.y + 4f / H, 12f / W, -12f / H), (x, y) => Color.white);
            Paint(Wood, (x, y) => { float v = y / 48, k = .72f + .42f * Mathf.Sin(Mathf.Pow(v, .72f) * Mathf.PI) - .22f * v, g = Mathf.PerlinNoise(x * .035f, y * .30f) + .5f * Mathf.PerlinNoise(x * .10f + 7, y * .9f); return Lit(Mix(More.Hex("b5713c"), More.Hex("d99a58"), g * .8f), k); });
            // a swing tag for the price, the little "new" ribbon, the needle, loops to hang the quilt up, the end of the roll, and a rosette for finished patches
            Paint(Tag, (x, y) => { float d = Box(x - 48, y - 22, 46, 20, 13), s = Along(x - 48, y - 22, 20, 12); if (d > .6f) return new Color(.1f, .05f, .2f, .5f * Cut(Box(x - 48, y - 25, 46, 20, 13), 3)); float k = 1.0f - .10f * y / 44 - .07f * Cut(Mathf.Abs(d + 4.5f) - .8f, 2); return new Color(k, k, k, Cut(d, 1.4f)); });
            Paint(Ribbon, (x, y) => { float d = Mathf.Max(Box(x - 58, y - 23, 56, 20, 4), 10 - Mathf.Abs(y - 23) * .95f - (x - 2) * 1f); d = Mathf.Max(d, 10 - Mathf.Abs(y - 23) * .95f - (114 - x)); if (d > .6f) return new Color(.1f, .05f, .2f, .5f * Cut(Box(x - 58, y - 26, 54, 20, 4), 4)); float k = 1.04f - .14f * y / 46; var c = Lit(More.Hex("f0455c"), k); bool dash = Frac(x / 8) < .6f; return new Color(dash ? Mathf.Lerp(c.r, 1, Cut(Mathf.Abs(Mathf.Abs(y - 23) - 15.4f) - .9f, 1.4f) * .8f) : c.r, dash ? Mathf.Lerp(c.g, .9f, Cut(Mathf.Abs(Mathf.Abs(y - 23) - 15.4f) - .9f, 1.4f) * .8f) : c.g, dash ? Mathf.Lerp(c.b, .85f, Cut(Mathf.Abs(Mathf.Abs(y - 23) - 15.4f) - .9f, 1.4f) * .8f) : c.b, Cut(d, 1.4f)); });
            Paint(Needle, (x, y) => { float t = Mathf.Clamp01((x - 6) / 190), r = Mathf.Lerp(6.4f, .9f, Mathf.Pow(t, 1.35f)), d = Line(x, y, 10, 15, 200, 15) - r; float eye = Box(x - 24, y - 15, 10, 2.2f, 2); d = Mathf.Max(d, -eye); if (d > .7f) return new Color(.08f, .04f, .18f, .42f * Cut(Line(x, y, 11, 20, 200, 20) - r, 3)); float k = Mathf.Clamp01(.5f - (y - 15) / (r * 2)); return new Color(Mathf.Lerp(.45f, 1, k), Mathf.Lerp(.52f, 1, k), Mathf.Lerp(.72f, 1, k), Cut(d, 1.5f)); });
            Paint(Loop, (x, y) => { float k = .90f + .16f * Mathf.Cos(y / 80 * 5.4f) - .10f * Mathf.Abs(x - 28) / 28, s = Frac(x / 14) < .5f ? 1 : .80f; float d = Box(x - 28, y - 40, 26, 40, 3); return new Color(k * s, k * s, k * s, Cut(d, 1.4f)); });
            Paint(Curl, (x, y) => { x -= 48; y -= 48; float l = Len(x, y), a = Mathf.Atan2(y, x) / 6.2832f, k = Frac(l / 11 - a); var c = Mix(More.Hex("fff0d2"), More.Hex("c9485a"), Mathf.Clamp01(Mathf.Abs(k - .5f) * 6 - 1)); c = Lit(c, 1.02f - .28f * l / 46); c.a = Cut(l - 46, 1.6f); return c; });
            Paint(Rosette, (x, y) => { x -= 48; y -= 46; float l = Len(x, y), a = Mathf.Atan2(y, x), r = 38 + 3.6f * Mathf.Cos(a * 14); if (l > r + .6f) return new Color(.1f, .05f, .2f, .45f * Cut(Len(x, y - 4) - r, 4)); float k = .86f + .16f * Mathf.Cos(a * 14) * Mathf.Clamp01(l / 38) + (-x * .4f - y * .7f) / 38 * .14f; var c = Lit(Mix(More.Hex("ffcf4a"), More.Hex("f08a1c"), Mathf.Clamp01((l - 22) / 22)), k); c = Mix(c, More.Hex("fff6d6"), Cut(l - 23, 1.5f)); c = Mix(c, More.Hex("e8912a"), Cut(StarOf(x, y, 17, 7.6f, 5), 1.4f)); c.a = Cut(l - r, 1.6f); return c; });
        }

        // ---- cloths that repeat ------------------------------------------------------------------------

        /// <summary>White cloth, 32 units square: give it a colour when drawing. Or the back of the quilt: cream dots on red.</summary>
        static Texture2D Cloth(bool back)
        {
            const int n = 64; var t = New(n, n, true, TextureWrapMode.Repeat); var r = new Rnd(8); var row = new float[n / 2]; var col = new float[n / 2]; for (int i = 0; i < n / 2; i++) { row[i] = r.Range(-.035f, .035f); col[i] = r.Range(-.035f, .035f); } var px = new Color32[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { bool over = (x / 2 + y / 2) % 2 == 0; float k = .93f + (over ? row[y / 2] + .018f : col[x / 2] - .018f) + .02f * r.Value; float d = Mathf.Min(Len((x + 32) % 64 - 32, (y + 32) % 64 - 32), Len(x - 32, y - 32)); k += .07f * Cut(d - 3.4f, 1.6f); px[y * n + x] = To(back ? Lit(Mix(More.Hex("d9455a"), Kit.Cream, Cut(d - 8, 1.5f)), k) : new Color(k, k, k, 1)); }
            t.SetPixels32(px); t.Apply(true, false); return t;
        }

        /// <summary>One printed border for each size the quilt has grown to: 44 units long, 11 wide, and a clear unit on both sides.</summary>
        static Texture2D Border(int k)
        {
            const int w = 128, h = 32; var t = New(w, h, true, TextureWrapMode.Repeat); var px = new Color32[w * h]; var cs = new[] { ("e5484d", "fff0d2"), ("1fa5a0", "fff0d2"), ("ffc145", "c23b45"), ("3a4fae", "ffd98a"), ("ff8fa8", "fffaf0"), ("f7a823", "a3262f") }; Color A = More.Hex(cs[k].Item1), B = More.Hex(cs[k].Item2);
            for (int j = 0; j < h; j++) for (int i = 0; i < w; i++)
                {
                    float x = (i + .5f) * 44 / w, y = (j + .5f) * 13 / h - 1, q = Mathf.Repeat(x, 11) - 5.5f, v = y - 5.5f; float d = k switch { 0 => (Mathf.Abs(Frac((x + y) / 11) - .5f) - .25f) * 7.8f, 1 => Mathf.Min(Len(q, v) - 2.7f, Len(Mathf.Abs(q) - 5.5f, Mathf.Abs(v) - 4.6f) - 1.3f), 2 => Mathf.Abs(v - (Mathf.Abs(q) - 2.75f) * 1.15f) - 1.5f, 3 => StarOf(q, v, 4.2f, 2, 5), 4 => Mathf.Abs(Len(q, v - 4.4f) - 5.4f) - 1.1f, _ => (Mathf.Abs(q) * .95f - (v + 4.2f) * .6f) * .85f };
                    var c = Mix(A, B, Cut(d, .6f)); if (k == 4) c = Mix(c, More.Hex("e5484d"), Cut(Len(q, v - 2.6f) - 1.8f, .6f)); if (k == 5) c = Mix(c, More.Hex("fff3c0"), Cut(Len(q, v - 1.4f) - 1, .6f)); float lit = 1.04f - .34f * Mathf.Pow(Mathf.Abs(v) / 5.5f, 4) + ((i / 2 + j / 2) % 2 == 0 ? .016f : -.016f); c = Lit(c, lit); c.a = Cut(Mathf.Abs(v) - 5.5f, .9f); px[j * w + i] = To(c);
                }
            t.SetPixels32(px); t.Apply(true, false); return t;
        }

        /// <summary>The ground for the Masterworks: a sunrise in gold thread on red velvet.</summary>
        static void Sunrise()
        {
            const int w = 1024, h = 160; var px = new Color32[w * h]; Color a = More.Hex("7a1f3a"), b = More.Hex("9c2c40"), gold = More.Hex("ffcf5c"); float s = 1206f / w; Rows(h, (from, to) =>
            {
                for (int j = from; j < to; j++) for (int i = 0; i < w; i++)
                    {
                        float x = (i + .5f) * s - 603, y = 188 - (j + .5f) * 190 / h, dx = x, dy = y - 250, l = Len(dx, dy * 1.6f), n = Mathf.Atan2(dx, -dy * 1.6f) / Mathf.PI * 44, f = Frac(n); int ray = Mathf.FloorToInt(n); float lit = .9f + .10f * Mathf.PerlinNoise(x * .03f, y * .05f) + .03f * ((Hash(i, j) & 255) / 255f); var c = Lit(Mix(a, b, (ray & 1) == 0 ? 1 : .15f), lit);
                        float off = Mathf.Min(f, 1 - f) * Mathf.PI / 44 * l; c = Mix(c, gold, .85f * Cut(off - .9f, 1.3f) * (Frac(l / 13) < .62f ? 1 : 0)); int cx = Mathf.FloorToInt(x / 58), cy = Mathf.FloorToInt(y / 48); int hs = Hash(cx + 50, cy); float sx = x - (cx + .5f) * 58 - hs % 13 + 6, sy = y - (cy + .5f) * 48 - hs / 13 % 11 + 5; if (Mathf.Abs(x) > 318) c = Mix(c, gold, Cut(StarOf(sx, sy, hs % 3 == 0 ? 9.5f : 6, hs % 3 == 0 ? 4.2f : 2.6f, 5), 1.3f)); px[j * w + i] = To(c);
                    }
            }, () => { Velvet = New(w, h, true, TextureWrapMode.Clamp); Velvet.SetPixels32(px); Velvet.Apply(true, true); });
        }
    }
}
