using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace HotMitts
{
    /// <summary>A model standing in the world: its parts can be found by name and moved.</summary>
    public class Puppet
    {
        public GameObject Go; public Transform T; public readonly Dictionary<string, Transform> Parts = new Dictionary<string, Transform>(); public readonly Dictionary<string, MeshRenderer> Skins = new Dictionary<string, MeshRenderer>();
        public Transform this[string part] => Parts.TryGetValue(part, out var t) ? t : null;
        public bool Has(string part) => Parts.ContainsKey(part);
        MaterialPropertyBlock block;
        /// <summary>Sets a colour or number on all parts, or on one.</summary>
        public void Paint(string name, Vector4 value, string part = null) { block ??= new MaterialPropertyBlock(); foreach (var s in Skins) if (part == null || s.Key == part) { s.Value.GetPropertyBlock(block); block.SetVector(name, value); s.Value.SetPropertyBlock(block); } }
        public void Paint(string name, float value, string part = null) { block ??= new MaterialPropertyBlock(); foreach (var s in Skins) if (part == null || s.Key == part) { s.Value.GetPropertyBlock(block); block.SetFloat(name, value); s.Value.SetPropertyBlock(block); } }
        public void Clean() { foreach (var s in Skins.Values) s.SetPropertyBlock(null); }
        public void Show(string part, bool on) { if (Parts.TryGetValue(part, out var t)) t.gameObject.SetActive(on); }
        public void Wear(Material m) { foreach (var s in Skins.Values) s.sharedMaterial = m; }
        public void Shadows(bool on) { foreach (var s in Skins.Values) s.shadowCastingMode = on ? ShadowCastingMode.On : ShadowCastingMode.Off; }
    }

    /// <summary>Reads the model packs written by art/kit.py and hands out meshes, puppets and materials. A model is found by its name, or as "pack/name" where two packs use the same one (there are three ducks).</summary>
    public static class Art
    {
        /// <summary>There is no graphics chip: tools/sim.sh plays without one.</summary>
        public static readonly bool Blind = SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null;
        public class Node { public string Name; public int Parent; public Vector3 At; public Quaternion Turn; public Mesh Mesh; }
        static readonly Dictionary<string, Node[]> models = new Dictionary<string, Node[]>(); static readonly HashSet<string> packs = new HashSet<string>();
        static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        static Mesh quad, ball, ring, column, flame;

        public static void Load(params string[] names)
        {
            foreach (var name in names)
            {
                if (!packs.Add(name)) continue;
                var file = Resources.Load<TextAsset>("Models/" + name); if (!file) { Debug.LogWarning("No model pack " + name); continue; }
                Read(name, file.bytes); Resources.UnloadAsset(file);
            }
        }

        static void Read(string pack, byte[] bytes)
        {
            using var r = new BinaryReader(new MemoryStream(bytes)); r.ReadUInt32(); int count = r.ReadInt32();
            string Text() => Encoding.UTF8.GetString(r.ReadBytes(r.ReadByte()));
            Vector3 V3() => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            for (int m = 0; m < count; m++)
            {
                var name = Text(); var nodes = new Node[r.ReadUInt16()]; models[pack + "/" + name] = nodes; models.TryAdd(name, nodes);
                for (int k = 0; k < nodes.Length; k++)
                {
                    var n = nodes[k] = new Node { Name = Text(), Parent = r.ReadInt16(), At = V3(), Turn = new Quaternion(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle()) };
                    int verts = r.ReadInt32(), inds = r.ReadInt32(); if (verts == 0) continue;
                    var pos = new Vector3[verts]; var nor = new Vector3[verts]; var col = new Color32[verts]; var idx = new int[inds];
                    for (int i = 0; i < verts; i++) pos[i] = V3();
                    for (int i = 0; i < verts; i++) { nor[i] = new Vector3(r.ReadSByte(), r.ReadSByte(), r.ReadSByte()) / 127f; r.ReadSByte(); }
                    for (int i = 0; i < verts; i++) col[i] = new Color32(r.ReadByte(), r.ReadByte(), r.ReadByte(), r.ReadByte());
                    for (int i = 0; i < inds; i++) idx[i] = verts < 65536 ? r.ReadUInt16() : r.ReadInt32();
                    n.Mesh = new Mesh { name = name + "/" + n.Name, indexFormat = verts < 65536 ? IndexFormat.UInt16 : IndexFormat.UInt32 };
                    n.Mesh.SetVertices(pos); n.Mesh.SetNormals(nor); n.Mesh.SetColors(col); n.Mesh.SetTriangles(idx, 0); n.Mesh.RecalculateBounds();
                }
            }
        }

        public static bool Has(string model) => models.ContainsKey(model);
        public static Node[] Nodes(string model) => models.TryGetValue(model, out var n) ? n : null;
        /// <summary>The mesh of a model's first node that has one.</summary>
        public static Mesh Mesh(string model) { if (models.TryGetValue(model, out var n)) foreach (var k in n) if (k.Mesh) return k.Mesh; Debug.LogWarning("No mesh " + model); return Ball; }

        public static Puppet Make(string model, Transform parent = null, Material skin = null, int layer = On.Props, bool shadows = true)
        {
            var p = new Puppet { Go = new GameObject(model) }; p.T = p.Go.transform; if (parent) p.T.SetParent(parent, false); p.Go.layer = layer;
            if (!models.TryGetValue(model, out var nodes)) { Debug.LogWarning("No model " + model); nodes = new[] { new Node { Name = "body", Parent = -1, Turn = Quaternion.identity, Mesh = Ball } }; }
            var made = new Transform[nodes.Length]; skin = skin ? skin : Toy;
            for (int i = 0; i < nodes.Length; i++)
            {
                var n = nodes[i]; var go = new GameObject(n.Name) { layer = layer }; var t = made[i] = go.transform; t.SetParent(n.Parent < 0 ? p.T : made[n.Parent], false); t.localPosition = n.At; t.localRotation = n.Turn; p.Parts[n.Name] = t;
                if (!n.Mesh) continue;
                go.AddComponent<MeshFilter>().sharedMesh = n.Mesh; var s = go.AddComponent<MeshRenderer>(); s.sharedMaterial = skin; s.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off; s.lightProbeUsage = LightProbeUsage.Off; s.reflectionProbeUsage = ReflectionProbeUsage.Off; p.Skins[n.Name] = s;
            }
            return p;
        }

        // ---- materials -----------------------------------------------------------------------------

        public static Shader Shade(string name) { var s = Resources.Load<Shader>("Shaders/" + name); if (!s) Debug.LogError("No shader " + name); return s; }
        /// <summary>A material of its own for one valley: it goes when the valley goes.</summary>
        public static Material New(string shader) => new Material(Shade(shader));

        /// <summary>One shared material per key.</summary>
        public static Material Shared(string key, string shader, System.Action<Material> set = null) { if (!materials.TryGetValue(key, out var m) || !m) { m = New(shader); m.name = key; m.hideFlags = HideFlags.DontSave; set?.Invoke(m); materials[key] = m; } return m; }

        public static Material Toy => Shared("toy", "Toy");
        public static Material ToyClean => Shared("toy clean", "Toy", m => { m.SetFloat("_Snow", 0); m.SetFloat("_Gloss", .35f); });
        public static Material ToyHero => Shared("toy hero", "Toy", m => { m.SetFloat("_Snow", 0); m.SetFloat("_Gloss", .45f); m.SetFloat("_Fade", .5f); m.SetFloat("_Glow", 2.6f); });
        // what stands in the valley many times over: see Alike
        public static Material ToyProp => Shared("toy prop", "Toy", m => m.enableInstancing = true);
        public static Material ToyTree => Shared("toy tree", "Toy", m => { m.SetFloat("_Snow", .85f); m.SetFloat("_Sway", 1f); m.SetFloat("_Gloss", .08f); m.enableInstancing = true; });
        public static Material ToyHill => Shared("toy hill", "Toy", m => { m.SetFloat("_Snow", 0); m.SetFloat("_Gloss", .1f); m.enableInstancing = true; });
        public static Material ToySnow => Shared("toy snow", "Toy", m => { m.SetFloat("_Snow", 0); m.SetFloat("_Gloss", .1f); });
        /// <summary>Windows with a lamp behind them: no snow on them, and they show through most of the fog.</summary>
        public static Material ToyLamp => Shared("toy lamp", "Toy", m => { m.SetFloat("_Snow", 0); m.SetFloat("_Gloss", .3f); m.SetFloat("_Glow", 2.0f); m.SetFloat("_Fog", .38f); });
        public static Material Rock => Shared("rock", "Rock");
        public static Material ToyMany => Shared("toy many", "Toy", m => { m.SetFloat("_Snow", 0); m.SetFloat("_Gloss", .4f); m.enableInstancing = true; });
        public static Material IceHeap => Shared("ice heap", "Ice");
        public static Material IceMany => Shared("ice many", "Ice", m => m.enableInstancing = true);
        public static Material IceChips => Shared("ice chips", "Ice", m => { m.enableInstancing = true; m.SetFloat("_Chip", 1); });

        static MaterialPropertyBlock alike;
        /// <summary>Lets equal parts be drawn together in one go. Their material must allow instancing; the block keeps them out of the pipeline's own batching, which draws one by one.</summary>
        public static Puppet Alike(Puppet p) { foreach (var s in p.Skins.Values) Alike(s); return p; }
        public static void Alike(MeshRenderer s) { if (alike == null) { alike = new MaterialPropertyBlock(); alike.SetVector("_Each", new Vector4(1, 1, 1, 0)); } s.SetPropertyBlock(alike); }

        // ---- simple shapes -------------------------------------------------------------------------

        public static Mesh Quad => quad ? quad : quad = new Mesh { name = "quad", vertices = new[] { new Vector3(-.5f, -.5f), new Vector3(.5f, -.5f), new Vector3(.5f, .5f), new Vector3(-.5f, .5f) }, uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) }, normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back }, triangles = new[] { 0, 2, 1, 0, 3, 2 } };

        public static Mesh Ball
        {
            get
            {
                if (ball) return ball; const int rows = 16, cols = 28; var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
                for (int y = 0; y <= rows; y++) for (int x = 0; x <= cols; x++) { float a = Mathf.PI * y / rows, b = 2 * Mathf.PI * x / cols; v.Add(new Vector3(Mathf.Sin(a) * Mathf.Cos(b), Mathf.Cos(a), Mathf.Sin(a) * Mathf.Sin(b))); uv.Add(new Vector2(x / (float)cols, 1 - y / (float)rows)); }
                for (int y = 0; y < rows; y++) for (int x = 0; x < cols; x++) { int i = y * (cols + 1) + x; t.AddRange(new[] { i, i + 1, i + cols + 1, i + 1, i + cols + 2, i + cols + 1 }); }
                ball = new Mesh { name = "ball" }; ball.SetVertices(v); ball.SetNormals(v); ball.SetUVs(0, uv); ball.SetTriangles(t, 0); ball.RecalculateBounds(); return ball;
            }
        }

        /// <summary>A flat disc on the ground, uv over its square.</summary>
        public static Mesh Disc => ring ? ring : ring = new Mesh { name = "disc", vertices = new[] { new Vector3(-1, 0, -1), new Vector3(1, 0, -1), new Vector3(1, 0, 1), new Vector3(-1, 0, 1) }, uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) }, normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up }, triangles = new[] { 0, 2, 1, 0, 3, 2 } };

        public static Mesh Column => column ? column : column = Spun("column", new[] { (1f, 0f, 0f), (1f, 1f, 1f) }, 24);
        public static Mesh Flame => flame ? flame : flame = Spun("flame", new[] { (0f, 0f, 0f), (.42f, .06f, .02f), (.5f, .22f, .18f), (.4f, .5f, .45f), (.2f, .8f, .78f), (0f, 1.1f, 1f) }, 12);

        static Mesh Spun(string name, (float r, float y, float v)[] line, int seg)
        {
            var p = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int k = 0; k < line.Length; k++) for (int i = 0; i <= seg; i++) { float a = 2 * Mathf.PI * i / seg; var o = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); p.Add(o * line[k].r + Vector3.up * line[k].y); n.Add(o); uv.Add(new Vector2(i / (float)seg, line[k].v)); }
            for (int k = 0; k + 1 < line.Length; k++) for (int i = 0; i < seg; i++) { int a = k * (seg + 1) + i, b = a + seg + 1; t.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 }); }
            var m = new Mesh { name = name }; m.SetVertices(p); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateBounds(); return m;
        }

        /// <summary>The tiling noise every shader reads. r: soft, g: crack lines, b: grain, a: blotches.</summary>
        public static Texture2D Noise()
        {
            const int N = 256; var px = new Color32[N * N]; var rnd = new Rnd(77);
            float[][] grids = new float[6][]; for (int o = 0; o < 6; o++) { int g = 4 << o; grids[o] = new float[g * g]; for (int i = 0; i < g * g; i++) grids[o][i] = rnd.Value; }
            float Grid(int o, float u, float v) { int g = 4 << o; float x = u * g, y = v * g; int xi = (int)x, yi = (int)y; float fx = x - xi, fy = y - yi; fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy); float a = grids[o][yi % g * g + xi % g], b = grids[o][yi % g * g + (xi + 1) % g], c = grids[o][(yi + 1) % g * g + xi % g], d = grids[o][(yi + 1) % g * g + (xi + 1) % g]; return a + (b - a) * fx + (c + (d - c) * fx - a - (b - a) * fx) * fy; }
            const int C = 9; var cells = new Vector2[C * C]; for (int i = 0; i < C * C; i++) cells[i] = new Vector2(rnd.Range(.1f, .9f), rnd.Range(.1f, .9f));
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                float u = x / (float)N, v = y / (float)N; float soft = 0, amp = .5f; for (int o = 0; o < 5; o++) { soft += Grid(o, u, v) * amp; amp *= .5f; }
                float wu = u + (Grid(2, u, v) - .5f) * .06f, wv = v + (Grid(2, v, u) - .5f) * .06f; float cx = (wu + 1) * C, cy = (wv + 1) * C; int ix = (int)cx, iy = (int)cy; float d1 = 9, d2 = 9;
                for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) { var q = cells[(iy + j) % C * C + (ix + i) % C]; float dx = ix + i + q.x - cx, dy = iy + j + q.y - cy, d = Mathf.Sqrt(dx * dx + dy * dy); if (d < d1) { d2 = d1; d1 = d; } else if (d < d2) d2 = d; }
                float line = Mathf.Clamp01(1 - (d2 - d1) * 5.5f); float blotch = Grid(1, u, v) * .6f + Grid(3, u, v) * .4f;
                px[y * N + x] = new Color32((byte)(Mathf.Clamp01((soft - .484f) * 1.75f + .5f) * 255), (byte)(line * line * 255), (byte)(rnd.Value * 255), (byte)(Mathf.Clamp01((blotch - .5f) * 1.6f + .5f) * 255));
            }
            var t = new Texture2D(N, N, TextureFormat.RGBA32, true, true) { name = "noise", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 2 }; t.SetPixels32(px); t.Apply(true, true); return t;
        }

        /// <summary>Wind-blown snow, for the ground by day. rg: how steep it is (.5: flat), b: how high. Crests that wander across the wind, with a gentle side and a steep one. Made of whole waves, so that it tiles. The wind blows along x.</summary>
        public static Texture2D Drift()
        {
            const int N = 256; var rnd = new Rnd(3); var wave = new float[N]; for (int i = 0; i < N; i++) wave[i] = Mathf.Cos(2 * Mathf.PI * i / N);
            float[] Waves(int n, float low, float high, float wide)     // n waves; low..high: how many of them fit into the picture; wide: how much longer they are than apart
            {
                var h = new float[N * N]; float power = 0; for (int most = (int)high + 1; n > 0;) { int a = Mathf.FloorToInt(rnd.Range(-most, most + 1f)), b = Mathf.FloorToInt(rnd.Range(-most, most + 1f)), at = (int)(rnd.Value * N); float q = Mathf.Sqrt(a * a + b * b * wide * wide); if (q < low || q > high) continue; n--; power += .5f / (q * q); for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) h[y * N + x] += wave[(a * x + b * y + at) & N - 1] / q; }
                power = 1 / Mathf.Sqrt(power); for (int i = 0; i < h.Length; i++) h[i] *= power; return h;
            }
            float[] line = Waves(20, 2, 4.5f, 1.6f), small = Waves(26, 9, 22, 2.2f), land = Waves(14, 1.5f, 5, 1.2f), raw = new float[N * N], all = new float[N * N]; for (int i = 0; i < raw.Length; i++) raw[i] = .45f * land[i] + .6f * (1.1f - Mathf.Sqrt(line[i] * line[i] + .04f)) + small[i] * .033f;
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { float q = x + 4 * raw[y * N + x] + N; int k = (int)q; all[y * N + x] = Mathf.Lerp(raw[y * N + (k & N - 1)], raw[y * N + (k + 1 & N - 1)], q - k); }
            var px = new Color32[N * N]; byte Part(float v) => (byte)(Mathf.Clamp01(v) * 255); for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) px[y * N + x] = new Color32(Part(.5f + 1.1f * (all[y * N + (x + 1 & N - 1)] - all[y * N + (x - 1 & N - 1)])), Part(.5f + 1.1f * (all[(y + 1 & N - 1) * N + x] - all[(y - 1 & N - 1) * N + x])), Part(.5f + all[y * N + x] * .28f), 255);
            var t = new Texture2D(N, N, TextureFormat.RGBA32, true, true) { name = "drift", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 }; t.SetPixels32(px); t.Apply(true, true); return t;
        }
    }
}
