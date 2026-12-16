using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HotMitts
{
    /// <summary>Houses, trees, fences, the stream and the mountains. Snow slides off and crowns burst open when the place they stand in thaws.</summary>
    public class Scenery : MonoBehaviour
    {
        class Item { public Puppet P; public Transform Snow, Crown, Lit, Trunk; public int Heap; public Vector3 At; public float K, Want, V, CrownSize; public bool Pine, Done; public string Model; }
        readonly List<Item> items = new List<Item>(); Valley v; readonly List<(Transform t, Vector3 axis, float speed, Item of)> turning = new List<(Transform, Vector3, float, Item)>(); int at; Item clock; float bell;
        static readonly HashSet<string> Walls = new HashSet<string> { "cottage_a", "cottage_b", "cottage_c", "bakery", "clock_tower", "windmill", "bandstand", "greenhouse", "barn", "well", "bridge", "jetty", "stall", "gate", "arch", "rock_2", "rock_3", "rowboat", "birdbath", "swing", "stones", "rock_1" };

        public void Build(Valley valley)
        {
            v = valley;
            foreach (var q in Plan.Props)
            {
                if (!Art.Has(q.Model)) { if (missing.Add(q.Model)) Debug.LogWarning("No model for prop " + q.Model); continue; } bool tree = q.Model.StartsWith("tree") || q.Model.StartsWith("pine") || q.Model == "willow", bush = q.Model.StartsWith("bush"), cliff = q.Model.StartsWith("cliff");
                var p = Art.Make(q.Model, transform, tree || bush ? Art.ToyTree : Art.Toy); float y = Ground.At(q.At); if (q.Model.StartsWith("rock") || cliff) y -= .25f * q.Size; if (q.Model == "bridge") y = Plan.WaterY + 1.0f; if (q.Model == "jetty" || q.Model == "rowboat" && Plan.ToStream(q.At) < 4 | (Plan.Pond - q.At).magnitude < Plan.PondR) y = Plan.WaterY + .05f; p.T.position = new Vector3(q.At.x, y, q.At.y); p.T.rotation = Quaternion.Euler(0, q.Turn, 0); p.T.localScale = Vector3.one * q.Size; if (cliff || p.T.position.magnitude > 108) p.Shadows(false);
                var it = new Item { P = p, Heap = q.Heap, At = p.T.position, Snow = p["snow"], Crown = p["crown"], Lit = p["lit"], Trunk = p["trunk"], Model = q.Model, Pine = q.Model.StartsWith("pine") }; items.Add(it); if (it.Lit) it.Lit.gameObject.SetActive(false); if (it.Crown) it.CrownSize = it.Crown.localScale.x;
                if (q.Solid) Solid(p, q.Model, tree);
                if (q.Model == "windmill" && p["sails"]) turning.Add((p["sails"], Vector3.forward, 34, it)); if (q.Model == "clock_tower") clock = it;
            }
            Water(); Mountains();
        }
        readonly HashSet<string> missing = new HashSet<string>();

        void Solid(Puppet p, string model, bool tree)
        {
            if (tree) { var c = p.Go.AddComponent<CapsuleCollider>(); c.radius = .34f; c.height = 4; c.center = Vector3.up * 1.8f; return; } if (model == "lantern_post" || model == "scarecrow") { var c = p.Go.AddComponent<CapsuleCollider>(); c.radius = .2f; c.height = 3.2f; c.center = Vector3.up * 1.6f; return; }
            var body = p["body"] ? p["body"] : p.T.childCount > 0 ? p.T.GetChild(0) : null; if (!body) return; var f = body.GetComponent<MeshFilter>(); if (!f) return; if (Walls.Contains(model)) { body.gameObject.AddComponent<MeshCollider>().sharedMesh = f.sharedMesh; return; } var b = body.gameObject.AddComponent<BoxCollider>(); b.center = f.sharedMesh.bounds.center; b.size = f.sharedMesh.bounds.size * .9f;
        }

        void Water()
        {
            var m = Art.New("Water"); var pos = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>(); var line = Plan.Stream; float along = 0; Vector2 last = line[0]; int steps = 0;
            for (int i = 0; i + 1 < line.Length; i++) for (int k = 0; k < 6; k++) { float t = k / 6f; Vector2 P(int j) => line[Mathf.Clamp(j, 0, line.Length - 1)]; Vector2 a = P(i - 1), b = P(i), c = P(i + 1), d = P(i + 2); var p = .5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t); var dir = (c - b).normalized; var n = new Vector2(-dir.y, dir.x) * 5.2f; along += (p - last).magnitude; last = p; pos.Add(new Vector3(p.x - n.x, Plan.WaterY, p.y - n.y)); pos.Add(new Vector3(p.x + n.x, Plan.WaterY, p.y + n.y)); uv.Add(new Vector2(along * .16f, 0)); uv.Add(new Vector2(along * .16f, 1)); if (steps++ > 0) { int o = pos.Count - 4; tri.AddRange(new[] { o, o + 1, o + 2, o + 1, o + 3, o + 2 }); } }
            int mid = pos.Count; pos.Add(new Vector3(Plan.Pond.x, Plan.WaterY - .02f, Plan.Pond.y)); uv.Add(new Vector2(0, .5f)); for (int i = 0; i <= 40; i++) { float a = i / 40f * 6.2832f; pos.Add(new Vector3(Plan.Pond.x + Mathf.Sin(a) * (Plan.PondR + 4), Plan.WaterY - .02f, Plan.Pond.y + Mathf.Cos(a) * (Plan.PondR + 4))); uv.Add(new Vector2(i * .12f, .78f)); if (i > 0) tri.AddRange(new[] { mid, mid + i, mid + i + 1 }); }
            var mesh = new Mesh { name = "water" }; mesh.SetVertices(pos); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0); mesh.RecalculateBounds(); var go = new GameObject("water") { layer = On.Ground }; go.transform.SetParent(transform, false); go.AddComponent<MeshFilter>().sharedMesh = mesh; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; go.AddComponent<MeshCollider>().sharedMesh = mesh;
        }

        void Mountains() { var rnd = new Rnd(31); if (!Art.Has("mountain_0")) return; for (int i = 0; i < 44; i++) { bool back = i >= 20; float a = (back ? (i - 20) / 24f : i / 20f) * 6.2832f + rnd.Range(-.07f, .07f), r = back ? rnd.Range(470f, 540f) : rnd.Range(330f, 380f), s = back ? rnd.Range(3.6f, 5.0f) : rnd.Range(2.1f, 3.0f); var p = Art.Make("mountain_" + rnd.Range(0, 5), transform, Art.ToySnow, On.Props, false); p.T.position = new Vector3(Mathf.Sin(a) * r, -12, Mathf.Cos(a) * r); p.T.rotation = Quaternion.Euler(0, a * Mathf.Rad2Deg + 180 + rnd.Range(-25f, 25f), 0); p.T.localScale = new Vector3(s * 1.35f, s * rnd.Range(.75f, 1f), s); } }

        float Goal(Item i) { float t = v.Ground.ThawAt(i.At); float h = i.Heap >= 0 ? v.Ice.HeapGone[i.Heap] : v.Thaw * 1.6f; return Mathf.Max(Ease.Smooth(.40f, .85f, t), Ease.Smooth(.55f, .95f, h)) ; }
        /// <summary>Warm wind passes: whatever stands between two circles around a point bounces.</summary>
        public void Sway(Vector2 from, float near, float far, float power = 2.6f) { foreach (var i in items) { float d = (i.At.XZ() - from).magnitude; if (d >= near && d < far) i.V += power; } }
        public void Snap() { foreach (var i in items) { i.Want = i.K = Goal(i); i.V = 0; Shape(i); } }

        void Shape(Item i)
        {
            float k = i.K; if (i.Snow) { float s = Mathf.Clamp01(1 - k * 1.5f); bool on = s > .02f; if (i.Snow.gameObject.activeSelf != on) i.Snow.gameObject.SetActive(on); if (on) i.Snow.localScale = new Vector3(Mathf.Lerp(.96f, 1, s), s, Mathf.Lerp(.96f, 1, s)); } if (i.Crown) { float c = Mathf.Max(0, (k - .35f) / .65f); bool on = c > .02f; if (i.Crown.gameObject.activeSelf != on) i.Crown.gameObject.SetActive(on); if (on) i.Crown.localScale = Vector3.one * (i.CrownSize * Mathf.Min(1.25f, c)); } if (i.Lit) { bool on = k > .5f; if (i.Lit.gameObject.activeSelf != on) { i.Lit.gameObject.SetActive(on); if (on && v.Ready) { v.Fx.Glitter(i.Lit.position + Vector3.up * 2, Fx.Gold, 12); } } }
        }

        public void Tick(float dt)
        {
            for (int n = 0; n < 24 && items.Count > 0; n++) { at = (at + 1) % items.Count; var i = items[at]; i.Want = Goal(i); } foreach (var i in items) { if (Mathf.Abs(i.K - i.Want) < .003f && Mathf.Abs(i.V) < .01f) continue; i.V += ((i.Want - i.K) * 22 - i.V * 4.6f) * dt; i.K += i.V * dt; Shape(i); }
            foreach (var (t, axis, speed, of) in turning) if (of.K > .2f) t.Rotate(axis, speed * Mathf.Clamp01(of.K) * dt, Space.Self); if (clock != null) { float h = (float)(v.G.S.seconds / 60 % 12); if (clock.P["hand_m"]) clock.P["hand_m"].localRotation = Quaternion.Euler(0, 0, -h * 360); if (clock.P["hand_h"]) clock.P["hand_h"].localRotation = Quaternion.Euler(0, 0, -h * 30); bell = Mathf.Max(0, bell - dt); if (clock.P["bell"]) clock.P["bell"].localRotation = Quaternion.Euler(0, 0, Mathf.Sin(bell * 8) * 22 * Mathf.Clamp01(bell * .4f)); }
        }

        /// <summary>A heap is gone: celebrate the place that came out.</summary>
        public void Swept(int h) { var q = Plan.Heaps[h]; var p = Ground.On(q.At, 1); v.Fx.Glitter(p + Vector3.up * 2, Fx.Gold, 40, 7); v.Fx.Ring(p, q.R * 1.5f, new Color(1.3f, 1.6f, .6f, .9f), 1.1f); v.Sound.Play("objective", .8f); if (v.Ice.Whole < .995f) v.UI.Banner(q.Name, "is free of ice"); if (q.Holds == "clock_tower") { bell = 8; v.Sound.Play("bell_night", .7f, 1.4f); } }

        // ---- odds and ends that were frozen in the ice -------------------------------------------------

        static readonly string[] Finds_ = { "find_boot", "find_teapot", "find_fish", "find_umbrella", "find_clock", "find_book", "find_wheel", "find_hat", "find_lamp", "find_spoon", "find_skate", "find_mug", "find_ball", "find_horn" }; readonly List<(Puppet p, float t)> knicks = new List<(Puppet, float)>();
        public void Knick(Vector3 at, Vector3 push) { var name = Finds_[Random.Range(0, Finds_.Length)]; if (!Art.Has(name)) return; if (knicks.Count > 30) { Destroy(knicks[0].p.Go); knicks.RemoveAt(0); } var p = Art.Make(name, transform, Art.ToyClean, On.Loose); p.T.position = at; p.T.rotation = Random.rotation; var b = p.Go.AddComponent<SphereCollider>(); b.radius = .24f; var r = p.Go.AddComponent<Rigidbody>(); r.mass = 2; r.linearVelocity = push + Vector3.up * 5; r.angularVelocity = Random.insideUnitSphere * 9; r.angularDamping = 1.5f; r.linearDamping = .2f; knicks.Add((p, 0)); v.Sound.At("find_pop", at, .6f); v.G.S.tally.finds++; }
    }
}
