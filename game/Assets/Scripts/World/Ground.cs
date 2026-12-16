using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace HotMitts
{
    /// <summary>The valley floor and the thaw map: a picture of the valley, about a metre per dot, that says where it is warm, where Coalby just walked and where things bloom.</summary>
    public class Ground : MonoBehaviour
    {
        public const int N = 256; public const float Size = 256, Min = -128;
        static float[] height;      // one number per metre
        Texture2D map; NativeArray<Color32> px; readonly float[] thaw = new float[N * N], want = new float[N * N], trail = new float[N * N], bloom = new float[N * N]; readonly byte[] path = new byte[N * N];
        readonly float[] order = new float[N * N];      // when a place thaws compared to its surroundings
        readonly int[] heapA = new int[N * N]; readonly float[] reach = new float[N * N]; int row; float upload; bool all;
        public Action<int, int> Woke; readonly bool[] awake = new bool[16 * 16]; public Func<float, float, bool> Iced; float[] share; float square = Plan.Square;

        // ---- heights ---------------------------------------------------------------------------------

        static float Hash(int x, int z) { uint h = (uint)(x * 374761393 + z * 668265263); h = (h ^ (h >> 13)) * 1274126177u; return ((h ^ (h >> 16)) & 0xFFFF) / 65535f; }
        static float Value(float x, float z) { int xi = Mathf.FloorToInt(x), zi = Mathf.FloorToInt(z); float fx = x - xi, fz = z - zi; fx = fx * fx * (3 - 2 * fx); fz = fz * fz * (3 - 2 * fz); return Mathf.Lerp(Mathf.Lerp(Hash(xi, zi), Hash(xi + 1, zi), fx), Mathf.Lerp(Hash(xi, zi + 1), Hash(xi + 1, zi + 1), fx), fz); }
        public static float Fbm(float x, float z) => Value(x, z) * .55f + Value(x * 2.1f + 9, z * 2.1f) * .28f + Value(x * 4.3f, z * 4.3f + 5) * .17f;

        static float Raw(float x, float z)
        {
            float r = Mathf.Sqrt(x * x + z * z); var p = new Vector2(x, z);
            float h = (Fbm(x * .017f + 3, z * .017f + 8) - .42f) * 9.5f * Ease.Smooth(20, 62, r) + (Fbm(x * .07f, z * .07f) - .5f) * 1.3f * Ease.Smooth(17, 32, r);
            // the hills around it, and the dip among them where the Sun has made himself a bed
            float bed_ = Mathf.DeltaAngle(Mathf.Atan2(x, z) * Mathf.Rad2Deg, SunFace.Side) / 15; h += Mathf.Pow(Ease.Smooth(101, 168, r), 1.35f) * (20 + 20 * Fbm(x * .022f, z * .022f)) * (1 - .52f * Ease.Smooth(112, 130, r) * Mathf.Exp(-bed_ * bed_)) * (r > Plan.Edge ? Plan.Pass(p) : 1);
            if (r > Plan.Edge) h += Plan.Bank(p) * Ease.Smooth(Plan.Edge, Plan.Edge + 5, r);
            // level ground below houses and heaps
            foreach (var q in Plan.Heaps) { float d = (q.At - p).magnitude, k = 1 - Ease.Smooth(q.R * .75f, q.R + 7, d); if (k > 0) h = Mathf.Lerp(h, (Fbm(q.At.x * .017f + 3, q.At.y * .017f + 8) - .42f) * 9.5f * Ease.Smooth(20, 62, q.At.magnitude) * .8f, k * .92f); }
            // the stream bed and the pond
            float s = Plan.ToStream(p), bed = Plan.WaterY - .9f; if (r < 118) h = Mathf.Lerp(bed, h, Ease.Smooth(1.6f, 7.5f, s)); h = Mathf.Lerp(bed - .5f, h, Ease.Smooth(Plan.PondR - 4, Plan.PondR + 5, (Plan.Pond - p).magnitude));
            return h;
        }

        const int HN = 361; const float HMin = -180;
        static void Prepare() { if (height != null) return; height = new float[HN * HN]; for (int z = 0; z < HN; z++) for (int x = 0; x < HN; x++) height[z * HN + x] = Raw(HMin + x, HMin + z); }

        /// <summary>Height of the bare ground.</summary>
        public static float At(float x, float z)
        {
            if (height == null) Prepare(); float u = Mathf.Clamp(x - HMin, 0, HN - 1.001f), v = Mathf.Clamp(z - HMin, 0, HN - 1.001f); int xi = (int)u, zi = (int)v; float fx = u - xi, fz = v - zi; int i = zi * HN + xi;
            float a = height[i], b = height[i + 1], c = height[i + HN], d = height[i + HN + 1]; return a + (b - a) * fx + (c - a) * fz + (a - b - c + d) * fx * fz;
        }
        public static float At(Vector2 p) => At(p.x, p.y);
        public static Vector3 On(Vector2 p, float up = 0) => new Vector3(p.x, At(p.x, p.y) + up, p.y);
        public static Vector3 Normal(float x, float z) => new Vector3(At(x - .7f, z) - At(x + .7f, z), 1.4f, At(x, z - .7f) - At(x, z + .7f)).normalized;

        // ---- building --------------------------------------------------------------------------------

        public void Build(int heaps)
        {
            Prepare(); share = new float[heaps]; var m = Art.New("Ground");
            // inner land in tiles of 32 m with a corner every 1.6 m, and a coarse rim far out
            for (int tz = -4; tz < 4; tz++) for (int tx = -4; tx < 4; tx++) Tile(new Rect(tx * 32, tz * 32, 32, 32), 20, m, true);
            for (int tz = -3; tz < 3; tz++) for (int tx = -3; tx < 3; tx++) if (tx is < -2 or > 1 || tz is < -2 or > 1) Tile(new Rect(tx * 64, tz * 64, 64, 64), 16, m, false);

            for (int z = 0; z < N; z++) for (int x = 0; x < N; x++)
            {
                int i = z * N + x; var p = new Vector2(Min + x + .5f, Min + z + .5f); float r = p.magnitude; float d = 1e9f; foreach (var line in Plan.Paths) d = Mathf.Min(d, Plan.ToLine(line, p)); float way = 1 - Ease.Smooth(.9f, 2.0f, d + (Fbm(p.x * .3f, p.y * .3f) - .5f) * 1.2f); if (r < Plan.Square + 1) way = Mathf.Max(way, 1 - Ease.Smooth(Plan.Square - .8f, Plan.Square + .6f, r)); if (Plan.ToStream(p) < 3.5f) way = 0;
                path[i] = (byte)(Mathf.Clamp01(way) * 255); order[i] = Mathf.Clamp01(Fbm(p.x * .09f + 20, p.y * .09f) * 1.5f - .25f);
                var near = p + new Vector2(Mathf.PerlinNoise(p.x * .085f + 40, p.y * .085f + 9) + .4f * Mathf.PerlinNoise(p.x * .27f + 7, p.y * .27f) - .7f, Mathf.PerlinNoise(p.x * .085f + 11, p.y * .085f + 70) + .4f * Mathf.PerlinNoise(p.x * .27f, p.y * .27f + 31) - .7f) * 13;     // the meadows meet in wavy lines, not in straight ones
                int best = 0; float bd = 1e9f; for (int k = 0; k < Plan.Heaps.Count; k++) { float q = (Plan.Heaps[k].At - near).magnitude - Plan.Heaps[k].R; if (q < bd) { bd = q; best = k; } } heapA[i] = best; reach[i] = Mathf.Max(0, bd);
            }
            map = new Texture2D(N, N, TextureFormat.RGBA32, false, true) { name = "thaw", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp }; px = new NativeArray<Color32>(N * N, Allocator.Persistent);
            Shader.SetGlobalTexture("_MeltMap", map); Shader.SetGlobalVector("_MeltRect", new Vector4(Min, Min, 1 / Size, Size / N));
        }

        void OnDestroy() { if (px.IsCreated) px.Dispose(); if (map) Destroy(map); }

        void Tile(Rect r, int n, Material m, bool solid)
        {
            var v = new Vector3[(n + 1) * (n + 1)]; var nor = new Vector3[v.Length]; var col = new Color32[v.Length]; var t = new int[n * n * 6]; float s = r.width / n;
            for (int z = 0; z <= n; z++) for (int x = 0; x <= n; x++) { int i = z * (n + 1) + x; float wx = r.x + x * s, wz = r.y + z * s; v[i] = new Vector3(wx, At(wx, wz), wz); nor[i] = Normal(wx, wz); float steep = 1 - nor[i].y; col[i] = new Color32((byte)(Ease.Smooth(.20f, .42f, steep) * 255), 0, 0, 255); }
            for (int z = 0, k = 0; z < n; z++) for (int x = 0; x < n; x++) { int i = z * (n + 1) + x; t[k++] = i; t[k++] = i + n + 1; t[k++] = i + 1; t[k++] = i + 1; t[k++] = i + n + 1; t[k++] = i + n + 2; }
            var go = new GameObject("tile") { layer = HotMitts.On.Ground }; go.transform.SetParent(transform, false); var mesh = new Mesh { name = "ground", vertices = v, normals = nor, colors32 = col, triangles = t }; mesh.RecalculateBounds(); var b = mesh.bounds; b.Expand(1); mesh.bounds = b;
            go.AddComponent<MeshFilter>().sharedMesh = mesh; var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = m; mr.shadowCastingMode = ShadowCastingMode.Off; mr.lightProbeUsage = LightProbeUsage.Off; if (solid) go.AddComponent<MeshCollider>().sharedMesh = mesh;
        }

        // ---- thaw ------------------------------------------------------------------------------------

        static int Dot(float x, float z) { int xi = Mathf.Clamp((int)(x - Min), 0, N - 1), zi = Mathf.Clamp((int)(z - Min), 0, N - 1); return zi * N + xi; }
        public float ThawAt(Vector3 p) => thaw[Dot(p.x, p.z)];
        public float BloomAt(Vector3 p) => bloom[Dot(p.x, p.z)];
        public bool PavedAt(Vector3 p) => path[Dot(p.x, p.z)] > 128;

        /// <summary>share: how much of each heap is gone, 0..1. Called now and then, not every frame.</summary>
        public void Aim(float[] gone, float whole, float squareRadius) { share = gone; square = squareRadius; all = whole >= .995f; total = whole; }
        float total;

        /// <summary>Everything at once: after loading, and for the finale.</summary>
        public void Snap() { for (int z = 0; z < N; z++) Want(z); for (int i = 0; i < N * N; i++) { thaw[i] = want[i]; bloom[i] = Bloomed(thaw[i]) * (all ? 1 : Open); } for (int z = 0; z < N; z++) Row(z, 0); Send(); Wake(); }

        /// <summary>The morning of the finale: everything within z metres of (x, y) wakes up, however cold it was. Hurry: how many times faster than usual the ground changes.</summary>
        public Vector3 Front; public float Hurry = 1;
        /// <summary>How far flowers may open outside of that front: they fold up in the dark hour before it comes.</summary>
        public float Open = 1;

        static float Bloomed(float t) => Mathf.Clamp01((t - .45f) / .5f);

        void Want(int z)
        {
            for (int x = 0; x < N; x++)
            {
                int i = z * N + x; float wx = Min + x + .5f, wz = Min + z + .5f, r = Mathf.Sqrt(wx * wx + wz * wz); if (all) { want[i] = r < 135 ? 1 : 1 - (r - 135) / 30; continue; } if (Front.z > 0 && (wx - Front.x) * (wx - Front.x) + (wz - Front.y) * (wz - Front.y) < Front.z * Front.z) { want[i] = r < 135 ? 1 : 1 - (r - 135) / 30; continue; }
                float home = 1 - Ease.Smooth(square - 1.5f, square + 3.5f, r + (order[i] - .5f) * 5);
                // a place thaws when the heap next to it shrinks: the closer, the sooner
                float gone = share[heapA[i]], late = order[i] * .42f + Mathf.Min(.5f, reach[i] * .022f); float land = Ease.Smooth(late + .06f, late + .40f, gone * 1.12f) * (1 - Ease.Smooth(26, 40, reach[i])); land = Mathf.Max(land, Ease.Smooth(order[i] * .5f + .42f, order[i] * .5f + .66f, total));
                if (land > 0 && Iced != null && Iced(wx, wz)) land *= .12f; want[i] = Mathf.Max(home, land);
            }
        }

        /// <summary>Warm feet: leaves a melted trail that freezes over again.</summary>
        public void Warm(Vector3 p, float radius, float amount)
        {
            int x0 = Mathf.Max(0, (int)(p.x - radius - Min)), x1 = Mathf.Min(N - 1, (int)(p.x + radius - Min) + 1), z0 = Mathf.Max(0, (int)(p.z - radius - Min)), z1 = Mathf.Min(N - 1, (int)(p.z + radius - Min) + 1);
            for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++) { float dx = Min + x + .5f - p.x, dz = Min + z + .5f - p.z, k = 1 - Mathf.Sqrt(dx * dx + dz * dz) / radius; if (k > 0) { int i = z * N + x; trail[i] = Mathf.Min(1, trail[i] + k * amount); } }
        }

        void Row(int z, float dt)
        {
            for (int x = 0, i = z * N; x < N; x++, i++)
            {
                float t = thaw[i], w = want[i]; t += Mathf.Clamp(w - t, -dt * .5f, dt * .55f); thaw[i] = t; trail[i] = Mathf.Max(0, trail[i] - dt * .055f); float b = Bloomed(t); if (Open < 1 && !all) { float fx = Min + x + .5f - Front.x, fz = Min + z + .5f - Front.y; if (Front.z <= 0 || fx * fx + fz * fz > Front.z * Front.z) b *= Open; } bloom[i] += Mathf.Clamp(b - bloom[i], -dt, dt * .30f);
                px[i] = new Color32((byte)(t * 255), (byte)(trail[i] * 255), (byte)(bloom[i] * 255), path[i]);
            }
        }

        void Send() { map.SetPixelData(px, 0); map.Apply(false); }

        void Wake()
        {
            for (int cz = 0; cz < 16; cz++) for (int cx = 0; cx < 16; cx++)
            {
                if (awake[cz * 16 + cx]) continue;
                for (int z = cz * 16 + 1; z < cz * 16 + 16; z += 3) for (int x = cx * 16 + 1; x < cx * 16 + 16; x += 3) if (thaw[z * N + x] > .30f) { awake[cz * 16 + cx] = true; Woke?.Invoke(cx, cz); z = 9999; break; }
            }
        }

        public void Tick(float dt)
        {
            const int rows = 32; float part = dt * (N / (float)rows) * Hurry;
            for (int k = 0; k < rows; k++) { Want(row); Row(row, part); row = (row + 1) % N; }
            upload += dt; if (upload > .085f) { upload = 0; Send(); if (row < rows * 2) Wake(); }
        }
    }
}
