using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace HotMitts
{
    /// <summary>
    /// Cloth tags over places in the world: what a toot has revealed, and where the goal is. Those outside the view wait at an oval around the middle and point the way.
    /// Never more than a handful: the goal, the nearest of every kind, and then whatever is closest. When one is taken the next moves up, so in the end a toot leads to all of them.
    /// Things that lie on each other share one tag with a count, and nobody but the goal says how far it is: the size of a tag tells that well enough.
    /// </summary>
    public class Marks : VisualElement
    {
        class Tag : VisualElement
        {
            public Mark Of; public Vector3 World; public float Away, Left, Size = 1, Open, Wait, Side, Hide = 1, Shy = 1, Beat, Bent, Push; public Vector2 Spot; public bool Here, Covered, Goal; public int Behind, Turned, told = -1; public string Icon;
            public readonly Cloth Patch; public readonly VisualElement Body = Kit.Box(), Picture; public readonly Drawing Tail, Arrow; public readonly Fat Far; public readonly VisualElement Count = Kit.Box(); public readonly Label More_ = Kit.Text("", 19, Kit.Cream);
            public Tag(bool goal)
            {
                Goal = goal; float d = goal ? 66 : 54; pickingMode = PickingMode.Ignore; this.At(0, 0).Size(0, 0); usageHints = UsageHints.DynamicTransform; Body.usageHints = UsageHints.DynamicTransform; Patch = new Cloth(goal ? Kit.Honey : Kit.Cream, goal ? 22 : 18, 4, goal ? Color.white : Trim.Alpha(Kit.Orange, .6f), 5);
                Tail = new Drawing((p, r) => { Point(p, r, new Vector2(r.width / 2, r.height), new Vector2(2, 0), new Vector2(r.width - 2, 0)); }).At(-12, d / 2 + 1).Size(24, 15); Arrow = new Drawing((p, r) => { Point(p, r, new Vector2(r.width, r.height / 2), new Vector2(3, 2), new Vector2(3, r.height - 2)); }).At(d / 2 + 5, -14).Size(20, 28); Arrow.style.transformOrigin = new TransformOrigin(-d / 2 - 5, 14);
                Picture = Kit.Icon(null, d - 4).Fill(); Picture.style.width = Picture.style.height = StyleKeyword.Auto; Patch.Add(Picture); Far = goal ? new Fat(24, Color.white) : null; Trim.Pill(Count, 14, .92f); Count.style.alignItems = Align.Center; Count.style.justifyContent = Justify.Center; Count.Add(More_); Count.Show(false);
                Add(Body); Body.At(0, 0).With(Tail, Arrow, Patch.At(-d / 2, -d / 2).Size(d, d), Count.At(d / 2 - 19, -d / 2 - 12).Size(38, 28)); if (goal) Body.Add(Kit.Centre(Far).At(-50, d / 2 - 14).Size(100, 28));
            }
            void Point(Painter2D p, Rect r, Vector2 a, Vector2 b, Vector2 c) { p.fillColor = Goal ? Kit.Dark(Kit.Honey, .12f) : Kit.Dark(Kit.Cream, .06f); p.BeginPath(); p.MoveTo(a); p.LineTo(b); p.LineTo(c); p.ClosePath(); p.lineJoin = LineJoin.Round; p.strokeColor = Trim.Alpha(Kit.Ink, .5f); p.lineWidth = 3; p.Stroke(); p.Fill(); }
        }
        readonly Dictionary<Mark, Tag> known = new Dictionary<Mark, Tag>(); readonly List<Tag> all = new List<Tag>(), spare = new List<Tag>(); readonly Tag goal = new Tag(true); float time, sort; int had; Vector2 him; float wide;
        const int Most = 6; const float Early = .10f, Close_ = 35; readonly List<Mark> near = new List<Mark>(), shown = new List<Mark>();

        public Marks() { pickingMode = PickingMode.Ignore; this.Fill(); Add(goal); goal.Show(false); }
        public void Clear_() { foreach (var t in all) { t.Show(false); spare.Add(t); } all.Clear(); known.Clear(); shown.Clear(); had = -1; goal.Open = 0; goal.Show(false); }

        /// <summary>Where a point of the world is on a panel of this size. z: how far in front of the camera; what is behind it comes out on the side to turn to.</summary>
        public static Vector3 Point(Eye eye, Vector3 at, float W, float H) { var q = Quaternion.Inverse(eye.T.rotation) * (at - eye.T.position); float f = .5f * H / Mathf.Tan(eye.Cam.fieldOfView * .5f * Mathf.Deg2Rad) / Mathf.Max(Mathf.Abs(q.z), .05f); return new Vector3(W * .5f + q.x * f, H * .5f - q.y * f, q.z); }

        static Color Cloth(string icon) => icon switch { "button" => More.Hex("c6f0de"), "keepsake" => More.Hex("ffe3a3"), "spool" => More.Hex("ffd0da"), "geyser" => More.Hex("c4e6fb"), "ice" => More.Hex("dcecff"), "bundle" => More.Hex("ffc9a3"), _ => Kit.Cream };

        /// <summary>A bit for every kind of thing. All helpers are one kind.</summary>
        static int Kind(Mark m) => m.Of is Helper ? 2 : m.Icon switch { "bundle" => 1, "button" => 4, "keepsake" => 8, "spool" => 16, "geyser" => 32, _ => 64 };
        static float Small(float away) => Mathf.Lerp(1, .68f, Mathf.InverseLerp(25, 105, away));

        /// <summary>Who gets a tag: the bundle, the nearest of every kind, then the nearest of the rest. While the valley is still white, only what is close by: the far end of the valley is no use to anybody yet.</summary>
        void Choose(Valley v, Vector3 me, float H)
        {
            near.Clear(); foreach (var m in v.Marks) { m.On = null; m.With = 0; m.Away = (m.At - me).magnitude; m.Rank = m.Away * (known.ContainsKey(m) ? .85f : 1); int k = near.Count; near.Add(m); while (k > 0 && near[k - 1].Rank > m.Rank) { near[k] = near[k - 1]; k--; } near[k] = m; }
            shown.Clear(); bool aim = goal.Open > 0 || v.Guide.GoalAt != null; int room = aim ? Most - 1 : Most, kinds = 0; var eye = v.Eye.T.position; float f = .5f * H / Mathf.Tan(v.Eye.Cam.fieldOfView * .5f * Mathf.Deg2Rad);
            for (int pass = 0; pass < 3; pass++) for (int i = 0; i < near.Count; i++)
            {
                var m = near[i]; int kind = Kind(m); if (m.On != null || pass == 0 && kind != 1 || pass == 1 && (kinds & kind) != 0) continue; if (aim && (kind != 1 || v.Guide.GoalIcon == "bundle") && (m.At - v.Guide.GoalAt.GetValueOrDefault(goal.World)).Flat().sqrMagnitude < 9 || i > 0 && kind > 2 && m.Away > Close_ && v.Thaw < Early) { m.On = m; continue; }     // the goal leads there already, or it is too far
                var dir = (m.At - eye).normalized; foreach (var o in shown) { float d = (known.ContainsKey(m) ? 22 : 27) * (Small(m.Away) + Small(o.Away)) / f; if (((o.At - eye).normalized - dir).sqrMagnitude < d * d) { m.On = o; o.With++; kinds |= kind; break; } } if (m.On != null || shown.Count >= room) continue;
                m.On = m; shown.Add(m); kinds |= kind;
            }
        }

        /// <param name="hold">a scene has just ended: the goal waits a moment before it shows up</param>
        public void Tick(Valley v, float W, float H, float dt, bool calm, bool hold)
        {
            time += dt; var me = v.Hero.Feet; foreach (var t in all) t.Here = false; if ((sort -= dt) <= 0 || had != v.Marks.Count) { sort = .2f; had = v.Marks.Count; Choose(v, me, H); }
            var body = Point(v.Eye, v.Hero.Chest, W, H); him = body; wide = body.z > .3f ? 1.3f * .5f * H / Mathf.Tan(v.Eye.Cam.fieldOfView * .5f * Mathf.Deg2Rad) / body.z : 0;
            foreach (var m in shown)
            {
                if (!known.TryGetValue(m, out var t)) { if (spare.Count > 0) { t = spare[spare.Count - 1]; spare.RemoveAt(spare.Count - 1); } else Add(t = new Tag(false)); t.Of = m; known[m] = t; all.Add(t); t.Open = 0; t.Hide = 1; t.Turned = 0; t.told = -1; t.Shy = 1; t.Wait = m.Left > m.Full - 1.5f ? Mathf.Min(1.2f, m.Away / 70) : .1f; if (t.Icon != m.Icon) { t.Icon = m.Icon; Kit.Show(t.Picture, m.Icon); t.Patch.Colour = Cloth(m.Icon); } t.Show(true); }
                t.Here = true; t.World = m.At; t.Left = m.Left; t.Behind = m.With;
            }
            for (int i = all.Count - 1; i >= 0; i--) { var t = all[i]; if (t.Here) { t.Away = (t.World - me).magnitude; continue; } t.Left = 0; t.Open -= dt * 4; if (t.Open > 0) continue; t.Show(false); known.Remove(t.Of); t.Of = null; all.RemoveAt(i); spare.Add(t); }
            for (int i = 1; i < all.Count; i++) { var t = all[i]; int k = i; while (k > 0 && all[k - 1].Away > t.Away) { all[k] = all[k - 1]; k--; } all[k] = t; }
            var g = v.Guide.GoalAt; if (g != null && !(hold && goal.Open <= 0)) { goal.World = g.Value; goal.Away = (g.Value - me).magnitude; string icon = v.Guide.GoalMark ?? v.Guide.GoalIcon; if (icon != goal.Icon) { goal.Icon = icon; Kit.Show(goal.Picture, goal.Icon); goal.Open = 0; } goal.Left = 9; goal.Open = Mathf.Min(1, goal.Open + dt * 3); } else goal.Open = Mathf.Max(0, goal.Open - dt * 4); goal.Show(goal.Open > 0); goal.Behind = 0; goal.Covered = false;
            if (goal.Open > 0) Place(goal, v, W, H, dt, calm);
            for (int i = 0; i < all.Count; i++)
            {
                var t = all[i]; if (!t.Here) t.Behind = 0; if (t.Here) { t.Wait -= dt; if (t.Wait <= 0) t.Open = Mathf.Min(1, t.Open + dt * 3.4f); } Place(t, v, W, H, dt, calm); t.Covered = false; if (t.Wait > 0) continue;
                // the bundle never hides behind another tag: it moves over
                bool own = t.Icon == "bundle"; if (own) { t.Push = Mathf.MoveTowards(t.Push, goal.Open > 0 && Close(t, goal) ? 1 : 0, dt * 5); if (t.Push > 0) t.Spot.y = Mathf.Lerp(t.Spot.y, goal.Spot.y + (goal.Spot.y < H * .4f ? 96 : -82), Ease.InOut(t.Push)); continue; }
                if (goal.Open > 0 && Close(t, goal)) { t.Covered = true; goal.Behind += 1 + t.Behind; continue; } for (int k = 0; k < all.Count; k++) { var o = all[k]; if (k == i || k > i && o.Icon != "bundle" || o.Covered || o.Wait > 0 || !Close(t, o)) continue; t.Covered = true; o.Behind += 1 + t.Behind; break; }
            }
            if (goal.Open > 0) Dress(goal, dt, calm); foreach (var t in all) Dress(t, dt, calm);
        }
        // a hidden tag comes back a little later than it goes, so that nothing flickers
        static bool Close(Tag a, Tag b) { float near = (a.Covered ? 30 : 24) * (b.Goal ? 1.25f : 1) * (a.Size + b.Size); var d = a.Spot - b.Spot; return Mathf.Abs(d.x) < near && Mathf.Abs(d.y) < near * 1.25f; }

        void Place(Tag t, Valley v, float W, float H, float dt, bool calm)
        {
            var p = Point(v.Eye, t.World, W, H); var c = new Vector2(W * .5f, H * .47f); var d = new Vector2(p.x, p.y) - c; float rx = W * .5f - 120, ry = H * .5f - 165; float k = Mathf.Sqrt(d.x * d.x / (rx * rx) + d.y * d.y / (ry * ry)); bool off = p.z < .3f || k > 1; var e = d; if (off)
            {
                // round the oval. What lies behind waits at its lower ends, to the left or to the right, and never below Coalby among the buttons
                if (k < .001f) { d = Vector2.up; k = 1 / ry; } d /= k; float a = Mathf.Atan2(d.x / rx, -d.y / ry) * Mathf.Rad2Deg, b = Mathf.Abs(a); if (t.Turned == 0 || b < 172) { int s = a < 0 ? -1 : 1; if (t.Turned == -s && b > 90) t.Open = Mathf.Min(t.Open, .01f); t.Turned = s; } bool thumb = Controls.Now == Controls.Kind.Touch && t.Turned > 0 != App.Me.Profile.leftHanded; float low = thumb ? 94 : 100; if (b > low) b = low + (b - low) * (thumb ? .07f : .32f); /* above the thumb's buttons */ e = new Vector2(Mathf.Sin(b * Mathf.Deg2Rad) * rx * t.Turned, -Mathf.Cos(b * Mathf.Deg2Rad) * ry);
            }
            else t.Turned = 0;
            t.Bent = t.Open <= .02f ? off ? 1 : 0 : Mathf.MoveTowards(t.Bent, off ? 1 : 0, dt * 5); d = Vector2.Lerp(d, e, Ease.InOut(t.Bent));
            t.Side = Mathf.MoveTowards(t.Side, off ? 1 : 0, dt * 7); t.Size = t.Goal ? 1 : Small(t.Away); t.Spot = c + d + Vector2.up * ((t.Goal ? -50 : -42) * t.Size * (1 - t.Side)); if (off || t.Side > 0) t.Arrow.Turn(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg); if (t.Goal && !calm) t.Beat = Mathf.Sin(time * 3.4f);
            t.Shy = Mathf.MoveTowards(t.Shy, wide > 0 && !off ? Mathf.InverseLerp(wide * .8f, wide * 1.15f + 30 * t.Size, (t.Spot - him).magnitude) : 1, dt * 5);     // nothing sits on Coalby
        }
        void Dress(Tag t, float dt, bool calm)
        {
            t.Hide = Mathf.MoveTowards(t.Hide, t.Covered ? 0 : 1, dt * 6); float near = t.Goal ? Mathf.InverseLerp(2.6f, 5, t.Away) : Mathf.Lerp(.35f, 1, Mathf.InverseLerp(2, 5, t.Away)), a = Mathf.Clamp01(t.Open * 3) * t.Hide * Mathf.Clamp01(t.Left / 2.5f + (t.Here ? .15f : 1)) * near * Mathf.Lerp(t.Goal ? .3f : .12f, 1, t.Shy); if (t.Goal && t.Icon == "sun") a *= t.Side; /* nobody needs a sign in front of the Sun's face to find him */ t.Body.Fade(a); if (a <= .01f) return;
            t.Move(Mathf.Round(t.Spot.x * 2) / 2, Mathf.Round((t.Spot.y + t.Beat * 4) * 2) / 2); t.Zoom(t.Size * (calm ? 1 : .4f + .6f * Ease.OutBack(t.Open, 2.2f)) * (.7f + .3f * t.Hide)); t.Tail.Fade(1 - t.Side * 2); t.Arrow.Fade(t.Side * 2 - 1); t.Far?.Say(Trim.Metres(t.Away)); if (t.Behind != t.told) { t.told = t.Behind; t.Count.Show(t.Behind > 0); if (t.Behind > 0) t.More_.Say("+" + Trim.Num(t.Behind)); } if (t.Behind > 0) t.Count.Zoom(1 / t.Size);
        }
    }

    /// <summary>What somebody says, in a cloth bubble above their head. It is typed out, follows them, and goes again.</summary>
    public class Bubbles : VisualElement
    {
        class One { public Transform Who; public string Text; public float Age, Stay, Up, Open; public int Shown; public VisualElement Root, Body; public Label Words; public float Pitch; public bool Going; }
        readonly List<One> all = new List<One>(), spare = new List<One>();
        public Bubbles() { pickingMode = PickingMode.Ignore; this.Fill(); } public void Clear_() { foreach (var o in all) { o.Root.Show(false); spare.Add(o); } all.Clear(); }

        public void Say(Transform who, string text)
        {
            One o = null; foreach (var q in all) if (q.Who == who) o = q; if (o == null) { if (spare.Count > 0) { o = spare[spare.Count - 1]; spare.RemoveAt(spare.Count - 1); } else o = Make(); all.Add(o); o.Open = 0; }
            o.Who = who; o.Text = text; o.Age = 0; o.Shown = -1; o.Going = false; o.Stay = 2.6f + text.Length * .055f; o.Root.Show(true); o.Pitch = .82f + (Mathf.Abs(who.name.GetHashCode()) % 100) * .0055f; float top = 1.2f; foreach (var r in who.GetComponentsInChildren<Renderer>()) top = Mathf.Max(top, r.bounds.max.y - who.position.y); o.Up = Mathf.Min(top, 4) + .15f;
        }
        One Make()
        {
            var o = new One { Root = Kit.Box().At(0, 0).Size(0, 0), Body = Kit.Box(), Words = Kit.Text("", 25, Kit.Ink).Wrap(330) }; o.Root.usageHints = UsageHints.DynamicTransform; var tail = new Drawing((p, r) => { p.BeginPath(); p.MoveTo(new Vector2(6, 0)); p.QuadraticCurveTo(new Vector2(14, 12), new Vector2(10, 26)); p.QuadraticCurveTo(new Vector2(28, 18), new Vector2(34, 0)); p.ClosePath(); p.fillColor = Kit.Dark(Kit.Cream, .34f); p.Fill(); p.BeginPath(); p.MoveTo(new Vector2(8, -6)); p.QuadraticCurveTo(new Vector2(15, 6), new Vector2(12, 18)); p.QuadraticCurveTo(new Vector2(26, 12), new Vector2(32, -6)); p.ClosePath(); p.fillColor = Kit.Cream; p.Fill(); });
            o.Body.Add(new Cloth(Kit.Cream, 22, 5, Trim.Alpha(Kit.Teal, .7f), 6).Fill()); tail.At(null, null, null, -25).Size(40, 26); tail.style.left = Length.Percent(50); tail.style.marginLeft = -20; o.Body.Add(tail); o.Body.Add(o.Words.Middle()); o.Body.Pad(24, 15); o.Body.style.position = Position.Absolute; o.Body.style.translate = new Translate(Length.Percent(-50), Length.Percent(-100)); o.Root.Add(o.Body); o.Words.style.minWidth = 40; Add(o.Root); return o;
        }
        public void Tick(Valley v, float W, float H, float dt)
        {
            for (int i = all.Count - 1; i >= 0; i--)
            {
                var o = all[i]; o.Age += dt; if (!o.Who || o.Age > o.Stay) o.Going = true; o.Open = Mathf.MoveTowards(o.Open, o.Going ? 0 : 1, dt * 5); if (o.Going && o.Open <= 0) { o.Root.Show(false); all.RemoveAt(i); spare.Add(o); continue; } if (!o.Who) continue;
                int n = Mathf.Min(o.Text.Length, (int)(o.Age * 40)); if (n != o.Shown) { if (n / 3 != o.Shown / 3 || o.Shown < 0) v.Sound.At("talk", o.Who.position, .5f, o.Pitch, 30, .12f); o.Shown = n; o.Words.Say(n >= o.Text.Length ? o.Text : o.Text.Substring(0, n) + "<alpha=#00>" + o.Text.Substring(n)); }
                var p = Marks.Point(v.Eye, o.Who.position + Vector3.up * o.Up, W, H); bool seen = p.z > .5f && p.z < 55; o.Root.Fade(seen ? Mathf.Clamp01(o.Open * 2) : 0); if (!seen) continue; float s = Mathf.Clamp(11 / p.z, .72f, 1), half = o.Body.resolvedStyle.width * .5f * s, tall = o.Body.resolvedStyle.height * s; if (!(half > 0)) half = tall = 100; o.Root.Move(Mathf.Clamp(p.x, half + 20, W - half - 20), Mathf.Clamp(p.y - 24 * s, tall + 120, H - 170)); o.Root.Zoom(s * (.5f + .5f * Ease.OutBack(o.Open, 2)));
            }
        }
    }
}
