using System;
using System.Globalization;
using System.Reflection;
using HotMitts;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>Plays and tests the puzzles of PuzzlesB: opens one with a chosen seed, clicks on the stage, and robots that solve them.</summary>
public static class DevPuzzlesb
{
    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    static Table Table => Valley.Now.UI.Table; static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
    static object Read(object o, string field) { for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(field, Any); if (f != null) return f.GetValue(o); } throw new Exception("no field " + field); }
    static void Set(object o, string field, object value) => o.GetType().GetField(field, Any).SetValue(o, value);

    /// <summary>Opens a puzzle for a certain neighbour with a certain seed.</summary>
    public static string Open(int kind, int hard, int seed, int guest) { Set(Table, "who", null); typeof(Table).GetMethod("Begin", Any).Invoke(Table, new object[] { kind, hard, seed, guest }); return "ok"; }
    public static void Share(string k) => Table.Progress(F(k));
    public static void Solved() => Table.Won();
    public static void Calm(int on) => Valley.Now.UI.LessMotion = on != 0;

    /// <summary>Presses (1), moves (2) or lets go of (0) the pointer at a point of the stage, as a mouse would.</summary>
    public static string Pointer(string x, string y, int what)
    {
        var stage = (VisualElement)Read(Table, "stage"); var at = stage.LocalToWorld(new Vector2(F(x), F(y))); var e = new Event { type = what == 1 ? EventType.MouseDown : what == 2 ? EventType.MouseDrag : EventType.MouseUp, mousePosition = at, button = 0, clickCount = 1 }; var root = stage.panel.visualTree; var hit = stage.panel.Pick(at) ?? root;
        using (EventBase ev = what == 1 ? PointerDownEvent.GetPooled(e) : what == 2 ? PointerMoveEvent.GetPooled(e) : PointerUpEvent.GetPooled(e)) { ev.target = hit; hit.SendEvent(ev); } return hit.GetType().Name;
    }
    public static string Click(string x, string y) { Pointer(x, y, 1); return Pointer(x, y, 0); }
    public static string Step(int x, int y) { Table.Robot = (false, new Vector2Int(x, y)); Next(() => Table.Robot = (false, Vector2Int.zero)); return "ok"; }
    public static string Hold(int on) { Table.Robot = (on != 0, Vector2Int.zero); return "ok"; }
    static void Next(Action then) { int f = Time.frameCount; void Wait() { if (Time.frameCount <= f) return; UnityEditor.EditorApplication.update -= Wait; then(); } UnityEditor.EditorApplication.update += Wait; }

    // ---- robots -----------------------------------------------------------------------------------------

    static T Get<T>(object o, string field) => (T)Read(o, field);
    static System.Random dice = new System.Random(1);
    static float Slip(float sigma) => sigma * Mathf.Sqrt(-2 * Mathf.Log(1 - (float)dice.NextDouble())) * Mathf.Cos(6.2832f * (float)dice.NextDouble());

    /// <summary>Plays so many seeds of a puzzle as fast as it can, sixty steps a second, and tells how it went. sloppy: 0 a careful player, 1 somebody who presses anything.</summary>
    public static string Solve(int kind, int hard, int seeds, int sloppy)
    {
        var times = new System.Collections.Generic.List<float>(); int stuck = 0; float extra = 0; string bad = ""; var table = Table; table.Robot = null; const float dt = 1 / 60f; dice = new System.Random(kind * 10 + hard);
        for (int seed = 0; seed < seeds; seed++)
        {
            Puzzle p = kind switch { 4 => new MittenPairs(), 5 => new Slide(), 6 => new WhistleStop(), _ => new LogStack() }; Set(table, "won", false); table.Held = table.Pressed = table.Released = table.KeyPressed = table.Finger = false; table.Step = Vector2Int.zero; p.Lay(table, hard, seed * 31 + 7); Bot bot = kind switch { 4 => new MittenBot(p, sloppy), 5 => new SlideBot(p, sloppy), 6 => new WhistleBot(p, sloppy), _ => new LogBot(p, sloppy) }; float t = 0; bool was = false;
            while (!Get<bool>(table, "won") && t < 600) { t += dt; table.Step = Vector2Int.zero; bool hold = bot.Play(dt, ref table.Step); table.Pressed = table.KeyPressed = hold && !was; table.Released = !hold && was; table.Held = hold; was = hold; p.Tick(dt); }
            if (t >= 600) { stuck++; bad += " " + (seed * 31 + 7); } else times.Add(t); extra += bot.Count;
        }
        Set(table, "won", false); table.Held = table.Pressed = false; ((VisualElement)Read(table, "ribbon")).style.display = DisplayStyle.None; times.Sort(); return $"kind {kind} hard {hard} {(sloppy > 0 ? "sloppy " : "careful")}: {times.Count}/{seeds} solved, stuck {stuck}{bad}; seconds min {times[0]:0} middle {times[times.Count / 2]:0} 90% {times[times.Count * 9 / 10]:0} max {times[times.Count - 1]:0}; {extra / seeds:0.0} moves or tries each";
    }
    /// <summary>All eight, fifty seeds each.</summary>
    public static string SolveAll(int sloppy) { var s = ""; for (int k = 4; k < 8; k++) for (int h = 0; h < 2; h++) s += Solve(k, h, 50, sloppy) + "\n"; return s; }

    /// <summary>Lets a robot play the puzzle that is open, at normal speed, to look at.</summary>
    public static string Auto(int sloppy)
    {
        var table = Table; var p = Read(table, "puzzle"); if (p == null) return "nothing open"; Bot bot = p switch { MittenPairs => new MittenBot(p, sloppy), Slide => new SlideBot(p, sloppy), WhistleStop => new WhistleBot(p, sloppy), LogStack => new LogBot(p, sloppy), _ => null }; if (bot == null) return "not one of mine"; int frame = Time.frameCount;
        void Go() { if (!table.Open || Read(table, "puzzle") != p) { table.Robot = null; UnityEditor.EditorApplication.update -= Go; return; } if (Time.frameCount == frame) return; frame = Time.frameCount; var step = Vector2Int.zero; bool hold = bot.Play(Mathf.Min(Time.unscaledDeltaTime, .05f), ref step); table.Robot = (hold, step); } UnityEditor.EditorApplication.update += Go; return "ok";
    }

    /// <summary>Takes a picture as soon as a number of the open puzzle gets above something.</summary>
    public static string When(string field, string above, string shot)
    {
        var p = Read(Table, "puzzle"); float limit = F(above); void Look() { if (Read(Table, "puzzle") != p) { UnityEditor.EditorApplication.update -= Look; return; } if (Convert.ToSingle(Read(p, field)) <= limit) return; UnityEditor.EditorApplication.update -= Look; Dev.Shot(shot); } UnityEditor.EditorApplication.update += Look; return "ok";
    }

    /// <summary>Sets a number of the open puzzle, to get to a rare moment quickly.</summary>
    public static string Force(string field, string value) { var p = Read(Table, "puzzle"); var f = p.GetType().GetField(field, Any); f.SetValue(p, Convert.ChangeType(value, f.FieldType, CultureInfo.InvariantCulture)); return "ok"; }

    /// <summary>Keys, Pad or Touch: what the rule talks about.</summary>
    public static void Hands(string kind) => Controls.Now = Enum.Parse<Controls.Kind>(kind);
    public static string Call(string method) { var p = Read(Table, "puzzle"); p.GetType().GetMethod(method, Any).Invoke(p, null); return "ok"; }

    public static string Peek(string field) => field + " = " + Read(Read(Table, "puzzle") ?? Table, field);

    /// <summary>What a frame of the open puzzle costs: time and garbage, without drawing.</summary>
    public static string Cost() { var p = (Puzzle)Read(Table, "puzzle"); for (int i = 0; i < 60; i++) p.Tick(1 / 60f); long g = GC.GetAllocatedBytesForCurrentThread(); var w = System.Diagnostics.Stopwatch.StartNew(); for (int i = 0; i < 600; i++) p.Tick(1 / 60f); return $"{p.Name}: {w.Elapsed.TotalMilliseconds / 600:0.000} ms, {(GC.GetAllocatedBytesForCurrentThread() - g) / 600} bytes a frame"; }

    /// <summary>Invents 200 trays of each hardness: how long that takes and how many pushes they need.</summary>
    public static string Trays()
    {
        var o = ""; for (int hard = 0; hard < 2; hard++) { var moves = new System.Collections.Generic.SortedDictionary<int, int>(); double worst = 0, all = 0; for (int seed = 0; seed < 200; seed++) { var p = new Slide(); var w = System.Diagnostics.Stopwatch.StartNew(); p.Lay(Table, hard, seed); double ms = w.Elapsed.TotalMilliseconds; worst = Math.Max(worst, ms); all += ms; int f = Get<int[]>(p, "far")[Get<int>(p, "start")]; moves[f] = moves.TryGetValue(f, out int n) ? n + 1 : 1; } o += $"hard {hard}: {all / 200:0.0} ms, worst {worst:0} ms; pushes"; foreach (var m in moves) o += $" {m.Key}:{m.Value}"; o += "\n"; } return o;
    }

    /// <summary>Walks up to a neighbour and helps them, as the game would.</summary>
    public static string Meet(int index) { var v = Valley.Now; var n = v.Finds.Neighbours[index]; v.Ice.ClearHeap(0); v.Hero.Put(n.At + new Vector3(0, .3f, -2.4f), 0); v.Eye.Snap(v.Hero.Chest, 0); v.UI.OpenPuzzle(n); return n.P.Go.name; }
    public static string Free(int index) => $"free {Valley.Now.Finds.Neighbours[index].Free}, open {Table.Open}, spools {Valley.Now.G.S.spools}";

    abstract class Bot { public int Count; protected float Wait = .6f; protected bool Down; public abstract bool Play(float dt, ref Vector2Int step); }

    /// <summary>Remembers what it has turned over itself, and nothing from the peek.</summary>
    class MittenBot : Bot
    {
        readonly object p; readonly System.Collections.IList all; readonly int sloppy, cols; readonly int[] known; int goal = -1; public MittenBot(object p, int sloppy) { this.p = p; this.sloppy = sloppy; all = (System.Collections.IList)Read(p, "all"); cols = Get<int>(p, "cols"); known = new int[all.Count]; Array.Fill(known, -1); }
        public override bool Play(float dt, ref Vector2Int step)
        {
            int a = Get<int>(p, "a"), b = Get<int>(p, "b"), at = Get<int>(p, "at"); if (a >= 0) known[a] = Get<int>(all[a], "Kind"); if (b >= 0) known[b] = Get<int>(all[b], "Kind"); Wait -= dt; if (Down) { Down = false; goal = -1; Wait = .45f; return false; } if (Wait > 0 || Get<float>(p, "gust") > 0 || b >= 0) return false;
            if (goal < 0) { for (int i = 0; i < all.Count && goal < 0; i++) if (!Done(i) && i != a && known[i] >= 0) { if (a >= 0 && known[i] == known[a]) goal = i; else if (a < 0) for (int k = 0; k < i; k++) if (!Done(k) && known[k] == known[i]) goal = i; } if (sloppy > 0) goal = -1; for (int n = 0; n < 400 && goal < 0; n++) { int i = dice.Next(all.Count); if (!Done(i) && i != a && (known[i] < 0 || n > 200 || sloppy > 0)) goal = i; } }
            if (at != goal) { step = at / cols != goal / cols ? new Vector2Int(0, at / cols == 0 ? -1 : 1) : new Vector2Int(goal % cols > at % cols ? 1 : -1, 0); Wait = .14f; return false; } Down = true; Count++; return true;
        }
        bool Done(int i) => Get<float>(all[i], "Dance") >= 0;
    }
    class SlideBot : Bot
    {
        readonly object p; readonly int sloppy; public SlideBot(object p, int sloppy) { this.p = p; this.sloppy = sloppy; }
        public override bool Play(float dt, ref Vector2Int step)
        {
            Wait -= dt; if (Wait > 0 || Get<bool>(p, "sliding") || Get<float>(p, "melt") >= 0) return false; Wait = .5f; var ways = Get<Vector2Int[]>(p, "Ways"); var run = p.GetType().GetMethod("Run", Any); var far = Get<int[]>(p, "far"); int at = Get<int>(p, "at"), best = dice.Next(4); if (sloppy == 0) for (int w = 0; w < 4; w++) { int d = (int)run.Invoke(p, new object[] { at, w }); if (d != at && far[d] >= 0 && far[d] < far[at]) best = w; } step = ways[best]; Count++; return false;
        }
    }
    /// <summary>Lets go when the puff is in the middle of the band, give or take a twentieth of a second.</summary>
    class WhistleBot : Bot
    {
        readonly object p; readonly int sloppy; float slip; readonly PropertyInfo middle = typeof(WhistleStop).GetProperty("Middle", Any); public WhistleBot(object p, int sloppy) { this.p = p; this.sloppy = sloppy; }
        public override bool Play(float dt, ref Vector2Int step)
        {
            Wait -= dt; if (Wait > 0) return false; if (!Down) { Down = true; Count++; slip = sloppy > 0 ? Mathf.Lerp(-1.6f, 1, (float)dice.NextDouble()) : Slip(.05f); return true; } if (Get<float>(p, "cool") > .3f) { Down = false; Wait = .5f; return false; }
            float level = Get<float>(p, "level"), speed = Get<float>(p, "speed"); if (level < (float)middle.GetValue(p) + slip * speed || level < .12f) return true; Down = false; Wait = .9f; return false;
        }
    }
    /// <summary>Presses when the log is over the pile, give or take.</summary>
    class LogBot : Bot
    {
        readonly object p; readonly int sloppy; float before, aim, due = -1; public LogBot(object p, int sloppy) { this.p = p; this.sloppy = sloppy; Aim(); } void Aim() => aim = Slip(1);
        public override bool Play(float dt, ref Vector2Int step)
        {
            Wait -= dt; if (Down) { Down = false; Wait = .5f; Aim(); return false; } var now = Read(p, "now"); if (now == null || Read(now, "State").ToString() != "Swings" || Get<float>(p, "come") > .1f || Get<float>(p, "pat") >= 0 || Wait > 0) { before = float.NaN; due = -1; return false; }
            float x = Get<float>(now, "X"), goal = ((ValueTuple<float, float>)typeof(LogStack).GetProperty("Under", Any).GetValue(p)).Item1; if (due >= 0) { due -= dt; if (due > 0) return false; due = -1; Down = true; Count++; return true; } bool sure = sloppy > 0 ? dice.NextDouble() < dt * 1.2 : !float.IsNaN(before) && (before - goal) * (x - goal) <= 0; before = x; if (sure) due = sloppy > 0 ? .001f : Mathf.Max(.001f, .05f + aim * .05f); return false;
        }
    }
}
