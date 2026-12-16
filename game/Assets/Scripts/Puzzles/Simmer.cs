using UnityEngine;
using UnityEngine.UIElements;
using static HotMitts.Crayon;

namespace HotMitts
{
    /// <summary>A pot on a small stove. Hold to heat, let go to cool, and keep the needle in the green part, which likes to wander.</summary>
    public class Simmer : Toy
    {
        public override string Name => "Simmer";
        public override string Rule => "{hold} to heat. Keep the needle in the green.";
        const float PotX = 206, PotY = 322, DialX = 548, DialY = 226, Long = 5; static readonly Color Cold = More.Hex("6f9be8"), Hot = More.Hex("f0323c"), Brass = More.Hex("d9943f"), Paper = More.Hex("fff6e2");
        Sheet flame, pot, lid, pal, needle, green; readonly Sheet[] knobs = new Sheet[2]; VisualElement glow, shine; Label mood; float half, age, heat, speed, mid = .5f, midGo, goal = .5f, goalT = 1.5f, full, out_, fire, inside, leap = -1, rattle, blink = 2, lidUp, lidGo, steam, bubble, done = -1; bool lit, jumped, boiled; int beat; Rnd chance = new Rnd(9);

        /// <summary>For the robot: how far the needle is from the middle of the green, and how fast it moves.</summary>
        public float Off => heat - mid; public float Speed => speed; public float Full => full;

        protected override void Build()
        {
            half = Hard > 0 ? .088f : .125f; mid = goal = Rnd.Range(.48f, .6f); var back = new Sheet(Kitchen); Add(back); Add(Grain(.8f)); glow = Glow(PotX, PotY - 50, 240, Alpha(Kit.Orange, .55f)); Add(glow); shine = Glow(DialX, DialY, 245, Alpha(Kit.Mint, .5f)); Add(shine);
            flame = new Sheet(Fire); Add(flame); Add(pal = new Sheet(Pal, 120, 120).Pivot(60, 110)); pal.style.opacity = 0; pot = new Sheet(Pot, 320, 190).Pivot(160, 176); Add(pot); lid = new Sheet(Lid, 280, 90).Pivot(140, 78); Add(lid); Add(new Sheet(Stove)); for (int i = 0; i < 2; i++) Add(knobs[i] = new Sheet(p => Line(p, 18, 18, 18, 6, 5.5f, Kit.Red), 36, 36).Pivot(18, 18)); Add(new Sheet(Dial)); green = new Sheet(Green); Add(green); needle = new Sheet(Needle, 300, 300).Pivot(150, 150); Add(needle); Add(new Sheet(p => { Disc(p, DialX, DialY + 4, 25, Alpha(Kit.Ink, .25f)); Disc(p, DialX, DialY + 2, 24, Kit.Dark(Kit.Red, .34f)); Disc(p, DialX, DialY - 1, 23, Kit.Red); Arc(p, DialX, DialY - 1, 15, 0, 360, 2.4f, Alpha(Color.white, .55f)); for (int i = 0; i < 4; i++) { var q = Polar(DialX, DialY - 1, 7, 45 + i * 90); Disc(p, q.x, q.y, 2.9f, Kit.Dark(Kit.Red, .55f)); } }));
            mood = Kit.Text("", 27, Kit.Grey, true).Middle(); mood.At(DialX - 100, DialY + 84).style.width = 200; Add(mood);
        }

        protected override void Play(float dt)
        {
            if (!lit) { if (!Held) return; lit = true; }
            // whoever needs longer gets a wider green, bit by bit
            age += dt; half = (Hard > 0 ? .088f : .125f) * (1 + .7f * Mathf.Clamp01((age - 18) / 25));
            speed += ((Held ? .60f : -.47f) - speed) * Ease.Towards(6.5f, dt); heat += speed * dt; if (heat <= 0 || heat >= 1) { if (heat >= 1 && !boiled) { boiled = true; rattle = 1; lidGo = -260; Noise("kettle_pop", .5f, .8f); Sparks.Burst(Sparks.Kind.Puff, new Vector2(PotX, PotY - 150), 7, 130, .9f, 22, Alpha(Kit.Cream, .8f)); } heat = Mathf.Clamp01(heat); speed = 0; } if (heat < .9f) boiled = false;
            if (leap >= 0) Leap(dt); else { goalT -= dt; if (goalT <= 0) { goalT = Rnd.Range(1.2f, 2.3f); goal = Mathf.Clamp(mid + Rnd.Range(.12f, .3f) * (Rnd.Chance(mid) ? -1 : 1), .22f, .84f); } mid = Mathf.SmoothDamp(mid, goal, ref midGo, .7f, Hard > 0 ? .15f : .11f, dt); if (Hard > 0 && !jumped && full > .45f) { jumped = true; leap = 0; Noise("find_pop", .4f, 1.4f); } }
            bubble -= dt * (.6f + heat * 2); if (bubble < 0 && heat > .15f) { bubble = 1; Noise("moka_bubble", .07f + .09f * inside, .75f + heat * .55f); }
            bool good = Mathf.Abs(heat - mid) < half; inside = Mathf.MoveTowards(inside, good ? 1 : 0, dt * 6); out_ = good ? 0 : out_ + dt; if (good) full += dt / Long; else if (out_ > .35f && leap < 0) full = Mathf.Max(0, full - dt * .045f);
            int now = Mathf.FloorToInt(full * 10); if (now > beat) { beat = now; if (full < 1) { Noise("puff_pick", .32f, .8f + now * .07f); Sparks.Throw(Sparks.Kind.Heart, new Vector2(PotX + chance.Range(-60f, 60f), PotY - 170), new Vector2(chance.Range(-30f, 30f), -110), 1.1f, 11, Kit.Rose); } }
            Progress(full); if (full < 1) return; full = 1; done = 0; inside = 1; lidGo = -900; Noise("kettle_whistle", .4f, 1.15f); Noise("good", .6f); for (int i = 0; i < 8; i++) Sparks.Throw(Sparks.Kind.Puff, new Vector2(PotX + (i - 3.5f) * 28, PotY - 158), Polar(0, 0, 250, 195 + i * 21.5f), .9f, 21 + i % 3 * 4, Alpha(Kit.Cream, .85f)); Sparks.Burst(Sparks.Kind.Heart, new Vector2(PotX, PotY - 170), 9, 250, 1.3f, 13, Kit.Rose, 120); Sparks.Throw(Sparks.Kind.Ring, new Vector2(DialX, DialY), default, .6f, 130, Kit.Honey); green.Bounce(.06f); Win();
        }

        // hard: the green part gets restless, jumps off the dial and lands somewhere else
        void Leap(float dt) { float was = leap; leap += dt; if (was < .7f && leap >= .7f) { mid = goal = mid > .53f ? Rnd.Range(.24f, .34f) : Rnd.Range(.72f, .82f); midGo = 0; goalT = 1.6f; Noise("steam_hop", .35f, 1.5f); } if (leap >= 1.15f) leap = -1; }

        protected override void Live(float dt)
        {
            if (done >= 0) done += dt; bool on = lit && Held && done < 0; fire = Mathf.Lerp(fire, on || done >= 0 ? 1 : .16f, Ease.Towards(9, dt)); flame.MarkDirtyRepaint(); glow.style.opacity = .15f + fire * .6f + heat * .25f; shine.style.opacity = inside * (.75f + .25f * Mathf.Sin(Clock * 7));
            float hot = Mathf.Clamp01((heat - mid - half) * 7), cold = lit ? Mathf.Clamp01((mid - half - heat) * 7) : 1; rattle = Mathf.MoveTowards(rattle, 0, dt * 1.6f); blink -= dt; if (blink < -.12f) blink = chance.Range(1.4f, 3.6f);
            float shiver = cold * Mathf.Sin(Clock * 46) * 2.2f * Sway + (hot + rattle) * Mathf.Sin(Clock * 60) * 2 * Sway, hum = inside * Mathf.Sin(Clock * 7.5f), jump = done >= 0 && done < 1.4f ? Mathf.Abs(Mathf.Sin(done * 8)) * 26 * (1 - done / 1.4f) * Sway : 0;
            pot.Pose(PotX - 160 + shiver, PotY - 176 - jump, 1 + hum * .022f * Sway + hot * .03f, 1 - hum * .03f * Sway + hot * .02f, hum * 1.2f * Sway); pot.MarkDirtyRepaint();
            knobs[0].Pose(PotX - 116, 395, 1, 1, fire * 130 - 40); knobs[1].Pose(PotX + 80, 395, 1, 1, 60 - heat * 120);
            lidGo += 1500 * dt; lidUp += lidGo * dt; if (lidUp > 0) { lidUp = 0; lidGo = lidGo > 130 ? -lidGo * .3f : 0; if (hot > .4f && chance.Chance(dt * 14)) { lidGo = -chance.Range(60f, 130f); Noise("cup_clink", .12f, 1.3f); } }
            // solved: a puff climbs out and wears the lid as a hat
            if (done > .05f) { float rise = Ease.OutBack((done - .05f) / .5f, 2.4f); lidUp = -68 * rise; lidGo = 0; pal.style.opacity = 1; pal.Pose(PotX - 60 + shiver, PotY - 126 - 114 * rise - jump, 1, 1 + .05f * Mathf.Sin(done * 16) * Sway, Mathf.Sin(done * 5) * 5 * Sway); }
            lid.Pose(PotX - 140 + shiver, PotY - 232 + lidUp - jump, 1, 1, hum * 2 * Sway + (lidUp < -1 ? Mathf.Sin(Clock * 30) * 5 * Sway : 0) + (done >= 0 ? Mathf.Sin(done * 5) * 10 : 0));
            steam -= dt * (.4f + heat * 2 + hot * 9 + (done >= 0 ? 5 : 0)); if (steam <= 0 && heat > .12f) { steam = .5f; float s = chance.Chance(.5f) ? -1 : 1; Sparks.Throw(Sparks.Kind.Puff, new Vector2(PotX + s * chance.Range(60f, 108f), PotY - 152), new Vector2(s * (20 + hot * 110), -60 - hot * 60), 1 + chance.Value * .5f, 10 + hot * 8 + chance.Value * 7, Alpha(Color.white, .7f)); }
            needle.style.translate = new Translate(DialX - 150, DialY - 150); needle.style.rotate = new Rotate(Angle(heat) + (1 - inside) * Mathf.Sin(Clock * 31) * .8f * Sway); green.MarkDirtyRepaint();
            mood.Say(done >= 0 ? "Perfect" : !lit ? "Brr" : leap >= .7f ? "Whoops" : leap >= 0 ? "Uh-oh" : inside > .5f ? "Lovely" : heat > mid ? "Too hot" : heat < .08f ? "Brr" : "Too cold"); mood.style.color = done >= 0 || inside > .5f ? More.Hex("1f9a6f") : lit && heat > mid ? Kit.Red : Kit.Blue;
        }

        static float Angle(float t) => 140 + t * 260;

        // ---- pictures ------------------------------------------------------------------------------

        static void Kitchen(Painter2D p)
        {
            Sky(p, More.Hex("3a2a72"), More.Hex("6b3a7d")); for (int y = 0; y < 5; y++) for (int x = 0; x < 9; x++) { float u = 40 + x * 88 + (y % 2) * 44, v = 34 + y * 84; Flake(p, u, v, 11, 2.2f, new Color(1, 1, 1, .07f)); }
            Box(p, 34, 62, 344, 14, 6, More.Hex("8a5a3c")); Box(p, 34, 72, 344, 6, 3, More.Hex("5d3a35")); Line(p, 74, 76, 74, 96, 4, Brass); Line(p, 74, 96, 74, 132, 9, More.Hex("b9c3e6")); Egg(p, 74, 146, 14, 19, More.Hex("b9c3e6")); Line(p, 338, 76, 338, 96, 4, Brass); Line(p, 338, 98, 338, 122, 9, Kit.Rose); for (int i = -2; i <= 2; i++) Bow(p, new Vector2(338, 120), new Vector2(338 + i * 13, 140), new Vector2(338, 166), 2.6f, More.Hex("b9c3e6"));
            Slab(p, 108, 26, 34, 36, 7, Kit.Teal, 0); Box(p, 105, 20, 40, 11, 5, Kit.Cream); Slab(p, 156, 34, 28, 28, 7, Kit.Honey, 0); Box(p, 153, 28, 34, 10, 5, Kit.Red); Slab(p, 262, 22, 38, 40, 9, Kit.Rose, 0); Box(p, 259, 16, 44, 11, 5, Kit.Cream); Heart(p, 281, 44, 8, Kit.Cream); Box(p, 0, 440, Puzzle.W, 40, 0, More.Hex("2b2350")); Seam(p, new Vector2(6, 452), new Vector2(754, 452), Alpha(Kit.Honey, .7f), 3, 11, 9);
        }

        static void Stove(Painter2D p)
        {
            Slab(p, PotX - 138, 366, 276, 96, 20, Kit.Teal, 8); Box(p, PotX - 130, 369, 260, 12, 6, Alpha(Color.white, .14f)); Box(p, PotX - 116, 350, 232, 18, 9, Kit.Ink); Box(p, PotX - 116, 350, 232, 6, 3, Alpha(Color.white, .18f)); Box(p, PotX - 62, 388, 124, 58, 22, Kit.Dark(Kit.Teal, .45f)); Box(p, PotX - 54, 394, 108, 46, 18, More.Hex("ff9a4a")); Box(p, PotX - 46, 402, 92, 34, 14, Kit.Honey); for (int i = -2; i <= 2; i++) Line(p, PotX + i * 20, 396, PotX + i * 20, 438, 5, Kit.Dark(Kit.Teal, .45f));
            for (int s = -1; s <= 1; s += 2) { Disc(p, PotX + s * 98, 416, 18, Kit.Dark(Kit.Teal, .45f)); Disc(p, PotX + s * 98, 413, 17, Kit.Cream); }
        }

        void Fire(Painter2D p)
        {
            for (int i = 0; i < 5; i++) { float k = i - 2, w = 46 - Mathf.Abs(k) * 5, h = (18 + fire * (66 - Mathf.Abs(k) * 10)) * (1 + .16f * Mathf.Sin(Clock * (11 + i) + i * 2)), lean = Mathf.Sin(Clock * (7 + i * .7f) + i) * 6 + k * fire * 11; Flame(p, PotX + k * 38, 354, w, h, lean, Kit.Red); Flame(p, PotX + k * 38, 354, w * .76f, h * .76f, lean * .7f, Kit.Orange); Flame(p, PotX + k * 38, 354, w * .48f, h * .5f, lean * .4f, Kit.Honey); }
        }

        // in its own sheet of 320 x 190, standing on y = 176
        void Pot(Painter2D p)
        {
            float hot = Mathf.Clamp01((heat - mid - half) * 7), cold = lit ? Mathf.Clamp01((mid - half - heat) * 7) : 1; var c = Color.Lerp(Color.Lerp(Cold, More.Hex("ef5350"), Mathf.Clamp01(heat / Mathf.Max(.1f, mid))), Hot, hot); if (done >= 0 || inside > .5f) c = Color.Lerp(c, More.Hex("f2555a"), .6f); var dark = Kit.Dark(c, .32f);
            for (int s = -1; s <= 1; s += 2) { Bow(p, new Vector2(160 + s * 112, 62), new Vector2(160 + s * 168, 66), new Vector2(160 + s * 108, 104), 19, Kit.Dark(Brass, .35f)); Bow(p, new Vector2(160 + s * 112, 60), new Vector2(160 + s * 166, 63), new Vector2(160 + s * 108, 101), 13, Brass); }
            Body(p, 0, 0, dark); Body(p, -5, -6, c); Body(p, -5, -6, c); for (int i = 0; i < Dots.Length; i++) Disc(p, Dots[i].x, Dots[i].y, Dots[i].z, Alpha(Color.white, .2f)); Egg(p, 56, 108, 6, 24, Alpha(Color.white, .34f), -8); Box(p, 34, 30, 252, 21, 10, dark); Box(p, 34, 27, 252, 19, 9, Kit.Light(c, .18f)); Seam(p, new Vector2(44, 36), new Vector2(276, 36), Alpha(Color.white, .6f), 2.4f, 9, 7);
            float x0 = 160, y0 = 98, shut = blink < 0 ? 0 : 1; var look = lit ? new Vector2(.9f, -.15f) : new Vector2(0, .1f); for (int s = -1; s <= 1; s += 2) { Egg(p, x0 + s * 60, y0 + 22, 15, 9, Alpha(Kit.Rose, .35f + .5f * inside + .3f * hot)); if (done >= 0 || inside > .5f && leap < 0) Glad(p, x0 + s * 36, y0, 15); else { Eye(p, x0 + s * 36, y0, 13 + hot * 3, shut * (cold > .5f ? .8f : 1), look); float up = -24 - hot * 6; Bow(p, new Vector2(x0 + s * 22, y0 + up - cold * 6), new Vector2(x0 + s * 37, y0 + up - 6 - cold * 2), new Vector2(x0 + s * 50, y0 + up + 2 + cold * 5), 4.5f, Kit.Ink); } }
            if (done >= 0) { p.fillColor = Kit.Ink; p.BeginPath(); p.Arc(new Vector2(x0, y0 + 20), 20, 0, 180); p.ClosePath(); p.Fill(); Egg(p, x0, y0 + 34, 11, 6, Kit.Rose); } else if (hot > .4f) { Egg(p, x0, y0 + 30, 11 + Mathf.Sin(Clock * 24), 13, Kit.Ink); Egg(p, x0, y0 + 35, 7, 6, Kit.Rose); } else if (cold > .5f) { p.strokeColor = Kit.Ink; p.lineWidth = 5; p.lineCap = LineCap.Round; p.lineJoin = LineJoin.Round; p.BeginPath(); float j = Mathf.Sin(Clock * 40) * 2; for (int i = 0; i <= 6; i++) { var q = new Vector2(x0 - 24 + i * 8, y0 + 28 + (i % 2 == 0 ? 4 + j : -4 - j)); if (i == 0) p.MoveTo(q); else p.LineTo(q); } p.Stroke(); } else Smile(p, x0, y0 + 22, 40, 9 + inside * 5);
        }
        static readonly Vector3[] Dots = { new Vector3(66, 78, 8), new Vector3(84, 148, 10), new Vector3(140, 64, 7), new Vector3(160, 158, 8), new Vector3(202, 66, 9), new Vector3(232, 150, 9), new Vector3(258, 84, 8) };
        static void Body(Painter2D p, float grow, float up, Color c) { float l = 42 - grow, r = 278 + grow, b = 176 + up; p.fillColor = c; p.BeginPath(); p.MoveTo(new Vector2(l, 40)); p.BezierCurveTo(new Vector2(l - 6, 118), new Vector2(l + 8, b), new Vector2(l + 66, b)); p.LineTo(new Vector2(r - 66, b)); p.BezierCurveTo(new Vector2(r - 8, b), new Vector2(r + 6, 118), new Vector2(r, 40)); p.ClosePath(); p.Fill(); }

        // who lives in the pot
        void Pal(Painter2D p) { Crayon.Puff(p, 60, 66, 44, More.Hex("cfc8ee")); Crayon.Puff(p, 60, 61, 44, Color.white); for (int s = -1; s <= 1; s += 2) { Glad(p, 60 + s * 15, 60, 8); Egg(p, 60 + s * 25, 70, 7, 4.5f, Kit.Rose); } p.fillColor = Kit.Ink; p.BeginPath(); p.Arc(new Vector2(60, 68), 8, 0, 180); p.ClosePath(); p.Fill(); }

        // in its own sheet of 280 x 90
        static void Lid(Painter2D p) { var c = Kit.Teal; Disc(p, 140, 22, 15, Kit.Dark(Kit.Honey, .34f)); Disc(p, 140, 19, 14, Kit.Honey); Disc(p, 135, 14, 4, Alpha(Color.white, .6f)); void Dome(float up, Color k) { p.fillColor = k; p.BeginPath(); p.MoveTo(new Vector2(26, 80 + up)); p.BezierCurveTo(new Vector2(44, 22 + up), new Vector2(236, 22 + up), new Vector2(254, 80 + up)); p.ClosePath(); p.Fill(); } Dome(0, Kit.Dark(c, .34f)); Dome(-5, c); Bow(p, new Vector2(62, 58), new Vector2(90, 42), new Vector2(120, 39), 6, Alpha(Color.white, .35f)); Box(p, 18, 73, 244, 14, 7, Kit.Dark(c, .34f)); Box(p, 18, 70, 244, 13, 6, Kit.Light(c, .12f)); }

        static void Dial(Painter2D p)
        {
            const float x = DialX, y = DialY; Disc(p, x, y + 12, 190, new Color(.04f, .02f, .14f, .32f)); Disc(p, x, y + 7, 187, Kit.Dark(Brass, .38f)); Disc(p, x, y, 187, Brass); Arc(p, x, y, 181, 200, 320, 5, Alpha(Color.white, .4f)); Disc(p, x, y, 170, Kit.Plum); Seam(p, x, y, 158, 0, 360, Alpha(Color.white, .16f), 3, 5, 12); Disc(p, x, y, 147, Kit.Linen); Disc(p, x, y + 2, 144, Paper);
            Arc(p, x, y, 110, 140, 400, 48, Alpha(Kit.Linen, .95f)); Arc(p, x, y, 110, 140, 178, 48, Color.Lerp(Paper, Kit.Sky, .45f)); Arc(p, x, y, 110, 362, 400, 48, Color.Lerp(Paper, Kit.Red, .42f)); Arc(p, x, y, 110, 172, 368, 48, Alpha(Kit.Linen, 1), LineCap.Butt); for (int i = 0; i <= 20; i++) { float a = 140 + i * 13; bool big = i % 5 == 0; var u = Polar(x, y, 139, a); var v = Polar(x, y, big ? 127 : 133, a); Line(p, u.x, u.y, v.x, v.y, big ? 4.5f : 3, Alpha(Kit.Ink, big ? .7f : .35f)); }
            var f = Polar(x, y, 110, 147); Flake(p, f.x, f.y, 15, 4, Kit.Blue); var h = Polar(x, y, 110, 393); Flame(p, h.x, h.y + 13, 25, 31, 2, Kit.Red); Flame(p, h.x, h.y + 13, 15, 19, 1, Kit.Honey);
        }

        void Green(Painter2D p)
        {
            const float x = DialX, y = DialY; if (full > .002f) { float to = 270 + 360 * full, lit_ = done >= 0 ? 1 : inside; Arc(p, x, y, 158, 270, to, 16, Color.Lerp(Kit.Orange, Kit.Honey, lit_)); Arc(p, x, y, 161, 270, to, 4, Alpha(Color.white, .35f)); var q = Polar(x, y, 158, to); if (done < 0) { Disc(p, q.x, q.y, 12 + 2 * inside * Mathf.Sin(Clock * 14), Kit.Honey); Star(p, q.x, q.y, 9, Clock * 90, Color.white); } }
            if (!lit) for (int i = 0; i < 6; i++) { float k = (i + Clock * 1.6f % 1) / 6, a0 = Mathf.Lerp(Angle(.07f), Angle(mid - half) - 6, k), z = Ease.Hump(k) * 15; var q = Polar(x, y, 110, a0); p.strokeColor = Alpha(Kit.Orange, Mathf.Clamp01(z / 6)); p.lineWidth = 7; p.lineCap = LineCap.Round; p.lineJoin = LineJoin.Round; p.BeginPath(); p.MoveTo(Polar(q.x, q.y, z * .8f, a0 - 45)); p.LineTo(Polar(q.x, q.y, z * .35f, a0 + 90)); p.LineTo(Polar(q.x, q.y, z * .8f, a0 + 225)); p.Stroke(); }
            float w = half, lift = 0; if (leap >= 0) { if (leap < .7f) { w *= 1 + .12f * Mathf.Sin(Clock * 40); lift = Mathf.Abs(Mathf.Sin(leap * 13)) * 5; } else w *= Ease.OutBack((leap - .7f) / .4f, 3); } float a = Angle(mid - w), b = Angle(mid + w); if (b - a < 1) return; var c = Color.Lerp(Kit.Mint, More.Hex("7bea9c"), inside * (.6f + .4f * Mathf.Sin(Clock * 9))); float r = 110 + lift;
            Band(p, x, y + 5, r, a, b, 52, 10, Kit.Dark(Kit.Mint, .4f)); Band(p, x, y, r, a, b, 52, 10, c); Seam(p, x, y, r + 18, a + 4, b - 4, Alpha(Color.white, .85f)); Seam(p, x, y, r - 18, a + 5, b - 5, Alpha(Color.white, .85f));
        }

        // points right in its own sheet of 300 x 300
        static void Needle(Painter2D p) { Line(p, 110, 150, 256, 150, 11, Kit.Ink); Line(p, 250, 150, 272, 150, 5, Kit.Ink); Line(p, 168, 150, 250, 150, 4, Kit.Red); Disc(p, 108, 150, 12, Kit.Ink); }
    }
}
