using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HotMitts
{
    /// <summary>Grass and flowers. A patch of 16 x 16 m is planted the first time its ground gets warm; the shader lets each plant pop up when the ground below it is in bloom.</summary>
    public class Flora : MonoBehaviour
    {
        public float Density = 1, Far = 62; readonly List<(int x, int z)> waiting = new List<(int, int)>(); readonly List<MeshRenderer> beds = new List<MeshRenderer>(); Material skin; Vector3 last = Vector3.down * 999; int round;
        class Plant { public Vector3[] P; public Color32[] C; public int[] T; } readonly Dictionary<string, Plant> plants = new Dictionary<string, Plant>();

        public void Wake(int x, int z) => waiting.Add((x, z));

        Plant Get(string name) { if (plants.TryGetValue(name, out var p)) return p; if (!Art.Has(name)) return plants[name] = null; var m = Art.Mesh(name); return plants[name] = new Plant { P = m.vertices, C = m.colors32, T = m.triangles }; }

        static readonly string[] Meadow = { "flower_1", "flower_4", "flower_2", "clover", "flower_6" }, Garden = { "flower_0", "flower_7", "flower_5", "flower_3" }, Wood = { "flower_3", "mushroom", "fern", "fern", "flower_5" }, Shore = { "reed", "reed", "flower_4", "fern" };

        // the bed that is being planted now, and the next plant in it
        readonly List<Vector3> v = new List<Vector3>(); readonly List<Color32> c = new List<Color32>(); readonly List<Vector4> uv = new List<Vector4>(); readonly List<int> t = new List<int>(); Rnd rnd; float x0, z0; int next = -1;

        /// <summary>Begins the waiting bed that is closest, if there is one within reach.</summary>
        bool Begin(Vector3 eye, float reach)
        {
            int best = -1; float d = reach * reach; for (int i = 0; i < waiting.Count; i++) { float q = (new Vector3(Ground.Min + waiting[i].x * 16 + 8, eye.y, Ground.Min + waiting[i].z * 16 + 8) - eye).sqrMagnitude; if (q < d) { d = q; best = i; } } if (best < 0) return false;
            var (cx, cz) = waiting[best]; waiting.RemoveAt(best); rnd = new Rnd(cx * 131 + cz * 7919 + 5); x0 = Ground.Min + cx * 16; z0 = Ground.Min + cz * 16; v.Clear(); c.Clear(); uv.Clear(); t.Clear(); next = 0; return true;
        }

        /// <summary>Puts so many more plants into the bed. The last ones finish it.</summary>
        void Plant_(int many)
        {
            int n = (int)(620 * Density), end = Mathf.Min(n, next + many);
            for (; next < end; next++)
            {
                float x = x0 + rnd.Value * 16, z = z0 + rnd.Value * 16, r = Mathf.Sqrt(x * x + z * z); if (r < Plan.Square + .6f || r > 122) continue; var at = new Vector2(x, z); float stream = Plan.ToStream(at), pond = (Plan.Pond - at).magnitude - Plan.PondR; float water = Mathf.Min(stream - 3.1f, pond); bool way = false; foreach (var line in Plan.Paths) if (Plan.ToLine(line, at) < 1.5f) { way = true; break; } if (way) continue;
                float y = Ground.At(x, z); if (Ground.Normal(x, z).y < .74f) continue; string what; float size = rnd.Range(.75f, 1.25f), stiff = .3f;
                if (water < 0) { if (pond < -1.5f && pond > -Plan.PondR + 1 && rnd.Chance(.10f)) { what = "lily"; y = Plan.WaterY + .03f; stiff = 1.1f; } else continue; }
                else
                {
                    // flowers grow in drifts: the same sort together
                    float drift = Ground.Fbm(x * .10f + 50, z * .10f); bool flower = rnd.Chance(drift > .52f ? .42f : .05f); int sort = (int)(Ground.Fbm(x * .045f, z * .045f + 70) * 17);
                    if (water < 2.2f && rnd.Chance(.5f)) what = Shore[rnd.Range(0, Shore.Length)]; else if (flower) { var set = r < 48 ? (rnd.Chance(.5f) ? Garden : Meadow) : r > 88 ? Wood : Meadow; what = set[(sort + (rnd.Chance(.2f) ? 1 : 0)) % set.Length]; size *= 1.05f; } else what = "grass_" + (char)('a' + rnd.Range(0, 3));
                }
                var p = Get(what); if (p == null) continue; float turn = rnd.Range(0f, 6.2832f), cs = Mathf.Cos(turn) * size, sn = Mathf.Sin(turn) * size, shade = rnd.Range(.86f, 1.10f); float when = rnd.Value; int o = v.Count; bool grass = what[0] == 'g';
                for (int i = 0; i < p.P.Length; i++) { var q = p.P[i]; v.Add(new Vector3(x + q.x * cs - q.z * sn, y - .03f + q.y * size, z + q.x * sn + q.z * cs)); var k32 = p.C[i]; c.Add(new Color32((byte)Mathf.Min(255, k32.r * (grass ? shade * 1.02f : 1)), (byte)Mathf.Min(255, k32.g * (grass ? shade : 1)), k32.b, (byte)(Mathf.Clamp01(q.y * size * .5f) * 255))); uv.Add(new Vector4(x, z, when, stiff)); }
                foreach (int i in p.T) t.Add(o + i);
            }
            if (next < n) return; next = -1; if (v.Count == 0) return;
            var m = new Mesh { name = "flora", indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; m.SetVertices(v); m.SetColors(c); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateBounds(); var b = m.bounds; b.Expand(2); m.bounds = b; m.UploadMeshData(true);
            var go = new GameObject("flora"); go.transform.SetParent(transform, false); go.AddComponent<MeshFilter>().sharedMesh = m; var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = skin ? skin : skin = Art.New("Flora"); mr.shadowCastingMode = ShadowCastingMode.Off; mr.lightProbeUsage = LightProbeUsage.Off; mr.reflectionProbeUsage = ReflectionProbeUsage.Off; mr.enabled = b.SqrDistance(last) < Far * Far; beds.Add(mr);
        }

        public void Tick(Vector3 eye)
        {
            // a bed takes some frames, but after loading or a jump to somewhere else the nearest ones have to be there at once
            bool jump = (eye - last).sqrMagnitude > 25; last = eye; if (next >= 0) Plant_(jump ? 9999 : 160); else if (!jump && Begin(eye, 999)) Plant_(160); if (jump) while (Begin(eye, 30)) Plant_(9999);
            Shader.SetGlobalVector("_FloraFar", new Vector4(Far, 1 / 14f, 0, 0)); round++; for (int i = jump ? 0 : round & 3; i < beds.Count; i += jump ? 1 : 4) beds[i].enabled = beds[i].bounds.SqrDistance(eye) < Far * Far;
        }
    }
}
