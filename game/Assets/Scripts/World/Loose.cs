using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace HotMitts
{
    public enum Bit { Chip, Puff, Seed, Button, Spool }

    /// <summary>Everything small that lies around and can be picked up: chips, puffs, seeds, buttons and spools. Light-weight bouncing, drawn in big batches.</summary>
    public class Loose : MonoBehaviour
    {
        public const int Most = 2200, Spare = 200;      // the last places are for seeds, buttons and spools only
        struct One { public Bit What; public byte Kind, State; public int Worth; public Vector3 At, V; public Quaternion Turn; public Vector3 Spin; public float Age, Floor, Seed, Wait; public int Goal; }
        // State: 0 flying, 1 resting, 2 on its way to Coalby, 3 on its way to a goal
        readonly One[] all = new One[Most]; int count; public int Count => count; public int MaxChips = 1300, MaxPuffs = 500;
        public class Goal { public Func<Vector3> Where; public Action<Bit, int, int> Take; public float Speed = 18; }
        public readonly List<Goal> Goals = new List<Goal>();

        public IceField Ice; public Func<Vector3> Hand; public Func<Bit, int, int> Pick; public Func<Bit, bool> Wants; public float Reach = 2; public bool Awake = true; public event Action<Bit, int, Vector3> Picked;
        int round, chips, puffs; public int Chips => chips;

        /// <summary>Throws something into the world.</summary>
        public void Throw(Bit what, Vector3 at, Vector3 v, int worth = 1, int kind = 0, float wait = .35f, int goal = -1)
        {
            bool small = what < Bit.Seed, sent = goal >= 0, full = count >= (small && !sent ? Most - Spare : Most) || !sent && (what == Bit.Chip && chips >= MaxChips || what == Bit.Puff && puffs >= MaxPuffs); if (full && !Fold(what) && !small && !Fold(Bit.Puff)) Fold(Bit.Chip);
            if (count >= Most) { if (goal >= 0) Goals[goal].Take(what, worth, kind); else Pick(what, worth); return; } // no room at all: it arrives at once, so that nothing is ever lost
            float r = UnityEngine.Random.value; if (what == Bit.Chip) chips++; else if (what == Bit.Puff) puffs++;
            all[count++] = new One { What = what, Kind = (byte)kind, Worth = worth, At = at, V = v, Turn = what == Bit.Chip ? UnityEngine.Random.rotation : Quaternion.Euler(0, r * 360, 0), Spin = UnityEngine.Random.insideUnitSphere * (what == Bit.Chip ? 700 : 90), Seed = r, Wait = wait, Goal = goal, Floor = float.NaN, State = (byte)(goal >= 0 ? 3 : 0) };
        }

        /// <summary>Too many: of all that lies around of a sort, the one furthest from Coalby is added to its neighbour. False if there are no two of them.</summary>
        bool Fold(Bit what)
        {
            int far = -1, near = -1; float d = -1; var from = Hand(); for (int i = 0; i < count; i++) if (all[i].What == what && all[i].State < 2) { float q = (all[i].At - from).sqrMagnitude; if (q > d) { d = q; far = i; } } if (far < 0) return false;
            d = 1e9f; from = all[far].At; for (int i = 0; i < count; i++) if (all[i].What == what && all[i].State < 2 && i != far) { float q = (all[i].At - from).sqrMagnitude; if (q < d) { d = q; near = i; } } if (near < 0) return false; all[near].Worth += all[far].Worth; Drop(far); return true;
        }

        /// <summary>The chips of a broken block: a handful of pieces that share its worth.</summary>
        public void Shatter(Vector3 at, float size, int worth, int kind, Vector3 push, int pieces)
        {
            pieces = Mathf.Clamp(pieces, 1, worth); for (int k = 0; k < pieces; k++) { int w = worth / pieces + (k < worth % pieces ? 1 : 0); var o = UnityEngine.Random.insideUnitSphere; Throw(Bit.Chip, at + o * size * .35f, o * 3.2f + push + Vector3.up * UnityEngine.Random.Range(2.2f, 5.2f), w, kind, .28f + k * .02f); }
        }

        /// <summary>Sends everything of a sort near a point to a goal. Returns how much.</summary>
        public int Call(Bit what, Vector3 p, float r, int goal, int most = int.MaxValue) { int n = 0; float rr = r * r; for (int i = 0; i < count && n < most; i++) if (all[i].What == what && all[i].State < 2 && (all[i].At - p).sqrMagnitude < rr) { all[i].State = 3; all[i].Goal = goal; all[i].V += Vector3.up * UnityEngine.Random.Range(3f, 8f); all[i].Wait = UnityEngine.Random.Range(0f, .35f); all[i].Age = 0; n += all[i].Worth; } return n; }

        /// <summary>Takes away up to so much of a sort near a point, for helpers and pocket suns.</summary>
        public int Eat(Bit what, Vector3 p, float r, int most, Action<Vector3, int> each = null) { int n = 0; float rr = r * r; for (int i = count - 1; i >= 0 && n < most; i--) if (all[i].What == what && all[i].State < 2 && (all[i].At - p).sqrMagnitude < rr) { if (n + all[i].Worth > most) { int part = most - n; all[i].Worth -= part; n = most; each?.Invoke(all[i].At, part); break; } n += all[i].Worth; each?.Invoke(all[i].At, all[i].Worth); Drop(i); } return n; }

        /// <summary>Where to go for more of a sort: the best pile not too far away.</summary>
        public bool Pile(Bit what, Vector3 from, float most, out Vector3 at, int look = 70)
        {
            float best = -1; at = default; for (int k = 0; k < look && count > 0; k++) { int i = UnityEngine.Random.Range(0, count); if (all[i].What != what || all[i].State != 1) continue; float d = (all[i].At - from).magnitude; if (d > most) continue; float s = Mathf.Sqrt(all[i].Worth) / (5 + d); if (s > best) { best = s; at = all[i].At; } } return best > 0;
        }
        public int Lying(Bit what) { int n = 0; for (int i = 0; i < count; i++) if (all[i].What == what && all[i].State < 2) n += all[i].Worth; return n; }

        void Drop(int i) { if (all[i].What == Bit.Chip) chips--; else if (all[i].What == Bit.Puff) puffs--; all[i] = all[--count]; }

        public void Tick(float dt)
        {
            var hand = Hand != null ? Hand() : Vector3.down * 999; float reach2 = Reach * Reach; round++;
            for (int i = 0; i < count; i++)
            {
                ref var o = ref all[i]; o.Age += dt; float r = o.What == Bit.Chip ? .11f : o.What == Bit.Puff ? .30f : .32f;
                if (o.State == 0)
                {
                    bool puff = o.What == Bit.Puff; o.V.y -= (puff ? 7.5f : 20f) * dt; if (puff) o.V *= 1 - 1.1f * dt; var p = o.At + o.V * dt;
                    if (o.V.y < 0) { float f = Ice.Floor(o.At, .25f) + r; o.Floor = f; if (p.y < f) { p.y = f; if (o.V.y < -2.2f) { o.V = new Vector3(o.V.x * .55f, -o.V.y * (puff ? .5f : .36f), o.V.z * .55f); o.Spin *= .5f; } else { o.State = 1; o.V = Vector3.zero; } } }
                    o.At = p; if (o.What == Bit.Chip) o.Turn = Quaternion.Euler(o.Spin * dt) * o.Turn; else o.Turn = Quaternion.Euler(0, o.Spin.y * dt, 0) * o.Turn; if (p.y < -40) { Drop(i); i--; continue; }
                }
                else if (o.State == 1)
                {
                    if (((round + i) & 31) == 0) { float f = Ice.Floor(o.At, .25f) + r; if (f < o.At.y - .12f) { o.State = 0; o.V = Vector3.zero; } else o.Floor = f; }
                    if (o.What != Bit.Chip) o.Turn = Quaternion.Euler(0, dt * (o.What == Bit.Puff ? 25 : 90), 0) * o.Turn;
                }
                if (o.State < 2)
                {
                    if (Awake && o.Age > o.Wait) { float d = (o.At - hand).sqrMagnitude, extra = o.What > Bit.Puff ? 2.2f : 1; if (d < reach2 * extra * extra && (Wants == null || Wants(o.What))) { o.State = 2; o.Age = 0; } }
                }
                else if (o.State == 2)
                {
                    var d = hand - o.At; float m = d.magnitude, speed = 7 + o.Age * 46; o.V = Vector3.Lerp(o.V, d / Mathf.Max(m, .01f) * speed, Ease.Towards(16, dt)); o.At += o.V * dt; o.Turn = Quaternion.Euler(o.Spin * dt) * o.Turn;
                    if (m < .45f || m < speed * dt * 1.2f) { int took = Pick(o.What, o.Worth); if (took > 0) { Picked?.Invoke(o.What, took, o.At); o.Worth -= took; } if (o.Worth <= 0) { Drop(i); i--; continue; } o.State = 0; o.Age = 0; o.Wait = 1.2f; o.V = new Vector3(UnityEngine.Random.Range(-2f, 2f), 3, UnityEngine.Random.Range(-2f, 2f)); }
                    else if (m > Reach * 3 + 3) { o.State = 0; o.Age = 0; }
                }
                else
                {
                    if (o.Age < o.Wait) { o.V *= 1 - 2 * dt; o.At += o.V * dt; continue; } var g = Goals[o.Goal]; var d = g.Where() - o.At; float m = d.magnitude, speed = g.Speed * (.5f + (o.Age - o.Wait) * 1.3f); if (m > 14) d.y += Mathf.Min(m * .35f, 16) ; o.V = Vector3.Lerp(o.V, d.normalized * speed, Ease.Towards(5 + o.Age * 3, dt)); o.At += o.V * dt; o.Turn = Quaternion.Euler(o.Spin * dt) * o.Turn;
                    if (m < .9f || m < speed * dt * 1.3f || o.Age > 9) { g.Take(o.What, o.Worth, o.Kind); Drop(i); i--; continue; }
                }
            }
        }

        // ---- drawing ---------------------------------------------------------------------------------

        class Batch { public Mesh Mesh; public Material Skin; public readonly Matrix4x4[] M = new Matrix4x4[Most]; public readonly Vector4[] E = new Vector4[Most]; public int N, F; }     // those that cast shadows from the front, the others from the back
        Batch[] batches; MaterialPropertyBlock block; readonly Vector4[] part = new Vector4[256]; static readonly int Each = Shader.PropertyToID("_Each"); const float Near = 36;

        /// <summary>Draws what the camera sees. Comes after the camera has moved.</summary>
        public void Draw(Camera cam)
        {
            if (Art.Blind) return; if (batches == null) { batches = new Batch[7]; for (int k = 0; k < 3; k++) batches[k] = new Batch { Mesh = Art.Mesh("chip_" + k), Skin = Art.IceChips }; batches[3] = new Batch { Mesh = Art.Mesh("puff"), Skin = Art.ToyMany }; batches[4] = new Batch { Mesh = Art.Mesh("seed"), Skin = Art.ToyMany }; batches[5] = new Batch { Mesh = Art.Mesh("button"), Skin = Art.ToyMany }; batches[6] = new Batch { Mesh = Art.Mesh("spool"), Skin = Art.ToyMany }; block = new MaterialPropertyBlock(); }
            foreach (var b in batches) { b.N = 0; b.F = Most; } float t = Time.time; var eye = cam.transform; Vector3 from = eye.position, ahead = eye.forward, right = eye.right, up = eye.up; float high = Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad), wide = high * Mathf.Max(cam.aspect, 1.8f);
            for (int i = 0; i < count; i++)
            {
                ref var o = ref all[i]; var d = o.At - from; float deep = Vector3.Dot(d, ahead) + 1.5f; if (deep < 0 || Mathf.Abs(Vector3.Dot(d, right)) > deep * wide + 1.5f || Mathf.Abs(Vector3.Dot(d, up)) > deep * high + 1.5f) continue;
                var b = batches[o.What == Bit.Chip ? (int)(o.Seed * 2.99f) : (int)o.What + 2]; float grow = Mathf.Min(1, o.Age * 9 + (o.State > 0 ? 1 : .2f)), s; var p = o.At; var e = new Vector4(1, 1, 1, 0);
                if (o.What == Bit.Chip) { s = (1.15f + Mathf.Min(1.5f, Mathf.Log(o.Worth, 2) * .22f) + o.Kind * .1f) * grow; e = new Vector4(o.Kind / 3f, 0, o.Seed, o.State == 2 ? .5f : .10f + .10f * Mathf.Max(0, Mathf.Sin(t * 3 + o.Seed * 40))); }
                else if (o.What == Bit.Puff) { s = (.82f + Mathf.Min(.8f, Mathf.Log(o.Worth, 2) * .16f)) * grow; p.y += Mathf.Sin(t * 2.4f + o.Seed * 9) * .06f + .02f; e.w = .02f; }
                else { s = grow * (o.State == 1 ? 1.15f : 1); p.y += .22f + Mathf.Sin(t * 3 + o.Seed * 9) * .09f; e.w = .10f + .08f * Mathf.Sin(t * 5 + o.Seed * 9); }
                o.Turn = Quaternion.Normalize(o.Turn); int n = o.What != Bit.Chip && d.sqrMagnitude < Near * Near ? b.N++ : --b.F; b.M[n] = Matrix4x4.TRS(p, o.Turn, new Vector3(s, s, s)); b.E[n] = e;
            }
            foreach (var b in batches) { Send(b, 0, b.N, true, new Bounds(from, Vector3.one * (Near * 2 + 4))); Send(b, b.F, Most, false, new Bounds(from, Vector3.one * 900)); }
        }
        void Send(Batch b, int o, int end, bool shade, Bounds box)
        {
            for (; o < end; o += 256) { int n = Mathf.Min(256, end - o); Array.Copy(b.E, o, part, 0, n); block.SetVectorArray(Each, part); Graphics.RenderMeshInstanced(new RenderParams(b.Skin) { matProps = block, shadowCastingMode = shade ? ShadowCastingMode.On : ShadowCastingMode.Off, receiveShadows = true, layer = On.Loose, worldBounds = box }, b.Mesh, 0, b.M, n, o); }
        }

        // ---- saving: what lies around is put back in piles --------------------------------------------

        public string Store() { var s = new StringBuilder(); for (int i = 0; i < count; i++) { ref var o = ref all[i]; if (s.Length > 0) s.Append(';'); s.Append((int)o.What).Append(',').Append(o.Kind).Append(',').Append(o.Worth).Append(',').Append(Mathf.RoundToInt(o.At.x * 5)).Append(',').Append(Mathf.RoundToInt(o.At.y * 5)).Append(',').Append(Mathf.RoundToInt(o.At.z * 5)); } return s.ToString(); }
        public void Restore(string s) { if (string.IsNullOrEmpty(s)) return; foreach (var line in s.Split(';')) { var f = line.Split(','); if (f.Length == 6 && int.TryParse(f[0], out int w) && w <= 4 && int.TryParse(f[1], out int k) && int.TryParse(f[2], out int n) && int.TryParse(f[3], out int x) && int.TryParse(f[4], out int y) && int.TryParse(f[5], out int z)) Throw((Bit)w, new Vector3(x / 5f, y / 5f + .3f, z / 5f), Vector3.zero, n, Mathf.Clamp(k, 0, 3), .1f); } }
    }
}
