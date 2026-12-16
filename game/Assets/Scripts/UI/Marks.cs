using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace HotMitts
{
    /// <summary>
    /// Cloth tags over places in the world: what a toot has revealed, and where the goal is. Those outside the view wait at an oval around the middle and point the way.
    /// The nearest come first: a tag that would cover a nearer one hides behind it and is counted there.
    /// </summary>
    public class Marks : VisualElement
    {
        class Tag : VisualElement
        {
            public Mark Of; public Vector3 World; public float Away, Z, Left, Seen, Size = 1, Open, Wait, Side, Hide = 1, Beat; public Vector2 Spot; public bool Here, Covered, Goal; public int Behind, told = -1; public string Icon;
            public readonly Cloth Patch; public readonly VisualElement Body = Kit.Box(), Picture; public readonly Drawing Tail, Arrow; public readonly Fat Far, More_;
            public Tag(bool goal)
            {
                Goal = goal; float d = goal ? 66 : 54; pickingMode = PickingMode.Ignore; this.At(0, 0).Size(0, 0); usageHints = UsageHints.DynamicTransform; Body.usageHints = UsageHints.DynamicTransform; Patch = new Cloth(goal ? Kit.Honey : Kit.Cream, goal ? 22 : 18, 4, goal ? Color.white : Trim.Alpha(Kit.Orange, .6f), 5);
                Tail = new Drawing((p, r) => { Point(p, r, new Vector2(r.width / 2, r.height), new Vector2(2, 0), new Vector2(r.width - 2, 0)); }).At(-12, d / 2 + 1).Size(24, 15); Arrow = new Drawing((p, r) => { Point(p, r, new Vector2(r.width, r.height / 2), new Vector2(3, 2), new Vector2(3, r.height - 2)); }).At(d / 2 + 5, -14).Size(20, 28); Arrow.style.transformOrigin = new TransformOrigin(-d / 2 - 5, 14);
                Picture = Kit.Icon(null, d - 4).Fill(); Picture.style.width = Picture.style.height = StyleKeyword.Auto; Patch.Add(Picture); Far = new Fat(goal ? 24 : 21, Color.white); More_ = new Fat(20, Color.white);
                Add(Body); Body.At(0, 0).With(Tail, Arrow, Patch.At(-d / 2, -d / 2).Size(d, d), Kit.Centre(Far).At(-50, d / 2 - 14).Size(100, 28), Kit.Centre(More_).At(d / 2 - 26, -d / 2 - 13).Size(44, 26));
            }
            void Point(Painter2D p, Rect r, Vector2 a, Vector2 b, Vector2 c) { p.fillColor = Goal ? Kit.Dark(Kit.Honey, .34f) : Kit.Dark(Kit.Cream, .34f); p.BeginPath(); p.MoveTo(a); p.LineTo(b); p.LineTo(c); p.ClosePath(); p.lineJoin = LineJoin.Round; p.strokeColor = Trim.Alpha(Kit.Ink, .5f); p.lineWidth = 3; p.Stroke(); p.Fill(); }
        }
        readonly Dictionary<Mark, Tag> known = new Dictionary<Mark, Tag>(); readonly List<Tag> all = new List<Tag>(), spare = new List<Tag>(); readonly Tag goal = new Tag(true); float time;

        public Marks() { pickingMode = PickingMode.Ignore; this.Fill(); Add(goal); goal.Show(false); }
        public void Clear_() { foreach (var t in all) { t.Show(false); spare.Add(t); } all.Clear(); known.Clear(); goal.Open = 0; goal.Show(false); }

        /// <summary>Where a point of the world is on a panel of this size. z: how far in front of the camera; what is behind it comes out on the side to turn to.</summary>
        public static Vector3 Point(Eye eye, Vector3 at, float W, float H) { var q = Quaternion.Inverse(eye.T.rotation) * (at - eye.T.position); float f = .5f * H / Mathf.Tan(eye.Cam.fieldOfView * .5f * Mathf.Deg2Rad) / Mathf.Max(Mathf.Abs(q.z), .05f); return new Vector3(W * .5f + q.x * f, H * .5f - q.y * f, q.z); }

        static Color Cloth(string icon) => icon switch { "button" => More.Hex("c6f0de"), "keepsake" => More.Hex("ffe3a3"), "spool" => More.Hex("ffd0da"), "geyser" => More.Hex("c4e6fb"), "ice" => More.Hex("dcecff"), "bundle" => More.Hex("ffc9a3"), _ => Kit.Cream };

        public void Tick(Valley v, float W, float H, float dt, bool calm)
        {
            time += dt; var me = v.Hero.Feet; foreach (var t in all) t.Here = false;
            foreach (var m in v.Marks)
            {
                if (!known.TryGetValue(m, out var t)) { if (spare.Count > 0) { t = spare[spare.Count - 1]; spare.RemoveAt(spare.Count - 1); } else Add(t = new Tag(false)); t.Of = m; known[m] = t; all.Add(t); t.Open = 0; t.Hide = 1; t.told = -1; t.Wait = Mathf.Min(1.2f, (m.At - me).magnitude / 70); if (t.Icon != m.Icon) { t.Icon = m.Icon; Kit.Show(t.Picture, m.Icon); t.Patch.Colour = Cloth(m.Icon); } t.Show(true); }
                t.Here = true; t.World = m.At; t.Left = m.Left;
            }
            for (int i = all.Count - 1; i >= 0; i--) { var t = all[i]; if (t.Here) { t.Away = (t.World - me).magnitude; continue; } t.Left = 0; t.Open -= dt * 4; if (t.Open > 0) continue; t.Show(false); known.Remove(t.Of); t.Of = null; all.RemoveAt(i); spare.Add(t); }
            for (int i = 1; i < all.Count; i++) { var t = all[i]; int k = i; while (k > 0 && all[k - 1].Away > t.Away) { all[k] = all[k - 1]; k--; } all[k] = t; }
            var g = v.Guide.GoalAt; if (g != null) { goal.World = g.Value; goal.Away = (g.Value - me).magnitude; string icon = v.Guide.GoalMark ?? v.Guide.GoalIcon; if (icon != goal.Icon) { goal.Icon = icon; Kit.Show(goal.Picture, goal.Icon); goal.Open = 0; } goal.Left = 9; goal.Open = Mathf.Min(1, goal.Open + dt * 3); } else goal.Open = Mathf.Max(0, goal.Open - dt * 4); goal.Show(goal.Open > 0); goal.Behind = 0; goal.Covered = false;
            if (goal.Open > 0) Place(goal, v, W, H, dt, calm);
            for (int i = 0; i < all.Count; i++)
            {
                var t = all[i]; t.Behind = 0; if (t.Here) { t.Wait -= dt; if (t.Wait <= 0) t.Open = Mathf.Min(1, t.Open + dt * 3.4f); } Place(t, v, W, H, dt, calm); t.Covered = false; if (t.Wait > 0) continue;
                if (goal.Open > 0 && Close(t, goal)) { t.Covered = true; goal.Behind++; continue; } for (int k = 0; k < i; k++) { var o = all[k]; if (o.Covered || o.Wait > 0 || !Close(t, o)) continue; t.Covered = true; o.Behind++; break; }
            }
            if (goal.Open > 0) Dress(goal, dt, calm); foreach (var t in all) Dress(t, dt, calm);
        }
        // a hidden tag comes back a little later than it goes, so that nothing flickers
        static bool Close(Tag a, Tag b) { float near = (a.Covered ? 30 : 24) * (a.Size + b.Size); var d = a.Spot - b.Spot; return Mathf.Abs(d.x) < near && Mathf.Abs(d.y) < near * 1.25f; }

        void Place(Tag t, Valley v, float W, float H, float dt, bool calm)
        {
            var p = Point(v.Eye, t.World, W, H); t.Z = p.z; var c = new Vector2(W * .5f, H * .47f); var d = new Vector2(p.x, p.y) - c; float rx = W * .5f - 120, ry = H * .5f - 165; float k = Mathf.Sqrt(d.x * d.x / (rx * rx) + d.y * d.y / (ry * ry)); bool off = p.z < .3f || k > 1; if (off) { if (k < .001f) { d = Vector2.up; k = 1 / ry; } d /= k; }
            t.Side = Mathf.MoveTowards(t.Side, off ? 1 : 0, dt * 7); t.Size = t.Goal ? 1 : Mathf.Lerp(1, .68f, Mathf.InverseLerp(25, 105, t.Away)); t.Spot = c + d + Vector2.up * ((t.Goal ? -50 : -42) * t.Size * (1 - t.Side)); if (off || t.Side > 0) t.Arrow.Turn(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg); if (t.Goal && !calm) t.Beat = Mathf.Sin(time * 3.4f);
        }
        void Dress(Tag t, float dt, bool calm)
        {
            t.Hide = Mathf.MoveTowards(t.Hide, t.Covered ? 0 : 1, dt * 6); float near = t.Goal ? Mathf.InverseLerp(2.6f, 5, t.Away) : Mathf.Lerp(.35f, 1, Mathf.InverseLerp(2, 5, t.Away)), a = Mathf.Clamp01(t.Open * 3) * t.Hide * Mathf.Clamp01(t.Left / 2.5f + (t.Here ? .15f : 1)) * near; t.Body.Fade(a); if (a <= .01f) return;
            t.Move(Mathf.Round(t.Spot.x * 2) / 2, Mathf.Round((t.Spot.y + t.Beat * 4) * 2) / 2); t.Zoom(t.Size * (calm ? 1 : .4f + .6f * Ease.OutBack(t.Open, 2.2f)) * (.7f + .3f * t.Hide)); t.Tail.Fade(1 - t.Side * 2); t.Arrow.Fade(t.Side * 2 - 1); t.Far.Say(Trim.Metres(t.Away)); if (t.Behind != t.told) { t.told = t.Behind; t.More_.Say(t.Behind > 0 ? "+" + t.Behind : ""); }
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
