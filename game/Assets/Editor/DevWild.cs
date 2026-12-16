using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using HotMitts;
using UnityEngine;

/// <summary>Helpers for looking at the animals, the neighbours and the Sun: tools/editor.sh call DevWild.Something.</summary>
public static class DevWild
{
    static Valley V => Valley.Now; static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
    static readonly List<Puppet> row = new List<Puppet>();

    /// <summary>Stands models in a row on a spot, in their rest pose if asked: DevWild.Row 0 8 1.6 1 neighbours/badger neighbours/hen ...</summary>
    public static string Row(string x, string z, string step, int rest, string names, string scale)
    {
        foreach (var p in row) Object.Destroy(p.Go); row.Clear(); var list = names.Split(','); for (int i = 0; i < list.Length; i++) { var p = Art.Make(list[i], V.transform, Art.ToyClean); p.T.position = Ground.On(new Vector2(F(x) + (i - (list.Length - 1) * .5f) * F(step), F(z)), .05f); p.T.rotation = Quaternion.Euler(0, 180, 0); p.T.localScale = Vector3.one * F(scale); if (rest == 1) foreach (var q in new[] { "body", "head", "arm_l", "arm_r", "leg_l", "leg_r" }) if (p[q]) p[q].localRotation = Quaternion.identity; row.Add(p); }
        return string.Join("\n", row.Select(p => p.Go.name + ": " + string.Join(" ", p.Parts.Select(k => k.Key + (k.Value.parent == p.T ? "" : "<" + k.Value.parent.name) + k.Value.localPosition.ToString("0.00") + k.Value.localEulerAngles.ToString("0")))));
    }
    public static void Clear() { foreach (var p in row) Object.Destroy(p.Go); row.Clear(); }

    /// <summary>How high the land stands against the sky, seen from a spot, all the way round.</summary>
    public static string Horizon(string x, string y, string z) { var o = new Vector3(F(x), F(y), F(z)); var t = ""; for (int a = -60; a <= 60; a += 4) { float best = -90, at = 0; var d = new Vector2(Mathf.Sin(a * Mathf.Deg2Rad), Mathf.Cos(a * Mathf.Deg2Rad)); for (float r = 20; r < 240; r += 2) { var p = new Vector2(o.x, o.z) + d * r; if (Mathf.Abs(p.x) > 178 || Mathf.Abs(p.y) > 178) break; float e = Mathf.Atan2(Ground.At(p) - o.y, r) * Mathf.Rad2Deg; if (e > best) { best = e; at = r; } } t += $"{a}:{best:0.0}@{at:0} "; } return t; }

    public static void Sun(string awake) => V.Wild.Awake = F(awake);
    public static void Wink() => V.Wild.Sun.Wink(); public static void Yawn() => V.Wild.Sun.Yawn(); public static void Wave() => V.Wild.Sun.Wave();
    public static void Rainbow(string k) => V.Wild.Clouds.Bow = F(k);
    /// <summary>Looks at the Sun from a spot: DevWild.AtSun 0 3 -10 58 0.</summary>
    public static void AtSun(string x, string y, string z, string fov, string lift) { var s = V.Wild.Sun.At; Dev.From(x, y, z, s.x.ToString(CultureInfo.InvariantCulture), (s.y + F(lift)).ToString(CultureInfo.InvariantCulture), s.z.ToString(CultureInfo.InvariantCulture), fov); }

    /// <summary>Thaws out one neighbour (0 to 15), or all of them with -1.</summary>
    public static string Free(int i) { for (int k = 0; k < 16; k++) if (i < 0 || k == i) V.Finds.Neighbours[k].Thaw(); return V.Wild.FreeCount + " free"; }
    public static void Dance(int on) => V.Wild.Dance(on != 0);
    /// <summary>Stands Coalby in front of a neighbour and looks at them: DevWild.Meet 7 3.4</summary>
    public static string Meet(int i, string away) { var f = V.Wild.Folks[i]; var q = f.N.P.T; var at = q.position + q.forward * F(away); V.Hero.Put(new Vector3(at.x, V.FloorAt(at + Vector3.up) + .1f, at.z), q.eulerAngles.y + 180); V.Eye.Snap(V.Hero.Chest, q.eulerAngles.y + 180, 12); return Where(i); }
    /// <summary>A close look at a neighbour without Coalby: DevWild.Look 7 2.6 1.2 20</summary>
    public static string Look(int i, string away, string up, string side) { var q = V.Wild.Folks[i].N.P.T; var d = Quaternion.Euler(0, q.eulerAngles.y + F(side), 0) * Vector3.forward; var a = q.position + d * F(away) + Vector3.up * F(up); var b = q.position + Vector3.up * .75f; string S(float x) => x.ToString(CultureInfo.InvariantCulture); Dev.From(S(a.x), S(a.y), S(a.z), S(b.x), S(b.y), S(b.z), "40"); return "ok"; }
    public static string Where(int i) { var q = V.Wild.Folks[i].N.P.T; return Neighbour.All[i].name + " " + q.position + " " + q.eulerAngles.y.ToString("0"); }
    public static string Talk(int i) { V.Wild.Folks[i].Use(); return "ok"; }
    public static string All() { var t = ""; for (int i = 0; i < 16; i++) t += Where(i) + "\n"; return t; }
    public static void Geese() => V.Wild.Critters.Geese();
    /// <summary>Where the first animal of a kind is (bird, butterfly, bee, bunny, duck, ducklet), and the camera close to it: DevWild.Spy bunny 3 1 4</summary>
    public static string Spy(string kind, string away, string up, int nth) { int n = 0, all = 0; Transform q = null; foreach (Transform c in V.Wild.Critters.transform) if (c.name.EndsWith(kind) && c.gameObject.activeSelf) { all++; if (n++ == nth) q = c; } if (!q) return "none of " + all; var d = Quaternion.Euler(0, q.eulerAngles.y + 40, 0) * Vector3.forward; var a = q.position + d * F(away) + Vector3.up * F(up); string S(float x) => x.ToString(CultureInfo.InvariantCulture); Dev.From(S(a.x), S(a.y), S(a.z), S(q.position.x), S(q.position.y + .15f), S(q.position.z), "40"); return all + " " + kind + " at " + q.position; }
    /// <summary>What the life in the valley costs in one frame, in milliseconds.</summary>
    public static string Cost() { var t = System.Diagnostics.Stopwatch.StartNew(); double Of(System.Action a) { double from = t.Elapsed.TotalMilliseconds; for (int i = 0; i < 300; i++) a(); return (t.Elapsed.TotalMilliseconds - from) / 300; } var w = V.Wild; long before = System.GC.GetAllocatedBytesForCurrentThread(); for (int i = 0; i < 100; i++) w.Tick(.0005f); long made = (System.GC.GetAllocatedBytesForCurrentThread() - before) / 100; return $"sun {Of(() => w.Sun.Tick(.0005f)):0.000} clouds {Of(() => w.Clouds.Tick(.0005f)):0.000} animals {Of(() => w.Critters.Tick(.0005f)):0.000} all {Of(() => w.Tick(.0005f)):0.000} ms, {made} bytes a frame"; }
    /// <summary>One neighbour calls on another: DevWild.Call 13 7</summary>
    public static string Call(int who, int on) => V.Wild.Folks[who].Call(V.Wild.Folks[on]) + " " + Where(who);
    /// <summary>A new Cosy valley in low (0), middle (1) or full (2) detail.</summary>
    public static string Detail(int level) { App.Me.Profile.quality = level; App.Me.Begin(Mode.Cosy, true); return "ok"; }
    public static void Calm(int on) => V.UI.LessMotion = on != 0;
}
