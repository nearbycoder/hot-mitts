using System.Collections.Generic;
using UnityEngine;

namespace HotMitts
{
    /// <summary>A way over the valley: corner after corner.</summary>
    public class Route { public readonly Vector2[] P = new Vector2[72]; public int Count, At; public bool Waiting, Found; public Vector3 To; public float Near, Tall; }

    /// <summary>
    /// The helpers' sense of direction. The valley in squares of 1.5 m that know how high they are and whether something stands on them.
    /// They are looked at again when ice breaks nearby, and ways are searched one at a time, a little per frame.
    /// </summary>
    public class Way
    {
        public const float Climb = 1.5f, Fall = 3.8f; const int N = 150, Nodes = 6000, PerFrame = 260; const float Step = 1.5f, Min = -112.5f;
        readonly Valley v; readonly float[] high = new float[N * N]; readonly bool[] shut = new bool[N * N], icy = new bool[N * N], wet = new bool[N * N], stale = new bool[N * N]; readonly Queue<int> changed = new Queue<int>(2048); int seen, round; static readonly Vector3 Room = new Vector3(.68f, .40f, .68f);

        public Way(Valley valley) { v = valley; v.Ice.Broken += (i, _, _) => Stir(v.Ice.At[i], v.Ice.Half[i].x + .8f); v.Ice.Swept += h => Stir(new Vector3(Plan.Heaps[h].At.x, 0, Plan.Heaps[h].At.y), Plan.Heaps[h].R + 2); }

        /// <summary>The whole valley has been looked at once.</summary>
        public bool Ready => seen >= N * N;
        static int Cell(float x, float z) => Mathf.Clamp((int)((z - Min) / Step), 0, N - 1) * N + Mathf.Clamp((int)((x - Min) / Step), 0, N - 1);
        static Vector2 Mid(int i) => new Vector2(Min + (i % N + .5f) * Step, Min + (i / N + .5f) * Step);
        public bool Shut(Vector3 p) => shut[Cell(p.x, p.z)];
        public bool Icy(Vector3 p) => icy[Cell(p.x, p.z)];

        /// <summary>In the stream or the pond, and it is not frozen any more.</summary>
        public bool Wades(Vector3 p) => wet[Cell(p.x, p.z)] && v.Ground.ThawAt(p) > .35f && Ground.At(p.x, p.z) < Plan.WaterY - .1f;

        /// <summary>What a helper stands on: ice, ground or water up to the knees.</summary>
        public float Floor(Vector3 p, float over) { float f = v.Ice.Floor(p, over); return wet[Cell(p.x, p.z)] ? Mathf.Max(f, Water(p)) : f; }
        float Water(Vector3 p) => Plan.WaterY - .24f * Ease.Smooth(.2f, .5f, v.Ground.ThawAt(p));

        void Look(int i)
        {
            var p = Mid(i); float g = Ground.At(p), t = v.Ice.Top(p.x, p.y); icy[i] = t > g + .3f; wet[i] = g < Plan.WaterY && (Plan.ToStream(p) < 6 || (Plan.Pond - p).magnitude < Plan.PondR + 4); if (wet[i]) t = Mathf.Max(t, Plan.WaterY); high[i] = t; stale[i] = false;
            shut[i] = p.magnitude > Plan.Edge - 3 || Physics.CheckBox(new Vector3(p.x, t + .85f, p.y), Room, Quaternion.identity, 1 << On.Props, QueryTriggerInteraction.Ignore);
        }

        /// <summary>Something changed here: look again soon.</summary>
        public void Stir(Vector3 p, float r)
        {
            int x0 = (int)((p.x - r - Min) / Step), x1 = (int)((p.x + r - Min) / Step), z0 = (int)((p.z - r - Min) / Step), z1 = (int)((p.z + r - Min) / Step);
            for (int z = Mathf.Max(0, z0); z <= Mathf.Min(N - 1, z1); z++) for (int x = Mathf.Max(0, x0); x <= Mathf.Min(N - 1, x1); x++) { int i = z * N + x; if (!stale[i] && i < seen) { stale[i] = true; changed.Enqueue(i); } }
        }

        /// <summary>Somebody bumped into something here that the squares do not know: go round it until it is looked at again.</summary>
        public void Block(Vector3 p) => shut[Cell(p.x, p.z)] = true;

        // ---- searching -------------------------------------------------------------------------------

        readonly Queue<Route> waiting = new Queue<Route>(); readonly Queue<Vector3> starts = new Queue<Vector3>(); Route now; readonly float[] cost = new float[N * N]; readonly int[] from = new int[N * N], mark = new int[N * N]; int run, spent, best, start; float bestLeft; Vector2 goal;
        readonly int[] heap = new int[32768]; readonly float[] key = new float[32768]; int held; readonly List<int> trace = new List<int>(256);
        static readonly int[] DX = { 1, -1, 0, 0, 1, 1, -1, -1 }, DZ = { 0, 0, 1, -1, 1, -1, 1, -1 };

        /// <summary>Looks for a way to within `near` metres of a point; tall: how far above or below it may end. The route says when it is done.</summary>
        public void Ask(Route r, Vector3 start, Vector3 to, float near, float tall) { bool was = r.Waiting; r.Waiting = true; r.Found = false; r.Count = r.At = 0; r.To = to; r.Near = near; r.Tall = tall; if (now == r) Begin(start); else if (!was) { waiting.Enqueue(r); starts.Enqueue(start); } }

        public void Tick()
        {
            if (!Ready) { Physics.SyncTransforms(); for (int n = 0; n < 400 && seen < N * N; n++) Look(seen++); return; }
            for (int n = 0; n < 16 && changed.Count > 0; n++) Look(changed.Dequeue()); for (int n = 0; n < 5; n++) { round = (round + 1) % (N * N); Look(round); }
            if (now == null) { if (waiting.Count == 0) return; now = waiting.Dequeue(); Begin(starts.Dequeue()); }
            for (int n = 0; n < PerFrame; n++) if (Search()) { Finish(); now = null; return; }
        }

        void Begin(Vector3 p) { run += 2; held = spent = 0; goal = new Vector2(now.To.x, now.To.z); start = best = Cell(p.x, p.z); cost[start] = 0; from[start] = -1; mark[start] = run; bestLeft = Left(start); Push(start, bestLeft); }
        float Left(int i) => Mathf.Max(0, (Mid(i) - goal).magnitude - now.Near);

        /// <summary>Takes the most promising square. True when the search is over.</summary>
        bool Search()
        {
            if (held == 0 || spent++ > Nodes) return true; int i = Pop(); if (mark[i] == run + 1) return false; mark[i] = run + 1; float left = Left(i); bool fits = Mathf.Abs(high[i] - now.To.y) < now.Tall; if (left < bestLeft && (fits || left > 2)) { bestLeft = left; best = i; }
            if (left <= .4f && fits && !shut[i]) { best = i; bestLeft = 0; return true; }
            int x = i % N, z = i / N; bool inside = shut[i];
            for (int k = 0; k < 8; k++)
            {
                int nx = x + DX[k], nz = z + DZ[k]; if (nx < 0 || nz < 0 || nx >= N || nz >= N) continue; int j = nz * N + nx; if (mark[j] == run + 1) continue; if (shut[j] && !inside) continue; if (k > 3 && !inside && (shut[z * N + nx] || shut[nz * N + x])) continue;
                float up = high[j] - high[i]; if (up > Climb || up < -Fall) continue; float c = cost[i] + (k > 3 ? 1.414f : 1) * Step * (icy[j] ? 1.5f : wet[j] ? 1.3f : 1) + (up > .4f ? 1 + up * 1.5f : up < -1 ? .8f : 0) + (shut[j] ? 12 : 0); if (mark[j] == run && cost[j] <= c) continue;
                mark[j] = run; cost[j] = c; from[j] = i; Push(j, c + Left(j) * 1.15f);
            }
            return false;
        }

        /// <summary>Turns the squares into a few straight lines.</summary>
        void Finish()
        {
            var r = now; r.Waiting = false; r.Found = bestLeft <= .4f; trace.Clear(); for (int i = best; i >= 0; i = from[i]) trace.Add(i); trace.Reverse(); int at = 0;
            while (at < trace.Count - 1 && r.Count < r.P.Length) { int to = at + 1; for (int k = Mathf.Min(trace.Count - 1, at + 16); k > at + 1; k--) if (Straight(Mid(trace[at]), Mid(trace[k]))) { to = k; break; } at = to; r.P[r.Count++] = Mid(trace[at]); }
        }

        bool Straight(Vector2 a, Vector2 b) { float len = (b - a).magnitude, last = high[Cell(a.x, a.y)]; int n = Mathf.CeilToInt(len / .6f); for (int k = 1; k <= n; k++) { var p = Vector2.Lerp(a, b, k / (float)n); int i = Cell(p.x, p.y); if (shut[i] || Mathf.Abs(high[i] - last) > .55f) return false; last = high[i]; } return true; }

        /// <summary>Nothing that stands in the way between two points; ice does not count.</summary>
        public bool Clear(Vector3 a, Vector3 b) { float len = (b - a).Flat().magnitude; int n = Mathf.CeilToInt(len / .8f); for (int k = 1; k < n; k++) if (Shut(Vector3.Lerp(a, b, k / (float)n))) return false; return true; }

        /// <summary>Can somebody with short legs get up here? Walks down from the point, step by step, to the ground.</summary>
        public bool Reachable(Vector3 p)
        {
            int i = Cell(p.x, p.z); if (Mathf.Abs(high[i] - p.y) > 1.7f) return false; for (int n = 0; n < 14; n++) { if (!icy[i] && !shut[i]) return true; int next = -1; float low = high[i]; int x = i % N, z = i / N; for (int k = 0; k < 8; k++) { int nx = x + DX[k], nz = z + DZ[k]; if (nx < 0 || nz < 0 || nx >= N || nz >= N) continue; int j = nz * N + nx; if (!shut[j] && high[j] < low && high[i] - high[j] <= Climb) { low = high[j]; next = j; } } if (next < 0) return false; i = next; }
            return false;
        }

        /// <summary>A free spot on the ground around a point.</summary>
        public Vector3 Free(Vector3 p, float from, float to) { for (int n = 0; n < 40; n++) { float a = Random.value * 6.2832f, r = Random.Range(from, to + n * .12f); var q = new Vector3(p.x + Mathf.Sin(a) * r, p.y, p.z + Mathf.Cos(a) * r); int i = Cell(q.x, q.z); if (shut[i] || icy[i] || wet[i]) continue; q.y = Ground.At(q.x, q.z); return q; } return v.HomeSpot; }

        void Push(int i, float k) { if (held >= heap.Length) return; int c = held++; while (c > 0) { int p = (c - 1) >> 1; if (key[p] <= k) break; heap[c] = heap[p]; key[c] = key[p]; c = p; } heap[c] = i; key[c] = k; }
        int Pop() { int top = heap[0], last = heap[--held]; float k = key[held]; int c = 0; while (true) { int d = c * 2 + 1; if (d >= held) break; if (d + 1 < held && key[d + 1] < key[d]) d++; if (key[d] >= k) break; heap[c] = heap[d]; key[c] = key[d]; c = d; } heap[c] = last; key[c] = k; return top; }
    }
}
