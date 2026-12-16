using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using HotMitts;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

/// <summary>Helpers for looking at the running game without a window. Called through tools/editor.sh call Dev.Something.</summary>
public static class Dev
{
    static Valley V => Valley.Now; static int width = 1600, height = 900; static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
    public static void Size(int w, int h) { width = w; height = h; }
    static string Folder { get { var d = Path.GetFullPath(Path.Combine(Application.dataPath, "../../build/shots")); Directory.CreateDirectory(d); return d; } }

    /// <summary>Takes a picture of the game as it is now, with the interface on top.</summary>
    public static string Shot(string name)
    {
        var cam = Camera.main; if (!cam) return "no camera"; var rt = RenderTexture.GetTemporary(new RenderTextureDescriptor(width, height, RenderTextureFormat.DefaultHDR, 24) { sRGB = false, msaaSamples = QualitySettings.renderPipeline is UniversalRenderPipelineAsset pipe ? pipe.msaaSampleCount : 4 }); float before = cam.aspect; cam.aspect = width / (float)height; var req = new UniversalRenderPipeline.SingleCameraRequest { destination = rt }; RenderPipeline.SubmitRenderRequest(cam, req); cam.aspect = before; cam.ResetAspect();
        var flat = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); Graphics.Blit(rt, flat);     // brighter than white until here, as in the game: otherwise nothing glows
        var tex = new Texture2D(width, height, TextureFormat.RGB24, false); RenderTexture.active = flat; tex.ReadPixels(new Rect(0, 0, width, height), 0, 0); tex.Apply(); RenderTexture.active = null; RenderTexture.ReleaseTemporary(rt); RenderTexture.ReleaseTemporary(flat);
        var ui = Panel ? Panel.targetTexture : null; if (ui) { var t2 = new Texture2D(ui.width, ui.height, TextureFormat.RGBA32, false); RenderTexture.active = ui; t2.ReadPixels(new Rect(0, 0, ui.width, ui.height), 0, 0); RenderTexture.active = null; var a = tex.GetPixels32(); var b = t2.GetPixels32(); if (a.Length == b.Length) for (int i = 0; i < a.Length; i++) { float k = 1 - b[i].a / 255f; a[i] = new Color32((byte)Mathf.Min(255, b[i].r + a[i].r * k), (byte)Mathf.Min(255, b[i].g + a[i].g * k), (byte)Mathf.Min(255, b[i].b + a[i].b * k), 255); } tex.SetPixels32(a); UnityEngine.Object.DestroyImmediate(t2); }
        var file = Path.Combine(Folder, name + ".jpg"); File.WriteAllBytes(file, tex.EncodeToJPG(92)); UnityEngine.Object.DestroyImmediate(tex); return file;
    }

    static PanelSettings Panel => Resources.FindObjectsOfTypeAll<PanelSettings>().FirstOrDefault(p => p.targetTexture);
    /// <summary>Draws the interface into a picture of its own, so that Shot can put it on top.</summary>
    public static string Interface() { var d = UnityEngine.Object.FindAnyObjectByType<UIDocument>(); if (!d) return "no interface"; var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); if (UnityEditor.AssetDatabase.Contains(d.panelSettings)) d.panelSettings = UnityEngine.Object.Instantiate(d.panelSettings); d.panelSettings.targetTexture = rt; d.panelSettings.clearColor = true; d.panelSettings.colorClearValue = Color.clear; return "ok"; }

    public static string State() => !V ? "no valley" : !V.Ready ? "building" : $"ready thaw={V.Thaw:0.000} blocks={V.Ice.Alive}/{V.Ice.Count} loose={V.Loose.Count} hero={V.Hero.Feet} warmth={V.Hero.Warmth:0} breath={V.Hero.Breath:0.0} chips={V.G.S.chips} puffs={V.G.S.puffs} seeds={V.G.S.seeds} t={V.Clock:0.0} fps={1 / Time.smoothDeltaTime:0}";
    public static string Go(string x, string z, string yaw, string pitch, string arm) { V.Hero.Put(Ground.On(new Vector2(F(x), F(z)), .2f), F(yaw)); V.Eye.Want = F(arm); V.Eye.Snap(V.Hero.Chest + Vector3.up * .5f, F(yaw), F(pitch)); return State(); }
    /// <summary>Puts the camera anywhere, looking at a point.</summary>
    public static void From(string x, string y, string z, string lx, string ly, string lz, string fov) { V.Eye.Borrowed = true; V.Eye.SceneAt = new Vector3(F(x), F(y), F(z)); V.Eye.SceneLook = new Vector3(F(lx), F(ly), F(lz)); V.Eye.SceneFov = F(fov); V.Eye.T.SetPositionAndRotation(V.Eye.SceneAt, Quaternion.LookRotation(V.Eye.SceneLook - V.Eye.SceneAt)); V.Eye.Cam.fieldOfView = F(fov); }
    public static void Back() => V.Eye.Borrowed = false;
    public static string Thaw(string share) { V.Ice.Clear(F(share), 7); V.Thaw = V.Ice.Whole; return State(); }
    /// <summary>Clears whole heaps, the nearest first, until so much of the ice is gone.</summary>
    public static string Near(string share) { float w = F(share); foreach (int h in Enumerable.Range(0, Plan.Heaps.Count).OrderBy(i => Plan.Heaps[i].At.magnitude)) { if (V.Ice.Whole >= w) break; V.Ice.ClearHeap(h); } return State(); }
    public static string Warm() { V.ThawShown = V.Ice.Whole; V.Ground.Aim(V.Ice.HeapGone, V.Ice.Whole, V.HomeRadius); V.Ground.Snap(); V.Scenery.Snap(); return "ok"; }
    public static string Give(int seeds, int buttons, int spools) { V.G.S.seeds += seeds; V.G.S.buttons += buttons; V.G.S.spools += spools; V.G.Touch(); return State(); }
    public static string Own(string patch, int level) { V.G.S.patches[(int)Enum.Parse<P>(patch)] = level; V.G.S.size = 7; V.G.Touch(); return State(); }
    public static string All() { for (int i = 0; i < V.G.S.patches.Length; i++) V.G.S.patches[i] = Patches.All[i].Levels; V.G.S.size = 7; V.G.Touch(); return State(); }
    /// <summary>Starts playing in the valley that stands there (a new one after entering play mode).</summary>
    public static string Play() { if (!V.Playing) App.Me.Begin(V.G.S.mode, false); return State(); }
    /// <summary>A completely new game: Cosy, HighSummer or LongNight. Wait for State to say ready.</summary>
    public static string Fresh(string mode) { App.Me.Begin(Enum.Parse<Mode>(mode), true); return "ok"; }
    /// <summary>Goes on with the last save of a mode, read from disk.</summary>
    public static string Load(string mode) { App.Me.Reload(Enum.Parse<Mode>(mode)); return "ok"; }
    public static string Save() { V.Keep(); return "ok"; }
    public static string Quilt() { V.UI.OpenQuilt(); return "ok"; }
    public static string Puzzle(int kind, int hard) { V.UI.Table.Try(kind, hard); return "ok"; }
    public static string Title() { App.Me.ToTitle(); return "ok"; }
    public static void Pause(int on) => App.Me.Pause(on != 0);
    public static string Find(string keep) { V.G.Keep(Enum.Parse<K>(keep)); V.UI.Found(Enum.Parse<K>(keep)); return "ok"; }
    static Robot robot;
    /// <summary>Lets the robot play, so many times as fast.</summary>
    public static string Robot(string fast) { if (robot) UnityEngine.Object.Destroy(robot.gameObject); Application.targetFrameRate = 500; Valley.Haste = F(fast); robot = HotMitts.Robot.Run(Path.Combine(Folder, "../robot.csv")); return "ok"; }
    public static string Report() => robot ? robot.Report() + $" fps {1 / Time.unscaledDeltaTime:0}" : "no robot";
    public static void Haste(string k) => Valley.Haste = F(k);
    public static void Move(string x, string y) { Controls.Robot = true; Controls.TouchMove = new Vector2(F(x), F(y)); }
    public static void Punch(int on) { Controls.Robot = true; Controls.TouchPunch = on != 0; }
    public static void Press(string act, int on) { Controls.Robot = true; Controls.TouchHeld[(int)Enum.Parse<Act>(act)] = on != 0; }
    public static string Heaps() => string.Join("\n", Enumerable.Range(0, Plan.Heaps.Count).Select(h => $"{Plan.Heaps[h].Name,-18} kind {Plan.Heaps[h].Kind} blocks {V.Ice.HeapCount[h],5} chips {V.Ice.HeapCount[h] * IceField.Worth[Plan.Heaps[h].Kind],6}")) + "\ntotal chips " + Enumerable.Range(0, Plan.Heaps.Count).Sum(h => V.Ice.HeapCount[h] * IceField.Worth[Plan.Heaps[h].Kind]);
}
