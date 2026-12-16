using System.Linq;
using HotMitts;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

/// <summary>For the title and the party. Called through tools/editor.sh call DevShows.Something.</summary>
public static class DevShows
{
    static Valley V => Valley.Now;
    /// <summary>Without a window the camera believes in a small square screen, also between two pictures. This gives it the shape of the picture for good: the title aims by it.</summary>
    public static string Shape(int w, int h) { Dev.Size(w, h); var s = Object.FindAnyObjectByType<Shaper>() ?? new GameObject("shape").AddComponent<Shaper>(); s.Wide = w / (float)h; return $"screen {Screen.width} x {Screen.height}, now {s.Wide:0.00}"; }
    [DefaultExecutionOrder(-900)] class Shaper : MonoBehaviour { public float Wide; void Update() { if (Camera.main) Camera.main.aspect = Wide; } void LateUpdate() => Update(); }
    /// <summary>Where the dancers stand, seen from the camera: kind, angle to the line between camera and Coalby (right is plus) and how far in front of the camera.</summary>
    public static string Ring()
    {
        var c = V.Eye.T; var to = V.Hero.Feet - c.position; float line = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, face = Mathf.Atan2(-to.x, -to.z) * Mathf.Rad2Deg; string o = $"camera {c.position} hero {V.Hero.Feet}\n"; string Line(string who, Vector3 p) { var d = p - c.position; return $"{who,-10} round the fire {Mathf.DeltaAngle(Mathf.Atan2(c.position.x, c.position.z) * Mathf.Rad2Deg, Mathf.Atan2(p.x, p.z) * Mathf.Rad2Deg),5:0}  in the picture {Mathf.DeltaAngle(line, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg),5:0}  ahead {Vector3.Dot(d, c.forward):0.0}\n"; }
        foreach (var h in V.Crew.All) o += Line(h.Kind.ToString(), h.At); foreach (var f in V.Wild.Folks) if (f.N.Free) o += Line("neighbour", f.At); return o;
    }
    /// <summary>So many helpers of each kind (Toasties, Cuppas, Mokas, Picnics) and neighbours, for the party. Call it before the valley opens its doors to them: the helpers come within a few seconds.</summary>
    public static string Guests(int toasties, int cuppas, int mokas, int picnics, int neighbours) { var p = V.G.S.patches; p[(int)P.Toastie] = toasties; p[(int)P.Cuppa] = cuppas; p[(int)P.Moka] = mokas; p[(int)P.Picnic] = picnics; V.G.Touch(); int n = 0; foreach (var f in V.Finds.Neighbours) if (n < neighbours) { n++; if (!f.Free) f.Thaw(); } return $"{V.Crew.All.Count} helpers, {V.Wild.FreeCount} neighbours"; }
    /// <summary>Is the door of the title still closed, and how does the hearth burn?</summary>
    public static string Hearth() => !V || !V.Ready ? "no valley yet" : $"knocked {TitlePage.Knocked} banked {V.Village.Banked:0.00} fire {V.Village.Fire:0.00} playing {V.Playing} pages {(V.UI && V.UI.Menus != null && V.UI.Menus.Top != null ? V.UI.Menus.Top.GetType().Name : "-")}";
    static void Ears() { InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView; }
    static Mouse mouse;
    /// <summary>Presses (1) or lets go of (0) a button of a mouse that is not there: Left, Right, Middle.</summary>
    public static string Mouse(string button, int on) { Ears(); if (mouse == null || !mouse.added) { foreach (var old in InputSystem.devices.ToArray()) if (old is Mouse) InputSystem.RemoveDevice(old); mouse = InputSystem.AddDevice<Mouse>(); } var m = mouse; var s = new MouseState { position = new Vector2(300, 200) }; InputSystem.QueueStateEvent(m, on != 0 ? s.WithButton(System.Enum.Parse<MouseButton>(button)) : s); return "ok"; }
    /// <summary>A finger goes down (1) or up (0).</summary>
    public static string Finger(int on) { Ears(); var t = Touchscreen.current ?? InputSystem.AddDevice<Touchscreen>(); InputSystem.QueueStateEvent(t, new TouchState { touchId = 5, position = new Vector2(300, 200), phase = on != 0 ? UnityEngine.InputSystem.TouchPhase.Began : UnityEngine.InputSystem.TouchPhase.Ended }); return "ok"; }
}
