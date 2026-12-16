using System;
using System.Globalization;
using System.Linq;
using HotMitts;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

/// <summary>Jumps to the scenes and goals of the story, to look at them. Called through tools/editor.sh call DevStory.Something.</summary>
public static class DevStory
{
    static Valley V => Valley.Now; static Save S => V.G.S; static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);

    /// <summary>The goal on the display, and what else the story knows.</summary>
    public static string Goal() => $"step {S.step} [{V.Guide.GoalIcon}] {V.Guide.Goal} | part {V.Guide.GoalPart:0.00} at {V.Guide.GoalAt?.ToString() ?? "-"} | turn {V.Guide.GoalTurn} acting {V.Guide.Acting} thaw {V.Ice.Whole:0.0000} finished {S.finished} signals {S.signals} size {S.size}" + (V.Night.On ? $" | {V.Night.Title} left {V.Night.Left:0} of {V.Night.Length:0} wants {V.Night.Need} {V.Night.Wants} fed {V.Night.Fed} dark {V.Night.Dark:0.00}" : "");
    public static string Step(int n) { Skip(); S.step = n; return Goal(); }
    /// <summary>Leaves the scene that is running.</summary>
    public static string Skip() { if (V.Guide.Acting) V.Guide.Finale.Leave(); else V.Guide.Tick(0); if (V.Guide.Acting) V.Guide.Finale.Leave(); return Goal(); }

    /// <summary>Lets the stalk grow and puts Coalby on its top.</summary>
    public static string Top(int fed) { S.stalkFed = Mathf.Max(S.stalkFed, fed); for (float was = -1; V.Village.Stalk.Height - was > .0001f;) { was = V.Village.Stalk.Height; for (int i = 0; i < 40; i++) V.Village.Stalk.Grow(.05f); } Physics.SyncTransforms(); V.Hero.Put(V.Village.Stalk.TopAt + Vector3.up * .3f, 0); V.Eye.Snap(V.Hero.Chest, 0, 8); return V.Village.Stalk.TopAt.ToString(); }

    /// <summary>Opens the valley's heart a little, climbs, and toots at the Sun: n = 0 or 1.</summary>
    public static string SignalNow(int n) { Skip(); S.signals = n; S.size = n == 0 ? 3 : 6; V.Wild.Awake = Finale.Asleep(n); Dev.Near(n == 0 ? "0.12" : "0.5"); Dev.Warm(); Top(n == 0 ? 120 : 300); V.Guide.Signal(); return Goal(); }
    /// <summary>Wakes so many neighbours.</summary>
    public static string Wake(int n) { foreach (var q in V.Finds.Neighbours) if (!q.Free && n-- > 0) q.Thaw(); return Goal(); }
    /// <summary>All the ice goes at once.</summary>
    public static string Gone() { for (int h = 0; h < Plan.Heaps.Count; h++) V.Ice.ClearHeap(h); V.Thaw = V.ThawShown = 1; Dev.Warm(); return Goal(); }
    /// <summary>Straight to the morning.</summary>
    public static string EndNow() { Skip(); Gone(); Top(330); V.Guide.Finale.Wake(S.mode != Mode.LongNight); return Goal(); }
    /// <summary>The next part of the scene: from the morning to the party.</summary>
    public static string Next() { V.Guide.Finale.Leave(); return Goal(); }
    public static string Begin() { V.Guide.Finale.Begin(); return Goal(); }
    public static string Lost(int froze) { Skip(); V.Guide.Finale.Lost(froze != 0); return Goal(); }
    /// <summary>The Long Night: night n (from 1) with so many seconds left, and enough in the purse if rich.</summary>
    public static string NightNow(int n, string left, int rich) { Skip(); S.night = n - 1; V.Night.Jump(F(left)); if (rich != 0) Dev.Give(400, 20, 8); return Goal(); }
    public static string Feed() { V.Night.Feed(); return Goal(); }
    public static string Cold() { V.Hero.Warmth = .01f; return Goal(); }

    /// <summary>Writes every new goal to build/goals.txt, with the minute of the game.</summary>
    public static string Watch() { var w = new GameObject("watch").AddComponent<Watcher>(); w.File = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "../../build/goals.txt")); System.IO.File.WriteAllText(w.File, ""); return w.File; }
    class Watcher : MonoBehaviour { public string File; int turn = -1, tips; string goal; float since; void Update() { if (!V || !V.Ready || !V.Guide) return; var g = V.Guide; if (S.tips != tips) { System.IO.File.AppendAllText(File, $"{S.seconds / 60:0.0}      tip {S.tips ^ tips:x}\n"); tips = S.tips; } if (g.GoalTurn == turn && g.Goal == goal) return; System.IO.File.AppendAllText(File, $"{S.seconds / 60:0.0} (+{S.seconds - since:0}s) thaw {V.Ice.Whole:0.000} size {S.size} {(g.GoalTurn == turn ? "  ~" : "")} [{g.GoalIcon}/{g.GoalMark}] {g.Goal}\n"); since = (float)S.seconds; turn = g.GoalTurn; goal = g.Goal; } }
    /// <summary>Holds one key of a keyboard that is not there; None lets go.</summary>
    public static string Key(string key) { InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView; var k = Keyboard.current ?? InputSystem.AddDevice<Keyboard>(); var what = Enum.Parse<Key>(key); InputSystem.QueueStateEvent(k, what == UnityEngine.InputSystem.Key.None ? new KeyboardState() : new KeyboardState(what)); return "ok"; }
    /// <summary>Presses the button with this text (spaces as _).</summary>
    public static string Tap(string text) { text = text.Replace('_', ' '); var p = V.UI.Root.Query<Press>().ToList().LastOrDefault(b => b.Query<Label>().ToList().Any(l => l.text.Contains(text)) && b.worldBound.width > 0); if (p == null) return "no such button"; p.Go(); return "ok"; }
    /// <summary>A finger on whatever lies at this place (shares of the screen from the top left), as the interface would feel it.</summary>
    public static string Poke(string x, string y)
    {
        var r = V.UI.Root; Vector2 at = new(F(x) * r.worldBound.width, F(y) * r.worldBound.height); var e = r.panel.Pick(at); if (e == null) return "nothing there";
        using (var d = PointerDownEvent.GetPooled(new UnityEngine.Touch { fingerId = 0, position = at, phase = UnityEngine.TouchPhase.Began })) { d.target = e; e.SendEvent(d); } using (var u = PointerUpEvent.GetPooled(new UnityEngine.Touch { fingerId = 0, position = at, phase = UnityEngine.TouchPhase.Ended })) { u.target = e; e.SendEvent(u); } return $"{e.GetType().Name} in {e.parent?.GetType().Name} {e.worldBound}";
    }
    /// <summary>The ride to the top, as if somebody had pressed the button.</summary>
    public static string Ride() { S.puffs = 0; V.Village.Stalk.Use(); return Height(); }
    public static string Height() => V.Village.Stalk.TopAt.ToString();
    /// <summary>Where one can stand at the top of the stalk: how far below the top the floor is, all the way round.</summary>
    public static string Leaves(int fed, string r) { Top(fed); var t = V.Village.Stalk.TopAt; string o = $"height {V.Village.Stalk.Height:0.0}:"; for (int a = 0; a < 360; a += 20) { var q = t + Quaternion.Euler(0, a, 0) * Vector3.forward * F(r) + Vector3.up * 1.3f; float y = V.FloorAt(q) - t.y; o += y < -3 ? $" {a}:-" : $" {a}:{y:0.0}"; } return o; }
    /// <summary>Takes so many pictures, one every so many seconds of the game: NAME_00, NAME_01 ...</summary>
    public static string Reel(string name, string every, int count) { var r = new GameObject("reel").AddComponent<Reeler>(); r.Name = name; r.Every = F(every); r.Count = count; return "ok"; }
    public static string Reeling() => Object.FindAnyObjectByType<Reeler>() ? "reeling" : "done";
    class Reeler : MonoBehaviour { public string Name; public float Every; public int Count; float t; int n; void LateUpdate() { t -= Mathf.Min(Time.unscaledDeltaTime, .05f); if (t > 0) return; t = Every; Dev.Shot($"{Name}_{n:00}"); if (++n >= Count) Destroy(gameObject); } }
}
