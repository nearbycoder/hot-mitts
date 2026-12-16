using System;
using System.Collections.Generic;
using System.Globalization;
using HotMitts;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

/// <summary>Helpers for trying out the display: goals, marks, messages, the Long Night and fingers on a touch screen that is not there.</summary>
public static class DevHud
{
    static Valley V => Valley.Now; static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture); static string S(string s) => s.Replace('_', ' ');

    public static void Goal(string text, string icon, string part) { V.Guide.GoalTurn++; V.Guide.Goal = text == "-" ? null : S(text); V.Guide.GoalIcon = V.Guide.GoalMark = icon; V.Guide.GoalPart = F(part); }
    public static void GoalAt(string x, string z) => V.Guide.GoalAt = Ground.On(new Vector2(F(x), F(z)), 2.5f);
    public static void NoGoalAt() => V.Guide.GoalAt = null;
    public static void Say(string text, string seconds) => V.UI.Say(S(text), F(seconds));
    public static void Banner(string title, string text) => V.UI.Banner(S(title), S(text));
    public static void Pop(string icon, int n) { if (icon == "chip") n = V.G.TakeChips(n); else if (icon == "puff") n = V.G.TakePuffs(n); else V.G.Earn(icon == "seed" ? Coin.Seed : icon == "button" ? Coin.Button : Coin.Spool, n); V.UI.Pop(icon, n); }
    public static void Load(int chips, int puffs) { V.G.S.chips = chips; V.G.S.puffs = puffs; }
    /// <summary>Sets warmth in coals and breath as a share.</summary>
    public static void Warm(string coals, string breath) { V.Hero.Warmth = F(coals) * Game.CoalSeconds; V.Hero.Breath = F(breath) * V.G.BreathMax; }
    public static void Bubble(int who, string text) => V.UI.Bubble(V.Finds.Neighbours[who].P.T, S(text));
    public static void BubbleHere(string text) => V.UI.Bubble(V.Village.Kettle.P.T, S(text));
    public static void Night(int on, string title, string left, string length, string wants, int need, int fed) { var n = V.Night; n.On = on != 0; n.Title = S(title); n.Left = F(left); n.Length = F(length); n.Wants = Enum.Parse<Coin>(wants); n.Need = need; n.Fed = fed != 0; }
    public static void Wait(string flash, string fire, string home) { V.Hero.FlashLeft = F(flash); V.Hero.FireLeft = F(fire); V.Hero.HomeLeft = F(home); }
    public static void Size(int size) { V.G.S.size = size; V.G.Touch(); }
    /// <summary>Marks at every neighbour, hamper, keepsake and geyser of the valley.</summary>
    public static void Everything(string seconds) => V.Finds.Toot(V.Hero.Feet, 400, F(seconds));
    public static void LessMotion(int on) => V.UI.LessMotion = on != 0;
    public static void Lefty(int on) => App.Me.Profile.leftHanded = on != 0;
    public static void Notch(string left, string top, string right, string bottom) => Hud.Notch = new Vector4(F(left), F(top), F(right), F(bottom));
    /// <summary>What the display costs per frame: milliseconds and bytes of garbage, over so many frames on the spot.</summary>
    public static string Cost(int frames) { var h = V.UI.Hud; h.Tick(.016f); var w = System.Diagnostics.Stopwatch.StartNew(); long before = GC.GetAllocatedBytesForCurrentThread(); for (int i = 0; i < frames; i++) h.Tick(.001f); long made = GC.GetAllocatedBytesForCurrentThread() - before; return $"{w.Elapsed.TotalMilliseconds / frames:0.000} ms, {made / (float)frames:0} bytes a frame, {V.Marks.Count} marks"; }

    // ---- fingers ---------------------------------------------------------------------------------------

    static Touchscreen glass; static readonly Dictionary<int, Vector2> fingers = new();
    public static string Kind(string kind) { Controls.Now = Enum.Parse<Controls.Kind>(kind); return "ok"; }
    /// <summary>A touch screen that only this class touches.</summary>
    public static string Glass() { InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView; glass ??= InputSystem.AddDevice<Touchscreen>(); return $"screen {Screen.width} x {Screen.height}, touch screens {InputSystem.devices.Count}"; }
    static Keyboard board;
    /// <summary>Holds keys on a keyboard that only this class types on: names with a comma in between, or "-" for none.</summary>
    public static string Keys(string names) { Glass(); board ??= InputSystem.AddDevice<Keyboard>(); var s = new KeyboardState(); if (names != "-") foreach (var n in names.Split(',')) s.Press(Enum.Parse<Key>(n)); InputSystem.QueueStateEvent(board, s); return "ok"; }
    /// <summary>phase: 1 down, 2 move, 3 up. x and y are shares of the screen from the top left.</summary>
    public static string Finger(int id, int phase, string x, string y) { var at = new Vector2(F(x) * Screen.width, (1 - F(y)) * Screen.height); var before = fingers.TryGetValue(id, out var b) ? b : at; fingers[id] = at; InputSystem.QueueStateEvent(glass, new TouchState { touchId = id, phase = (UnityEngine.InputSystem.TouchPhase)phase, position = at, delta = at - before, pressure = 1 }); return "ok"; }
    public static string Open() => $"quilt {V.UI.Quilt.Open} menu {V.UI.Menus.Open} puzzle {V.UI.Table.Open} display {V.UI.Hud.resolvedStyle.opacity:0.0}";
    public static string Wants() => $"now {Controls.Now} move {Controls.TouchMove} run {Controls.TouchRun} punch {Controls.TouchPunch} held {string.Join(",", Array.ConvertAll(Controls.TouchHeld, h => h ? "1" : "0"))} yaw {V.Eye.Yaw:0.0} pitch {V.Eye.Pitch:0.0} at {V.Hero.Feet}";
}
