using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HotMitts
{
    /// <summary>Who broke it. Decides about sounds, shakes and where the chips go.</summary>
    public enum Cause { Punch, Crack, Toast, Geyser, Fireball, Sun, Flop, Wave, Fall, Own }

    /// <summary>
    /// All the ice of the valley: thousands of blocks stacked into heaps. Blocks at rest are baked into a few dozen meshes;
    /// a block that gets hit or loses its footing comes free, is drawn on its own, tumbles with real physics, and is baked in again where it comes to rest.
    /// </summary>
    public class IceField : MonoBehaviour
    {
        public static readonly float[] Toughness = { 3, 11, 42, 150 };
        public static readonly int[] Worth = { 2, 5, 14, 40 };
        const byte Gone = 0, Still = 1, Tumbling = 2, Sinking = 3;

        // ---- the blocks: one entry per block in each list
        public int Count, Alive; public Vector3[] At, Size, Half; public Quaternion[] Turn; public float[] Hp, HpMax; public byte[] Kind, Shape, State; public short[] Heap; byte[] seed, open, fell, reach; bool[] perch, free, bump;
        int[] cellOf, vertAt, next, prev, head, pend; IceBit[] box; float[] wobT; Vector3[] wobDir;
        public int[] HeapCount, HeapLeft; public float[] HeapGone; public bool[] HeapSwept; int[] first; bool[] shaky;

        public event Action<int, Cause, Vector3> Broken; public event Action<int, float, Cause, Vector3> Hurt; public event Action<int> Swept; public event Action<Vector3, float, int> Knock;
        public int MaxTumbling = 260; public float Whole => Count == 0 ? 0 : 1 - Alive / (float)Count;

        // ---- meshes
        struct Vert { public Vector3 P; public uint N, C, E; }
        class Cell { public GameObject Go; public Mesh Mesh; public Vert[] V; public int[] I; public ushort[] I16; public List<int> Blocks = new List<int>(); public int Verts, Inds, Lo, Hi; public bool Moved, Listed; public MeshRenderer Skin; public Bounds Box; }
        readonly List<Cell> cells = new List<Cell>(); class Form { public Mesh Mesh; public Vector3[] P; public Vector3[] N; public Color32[] C; public int[] T; public Vector3 Ext, Mid; } Form[] forms;
        static readonly VertexAttributeDescriptor[] Layout = { new(VertexAttribute.Position, VertexAttributeFormat.Float32, 3), new(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4), new(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4), new(VertexAttribute.TexCoord0, VertexAttributeFormat.UNorm8, 4) };
        const MeshUpdateFlags Quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers | MeshUpdateFlags.DontResetBoneBounds;

        // ---- columns of 3 x 3 m to find blocks quickly
        const int G = 88; const float GMin = -132, GStep = 3;
        static int Col(float x, float z) => Mathf.Clamp((int)((z - GMin) / GStep), 0, G - 1) * G + Mathf.Clamp((int)((x - GMin) / GStep), 0, G - 1);
        float widest = 1;

        struct Later { public float When; public int Block; public float Damage; public Cause Cause; public Vector3 From; public bool Drop; }
        readonly List<Later> later = new List<Later>(); readonly List<int> loose = new List<int>(), shaking = new List<int>(); readonly Stack<IceBit> boxes = new Stack<IceBit>(); readonly Stack<Tumbler> tumblers = new Stack<Tumbler>(); Tumbler[] body; float now; int sweeping = -1; readonly List<int> found = new List<int>(512);
        public struct Hole { public Vector3 At; public float R, H; }

        // ---- building --------------------------------------------------------------------------------

        public void Build(List<Hole> holes, string saved)
        {
            Windows(); forms = new Form[10]; for (int i = 0; i < 10; i++) { var m = Art.Mesh("block_" + i); forms[i] = new Form { Mesh = m, P = m.vertices, N = m.normals, C = Facets(m), T = m.triangles, Ext = m.bounds.extents, Mid = m.bounds.center }; }
            var at = new List<Vector3>(); var size = new List<Vector3>(); var turn = new List<Quaternion>(); var kind = new List<byte>(); var shape = new List<byte>(); var heap = new List<short>();
            for (int h = 0; h < Plan.Heaps.Count; h++) Pile(h, holes, at, size, turn, kind, shape, heap);
            int n = Count = Alive = at.Count; At = at.ToArray(); Size = size.ToArray(); Turn = turn.ToArray(); Kind = kind.ToArray(); Shape = shape.ToArray(); Heap = heap.ToArray();
            Half = new Vector3[n]; Hp = new float[n]; HpMax = new float[n]; State = new byte[n]; seed = new byte[n]; open = new byte[n]; perch = new bool[n]; fell = new byte[n]; reach = new byte[n]; free = new bool[n]; bump = new bool[n]; cellOf = new int[n]; vertAt = new int[n]; next = new int[n]; prev = new int[n]; box = new IceBit[n]; body = new Tumbler[n]; wobT = new float[n]; wobDir = new Vector3[n]; pend = new int[n];
            head = new int[G * G]; Array.Fill(head, -1); HeapCount = new int[Plan.Heaps.Count]; HeapLeft = new int[HeapCount.Length]; HeapGone = new float[HeapCount.Length]; HeapSwept = new bool[HeapCount.Length]; first = new int[HeapCount.Length]; shaky = new bool[HeapCount.Length];
            var rnd = new Rnd(9);
            for (int i = 0; i < n; i++)
            {
                var f = forms[Shape[i]]; Half[i] = Vector3.Scale(f.Ext, Size[i]); widest = Mathf.Max(widest, Mathf.Max(Half[i].x, Half[i].z)); seed[i] = (byte)((Heap[i] * 5 + 3) % 8 * 32 + rnd.Range(0, 256) % 32);     // the upper three bits are the tone of the whole heap
               
                float s = Mathf.Max(.6f, Size[i].x * Size[i].y * Size[i].z / Mathf.Pow(Plan.Heaps[Heap[i]].Block, 3)); Hp[i] = HpMax[i] = Toughness[Kind[i]] * Mathf.Lerp(1, s, .5f); State[i] = Still; HeapCount[Heap[i]]++; Link(i);
            }
            for (int i = 0, k = 0; i < HeapCount.Length; i++) { HeapLeft[i] = HeapCount[i]; first[i] = k; k += HeapCount[i]; }
            bool moved = Restore(saved); if (moved) { Sink(); Array.Fill(shaky, true); } else for (int i = 0; i < n; i++) perch[i] = !Held(i);
            for (int i = 0; i < n; i++) if (State[i] != Gone) open[i] = Opened(i);
            Bake(); for (int i = 0; i < n; i++) if (State[i] == Still && open[i] > 0) Box(i);
        }

        /// <summary>Corner colours for the shader: g = tint of the facet, b = how much of a thin bevel it is.</summary>
        static Color32[] Facets(Mesh m)
        {
            var c = m.colors32; var p = m.vertices; var n = m.normals; var t = m.triangles; var area = new Dictionary<Vector3Int, float>(); Vector3Int Key(Vector3 v) => Vector3Int.RoundToInt(v * 40); float most = 0;
            for (int i = 0; i < t.Length; i += 3) { var k = Key(n[t[i]]); area.TryGetValue(k, out float a); a += Vector3.Cross(p[t[i + 1]] - p[t[i]], p[t[i + 2]] - p[t[i]]).magnitude * .5f; area[k] = a; most = Mathf.Max(most, a); }
            for (int i = 0; i < c.Length; i++) { area.TryGetValue(Key(n[i]), out float a); float lum = (c[i].r + c[i].g + c[i].b) / 765f; c[i] = new Color32(255, (byte)(Mathf.Clamp01((lum - .72f) / .28f) * 255), (byte)(Mathf.Clamp01(1 - a / most * 3.2f) * 255), 255); }
            return c;
        }

        void Pile(int h, List<Hole> holes, List<Vector3> at, List<Vector3> size, List<Quaternion> turn, List<byte> kind, List<byte> shape, List<short> heap)
        {
            var q = Plan.Heaps[h]; var rnd = new Rnd(100 + h * 31); float s = q.Block, step = s * .80f, grid = s * .97f, row = grid * .90f; int layers = Mathf.CeilToInt(q.H / step); int reach = Mathf.CeilToInt(q.R * 1.2f / row);
            float Top(Vector2 p) { float d = (p - q.At).magnitude / q.R; float edge = 1.0f + (Ground.Fbm(p.x * .19f + h * 7, p.y * .19f) - .5f) * .55f; d /= edge; if (d >= 1) return 0; float crag = .72f + .62f * Ground.Fbm(p.x * .27f + 31, p.y * .27f + h * 3); return q.H * Mathf.Pow(1 - d * d, .52f) * crag; }
            for (int k = 0; k < layers + 2; k++) for (int b = -reach; b <= reach; b++) for (int a = -reach; a <= reach; a++)
            {
                var p = q.At + new Vector2((a + (b & 1) * .5f + (k & 1) * .5f) * grid, (b + (k & 1) * .52f) * row) + new Vector2(rnd.Range(-.10f, .10f), rnd.Range(-.10f, .10f)) * s; float y = (k + .42f) * step + rnd.Range(-.05f, .05f) * s, top = Top(p); if (y > top) continue;
                if (p.magnitude < Plan.Square + 1.5f + s * .5f) continue; float g = Ground.At(p); var w = new Vector3(p.x, g + y, p.y); bool crown = y + step > top;
                float d = (p - q.At).magnitude; if (q.HollowR > 0 && d < q.HollowR + s * .30f && y < q.HollowH + s * .2f) continue;
                bool skip = false; foreach (var o in holes) { float dx = o.At.x - w.x, dz = o.At.z - w.z; if (dx * dx + dz * dz < (o.R + s * .36f) * (o.R + s * .36f) && w.y > o.At.y - s * .9f && w.y < o.At.y + o.H + s * .40f) { skip = true; break; } } if (skip) continue;
                var v = new Vector3(rnd.Range(.96f, 1.16f), rnd.Range(.92f, 1.12f), rnd.Range(.96f, 1.16f)) * s; float yaw = rnd.Range(0, 4) * 90 + rnd.Range(-16f, 16f), tilt = crown ? 15 : 6; int form = rnd.Range(0, 10);
                if (crown && rnd.Chance(.10f)) { form = rnd.Chance(.6f) ? 5 : 9; v *= 1.30f; w.y += s * .14f; }
                at.Add(w); size.Add(v); turn.Add(Quaternion.Euler(rnd.Range(-tilt, tilt), yaw, rnd.Range(-tilt, tilt))); kind.Add((byte)q.Kind); shape.Add((byte)form); heap.Add((short)h);
            }
        }

        // ---- finding ---------------------------------------------------------------------------------

        void Link(int i) { int c = Col(At[i].x, At[i].z); pend[i] = c; prev[i] = -1; next[i] = head[c]; if (head[c] >= 0) prev[head[c]] = i; head[c] = i; }
        void Unlink(int i) { if (prev[i] >= 0) next[prev[i]] = next[i]; else head[pend[i]] = next[i]; if (next[i] >= 0) prev[next[i]] = prev[i]; }

        /// <summary>All blocks whose middle is within r, in no order. The list is reused: copy it if you keep it.</summary>
        public List<int> Near(Vector3 p, float r)
        {
            found.Clear(); int x0 = Mathf.Clamp((int)((p.x - r - GMin) / GStep), 0, G - 1), x1 = Mathf.Clamp((int)((p.x + r - GMin) / GStep), 0, G - 1), z0 = Mathf.Clamp((int)((p.z - r - GMin) / GStep), 0, G - 1), z1 = Mathf.Clamp((int)((p.z + r - GMin) / GStep), 0, G - 1); float rr = r * r;
            for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++) for (int i = head[z * G + x]; i >= 0; i = next[i]) if ((At[i] - p).sqrMagnitude < rr) found.Add(i);
            return found;
        }

        /// <summary>The closest block to a point, or -1. Only counts blocks that stick out.</summary>
        public int Closest(Vector3 p, float most, Func<int, bool> but = null)
        {
            int best = -1; float d = most * most;
            for (int ring = 0; ring * GStep <= most + GStep; ring++)
            {
                int cx = (int)((p.x - GMin) / GStep), cz = (int)((p.z - GMin) / GStep);
                for (int z = cz - ring; z <= cz + ring; z++) for (int x = cx - ring; x <= cx + ring; x++)
                {
                    if (x < 0 || z < 0 || x >= G || z >= G || (Mathf.Abs(x - cx) != ring && Mathf.Abs(z - cz) != ring)) continue;
                    for (int i = head[z * G + x]; i >= 0; i = next[i]) { if (open[i] == 0) continue; float q = (At[i] - p).sqrMagnitude; if (q < d && (but == null || !but(i))) { d = q; best = i; } }
                }
                if (best >= 0 && ring * GStep > Mathf.Sqrt(d)) break;
            }
            return best;
        }

        /// <summary>How far a point is outside a block. 0 inside.</summary>
        public float Gap(int i, Vector3 p) { var q = Quaternion.Inverse(Turn[i]) * (p - At[i]); var h = Half[i]; var o = new Vector3(Mathf.Max(0, Mathf.Abs(q.x) - h.x), Mathf.Max(0, Mathf.Abs(q.y) - h.y), Mathf.Max(0, Mathf.Abs(q.z) - h.z)); return o.magnitude; }

        /// <summary>What a punch would hit: the block that lies best along the line, with a little help in aiming.</summary>
        public int Aim(Vector3 from, Vector3 dir, float reach, float help, out Vector3 point)
        {
            int best = -1; float score = 1e9f; point = default; var list = Near(from + dir * reach * .5f, reach * .5f + widest + help);
            foreach (int i in list)
            {
                var d = At[i] - from; float along = Mathf.Clamp(Vector3.Dot(d, dir), 0, reach); var on = from + dir * along; float gap = Gap(i, on); if (gap > help) continue;
                float near = Mathf.Max(0, d.magnitude - Half[i].x); float s = gap * 1.6f + near; if (s < score) { score = s; best = i; }
            }
            if (best >= 0) { var q = Quaternion.Inverse(Turn[best]) * (from - At[best]); var h = Half[best]; point = At[best] + Turn[best] * new Vector3(Mathf.Clamp(q.x, -h.x, h.x), Mathf.Clamp(q.y, -h.y, h.y), Mathf.Clamp(q.z, -h.z, h.z)); }
            return best;
        }

        /// <summary>The highest solid thing below a point: ice or ground.</summary>
        public float Floor(Vector3 p, float over = .4f)
        {
            float top = Ground.At(p.x, p.z), w = widest; int x0 = Mathf.Clamp((int)((p.x - w - GMin) / GStep), 0, G - 1), x1 = Mathf.Clamp((int)((p.x + w - GMin) / GStep), 0, G - 1), z0 = Mathf.Clamp((int)((p.z - w - GMin) / GStep), 0, G - 1), z1 = Mathf.Clamp((int)((p.z + w - GMin) / GStep), 0, G - 1);
            for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++) for (int i = head[z * G + x]; i >= 0; i = next[i])
            {
                if (State[i] != Still) continue; var a = At[i]; var h = Half[i]; float dx = Mathf.Abs(p.x - a.x), dz = Mathf.Abs(p.z - a.z), r = (h.x + h.z) * .5f; if (dx > r || dz > r) continue; float t = a.y + h.y; if (t > top && t < p.y + over) top = t;
            }
            return top;
        }
        /// <summary>The highest solid thing at this spot, however high.</summary>
        public float Top(float x, float z) => Floor(new Vector3(x, 999, z));
        public bool Covered(float x, float z) { float w = .5f; int c = Col(x, z); for (int i = head[c]; i >= 0; i = next[i]) if (Mathf.Abs(At[i].x - x) < Half[i].x + w && Mathf.Abs(At[i].z - z) < Half[i].z + w) return true; return false; }

        // ---- standing --------------------------------------------------------------------------------

        bool Held(int i)
        {
            var a = At[i]; var h = Half[i]; float bottom = a.y - h.y; if (bottom < Ground.At(a.x, a.z) + .22f + h.y * .2f) return true; float share = 0, area = 4 * h.x * h.z; float r = widest + h.x;
            int x0 = Mathf.Clamp((int)((a.x - r - GMin) / GStep), 0, G - 1), x1 = Mathf.Clamp((int)((a.x + r - GMin) / GStep), 0, G - 1), z0 = Mathf.Clamp((int)((a.z - r - GMin) / GStep), 0, G - 1), z1 = Mathf.Clamp((int)((a.z + r - GMin) / GStep), 0, G - 1); int near = 0;
            for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++) for (int j = head[z * G + x]; j >= 0; j = next[j])
            {
                if (j == i || State[j] != Still) continue; var b = At[j]; var k = Half[j]; float ox = h.x + k.x - Mathf.Abs(a.x - b.x), oz = h.z + k.z - Mathf.Abs(a.z - b.z); if (ox <= 0 || oz <= 0) continue;
                if (Mathf.Abs(a.y - b.y) < h.y + k.y + .1f) near++;
                if (b.y > a.y - h.y * .55f || b.y + k.y < bottom - h.y * .45f) continue; share += Mathf.Min(ox, 2 * Mathf.Min(h.x, k.x)) * Mathf.Min(oz, 2 * Mathf.Min(h.z, k.z)) / area; if (share > .26f) return true;
            }
            return perch != null && perch[i] && near >= 4;
        }

        /// <summary>
        /// Ice over a house or a hollow is wedged between its neighbours, and a group of such blocks would hold itself up in mid air for ever.
        /// So, after something has moved in a heap: start at what stands on the ground or on a house and go on from block to block, upwards as far as it goes, sideways only a few blocks. Whatever is not reached comes down.
        /// </summary>
        void Loosen(int h)
        {
            int a = first[h], b = a + HeapCount[h]; bool any = false; for (int i = a; i < b; i++) { reach[i] = 255; any |= perch[i] && State[i] == Still; } if (!any) return; int far = Mathf.Max(3, Mathf.CeilToInt(Plan.Heaps[h].HollowR / Plan.Heaps[h].Block)); foreach (var w in wave) w.Clear();
            for (int i = a; i < b; i++) if (State[i] == Still && Stands(i)) { reach[i] = 0; wave[0].Add(i); }
            for (int round = 0; round < 2; round++)
            {
                for (int step = 0; step <= far; step++) for (int k = 0; k < wave[step].Count; k++) { int i = wave[step][k]; if (reach[i] == step) Around(i, h, step, far); }
                if (round == 0) { foreach (var w in wave) w.Clear(); for (int i = a; i < b; i++) if (State[i] == Still && reach[i] == 255 && Around(i, h, -1, 0)) { reach[i] = 0; wave[0].Add(i); } } // the next heap may hold it
            }
            for (int i = a; i < b; i++) if (State[i] == Still && reach[i] == 255) { perch[i] = false; if (!Held(i) && At[i].y - Half[i].y - Floor(At[i] - Vector3.up * Half[i].y * .5f, 0) > .25f) later.Add(new Later { When = now + .2f * (seed[i] % 32 / 31f), Block = i, Drop = true }); }
        }
        readonly List<int>[] wave = { new(), new(), new(), new(), new(), new(), new() }; float check; int checkAt;

        bool Stands(int i) { var h = Half[i]; return fell[i] > 5 || At[i].y - Bulk(i).y < Ground.At(At[i].x, At[i].z) + .22f + h.y * .2f || perch[i] && Physics.CheckBox(At[i], h * 1.02f, Turn[i], 1 << On.Props, QueryTriggerInteraction.Ignore); }
        /// <summary>Half the room a block takes up. One that has tumbled lies at any angle.</summary>
        Vector3 Bulk(int i) => fell[i] > 0 ? Vector3.one * Half[i].magnitude : Half[i];

        /// <summary>Hands the hold of a block on to the blocks that touch it. With step -1 it only looks for a block of another heap.</summary>
        bool Around(int i, int heap, int step, int far)
        {
            var a = At[i]; var h = Bulk(i); float r = widest * 1.3f + h.x; int x0 = Mathf.Clamp((int)((a.x - r - GMin) / GStep), 0, G - 1), x1 = Mathf.Clamp((int)((a.x + r - GMin) / GStep), 0, G - 1), z0 = Mathf.Clamp((int)((a.z - r - GMin) / GStep), 0, G - 1), z1 = Mathf.Clamp((int)((a.z + r - GMin) / GStep), 0, G - 1);
            for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++) for (int j = head[z * G + x]; j >= 0; j = next[j])
            {
                if (j == i || State[j] != Still || Heap[j] == heap == step < 0 || step >= 0 && reach[j] <= step) continue; var b = At[j]; var k = Bulk(j); if (Mathf.Abs(a.x - b.x) > h.x + k.x || Mathf.Abs(a.z - b.z) > h.z + k.z || Mathf.Abs(a.y - b.y) > h.y + k.y + .1f) continue;
                if (step < 0) return true; int s = b.y - a.y > (Half[i].y + Half[j].y) * .5f ? step : step + 1; if (s <= far && s < reach[j]) { reach[j] = (byte)s; wave[s].Add(j); }
            }
            return false;
        }

        /// <summary>0: hidden behind other blocks. Otherwise how open it stands, up to 255.</summary>
        byte Opened(int i)
        {
            var a = At[i]; var h = Half[i]; int sides = 0, above = 0; float r = Mathf.Max(h.x, h.z) * 2.5f; bool low = a.y - h.y < Ground.At(a.x, a.z) + .3f;
            int x0 = Mathf.Clamp((int)((a.x - r - GMin) / GStep), 0, G - 1), x1 = Mathf.Clamp((int)((a.x + r - GMin) / GStep), 0, G - 1), z0 = Mathf.Clamp((int)((a.z - r - GMin) / GStep), 0, G - 1), z1 = Mathf.Clamp((int)((a.z + r - GMin) / GStep), 0, G - 1); float rr = r * r;
            for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++) for (int j = head[z * G + x]; j >= 0; j = next[j])
            {
                if (j == i || State[j] != Still) continue; var d = At[j] - a; float m = d.sqrMagnitude; if (m > rr || m < .0001f) continue; d /= Mathf.Sqrt(m);
                if (d.y > .60f) { sides |= 1; if (m < h.y * h.y * 7) above++; } else if (d.y < -.6f) sides |= 32; if (d.x > .62f) sides |= 2; if (d.x < -.62f) sides |= 4; if (d.z > .62f) sides |= 8; if (d.z < -.62f) sides |= 16;
            }
            if (low) sides |= 32; if (sides == 63) return 0; int freeSides = 0; for (int b = 2; b <= 16; b <<= 1) if ((sides & b) == 0) freeSides++;
            return (byte)Mathf.Max(255 - above * 44, 60 + freeSides * 22);
        }

        // ---- baking ----------------------------------------------------------------------------------

        void Bake()
        {
            foreach (var c in cells) Destroy(c.Go); cells.Clear(); var map = new Dictionary<int, int>();
            for (int i = 0; i < Count; i++)
            {
                if (State[i] == Gone) { cellOf[i] = -1; continue; } int key = (Mathf.FloorToInt(At[i].z / 13) + 40) * 100 + Mathf.FloorToInt(At[i].x / 13) + 40;
                if (!map.TryGetValue(key, out int c) || cells[c].Verts + 200 > 65000) { c = cells.Count; map[key] = c; cells.Add(new Cell()); }
                var cell = cells[c]; cell.Blocks.Add(i); cellOf[i] = c; vertAt[i] = cell.Verts; cell.Verts += forms[Shape[i]].P.Length; cell.Inds += forms[Shape[i]].T.Length;
            }
            foreach (var c in cells)
            {
                c.V = new Vert[c.Verts]; c.I16 = new ushort[c.Inds]; c.Mesh = new Mesh { name = "ice" }; c.Mesh.MarkDynamic(); c.Mesh.SetVertexBufferParams(c.Verts, Layout); c.Mesh.SetIndexBufferParams(c.Inds, IndexFormat.UInt16); bool first = true;
                foreach (int i in c.Blocks) { Write(c, i); var b = new Bounds(At[i], Half[i] * 2.6f); if (first) { c.Box = b; first = false; } else c.Box.Encapsulate(b); }
                c.Box.Encapsulate(c.Box.min - Vector3.up * 2); c.Go = new GameObject("ice cell") { layer = On.Ice }; c.Go.transform.SetParent(transform, false); c.Go.AddComponent<MeshFilter>().sharedMesh = c.Mesh; c.Skin = c.Go.AddComponent<MeshRenderer>(); c.Skin.sharedMaterial = Art.IceHeap; c.Skin.lightProbeUsage = LightProbeUsage.Off; c.Skin.reflectionProbeUsage = ReflectionProbeUsage.Off;
                c.Lo = 0; c.Hi = c.Verts; c.Moved = true; Send(c);
            }
        }

        static uint Pack(float x, float y, float z, float w) => (uint)(byte)(sbyte)(x * 127) | (uint)(byte)(sbyte)(y * 127) << 8 | (uint)(byte)(sbyte)(z * 127) << 16 | (uint)(byte)(sbyte)(w * 127) << 24;
        byte Hurtness(int i) => (byte)(Mathf.Clamp01(1 - Hp[i] / HpMax[i]) * 255);

        // ---- a lamp was left on in every frozen house: its light comes out of the windows and shows on the ice in front of them
        struct Lamp { public Vector3 At, Out; } List<Lamp>[] lamps;
        void Windows()
        {
            lamps = new List<Lamp>[Plan.Heaps.Count];
            foreach (var q in Plan.Props)
            {
                if (q.Heap < 0 || Plan.Heaps[q.Heap].Holds != q.Model || !Art.Has(q.Model)) continue; var list = new List<Lamp>(); var turn = Quaternion.Euler(0, q.Turn, 0); var foot = Ground.On(q.At);
                foreach (var part in Art.Nodes(q.Model)) { if (part.Name != "lit" || !part.Mesh) continue; var p = part.Mesh.vertices; var n = part.Mesh.normals; for (int i = 0; i < p.Length; i++) { var o = turn * n[i]; o.y = 0; if (o.magnitude < .5f) continue; o.Normalize(); var at = foot + turn * (part.At + p[i]) * q.Size; bool old = false; for (int k = 0; k < list.Count && !old; k++) if (Vector3.Dot(list[k].Out, o) > .8f && (list[k].At - at).sqrMagnitude < 1.6f) { old = true; list[k] = new Lamp { At = Vector3.Lerp(list[k].At, at, .25f), Out = o }; } if (!old && list.Count < 14) list.Add(new Lamp { At = at, Out = o }); } }
                if (list.Count > 0) lamps[q.Heap] = list;
            }
        }
        static bool Lit(List<Lamp> list, Vector3 p, float r) { foreach (var l in list) { var d = p - l.At; float far = Vector3.Dot(d, l.Out); if (far > -r && far < 9 && (d - l.Out * far).sqrMagnitude < (2.2f + r) * (2.2f + r)) return true; } return false; }
        static float Shine(List<Lamp> list, Vector3 p) { float sum = 0; foreach (var l in list) { var d = p - l.At; float far = Vector3.Dot(d, l.Out); if (far < -.6f || far > 9) continue; float wide = .62f + .15f * Mathf.Max(0, far); sum += Mathf.Exp(-(d - l.Out * far).sqrMagnitude / (wide * wide) - Mathf.Max(0, far) * .13f); } return Mathf.Min(1, sum); }

        /// <summary>Writes the corners of one block into the mesh of its cell.</summary>
        void Write(Cell c, int i)
        {
            var f = forms[Shape[i]]; int o = vertAt[i], n = f.P.Length; var m = Matrix4x4.TRS(At[i], Turn[i], Size[i]); var r = Turn[i]; var s = Size[i]; var inv = new Vector3(1 / s.x, 1 / s.y, 1 / s.z); uint e = (uint)(Kind[i] * 85) | (uint)Hurtness(i) << 8 | (uint)seed[i] << 16; byte a = open[i]; var lit = a > 0 ? lamps[Heap[i]] : null; if (lit != null && !Lit(lit, At[i], Half[i].x + .8f)) lit = null;
            for (int k = 0; k < n; k++)
            {
                var q = f.N[k]; q = new Vector3(q.x * inv.x, q.y * inv.y, q.z * inv.z).normalized; q = r * q; var col = f.C[k];
                var at = m.MultiplyPoint3x4(f.P[k]); c.V[o + k] = new Vert { P = at, N = Pack(q.x, q.y, q.z, lit == null ? 0 : Shine(lit, at)), C = (uint)((byte)(Mathf.Clamp01((r * Vector3.Scale(f.P[k], s)).y / (Half[i].y * 2) + .5f) * 255) | col.g << 8 | col.b << 16 | a << 24), E = e };
            }
            c.Lo = Mathf.Min(c.Lo, o); c.Hi = Mathf.Max(c.Hi, o + n);
        }

        void Touch(int i, bool corners)
        {
            if (cellOf[i] < 0) return; var c = cells[cellOf[i]]; if (!c.Listed) { c.Listed = true; c.Lo = int.MaxValue; c.Hi = 0; dirty.Add(c); }
            if (corners) Write(c, i); c.Moved = true;
        }
        readonly List<Cell> dirty = new List<Cell>();

        void Send(Cell c)
        {
            if (c.Hi > c.Lo) c.Mesh.SetVertexBufferData(c.V, c.Lo, c.Lo, c.Hi - c.Lo, 0, Quiet);
            if (c.Moved)
            {
                int k = 0; foreach (int i in c.Blocks) { if (State[i] != Still || open[i] == 0 || free[i]) continue; var t = forms[Shape[i]].T; int o = vertAt[i]; for (int j = 0; j < t.Length; j++) c.I16[k++] = (ushort)(o + t[j]); }
                if (k > 0) c.Mesh.SetIndexBufferData(c.I16, 0, 0, k, Quiet); c.Mesh.subMeshCount = 1; c.Mesh.SetSubMesh(0, new SubMeshDescriptor(0, k) { bounds = c.Box, vertexCount = c.Verts }, Quiet); c.Mesh.bounds = c.Box; c.Skin.enabled = k > 0;
            }
            c.Moved = c.Listed = false; c.Lo = int.MaxValue; c.Hi = 0;
        }

        // ---- colliders -------------------------------------------------------------------------------

        void Box(int i)
        {
            if (box[i]) return; IceBit b; if (boxes.Count > 0) { b = boxes.Pop(); b.gameObject.SetActive(true); } else { var go = new GameObject("block") { layer = On.Ice }; go.transform.SetParent(transform, false); b = go.AddComponent<IceBit>(); b.Box = go.AddComponent<BoxCollider>(); }
            b.I = i; b.transform.SetPositionAndRotation(At[i], Turn[i]); var f = forms[Shape[i]]; b.Box.size = Vector3.Scale(f.Ext * 1.94f, Size[i]); b.Box.center = Vector3.Scale(f.Mid, Size[i]); box[i] = b;
        }
        void Unbox(int i) { if (!box[i]) return; box[i].gameObject.SetActive(false); boxes.Push(box[i]); box[i] = null; }

        // ---- hitting ---------------------------------------------------------------------------------

        /// <summary>Damages a block now. Returns true if it broke.</summary>
        public bool Hit(int i, float damage, Vector3 from, Cause cause)
        {
            if (i < 0 || State[i] == Gone) return false; Hp[i] -= damage; var push = (At[i] - from).normalized;
            if (Hp[i] <= .001f) { Break(i, cause, from); return true; }
            Wobble(i, push); Hurt?.Invoke(i, damage, cause, from); return false;
        }

        /// <summary>Damages a block a moment later.</summary>
        public void HitLater(int i, float damage, Vector3 from, Cause cause, float wait) => later.Add(new Later { When = now + wait, Block = i, Damage = damage, Cause = cause, From = from });

        /// <summary>Cracks that jump from block to block, starting at i.</summary>
        public void Crackle(int i, int jumps, float damage, Cause cause)
        {
            if (jumps <= 0) return; var start = At[i]; var list = Near(start, Half[i].x * 2 + 2.2f + jumps * .24f); pick.Clear(); foreach (int j in list) if (j != i && State[j] != Gone) pick.Add(j);
            pick.Sort((a, b) => (At[a] - start).sqrMagnitude.CompareTo((At[b] - start).sqrMagnitude)); for (int k = 0; k < jumps && k < pick.Count; k++) HitLater(pick[k], damage, start, cause, .05f + k * .028f);
        }
        readonly List<int> pick = new List<int>();

        /// <summary>Damages everything in a ball, spreading outwards.</summary>
        public int Blast(Vector3 p, float r, float damage, Cause cause, float spread = .22f, float edge = .45f)
        {
            int n = 0; foreach (int i in Near(p, r + .5f)) { float d = Mathf.Clamp01((At[i] - p).magnitude / r); HitLater(i, damage * Mathf.Lerp(1, edge, d), p, cause, d * spread); n++; }
            return n;
        }

        void Wobble(int i, Vector3 dir) { wobT[i] = .001f; wobDir[i] = dir; if (!free[i]) { Free(i); } if (!bump[i]) { bump[i] = true; shaking.Add(i); } }
        void Free(int i) { free[i] = true; Touch(i, false); }

        void Break(int i, Cause cause, Vector3 from)
        {
            if (cause != Cause.Sun && ghosts.Count < 48) ghosts.Add(new Ghost { I = i, At = At[i], Turn = Turn[i], Hot = Calm ? .2f : cause is Cause.Geyser or Cause.Fall or Cause.Own ? .35f : .86f }); byte was = State[i]; Hp[i] = 0; State[i] = Gone; Alive--; Unlink(i); Unbox(i); if (body[i]) { tumblers.Push(body[i]); body[i].Rest(); body[i] = null; } if (was != Still) loose.Remove(i); Touch(i, false); free[i] = false;
            int h = Heap[i]; HeapLeft[h]--; HeapGone[h] = 1 - HeapLeft[h] / (float)HeapCount[h]; Broken?.Invoke(i, cause, from); Disturb(i);
            if (!HeapSwept[h] && HeapLeft[h] <= Mathf.Max(6, HeapCount[h] * .03f)) Sweep(h);
        }

        /// <summary>The last crumbs of a heap shatter by themselves.</summary>
        void Sweep(int h)
        {
            HeapSwept[h] = true; float t = .25f; for (int i = 0; i < Count; i++) if (Heap[i] == h && State[i] != Gone) { HitLater(i, 1e6f, At[i] - Vector3.up, Cause.Own, t); t += .07f; }
            Swept?.Invoke(h);
        }

        /// <summary>A block has gone or moved: look at what stood on it or hid behind it.</summary>
        void Disturb(int i)
        {
            var p = At[i]; var h = Half[i]; float r = Mathf.Max(h.x, h.z) * 2.6f + .3f; near.Clear(); near.AddRange(Near(p, r));
            foreach (int j in near)
            {
                if (State[j] != Still) continue; shaky[Heap[j]] = true; byte o = Opened(j); if (o != open[j]) { open[j] = o; Touch(j, !free[j]); if (o > 0) Box(j); }
                if (At[j].y > p.y - h.y * .4f && !Held(j)) later.Add(new Later { When = now + .05f + .10f * (seed[j] / 255f), Block = j, Drop = true });
            }
        }
        readonly List<int> near = new List<int>();

        void Drop(int i)
        {
            if (State[i] != Still || Held(i)) return; Free(i); Unbox(i);
            if (loose.Count < MaxTumbling)
            {
                State[i] = Tumbling; Tumbler t; if (tumblers.Count > 0) t = tumblers.Pop(); else { var go = new GameObject("tumbling") { layer = On.Loose }; go.transform.SetParent(transform, false); t = go.AddComponent<Tumbler>(); t.Field = this; }
                var f = forms[Shape[i]]; t.Go(i, At[i], Turn[i], Vector3.Scale(f.Ext * 1.86f, Size[i]), Vector3.Scale(f.Mid, Size[i]), Kind[i]); body[i] = t;
            }
            else { State[i] = Sinking; wobDir[i] = Vector3.zero; }
            loose.Add(i); Disturb(i);
        }

        /// <summary>A falling block hit something. Speed in metres per second.</summary>
        public void Bump(int i, float speed)
        {
            if (State[i] != Tumbling) return; if (speed > 3.2f) Knock?.Invoke(At[i], speed, Kind[i]);
            if (speed > 5.5f) { float share = Mathf.Clamp01((speed - 5) / 8) * .9f; HitLater(i, HpMax[i] * share, At[i] + Vector3.down, Cause.Fall, 0); }
        }

        void Settle(int i) { if (body[i]) { tumblers.Push(body[i]); body[i].Rest(); body[i] = null; } State[i] = Still; if (fell[i] < 255) fell[i]++; perch[i] = false; perch[i] = !Held(i); loose.Remove(i); var c = cellOf[i] >= 0 ? cells[cellOf[i]] : null; if (c != null) c.Box.Encapsulate(new Bounds(At[i], Half[i] * 2.6f)); open[i] = Opened(i); if (!bump[i]) free[i] = false; Touch(i, true); if (open[i] > 0) Box(i); foreach (int j in new List<int>(Near(At[i], Half[i].x * 2.6f))) if (j != i && State[j] == Still) { byte o = Opened(j); if (o != open[j]) { open[j] = o; Touch(j, !free[j]); if (o == 0) Unbox(j); else Box(j); } } }

        void Place(int i, Vector3 p) { At[i] = p; int c = Col(p.x, p.z); if (c != pend[i]) { Unlink(i); Link(i); } }

        // ---- every frame -----------------------------------------------------------------------------

        public void Tick(float dt)
        {
            now += dt; int done = 0;
            for (int k = 0; k < later.Count && done < 140; k++)
            {
                var l = later[k]; if (l.When > now) continue; later[k] = later[later.Count - 1]; later.RemoveAt(later.Count - 1); k--; done++;
                if (l.Drop) Drop(l.Block); else Hit(l.Block, l.Damage, l.From, l.Cause);
            }
            if ((check -= dt) < 0) { check = .15f; for (int k = 0; k < shaky.Length; k++) { checkAt = (checkAt + 1) % shaky.Length; if (!shaky[checkAt]) continue; shaky[checkAt] = false; Loosen(checkAt); if (now > .5f) break; } } // all at once after loading
            for (int k = loose.Count - 1; k >= 0; k--)
            {
                int i = loose[k];
                if (State[i] == Tumbling) { var t = body[i]; Turn[i] = t.transform.rotation; Place(i, t.transform.position); t.Age += dt; if (t.Still(dt) || t.Age > 7) Settle(i); else if (At[i].y < -30) Break(i, Cause.Own, At[i]); }
                else { var p = At[i]; var v = wobDir[i]; v.y -= 19 * dt; p.y += v.y * dt; float f = Floor(p - Vector3.up * Half[i].y * .5f, .3f) + Half[i].y * .86f; wobDir[i] = v; if (p.y <= f) { p.y = f; Place(i, p); Settle(i); if (v.y < -6) HitLater(i, HpMax[i] * .5f, p, Cause.Fall, 0); } else Place(i, p); }
            }
            for (int k = shaking.Count - 1; k >= 0; k--) { int i = shaking[k]; wobT[i] += dt; if (wobT[i] < .42f && State[i] != Gone) continue; shaking.RemoveAt(k); bump[i] = false; if (State[i] == Still) { free[i] = false; Touch(i, true); } }
            foreach (var c in dirty) Send(c); dirty.Clear(); Draw();
        }

        /// <summary>A block that has just burst: it swells and flashes for two or three pictures before only splinters are left.</summary>
        struct Ghost { public int I; public Vector3 At; public Quaternion Turn; public float Age, Hot; } readonly List<Ghost> ghosts = new List<Ghost>(); const float GhostLife = .045f; /// <summary>Less motion.</summary>
        public bool Calm;
        readonly Matrix4x4[][] mats = new Matrix4x4[10][]; readonly Vector4[][] each = new Vector4[10][]; readonly int[] many = new int[10]; MaterialPropertyBlock block; static readonly int Each = Shader.PropertyToID("_Each"); Vector4[] part = new Vector4[256];
        void Draw()
        {
            if (shaking.Count + loose.Count + ghosts.Count == 0) return; block ??= new MaterialPropertyBlock(); Array.Clear(many, 0, 10);
            foreach (int i in loose) if (!bump[i]) One(i, 0); foreach (int i in shaking) if (State[i] != Gone) One(i, wobT[i]);
            float real = Mathf.Min(Time.unscaledDeltaTime, .05f); for (int k = ghosts.Count - 1; k >= 0; k--) { var g = ghosts[k]; int s = Shape[g.I], n = many[s]; if (mats[s] == null) { mats[s] = new Matrix4x4[1024]; each[s] = new Vector4[1024]; } if (n < 1024) { many[s]++; mats[s][n] = Matrix4x4.TRS(g.At, g.Turn, Size[g.I] * (1.05f + .20f * g.Age / GhostLife)); each[s][n] = new Vector4(Kind[g.I] / 3f, .75f, seed[g.I] / 255f, g.Hot); } g.Age += real; if (g.Age > GhostLife) { ghosts[k] = ghosts[ghosts.Count - 1]; ghosts.RemoveAt(ghosts.Count - 1); } else ghosts[k] = g; }
            for (int s = 0; s < 10; s++) for (int o = 0; o < many[s]; o += 256)
            {
                int n = Mathf.Min(256, many[s] - o); Array.Copy(each[s], o, part, 0, n); block.SetVectorArray(Each, part);
                if (!Art.Blind) Graphics.RenderMeshInstanced(new RenderParams(Art.IceMany) { matProps = block, shadowCastingMode = ShadowCastingMode.On, receiveShadows = true, layer = On.Ice, worldBounds = new Bounds(Vector3.zero, Vector3.one * 600) }, forms[s].Mesh, 0, mats[s], n, o);
            }
        }

        void One(int i, float t)
        {
            int s = Shape[i], n = many[s]; if (mats[s] == null) { mats[s] = new Matrix4x4[1024]; each[s] = new Vector4[1024]; } if (n >= 1024) return; many[s]++;
            var p = At[i]; var size = Size[i]; float flash = 0; var turn = Turn[i];
            if (t > 0) { float k = Mathf.Exp(-t * 11) * Mathf.Cos(t * 46) * (Calm ? .4f : 1), hurt = 1 - Hp[i] / HpMax[i]; if (State[i] != Sinking) p += wobDir[i] * (k * .12f * size.x * (1 + hurt * .6f)); size *= 1 + k * .08f; flash = Mathf.Exp(-t * 15) * (Calm ? .2f : .75f); turn = Quaternion.AngleAxis(k * 5, Vector3.Cross(Vector3.up, wobDir[i] + new Vector3(.001f, 0, 0)).normalized) * turn; }
            mats[s][n] = Matrix4x4.TRS(p, turn, size); each[s][n] = new Vector4(Kind[i] / 3f, 1 - Hp[i] / HpMax[i], seed[i] / 255f, flash);
        }

        public Mesh FormOf(int i) => forms[Shape[i]].Mesh;

        // ---- saving ----------------------------------------------------------------------------------

        public string Store() { var b = new byte[(Count + 7) / 8]; for (int i = 0; i < Count; i++) if (State[i] != Gone) b[i >> 3] |= (byte)(1 << (i & 7)); return Count + ":" + Convert.ToBase64String(b); }

        bool Restore(string s)
        {
            if (string.IsNullOrEmpty(s)) return false; int at = s.IndexOf(':'); if (at < 0 || !int.TryParse(s[..at], out int n) || n != Count) return false; byte[] b; try { b = Convert.FromBase64String(s[(at + 1)..]); } catch { return false; } if (b.Length < (n + 7) / 8) return false;
            // who hangs on to a house has to be known before blocks are taken away
            for (int i = 0; i < n; i++) perch[i] = !Held(i);
            for (int i = 0; i < n; i++) if ((b[i >> 3] & 1 << (i & 7)) == 0) { State[i] = Gone; Hp[i] = 0; Alive--; Unlink(i); HeapLeft[Heap[i]]--; }
            for (int h = 0; h < HeapCount.Length; h++) { HeapGone[h] = 1 - HeapLeft[h] / (float)Mathf.Max(1, HeapCount[h]); HeapSwept[h] = HeapLeft[h] == 0; }
            return true;
        }

        /// <summary>After loading: blocks without footing sink straight down, lowest first. Those over houses are left to Loosen: the houses are not there yet.</summary>
        void Sink()
        {
            var order = new List<int>(); for (int i = 0; i < Count; i++) if (State[i] == Still) order.Add(i); order.Sort((a, b) => At[a].y.CompareTo(At[b].y));
            foreach (int i in order) { if (perch[i] || Held(i)) continue; State[i] = Sinking; float f = Floor(At[i] - Vector3.up * Half[i].y * .5f, 0) + Half[i].y * .9f; State[i] = Still; if (f < At[i].y) Place(i, new Vector3(At[i].x, f, At[i].z)); }
        }

        public void Clear(float share, int seedling = 1) { var r = new Rnd(seedling); for (int i = 0; i < Count; i++) if (State[i] != Gone && r.Value < share) { State[i] = Gone; Alive--; Unlink(i); Unbox(i); HeapLeft[Heap[i]]--; HeapGone[Heap[i]] = 1 - HeapLeft[Heap[i]] / (float)HeapCount[Heap[i]]; Touch(i, false); } }
        public void ClearHeap(int h) { for (int i = 0; i < Count; i++) if (Heap[i] == h && State[i] != Gone) { if (State[i] != Still) loose.Remove(i); if (body[i]) { tumblers.Push(body[i]); body[i].Rest(); body[i] = null; } State[i] = Gone; Alive--; Unlink(i); Unbox(i); Touch(i, false); } HeapLeft[h] = 0; HeapGone[h] = 1; HeapSwept[h] = true; }
        void OnDestroy() { foreach (var c in cells) if (c.Mesh) Destroy(c.Mesh); }
    }

    /// <summary>The collider of a block at rest.</summary>
    public class IceBit : MonoBehaviour { public int I; public BoxCollider Box; }

    /// <summary>The body of a block that falls.</summary>
    public class Tumbler : MonoBehaviour
    {
        public IceField Field; public float Age; Rigidbody rb; BoxCollider box; int i = -1; float quiet;
        static PhysicsMaterial skin;
        public void Go(int block, Vector3 p, Quaternion r, Vector3 size, Vector3 mid, int kind)
        {
            if (!rb) { rb = gameObject.AddComponent<Rigidbody>(); box = gameObject.AddComponent<BoxCollider>(); skin = skin ? skin : new PhysicsMaterial { dynamicFriction = .25f, staticFriction = .32f, bounciness = .18f }; box.sharedMaterial = skin; rb.interpolation = RigidbodyInterpolation.Interpolate; rb.maxDepenetrationVelocity = 2.5f; rb.angularDamping = .4f; }
            i = block; Age = quiet = 0; transform.SetPositionAndRotation(p, r); gameObject.SetActive(true); box.size = size; box.center = mid; rb.position = p; rb.rotation = r; rb.mass = 20 * size.x * size.y * size.z; rb.linearVelocity = Vector3.zero; var v = UnityEngine.Random.insideUnitSphere; rb.angularVelocity = v * .9f;
        }
        public void Push(Vector3 v) { if (rb) rb.AddForce(v, ForceMode.VelocityChange); }
        public bool Still(float dt) { quiet = rb.IsSleeping() || rb.linearVelocity.sqrMagnitude < .02f && rb.angularVelocity.sqrMagnitude < .05f ? quiet + dt : 0; return Age > .4f && quiet > .3f; }
        public void Rest() { i = -1; gameObject.SetActive(false); }
        void OnCollisionEnter(Collision c) { if (i >= 0) Field.Bump(i, c.relativeVelocity.magnitude); }
    }
}
