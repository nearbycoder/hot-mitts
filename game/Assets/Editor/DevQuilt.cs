using System;
using System.Globalization;
using HotMitts;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>Plays the quilt without hands. Called through tools/editor.sh call DevQuilt.Something.</summary>
public static class DevQuilt
{
    static Valley V => Valley.Now; static QuiltScreen Q => V.UI.Quilt;
    public static string Open() { Q.Unroll(); return State(); }
    public static string Leave() { Q.Away(); return State(); }
    public static string State() => $"open={Q.Open} size={V.G.S.size} chosen={Q.Cloth.Sel} rolling={Q.Cloth.Rolling} seeds={V.G.S.seeds} buttons={V.G.S.buttons} spools={V.G.S.spools} owned={V.G.Owned}";
    /// <summary>Like an arrow key: 1 0 is right, 0 1 is down.</summary>
    public static string Go(int x, int y) { Q.Go(x, y); return State(); }
    public static string Enter() { Q.Enter(); return State(); }
    public static string Pick(string patch) { Q.Cloth.Choose(Enum.Parse<P>(patch)); Q.Cloth.Pick(Enum.Parse<P>(patch)); return State(); }
    public static string Page(int n) { Q.Turn(n); return State(); }
    public static string Shelf(int n) { Q.Shelf.Choose(n); return State(); }
    /// <summary>The quilt as it is at a size, with this share of what can be had sewn on.</summary>
    public static string At(int size, string share) { float k = float.Parse(share, CultureInfo.InvariantCulture); var s = V.G.S; s.size = size; s.signals = size > 6 ? 2 : size > 3 ? 1 : 0; foreach (var p in Patches.All) { int can = 0; foreach (int z in p.Size) if (z <= size) can++; s.patches[(int)p.Id] = Mathf.RoundToInt(can * k + ((int)p.Id * 7 % 5 - 2) * .12f * can * (k > 0 && k < 1 ? 1 : 0)); } V.G.Touch(); return State(); }
    /// <summary>Finds some keepsakes and frees some neighbours, without the cards.</summary>
    public static string Meet(int keeps, int folk) { for (int i = 0; i < 18; i++) V.G.S.keepsakes[i * 7 % 18] = i < keeps; for (int i = 0; i < 16; i++) V.G.S.neighbours[i * 5 % 16] = i < folk; return State(); }
    public static string Signal(int n) { V.G.S.signals = n; V.G.Touch(); return State(); }
    /// <summary>Presses Enter and then takes a picture every so many frames.</summary>
    public static string Film(string name, int pictures, int frames) { System.Collections.IEnumerator Run() { Q.Enter(); for (int i = 0; i < pictures; i++) { for (int k = 0; k < frames; k++) yield return null; Dev.Shot(name + i); } } App.Me.StartCoroutine(Run()); return State(); }
    /// <summary>Two quick taps on a patch, as a finger does them.</summary>
    public static string Twice(string patch) { var at = Q.Cloth.LocalToWorld(Q.Cloth.Where(Enum.Parse<P>(patch))); for (int i = 0; i < 2; i++) { Finger((int)at.x, (int)at.y, 1); Finger((int)at.x, (int)at.y, 3); } return State(); }
    /// <summary>A finger on the quilt, in points of the panel. phase: 1 down, 2 move, 3 up.</summary>
    public static string Finger(int x, int y, int phase)
    {
        var root = Q.panel.visualTree; var at = new Vector2(x, y); var t = new Touch { fingerId = 0, position = at, phase = phase == 1 ? TouchPhase.Began : phase == 2 ? TouchPhase.Moved : TouchPhase.Ended }; var on = Q.panel.Pick(at) ?? root;
        void Send<T>(PointerEventBase<T> e) where T : PointerEventBase<T>, new() { using (e) { e.target = on; on.SendEvent(e); } } if (phase == 1) Send(PointerDownEvent.GetPooled(t)); else if (phase == 2) Send(PointerMoveEvent.GetPooled(t)); else Send(PointerUpEvent.GetPooled(t)); return on.GetType().Name + " " + State();
    }
    /// <summary>Goes through all patches, sewn and unsewn, and names those whose card is too full for this screen.</summary>
    public static string Tight()
    {
        System.Collections.IEnumerator Run() { foreach (var p in Patches.All) for (int n = 0; n <= p.Levels; n += Mathf.Max(1, p.Levels - 1)) { V.G.S.patches[(int)p.Id] = n; V.G.Touch(); Pick(p.Id.ToString()); yield return null; yield return null; yield return null; foreach (var b in Q.Query<Press>().ToList()) if (b.worldBound.width > 0 && b.GetFirstAncestorOfType<HotMitts.Cloth>() is { } on && b.worldBound.yMax > on.worldBound.yMax - 12) Debug.Log($"tight: {p.Id} {n}: button {b.worldBound.yMax - on.worldBound.yMax + 12:0} too low"); foreach (var l in Q.Query<Label>().ToList()) { var card = l.GetFirstAncestorOfType<HotMitts.Cloth>(); if (l.text.Length < 6 || card == null || !(l.worldBound.width > 0) || l.resolvedStyle.display == DisplayStyle.None) continue; var r = l.worldBound; var b = card.worldBound; if (r.xMin < b.xMin || r.xMax > b.xMax || r.yMax > b.yMax + 12) Debug.Log($"tight: {p.Id} {n}: {l.text} {r} in {b}"); } } Debug.Log("tight: done"); }
        App.Me.StartCoroutine(Run()); return State();
    }
    /// <summary>The size of the interface, as in the settings: 1 is normal.</summary>
    public static string Scale(string k) { V.UI.Scale(float.Parse(k, CultureInfo.InvariantCulture)); return State(); }
    public static string Less(int on) { V.UI.LessMotion = on != 0; return State(); }
    public static string Touch(int on) { Controls.Now = on == 1 ? Controls.Kind.Touch : on == 2 ? Controls.Kind.Pad : Controls.Kind.Keys; return State(); }
}
