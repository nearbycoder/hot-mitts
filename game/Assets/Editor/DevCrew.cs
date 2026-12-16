using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;
using HotMitts;
using UnityEngine;

/// <summary>Looking at the helpers: tools/editor.sh call DevCrew.Something args.</summary>
public static class DevCrew
{
    static Valley V => Valley.Now; static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
    static object Get(object o, string field) { for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(field, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly); if (f != null) return f.GetValue(o); } return null; }
    static void Call(object o, string method, params object[] with) { for (var t = o.GetType(); t != null; t = t.BaseType) { var m = t.GetMethod(method, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly); if (m != null) { m.Invoke(o, with); return; } } }

    /// <summary>Lists the parts of a model with their places.</summary>
    public static string Parts(string model) { var s = new StringBuilder(); var n = Art.Nodes(model); foreach (var k in n) s.AppendLine($"{k.Name,-10} parent {(k.Parent < 0 ? "-" : n[k.Parent].Name),-6} at {k.At.ToString("F3")} turn {k.Turn.eulerAngles.ToString("F0")} verts {(k.Mesh ? k.Mesh.vertexCount : 0)} box {(k.Mesh ? k.Mesh.bounds.ToString("F2") : "")}"); return s.ToString(); }

    /// <summary>The paints of a model, part by part, with hue, saturation and value.</summary>
    public static string Paints(string model) { var s = new StringBuilder(); foreach (var n in Art.Nodes(model)) { if (!n.Mesh) continue; s.Append(n.Name + ": "); foreach (var g in n.Mesh.colors32.GroupBy(c => (c.r / 24, c.g / 24, c.b / 24)).OrderByDescending(g => g.Count()).Take(9)) { Color.RGBToHSV(g.First(), out float h, out float sat, out float v); s.Append($"{h:0.00}/{sat:0.00}/{v:0.00} x{g.Count()}  "); } s.Append('\n'); } return s.ToString(); }

    /// <summary>What everybody is doing.</summary>
    public static string List() { var s = new StringBuilder($"ready {V.Crew.Way.Ready} thaw {V.Thaw:0.000} blocks {V.Ice.Alive} fps {1 / Time.smoothDeltaTime:0}\n"); foreach (var h in V.Crew.All) { var r = (Route)Get(h, "route"); s.AppendLine($"{h.Kind,-8}{h.Nr} {Get(h, "now"),-7} {((float)Get(h, "since")):0.0} s at {h.At.ToString("F1")} warm {h.Warm:0} speed {h.Speed:0.0} think {((float)Get(h, "think")):0.0} load {Get(h, "load") ?? Get(h, "water")} target {Get(h, "Target")} way {r.At}/{r.Count} waiting {r.Waiting} found {r.Found} stuck {((float)Get(h, "stuck")):0.0}"); } return s.ToString(); }
    /// <summary>One of each sort in a row, standing where they are told to: x z of the middle, and where they look.</summary>
    public static string Row(string x, string z, string yaw, string gap) { int n = 0; var turn = Quaternion.Euler(0, F(yaw), 0); foreach (var h in V.Crew.All.GroupBy(h => h.Kind).Select(g => g.First())) { var p = new Vector3(F(x), 0, F(z)) + turn * Vector3.right * ((n++ - 1.5f) * F(gap)); p.y = Ground.At(p.x, p.z); h.Stand(p, F(yaw)); Call(h, "Rest", 1000f); Set(h, "wantYaw", F(yaw)); } return List(); }
    /// <summary>Everybody on parade, one row for each sort, looking at the camera.</summary>
    public static string Parade(string x, string z) { foreach (var g in V.Crew.All.GroupBy(h => h.Kind)) { int n = 0, all = g.Count(); foreach (var h in g) { var p = new Vector3(F(x) - (n++ - (all - 1) * .5f) * 1.5f, 0, F(z) + (int)g.Key * 1.7f); p.y = Ground.At(p.x, p.z); h.Stand(p, 180); Call(h, "Rest", 1000f); Set(h, "wantYaw", 180f); } } return "parade"; }
    static void Set(object o, string field, object value) { for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(field, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly); if (f != null) { f.SetValue(o, value); return; } } }
    /// <summary>Makes everybody cold: so many seconds of warmth left.</summary>
    public static void Tire(string seconds) { foreach (var h in V.Crew.All) h.Warm = F(seconds); }
    /// <summary>Puts the nth helper somewhere, as if it had walked there.</summary>
    public static string Place(int n, string x, string z) { var h = V.Crew.All[n]; var p = new Vector3(F(x), 0, F(z)); p.y = V.Ice.Top(p.x, p.z); h.Stand(p, 180); Call(h, "Rest", .1f); return h.Name + p; }
    public static string Nap(int n) { Call(V.Crew.All[n], "Nap"); return V.Crew.All[n].Name; }
    public static string Hug(int n) { V.Crew.Hug(V.Crew.All[n]); return V.Crew.All[n].Name; }
    public static void Cheer(string seconds) => V.Crew.Cheer(F(seconds));
    /// <summary>Puts Coalby at the side of the nth helper.</summary>
    public static string Visit(int n, string away, string yaw, string pitch, string arm) { var h = V.Crew.All[n]; var p = h.At + Quaternion.Euler(0, F(yaw), 0) * Vector3.back * F(away); p.y = V.FloorAt(p + Vector3.up); V.Hero.Put(p + Vector3.up * .1f, F(yaw)); V.Eye.Want = F(arm); V.Eye.Snap(V.Hero.Chest + Vector3.up * .5f, F(yaw), F(pitch)); return h.Name + h.At; }
    /// <summary>The squares of the path finder around a spot: # something stands there, otherwise the height in decimetres, with a star on ice; and the names of what stands close.</summary>
    public static string Map(string x, string z, int r) { var w = V.Crew.Way; var s = new StringBuilder(); var at = new Vector3(F(x), 0, F(z)); for (int k = r; k >= -r; k--) { s.Append($"{at.z + k * 1.5f,7:0.0} "); for (int i = -r; i <= r; i++) { var p = at + new Vector3(i * 1.5f, 0, k * 1.5f); p.y = V.Ice.Top(p.x, p.z); s.Append(w.Shut(p) ? "   # " : $"{w.Floor(p, 3) * 10,4:0}{(w.Icy(p) ? '*' : ' ')}"); } s.Append('\n'); } foreach (var c in Physics.OverlapSphere(new Vector3(at.x, Ground.At(at.x, at.z) + 1, at.z), 4, 1 << On.Props)) s.Append($"{c.name} {c.GetType().Name} {c.bounds.min:F1} {c.bounds.max:F1}\n"); return s.ToString(); }
    /// <summary>What Coalby could use right now, and the hugs so far.</summary>
    public static string Offer() => $"{V.Near?.GetType().Name ?? "nothing"}: {V.Near?.Ask() ?? "-"}, hugs {V.G.S.tally.hugs}, marks {V.Marks.Count}";
    /// <summary>The camera close to the nth helper: angle, height, distance.</summary>
    public static string Eye(int n, string angle, string up, string away, string fov) { var h = V.Crew.All[n]; var at = h.At + Vector3.up * .55f; var from = at + Quaternion.Euler(0, h.Doll.T.eulerAngles.y + F(angle), 0) * Vector3.forward * F(away) + Vector3.up * F(up); V.Eye.Borrowed = true; V.Eye.SceneAt = from; V.Eye.SceneLook = at; V.Eye.SceneFov = F(fov); V.Eye.T.SetPositionAndRotation(from, Quaternion.LookRotation(at - from)); V.Eye.Cam.fieldOfView = F(fov); return h.Name + " " + Get(h, "now"); }
    /// <summary>Chips or puffs on the ground around a spot.</summary>
    public static string Spill(string what, int pieces, int worth, string x, string z) { var b = System.Enum.Parse<Bit>(what); for (int i = 0; i < pieces; i++) { var o = Random.insideUnitCircle * 1.6f; V.Loose.Throw(b, new Vector3(F(x) + o.x, V.Ice.Top(F(x), F(z)) + 1.5f, F(z) + o.y), Vector3.up, worth, 0); } return "lying " + V.Loose.Lying(b); }
    /// <summary>How long a frame of the whole crew takes: runs so many extra frames and takes the mean, the slowest of every hundred and the worst, and how much memory they ask for.</summary>
    public static string Cost(int frames)
    {
        var w = new Stopwatch(); var all = new double[frames]; long bytes = 0; for (int i = 0; i < frames; i++) { long before = System.GC.GetAllocatedBytesForCurrentThread(); w.Restart(); V.Crew.Tick(1 / 60f); w.Stop(); bytes += System.GC.GetAllocatedBytesForCurrentThread() - before; all[i] = w.Elapsed.TotalMilliseconds; V.Ice.Tick(1 / 60f); V.Loose.Tick(1 / 60f); }
        System.Array.Sort(all); return $"{V.Crew.All.Count} helpers: {all.Average():0.000} ms, half are under {all[frames / 2]:0.000}, 99 of 100 under {all[frames * 99 / 100]:0.00}, worst {all[^1]:0.00} ms, {bytes / frames} bytes a frame";
    }
    /// <summary>Films a helper: so many pictures (film_0, film_1, ...), one every so many seconds, from a camera that goes along.</summary>
    public static string Film(int n, int pictures, string every, string angle, string up, string away, string fov) { int k = 0; float next = V.Clock, step = F(every); Time.captureDeltaTime = Mathf.Min(step, 1 / 40f); void Take() { if (!V || k >= pictures) { UnityEditor.EditorApplication.update -= Take; Time.captureDeltaTime = 0; return; } if (V.Clock < next) return; next += step; Eye(n, angle, up, away, fov); Dev.Shot("film_" + k++); } UnityEditor.EditorApplication.update += Take; return "filming " + V.Crew.All[n].Name; }
    /// <summary>Films a hug from the game's own camera.</summary>
    public static string FilmHug(int n, int pictures, string every) { int k = 0; float next = V.Clock, step = F(every); Time.captureDeltaTime = 1 / 40f; V.Crew.Hug(V.Crew.All[n]); void Take() { if (!V || k >= pictures) { UnityEditor.EditorApplication.update -= Take; Time.captureDeltaTime = 0; return; } if (V.Clock < next) return; next += step; Dev.Shot("film_" + k++); } UnityEditor.EditorApplication.update += Take; return "filming a hug with " + V.Crew.All[n].Name; }
    /// <summary>Films from where the camera is: so many pictures, one every so many seconds.</summary>
    public static void FilmHere(int pictures, string every) { int k = 0; float next = V.Clock, step = F(every); Time.captureDeltaTime = 1 / 40f; void Take() { if (!V || k >= pictures) { UnityEditor.EditorApplication.update -= Take; Time.captureDeltaTime = 0; return; } if (V.Clock < next) return; next += step; Dev.Shot("film_" + k++); } UnityEditor.EditorApplication.update += Take; }
    /// <summary>Nothing to find in the valley, so that the robot only works.</summary>
    public static void Bare() => V.Things.RemoveAll(t => t is Hamper or Keepsake or Neighbour);
    static readonly System.Collections.Generic.Dictionary<string, int> busy = new(); static bool watching;
    static readonly System.Collections.Generic.Dictionary<Helper, (Vector3 at, string now)> last = new(); static readonly System.Collections.Generic.List<string> jumps = new();
    static void Watch() { if (!V || !V.Playing) return; foreach (var h in V.Crew.All) { var now = Get(h, "now").ToString(); var k = h.Kind + " " + now; busy.TryGetValue(k, out int n); busy[k] = n + 1; if (last.TryGetValue(h, out var w) && now is not ("Hug" or "Arrive") && (h.At - w.at).Flat().magnitude > 1.4f) jumps.Add($"{(h.At.y - w.at.y > 3 ? "home" : "stuck")}: {h.Kind} {h.Nr} {w.now} from {w.at:F1} to {h.At:F1}"); last[h] = (h.At, now); } }
    /// <summary>Who went up in a puff of steam because it was stuck, and where.</summary>
    public static string Puffs() => $"{jumps.Count} jumps, {jumps.Count(j => j.StartsWith("stuck"))} of them because they were stuck\n" + string.Join("\n", jumps.Skip(System.Math.Max(0, jumps.Count - 25)));
    /// <summary>What each sort has spent its time with since Begin.</summary>
    public static string Busy() => string.Join("\n", busy.GroupBy(b => b.Key.Split(' ')[0]).Select(g => g.Key + ": " + string.Join(", ", g.OrderByDescending(b => b.Value).Select(b => b.Key.Split(' ')[1] + " " + (100 * b.Value / g.Sum(c => c.Value)) + " %"))));
    static double t0; static long fed, boiled; static readonly int[] blocks = new int[2], chips = new int[2]; static Valley counted;
    /// <summary>Starts counting what toast breaks, what Coalby breaks, and how much gets home.</summary>
    public static string Begin() { t0 = V.Clock; fed = V.G.S.stalkFed; boiled = V.G.S.tally.puffs; System.Array.Clear(blocks, 0, 2); System.Array.Clear(chips, 0, 2); busy.Clear(); last.Clear(); jumps.Clear(); if (!watching) { watching = true; UnityEditor.EditorApplication.update += Watch; } if (counted != V) { counted = V; V.Ice.Broken += (i, cause, _) => { int who = cause == Cause.Toast ? 0 : 1; blocks[who]++; chips[who] += IceField.Worth[V.Ice.Kind[i]]; }; } return "counting"; }
    /// <summary>Per minute since Begin: toast against everything else.</summary>
    public static string Count() { double m = System.Math.Max(.01, (V.Clock - t0) / 60); int naps = V.Crew.All.Count(h => h.Asleep); return $"{m:0.00} min: toast {blocks[0] / m:0} blocks {chips[0] / m:0} chips a minute, the rest {blocks[1] / m:0} blocks {chips[1] / m:0} chips, stalk fed {(V.G.S.stalkFed - fed) / m:0.0}, puffs {(V.G.S.tally.puffs - boiled) / m:0}, napping {naps}/{V.Crew.All.Count}, lying {V.Loose.Lying(Bit.Chip)}, kettle {V.G.S.kettleQueue}, thaw {V.Thaw:0.000}"; }
}
