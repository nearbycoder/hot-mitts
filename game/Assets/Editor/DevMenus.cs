using System;
using System.Globalization;
using System.Linq;
using System.Reflection;
using HotMitts;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UIElements;
using Touch = UnityEngine.Touch;

/// <summary>Helpers for looking at the menus. tools/editor.sh call DevMenus.Something</summary>
public static class DevMenus
{
    static Menus M => App.Me.Ui.Menus; static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
    static FieldInfo Field(object o, string n) => o.GetType().GetField(n, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
    /// <summary>What is being held: Keys, Pad or Touch.</summary>
    public static void Device(string kind) => Controls.Now = Enum.Parse<Controls.Kind>(kind);
    /// <summary>Opens a page: Settings, How, Badges, Credits, Modes, Pause, Title or Ask.</summary>
    public static string Page(string name) { M.Push(name switch { "Settings" => new SettingsPage(), "How" => new HowPage(), "Badges" => new BadgesPage(), "Credits" => new CreditsPage(), "Modes" => new ModesPage(), "Pause" => new PausePage(), "Ask" => new AskPage("Start again?", "Cosy is 46 % thawed after 1 h 12 min. A new game lets all of it freeze over again.", "Freeze it all", "Keep my valley", () => { }), _ => new TitlePage() }); return "ok"; }
    public static void Close() => M.Close();
    /// <summary>One press: up, down, left, right, yes or no.</summary>
    public static string Key(string what) { M.Robot = what switch { "up" => (Vector2Int.up, false, false), "down" => (Vector2Int.down, false, false), "left" => (Vector2Int.left, false, false), "right" => (Vector2Int.right, false, false), "yes" => (Vector2Int.zero, true, false), _ => (Vector2Int.zero, false, true) }; return "ok"; }
    static bool ours;
    /// <summary>A real key on a real (made up) keyboard, held until the next call. None lets go.</summary>
    public static string Real(string key) { InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView; foreach (var old in InputSystem.devices.ToArray()) if (old is Keyboard && !ours) InputSystem.RemoveDevice(old); ours = true; var k = Keyboard.current ?? InputSystem.AddDevice<Keyboard>(); InputSystem.QueueStateEvent(k, key == "None" ? new KeyboardState() : new KeyboardState(Enum.Parse<Key>(key))); return "ok"; }
    /// <summary>The same for a gamepad button.</summary>
    public static string Pad(string button) { InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView; var g = Gamepad.current ?? InputSystem.AddDevice<Gamepad>(); InputSystem.QueueStateEvent(g, button == "None" ? new GamepadState() : new GamepadState(Enum.Parse<GamepadButton>(button))); return "ok"; }
    /// <summary>Holds a key down for a while. Without a window a key lets go after one frame, so it is pressed again and again.</summary>
    public static string Hold(string key, string seconds) { double end = UnityEditor.EditorApplication.timeSinceStartup + F(seconds); void Again() { if (UnityEditor.EditorApplication.timeSinceStartup > end) { UnityEditor.EditorApplication.update -= Again; Real("None"); } else Real(key); } UnityEditor.EditorApplication.update += Again; return "ok"; }
    public static string Keys() { var k = Keyboard.current; return k == null ? "no keyboard" : $"any {k.anyKey.isPressed} space {k.spaceKey.isPressed} enter {k.enterKey.isPressed} devices {InputSystem.devices.Count} enabled {k.enabled}"; }
    /// <summary>A picture of every second frame, after pressing a key (see Key) or opening a page.</summary>
    public static string Film(string name, int frames, string key) { System.Collections.IEnumerator Run() { if (key.StartsWith("page:")) Page(key.Substring(5)); else if (key.StartsWith("tap:")) Tap(key.Substring(4), "mouse"); else Key(key); for (int i = 0; i < frames; i++) { yield return null; yield return null; Dev.Shot(name + i.ToString("00")); } } App.Me.StartCoroutine(Run()); return "ok"; }
    /// <summary>What is open, what has the focus, and what could have it.</summary>
    public static string Where() { var f = M.panel.focusController.focusedElement as VisualElement; return $"top {M.Top?.GetType().Name ?? "nothing"} open {M.Open} busy {App.Me.Ui.Busy} paused {App.Me.V.Paused} playing {App.Me.Playing} now {Controls.Now} focus {f?.GetType().Name ?? "none"} '{f?.Q<Label>()?.text}' scale {Time.timeScale}"; }
    /// <summary>Presses whatever carries this text, with a pointer, in the middle of it. Underscores are spaces.</summary>
    public static string Tap(string text, string kind) { text = text.Replace('_', ' '); var l = M.Query<Label>().ToList().FirstOrDefault(x => x.text == text && x.worldBound.width > 0); if (l == null) return "no " + text; VisualElement e = l; while (e != null && e is not Press) e = e.parent; return e == null ? "no button around it" : Poke(e, e.worldBound.center, kind); }
    static string Poke(VisualElement e, Vector2 at, string kind) { var t = kind == "touch"; Vector3 p = at; using (var d = PointerDownEvent.GetPooled(new Touch { fingerId = 0, position = at, phase = UnityEngine.TouchPhase.Began })) { d.target = e; e.SendEvent(d); } using (var u = PointerUpEvent.GetPooled(new Touch { fingerId = 0, position = at, phase = UnityEngine.TouchPhase.Ended })) { u.target = e; e.SendEvent(u); } return "ok " + p; }
    /// <summary>Earns the first n badges, only in memory.</summary>
    public static string Earn(int n) { App.Me.Profile.badges = Badges.All.Take(n).Select(b => b.Id).ToList(); return "ok"; }
    public static string NewBadge(string id) { M.NewBadge(id); return "ok"; }
    /// <summary>Opens the other modes, with best times.</summary>
    public static string Cleared(int on) { var p = App.Me.Profile; p.cleared = on != 0; p.bestCosy = on != 0 ? 4325 : 0; p.bestSummer = on != 0 ? 1391 : 0; return "ok"; }
    /// <summary>Pretends that the standing valley has been played for a while.</summary>
    public static string Played(int minutes) { var s = App.Me.V.G.S; s.seconds = minutes * 60; s.when = DateTime.Now.ToString("yyyy-MM-dd HH:mm"); var t = s.tally; t.blocks = 8412; t.punches = 12930; t.chips = 61230; t.puffs = 5120; t.seeds = 1418; t.hugs = 44; t.frozen = 2; s.size = 5; for (int i = 0; i < 9; i++) s.neighbours[i] = true; for (int i = 0; i < 7; i++) s.hampers[i] = s.keepsakes[i] = true; return "ok"; }
    /// <summary>The end: won or lost.</summary>
    public static string End(int won) { if (won != 0) M.Ending("Good morning, Dapplebrook", new[] { "The Sun opens one eye. Then the other.", "Snow slides off the last roof and pretends it was never there.", "Somebody puts the kettle on. It is the Kettle." }, () => Debug.Log("ending done")); else M.Ending("The hearth went out", new[] { "Seven nights. Winter counted every one of them.", "Under the ash, one ember is still awake." }, () => Debug.Log("ending done")); return "ok"; }
    /// <summary>Holds the loading screen at a part of the way; -1 lets it go.</summary>
    public static string Wait(string part) { M.Wait(0); M.Wait(F(part)); return "ok"; }
    /// <summary>Moves the title's camera to another moment of its swing.</summary>
    public static string At(string seconds) { var v = Field(M, "view").GetValue(M); Field(v, "time").SetValue(v, F(seconds)); return "ok"; }
    public static string Sew(string patch) { var g = App.Me.V.G; var p = Patches.Get(Enum.Parse<P>(patch)); g.S.size = 7; g.S.buttons += 99; g.S.seeds += 999; return g.Sew(p.Id).ToString(); }
    public static string Knock(int on) { TitlePage.Knocked = on != 0; App.Me.ToTitle(); return "ok"; }
    public static void Calm(int on) { App.Me.Profile.lessMotion = on != 0; App.Me.Ui.LessMotion = on != 0; }
    public static void Scale(string k) { App.Me.Profile.scale = F(k); App.Me.Ui.Scale(F(k)); }
}
