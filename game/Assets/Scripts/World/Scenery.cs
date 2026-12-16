using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HotMitts
{
    /// <summary>Houses, trees, fences, the stream and the mountains. Snow slides off and crowns burst open when the place they stand in thaws.</summary>
    public class Scenery : MonoBehaviour
    {
        class Item { public Puppet P; public Transform Snow, Crown, Lit, Trunk; public int Heap; public Vector3 At; public float K, Want, V, CrownSize; public bool Pine, Home, Lamp; public string Model; }
        readonly List<Item> items = new List<Item>(); Valley v; readonly List<(Transform t, Vector3 axis, float speed, Item of)> turning = new List<(Transform, Vector3, float, Item)>(); int at, puff; Item clock; float bell, draught; readonly List<(Vector3 At, Item Of)> chimneys = new List<(Vector3, Item)>();
        static readonly HashSet<string> Walls = new HashSet<string> { "cottage_a", "cottage_b", "cottage_c", "bakery", "clock_tower", "windmill", "bandstand", "greenhouse", "barn", "well", "bridge", "jetty", "stall", "gate", "arch", "rock_2", "rock_3", "rowboat", "birdbath", "swing", "stones", "rock_1" };

        // closed houses and big rocks push the camera, it looks past everything else
        static readonly HashSet<string> Big = new HashSet<string> { "cottage_a", "cottage_b", "cottage_c", "bakery", "clock_tower", "windmill", "greenhouse", "barn", "rock_2", "rock_3" };

        public void Build(Valley valley)
        {
            v = valley;
            foreach (var q in Plan.Props)
            {
                if (!Art.Has(q.Model)) { if (missing.Add(q.Model)) Debug.LogWarning("No model for prop " + q.Model); continue; } bool tree = q.Model.StartsWith("tree") || q.Model.StartsWith("pine") || q.Model == "willow", bush = q.Model.StartsWith("bush");
                var p = Art.Alike(Art.Make(q.Model, transform, tree || bush ? Art.ToyTree : Art.ToyProp)); float y = Ground.At(q.At); if (q.Model.StartsWith("rock")) y -= .25f * q.Size; if (q.Model == "bridge") y = Plan.WaterY + 1.0f; if (q.Model == "jetty" || q.Model == "rowboat" && Plan.ToStream(q.At) < 4 | (Plan.Pond - q.At).magnitude < Plan.PondR) y = Plan.WaterY + .05f; p.T.position = new Vector3(q.At.x, y, q.At.y); p.T.rotation = Quaternion.Euler(0, q.Turn, 0); p.T.localScale = Vector3.one * q.Size; if (p.T.position.magnitude > 108) p.Shadows(false);
                var it = new Item { P = p, Heap = q.Heap, At = p.T.position, Snow = p["snow"], Crown = p["crown"], Lit = p["lit"], Trunk = p["trunk"], Model = q.Model, Pine = q.Model.StartsWith("pine") }; items.Add(it); if (it.Lit) { it.Home = q.Heap >= 0 && Plan.Heaps[q.Heap].Holds == q.Model; it.Lit.gameObject.SetActive(it.Home); var lamp = p.Skins["lit"]; lamp.sharedMaterial = Art.ToyLamp; lamp.shadowCastingMode = ShadowCastingMode.Off; lamp.SetPropertyBlock(null); } if (p["smoke"]) chimneys.Add((p["smoke"].position, it)); if (it.Crown) it.CrownSize = it.Crown.localScale.x;
                if (q.Solid) Solid(p, q.Model, tree); if (tree || bush ? q.At.magnitude < 112 : q.Model is "stall" or "well" or "haystack" or "snowman" or "bandstand") v.Eye.Veils.Add(new Veil(p, q.Model == "bandstand" ? p["body"].GetComponent<Collider>() : null, tree));
                if (q.Model == "windmill" && p["sails"]) turning.Add((p["sails"], Vector3.forward, 34, it)); if (q.Model == "clock_tower") clock = it;
            }
            Water(); Rim(); Mountains();
        }
        readonly HashSet<string> missing = new HashSet<string>();

        void Solid(Puppet p, string model, bool tree)
        {
            if (tree) { var c = p.Go.AddComponent<CapsuleCollider>(); p.Go.layer = On.Slim; c.radius = .34f; c.height = 4; c.center = Vector3.up * 1.8f; return; } if (model == "lantern_post" || model == "scarecrow") { var c = p.Go.AddComponent<CapsuleCollider>(); p.Go.layer = On.Slim; c.radius = .2f; c.height = 3.2f; c.center = Vector3.up * 1.6f; return; }
            var body = p["body"] ? p["body"] : p.T.childCount > 0 ? p.T.GetChild(0) : null; if (!body) return; var f = body.GetComponent<MeshFilter>(); if (!f) return; if (!Big.Contains(model)) body.gameObject.layer = On.Slim; if (Walls.Contains(model)) { body.gameObject.AddComponent<MeshCollider>().sharedMesh = f.sharedMesh; return; } var b = body.gameObject.AddComponent<BoxCollider>(); b.center = f.sharedMesh.bounds.center; b.size = f.sharedMesh.bounds.size * .9f;
        }

        void Water()
        {
            var m = Art.New("Water"); var pos = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>(); var line = Plan.Stream; float along = 0; Vector2 last = line[0]; int steps = 0;
            for (int i = 0; i + 1 < line.Length; i++) for (int k = 0; k < 6; k++) { float t = k / 6f; Vector2 P(int j) => line[Mathf.Clamp(j, 0, line.Length - 1)]; Vector2 a = P(i - 1), b = P(i), c = P(i + 1), d = P(i + 2); var p = .5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t); var dir = (c - b).normalized; var n = new Vector2(-dir.y, dir.x) * 5.2f; along += (p - last).magnitude; last = p; pos.Add(new Vector3(p.x - n.x, Plan.WaterY, p.y - n.y)); pos.Add(new Vector3(p.x + n.x, Plan.WaterY, p.y + n.y)); uv.Add(new Vector2(along * .16f, 0)); uv.Add(new Vector2(along * .16f, 1)); if (steps++ > 0) { int o = pos.Count - 4; tri.AddRange(new[] { o, o + 1, o + 2, o + 1, o + 3, o + 2 }); } }
            int mid = pos.Count; pos.Add(new Vector3(Plan.Pond.x, Plan.WaterY - .02f, Plan.Pond.y)); uv.Add(new Vector2(0, .5f)); for (int i = 0; i <= 40; i++) { float a = i / 40f * 6.2832f; pos.Add(new Vector3(Plan.Pond.x + Mathf.Sin(a) * (Plan.PondR + 4), Plan.WaterY - .02f, Plan.Pond.y + Mathf.Cos(a) * (Plan.PondR + 4))); uv.Add(new Vector2(i * .12f, .78f)); if (i > 0) tri.AddRange(new[] { mid, mid + i, mid + i + 1 }); }
            var mesh = new Mesh { name = "water" }; mesh.SetVertices(pos); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0); mesh.RecalculateBounds(); var go = new GameObject("water") { layer = On.Ground }; go.transform.SetParent(transform, false); go.AddComponent<MeshFilter>().sharedMesh = mesh; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; go.AddComponent<MeshCollider>().sharedMesh = mesh;
        }

        /// <summary>The crags, boulders and pines of the valley's edge, baked into one mesh for every thirty degrees. What nobody can see from inside the valley is left out: backs, and whatever is under the ground. Snow lies on them by the thaw map, like on the land around.</summary>
        void Rim()
        {
            const int parts = 12; var pos = new List<Vector3>[parts]; var nor = new List<Vector3>[parts]; var col = new List<Color32>[parts]; var tri = new List<int>[parts]; for (int i = 0; i < parts; i++) { pos[i] = new(); nor[i] = new(); col[i] = new(); tri[i] = new(); }
            var shapes = new Dictionary<string, (Vector3[] p, Vector3[] n, Color32[] c, int[] t, float h)>(); int[] kept = new int[4096]; var rnd = new Rnd(5);
            foreach (var q in Plan.Edges)
            {
                if (!Art.Has(q.Model)) continue; string name = (v.Detail == Valley.Level.Low || q.At.magnitude - (q.Model[0] == 'c' ? q.Size * 2.4f : 2) > 117) && Art.Has(q.Model + "_far") ? q.Model + "_far" : q.Model; if (!shapes.TryGetValue(name, out var f)) { var m = Art.Mesh(name); shapes[name] = f = (m.vertices, m.normals, m.colors32, m.triangles, m.bounds.max.y); }     // what nobody comes close to has fewer corners
                int s = (int)(Mathf.Repeat(Mathf.Atan2(q.At.x, q.At.y) / 6.2831853f, 1) * parts) % parts; bool crag = q.Model[0] == 'c', rock = q.Model[0] == 'r'; var at = Ground.On(q.At, -(crag ? Mathf.Max(q.Sink, 1 - 11 / (f.h * q.Size)) : q.Sink) * f.h * q.Size); var turn = Quaternion.Euler(0, q.Turn, 0); System.Array.Fill(kept, -1); float k = rnd.Range(.92f, 1.08f), warm = rnd.Range(-.04f, .04f);
                Color32 Tint(Color32 c) => rock ? new Color32((byte)(c.r * .80f * k), (byte)(c.g * .92f * k), (byte)Mathf.Min(255, c.b * 1.22f * k), 0) : new Color32((byte)Mathf.Min(255, c.r * (k + warm)), (byte)Mathf.Min(255, c.g * k), (byte)Mathf.Min(255, c.b * (k - warm)), (byte)(crag ? 0 : 255));
                Vector3 Place(int i) { var p = at + turn * f.p[i] * q.Size; if (crag && f.p[i].y < .1f) p.y = Mathf.Min(p.y, Ground.At(p.x, p.z) - .5f); return p; }     // feet reach down to the land, however steep it is
                int Corner(int i) { if (kept[i] >= 0) return kept[i]; kept[i] = pos[s].Count; pos[s].Add(Place(i)); nor[s].Add(turn * f.n[i]); col[s].Add(Tint(f.c[i])); return kept[i]; }
                for (int i = 0; i < f.t.Length; i += 3)
                {
                    Vector3 a = Place(f.t[i]), b = Place(f.t[i + 1]), c = Place(f.t[i + 2]); if (a.y < Ground.At(a.x, a.z) - .3f && b.y < Ground.At(b.x, b.z) - .3f && c.y < Ground.At(c.x, c.z) - .3f) continue;
                    var n = Vector3.Cross(b - a, c - a).normalized; if (n.Flat().magnitude * Plan.Edge + Mathf.Max(n.y * 70, 0) < Vector3.Dot(n, a)) continue; tri[s].Add(Corner(f.t[i])); tri[s].Add(Corner(f.t[i + 1])); tri[s].Add(Corner(f.t[i + 2]));
                }
            }
            for (int i = 0; i < parts; i++)
            {
                if (tri[i].Count == 0) continue; var m = new Mesh { name = "rim" }; m.SetVertices(pos[i]); m.SetNormals(nor[i]); m.SetColors(col[i]); m.SetTriangles(tri[i], 0); m.RecalculateBounds(); m.UploadMeshData(true);
                var go = new GameObject("rim") { layer = On.Props }; go.transform.SetParent(transform, false); go.AddComponent<MeshFilter>().sharedMesh = m; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = Art.Rock; r.shadowCastingMode = ShadowCastingMode.Off; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }
        }

        void Mountains() { var rnd = new Rnd(31); if (!Art.Has("mountain_0")) return; for (int i = 0; i < 44; i++) { bool back = i >= 20; float a = (back ? (i - 20) / 24f : i / 20f) * 6.2832f + rnd.Range(-.07f, .07f), r = back ? rnd.Range(470f, 540f) : rnd.Range(330f, 380f), s = back ? rnd.Range(3.6f, 5.0f) : rnd.Range(2.1f, 3.0f); var p = Art.Alike(Art.Make("mountain_" + rnd.Range(0, 5), transform, Art.ToyHill, On.Props, false)); p.T.position = new Vector3(Mathf.Sin(a) * r, -12, Mathf.Cos(a) * r); p.T.rotation = Quaternion.Euler(0, a * Mathf.Rad2Deg + 180 + rnd.Range(-25f, 25f), 0); p.T.localScale = new Vector3(s * 1.35f, s * rnd.Range(.75f, 1f), s); } }

        float Goal(Item i) { float t = v.Ground.ThawAt(i.At); float h = i.Heap >= 0 ? v.Ice.HeapGone[i.Heap] : v.Thaw * 1.6f; return Mathf.Max(Ease.Smooth(.40f, .85f, t), Ease.Smooth(.55f, .95f, h)) ; }
        /// <summary>Warm wind passes: whatever stands between two circles around a point bounces.</summary>
        public void Sway(Vector2 from, float near, float far, float power = 2.6f) { foreach (var i in items) { float d = (i.At.XZ() - from).magnitude; if (d >= near && d < far) i.V += power; } }
        public void Snap() { foreach (var i in items) { i.Want = i.K = Goal(i); i.V = 0; Shape(i); } }

        void Shape(Item i)
        {
            float k = i.K; if (i.Snow) { float s = Mathf.Clamp01(1 - k * 1.5f); bool on = s > .02f; if (i.Snow.gameObject.activeSelf != on) i.Snow.gameObject.SetActive(on); if (on) i.Snow.localScale = new Vector3(Mathf.Lerp(.96f, 1, s), s, Mathf.Lerp(.96f, 1, s)); } if (i.Crown) { float c = Mathf.Max(0, (k - .35f) / .65f); bool on = c > .02f; if (i.Crown.gameObject.activeSelf != on) i.Crown.gameObject.SetActive(on); if (on) i.Crown.localScale = Vector3.one * (i.CrownSize * Mathf.Min(1.25f, c)); } if (i.Lit) { bool on = k > .5f; if (i.Lamp != on) { i.Lamp = on; i.Lit.gameObject.SetActive(on || i.Home); if (on && v.Ready) v.Fx.Glitter(i.Lit.position + Vector3.up * 2, Fx.Gold, 12); } }     // in the frozen houses a lamp was left on
        }

        public void Tick(float dt)
        {
            Lost(); for (int n = 0; n < 24 && items.Count > 0; n++) { at = (at + 1) % items.Count; var i = items[at]; i.Want = Goal(i); } foreach (var i in items) { if (Mathf.Abs(i.K - i.Want) < .003f && Mathf.Abs(i.V) < .01f) continue; i.V += ((i.Want - i.K) * 22 - i.V * 4.6f) * dt; i.K += i.V * dt; Shape(i); }
            // whoever is home again lights the stove
            if (chimneys.Count > 0) for (draught += dt * (v.Fx.Lite ? 2.4f : 4.4f); draught > 1; draught--) { var c = chimneys[puff = (puff + 1) % chimneys.Count]; if (c.Of.K > .7f) v.Fx.Puff(c.At, new Color(.98f, .96f, .95f, .80f), 1, .10f, 1.25f, 6.5f, new Vector3(.5f, 2.0f, .33f)); }
            foreach (var (t, axis, speed, of) in turning) if (of.K > .2f) t.Rotate(axis, speed * Mathf.Clamp01(of.K) * dt, Space.Self); if (clock != null) { float h = (float)(v.G.S.seconds / 60 % 12); if (clock.P["hand_m"]) clock.P["hand_m"].localRotation = Quaternion.Euler(0, 0, -h * 360); if (clock.P["hand_h"]) clock.P["hand_h"].localRotation = Quaternion.Euler(0, 0, -h * 30); bell = Mathf.Max(0, bell - dt); if (clock.P["bell"]) clock.P["bell"].localRotation = Quaternion.Euler(0, 0, Mathf.Sin(bell * 8) * 22 * Mathf.Clamp01(bell * .4f)); }
        }

        /// <summary>A heap is gone: celebrate the place that came out.</summary>
        public void Swept(int h) { var q = Plan.Heaps[h]; var p = Ground.On(q.At, 1); v.Fx.Glitter(p + Vector3.up * 2, Fx.Gold, 40, 7); v.Fx.Ring(p, q.R * 1.5f, new Color(1.3f, 1.6f, .6f, .9f), 1.1f); v.Sound.Play("objective", .8f); if (v.Ice.Whole < .995f) v.UI.Banner(Plan.The(h, true), Plan.Is(h) + " free of ice"); if (q.Holds == "clock_tower") { bell = 8; v.Sound.Play("bell_night", .7f, 1.4f); } }

        // ---- odds and ends that were frozen in the ice -------------------------------------------------

        static readonly string[] Finds_ = { "find_boot", "find_teapot", "find_fish", "find_umbrella", "find_clock", "find_book", "find_wheel", "find_hat", "find_lamp", "find_spoon", "find_skate", "find_mug", "find_ball", "find_horn" }; readonly List<(Puppet p, float t)> knicks = new List<(Puppet, float)>(); int look;
        /// <summary>Falling ice can push one of them through the ground: it comes back up.</summary>
        void Lost() { if (knicks.Count == 0) return; var t = knicks[look = (look + 1) % knicks.Count].p.T; var p = t.position; if (p.y > Ground.At(p.x, p.z) - .8f) return; var r = t.GetComponent<Rigidbody>(); r.linearVelocity = Vector3.zero; r.position = t.position = new Vector3(p.x, v.Ice.Top(p.x, p.z) + .3f, p.z); }
        public void Knick(Vector3 at, Vector3 push) { var name = Finds_[Random.Range(0, Finds_.Length)]; if (!Art.Has(name)) return; if (knicks.Count > 30) { Destroy(knicks[0].p.Go); knicks.RemoveAt(0); } var p = Art.Make(name, transform, Art.ToyClean, On.Loose); p.T.position = at; p.T.rotation = Random.rotation; var b = p.Go.AddComponent<SphereCollider>(); b.radius = .24f; var r = p.Go.AddComponent<Rigidbody>(); r.mass = 2; r.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; r.linearVelocity = push + Vector3.up * 5; r.angularVelocity = Random.insideUnitSphere * 9; r.angularDamping = 1.5f; r.linearDamping = .2f; knicks.Add((p, 0)); v.Sound.At("find_pop", at, .6f); v.G.S.tally.finds++; }
    }
}
