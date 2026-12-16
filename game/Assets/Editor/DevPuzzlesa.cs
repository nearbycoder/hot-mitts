using System;
using System.Globalization;
using System.Reflection;
using HotMitts;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>Plays the first four puzzles by itself, quickly or so that one can watch. tools/editor.sh call DevPuzzlesa.Something</summary>
public static class DevPuzzlesa
{
    static Table T => App.Me.Ui.Table; static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture); static Puzzle now; static bool auto;
    static FieldInfo Field(string name) => typeof(Table).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance); static MethodInfo Method(string name) => typeof(Table).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance);
    static readonly FieldInfo won = Field("won"), puzzle = Field("puzzle"); static readonly MethodInfo begin = Method("Begin"), shut = Method("Shut"); static bool Won => (bool)won.GetValue(T);

    /// <summary>Opens a puzzle of a kind with any seed.</summary>
    public static string Open(int kind, int hard, int seed) { T.Robot = null; auto = false; wait = 0; slips = seed % 3 == 0 ? 0 : 30; begin.Invoke(T, new object[] { kind, hard, seed, seed % 16 }); now = (Puzzle)puzzle.GetValue(T); return "ok"; }
    /// <summary>The real thing: asks neighbour i for help, as if E had been pressed in front of them.</summary>
    public static string Meet(int i) { T.Robot = null; auto = false; wait = 0; Valley.Now.Finds.Neighbours[i].Use(); now = (Puzzle)puzzle.GetValue(T); return $"{now.Name} for {Neighbour.All[i].name}"; }
    public static string Freed(int i) => $"{Neighbour.All[i].name} free: {Valley.Now.Finds.Neighbours[i].Free}, table open: {T.Open}";
    /// <summary>The button: 1 down, 0 up, -1 back to real input.</summary>
    public static void Hold(int on) { auto = false; T.Robot = on < 0 ? null : (on > 0, default); }
    /// <summary>One step of the arrow keys.</summary>
    public static void Step(int x, int y) { auto = false; int frame = Time.frameCount; T.Robot = (false, new Vector2Int(x, y)); void After() { if (Time.frameCount <= frame) return; T.Robot = (false, default); EditorApplication.update -= After; } EditorApplication.update += After; }
    /// <summary>What the open puzzle is waiting for.</summary>
    public static string Ask() => now switch { BirdsOnAWire b => $"want {b.Want} chosen {b.Chosen} at {b.Count}", PipeDream d => $"wrong {d.Wrong} at {(d.Wrong >= 0 ? d.Point(d.Wrong) : default)} cursor {d.Cursor}", ThinIce i => $"right {i.Right} left {i.Left}", Simmer m => $"off {m.Off:0.00} full {m.Full:0.00}", _ => "nothing open" } + $" open {T.Open} won {Won}";
    /// <summary>A touch screen, a gamepad or the keyboard is in the hands: Touch, Pad or Keys.</summary>
    public static void Hands(string kind) => Controls.Now = Enum.Parse<Controls.Kind>(kind);
    public static void Calm(int on) => App.Me.Ui.LessMotion = on != 0;
    /// <summary>A real key through the input system: Digit1, Space, LeftArrow. It goes down and up again.</summary>
    public static string Type(string key) { T.Robot = null; var set = UnityEngine.InputSystem.InputSystem.settings; set.backgroundBehavior = UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus; set.editorInputBehaviorInPlayMode = UnityEngine.InputSystem.InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView; var board = UnityEngine.InputSystem.Keyboard.current ?? UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Keyboard>(); var which = Enum.Parse<UnityEngine.InputSystem.Key>(key); UnityEngine.InputSystem.InputSystem.QueueStateEvent(board, new UnityEngine.InputSystem.LowLevel.KeyboardState(which)); int frame = Time.frameCount; void Up() { if (Time.frameCount < frame + 3) return; UnityEngine.InputSystem.InputSystem.QueueStateEvent(board, new UnityEngine.InputSystem.LowLevel.KeyboardState()); EditorApplication.update -= Up; } EditorApplication.update += Up; return "ok"; }
    /// <summary>A real click at a point of the stage, through the panel.</summary>
    public static string Tap(string x, string y) { T.Robot = null; Send(EventType.MouseDown, F(x), F(y)); EditorApplication.delayCall += () => EditorApplication.delayCall += () => Send(EventType.MouseUp, F(x), F(y)); return "ok"; }
    /// <summary>Clicks n pipes one after the other and counts how far each has really turned: every click must count once.</summary>
    public static string Clicks(int n) { if (now is not PipeDream d) return "open Pipe Dream first"; T.Robot = null; string log = ""; var turn = (int[])typeof(PipeDream).GetField("turn", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(d); for (int k = 0; k < n; k++) { int c = k * 4 % turn.Length, before = turn[c]; var at = d.Point(c); Send(EventType.MouseDown, at.x, at.y); T.Tick(.016f); T.Tick(.016f); Send(EventType.MouseUp, at.x, at.y); T.Tick(.016f); log += $"{(turn[c] - before + 4) % 4} "; } return "quarters per click: " + log; }
    /// <summary>Draws over the tiles of Thin Ice with the pointer, the whole right way in one go.</summary>
    public static string Trace() { if (now is not ThinIce t) return "open Thin Ice first"; T.Robot = null; var type = typeof(ThinIce); Vector2 Middle(int i) => (Vector2)type.GetMethod("Middle", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(t, new object[] { i }); int Solve() => (int)type.GetMethod("Solve", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(t, null); int Here() => (int)type.GetProperty("Here", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(t); var at = Middle(Here()); Send(EventType.MouseDown, at.x, at.y); int steps = 0; while (t.Left > 0 && steps++ < 60) { int n = Solve(); if (n < 0) return $"lost with {t.Left} left"; var to = Middle(n); var a = at; for (int k = 1; k <= 4; k++) { var q = Vector2.Lerp(a, to, k / 4f); Send(EventType.MouseMove, q.x, q.y); } at = to; for (int k = 0; k < 10; k++) T.Tick(.02f); } Send(EventType.MouseUp, at.x, at.y); T.Tick(.016f); return $"left {t.Left} after {steps} tiles, won {Won}"; }
    /// <summary>The shapes of Thin Ice for some seeds, as text. The number is how often one can go wrong on the right way.</summary>
    public static string Shapes(int hard, int from, int n) { string all = ""; for (int seed = from; seed < from + n; seed++) { Open(3, hard, seed); var tiles = (System.Collections.Generic.List<Vector2Int>)typeof(ThinIce).GetField("tiles", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(now); int forks = 0; for (int i = 0; i < tiles.Count - 1; i++) { int ways = 0; for (int j = i + 1; j < tiles.Count; j++) if ((tiles[j] - tiles[i]).sqrMagnitude == 1) ways++; if (ways > 1) forks++; } all += $"seed {seed} tiles {tiles.Count} forks {forks}\n"; for (int y = 0; y < 4; y++) { for (int x = 0; x < 7; x++) all += tiles.Contains(new Vector2Int(x, y)) ? tiles[0] == new Vector2Int(x, y) ? "S" : "#" : "."; all += "\n"; } } return all; }
    /// <summary>Plays for so many seconds and says what the open puzzle costs: garbage per frame, and the time the interface takes.</summary>
    public static string Cost() { if (gc.Valid) { string r = $"garbage {Mean(gc):0} bytes a frame, interface {Mean(ui) / 1e6:0.00} ms, frames {gc.Count}"; gc.Dispose(); ui.Dispose(); return r; } gc = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Memory, "GC Allocated In Frame", 240); ui = Unity.Profiling.ProfilerRecorder.StartNew(new Unity.Profiling.ProfilerCategory("UI Toolkit"), "UpdateAllPanels", 240); return "measuring, call again"; }
    static Unity.Profiling.ProfilerRecorder gc, ui; static double Mean(Unity.Profiling.ProfilerRecorder r) { double sum = 0; for (int i = 0; i < r.Count; i++) sum += r.GetSample(i).Value; return r.Count == 0 ? -1 : sum / r.Count; }
    /// <summary>What every drawing method of the open puzzle and Live cost for one call: garbage in bytes, and the best time in microseconds.</summary>
    public static string Garbage()
    {
        string all = ""; const BindingFlags any = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly; using var pen = new Painter2D();
        void Weigh(string name, Action run) { run(); pen.Clear(); long a = GC.GetTotalMemory(false); double best = 1e9; var watch = new System.Diagnostics.Stopwatch(); for (int i = 0; i < 40; i++) { watch.Restart(); run(); best = Math.Min(best, watch.Elapsed.TotalMilliseconds * 1000); pen.Clear(); } all += $"{name,-14} {(GC.GetTotalMemory(false) - a) / 40,6} B {best,6:0} us\n"; }
        foreach (var m in now.GetType().GetMethods(any)) { var q = m.GetParameters(); if (q.Length == 1 && q[0].ParameterType == typeof(Painter2D)) { var draw = (Action<Painter2D>)Delegate.CreateDelegate(typeof(Action<Painter2D>), m.IsStatic ? null : now, m); Weigh(m.Name, () => draw(pen)); } else if (q.Length == 2 && q[0].ParameterType == typeof(Painter2D) && q[1].ParameterType == typeof(int)) { var draw = (Action<Painter2D, int>)Delegate.CreateDelegate(typeof(Action<Painter2D, int>), m.IsStatic ? null : now, m); Weigh(m.Name, () => draw(pen, 0)); } }
        var live = (Action<float>)Delegate.CreateDelegate(typeof(Action<float>), now, now.GetType().GetMethod("Live", any)); Weigh("Live", () => live(.016f)); return all;
    }
    /// <summary>Two tiles ahead, then the arrow back with a shaky hand: exactly one step back, and no swipe.</summary>
    public static string Shaky() { if (now is not ThinIce t) return "open Thin Ice first"; void Frames(int n) { for (int k = 0; k < n; k++) T.Tick(.02f); } T.Robot = (false, default); Frames(2); for (int k = 0; k < 2; k++) { T.Robot = (false, t.Right); Frames(1); T.Robot = (false, default); Frames(12); } int before = t.Left; T.Robot = null; Send(EventType.MouseDown, 57, 415); Frames(1); for (int k = 0; k < 8; k++) { Send(EventType.MouseMove, 57 + k * 4, 415 - k * 2); Frames(1); } Send(EventType.MouseUp, 60, 410); Frames(20); return $"left {before}, then {t.Left}"; }
    static void Send(EventType type, float x, float y) { if (now?.panel == null) return; var at = now.LocalToWorld(new Vector2(x, y)); var e = new Event { type = type, mousePosition = at, delta = new Vector2(5, 5), button = 0, clickCount = 1 }; var to = now.panel.Pick(at) ?? now; if (type == EventType.MouseDown) { using var d = PointerDownEvent.GetPooled(e); d.target = to; now.panel.visualTree.SendEvent(d); } else if (type == EventType.MouseUp) { using var u = PointerUpEvent.GetPooled(e); u.target = to; now.panel.visualTree.SendEvent(u); } else { using var m = PointerMoveEvent.GetPooled(e); m.target = to; now.panel.visualTree.SendEvent(m); } }

    /// <summary>The robot plays the open puzzle at normal speed.</summary>
    public static void Auto() { auto = true; EditorApplication.update -= Follow; EditorApplication.update += Follow; }
    /// <summary>Lets the robot play to the end and takes a picture so many seconds after the win.</summary>
    public static void Finish(string name, string after) { Auto(); float at = -1; void Wait() { if (at < 0 && Won) at = Time.unscaledTime + F(after); if (at < 0 || Time.unscaledTime < at) { if (Application.isPlaying && T.Open) return; } else Dev.Shot(name); EditorApplication.update -= Wait; } EditorApplication.update += Wait; }
    static void Follow() { if (!auto || !Application.isPlaying || now == null || !T.Open) { EditorApplication.update -= Follow; if (Application.isPlaying) T.Robot = null; return; } T.Robot = Think(now, Time.unscaledDeltaTime); }

    /// <summary>Solves n seeds as fast as the computer can and says how long a person with these reactions would have needed.</summary>
    public static string Run(int kind, int hard, int n)
    {
        float all = 0, worst = 0, best = 999; int stuck = 0; string which = "", name = ""; const float dt = 1 / 60f;
        for (int seed = 1; seed <= n; seed++) { Open(kind, hard, seed); name = now.Name; float t = 0; while (!Won && t < 180) { T.Robot = Think(now, dt); T.Tick(dt); t += dt; } if (!Won) { stuck++; which += " " + seed; } all += t; worst = Mathf.Max(worst, t); best = Mathf.Min(best, t); shut.Invoke(T, null); }
        T.Robot = null; return $"{name} hard={hard}: solved {n - stuck}/{n}, seconds {best:0.0} to {worst:0.0}, mean {all / n:0.0}{(stuck > 0 ? ", stuck:" + which : "")}";
    }

    // what a calm person would do now; wait is the time until the next key, slips the mistakes still to be made
    static float wait; static int slips; static readonly System.Random dice = new System.Random(4); static (bool, Vector2Int) Nothing => (false, default);
    static (bool, Vector2Int) Think(Puzzle p, float dt)
    {
        wait -= dt; if (p is Simmer s) return (wait < -.3f && s.Off + s.Speed * .22f < 0, default); if (wait > 0) return Nothing; wait = .17f;
        if (p is PipeDream d) { int w = d.Wrong; if (w < 0) return Nothing; var go = d.Cell(w) - d.Cursor; return go == default ? (true, default) : (false, go.x != 0 ? new Vector2Int(Math.Sign(go.x), 0) : new Vector2Int(0, -Math.Sign(go.y))); }
        if (p is BirdsOnAWire b) { if (b.Want < 0) return Nothing; wait = .3f; if (slips-- == 4) return (true, default); return b.Want == b.Chosen ? (true, default) : (false, new Vector2Int(Math.Sign(b.Want - b.Chosen), 0)); }
        if (p is ThinIce i) { if (i.Sliding) return Nothing; for (int k = 0; k < 3 && slips > 0; k++, slips--) { var any = new[] { Vector2Int.up, Vector2Int.left, Vector2Int.down, Vector2Int.right }[dice.Next(4)]; if (i.Can(any)) return (false, any); } var go = i.Right; return go == default ? (true, default) : (false, go); }
        return Nothing;
    }
}
