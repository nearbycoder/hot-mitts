using System;
using System.Collections;
using System.Globalization;
using System.IO;
using HotMitts;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>Shoots the trailer and the pictures of the website: small staged scenes, 30 pictures for every second of the game, however long each one takes. See tools/film.sh.</summary>
public static class DevFilm
{
    static Valley V => Valley.Now; static Hero H => V.Hero; static Game G => V.G; static Cameraman man;

    /// <summary>Roll("punch", "3.5") writes build/film/punch/00000.jpg and so on.</summary>
    public static string Roll(string scene, string seconds)
    {
        if (man) UnityEngine.Object.DestroyImmediate(man.gameObject); DevStory.Skip(); Random.InitState(7); man = new GameObject("cameraman").AddComponent<Cameraman>(); man.Name = scene; man.Left = float.Parse(seconds, CultureInfo.InvariantCulture);
        man.Scene = scene switch { "winter" => Winter(), "punch" => Punch(), "kettle" => Kettle(), "stalk" => Stalk(), "boom" => Boom(), "flop" => Flop(), "glide" => Glide(), "crew" => Crew(), "square" => Square(), "quilt" => Quilt(), "geyser" => Geyser(), "wake" => Wake(), "party" => Party(), "free" => Free(), _ => Still() }; return "ok";
    }
    public static string Rolling() => man ? "rolling" : "cut";
    /// <summary>The same view in winter and in summer.</summary>
    public static string Pair() { H.Put(On_(2.6f, -3.6f, .1f), 200); Cam(On_(-3.4f, -12.2f, 6.4f), new Vector3(1.2f, 4.5f, 8), 60); V.UI.Root.style.display = UnityEngine.UIElements.DisplayStyle.None; return "ok"; }

    static void Cam(Vector3 at, Vector3 look, float wide) { float low = Ground.At(at.x, at.z) + .3f; if (at.y < low) at.y = low; V.Eye.Cut(at, look, wide); V.Eye.T.SetPositionAndRotation(at, Quaternion.LookRotation(look - at)); V.Eye.Cam.fieldOfView = wide; }
    static Vector3 On_(float x, float z, float up = 0) => Ground.On(new Vector2(x, z), up);
    static void Hands(bool punch = false, float x = 0, float y = 0, bool run = false) { Controls.Robot = true; Controls.TouchPunch = punch; Controls.TouchMove = new Vector2(x, y); Controls.TouchRun = run; H.Warmth = G.WarmthMax; H.Breath = G.BreathMax; }
    static void Hold(Act a, bool on) => Controls.TouchHeld[(int)a] = on;
    static Vector3 Turn(Vector3 v, float yaw) => Quaternion.Euler(0, yaw, 0) * v;

    static IEnumerator Still() { Pair(); while (true) yield return 0f; }

    static IEnumerator Winter()
    {
        H.Put(On_(1.8f, -3.2f, .1f), 195); while (true) { Hands(); float k = Ease.InOut(Mathf.Clamp01(Clock / 5)); Cam(Vector3.Lerp(new Vector3(-13, 11, -16), new Vector3(-3.6f, 3.4f, -11.4f), k), Vector3.Lerp(new Vector3(3, 3, 12), new Vector3(2.2f, 4.4f, 8), k), 54); yield return 0f; }
    }
    static float Clock => man.Clock;

    /// <summary>The nearest heap of this kind that is still whole.</summary>
    static int Whole(int kind) { int best = -1; for (int h = 0; h < Plan.Heaps.Count; h++) if (Plan.Heaps[h].Kind == kind && V.Ice.HeapLeft[h] >= V.Ice.HeapCount[h] * .97f && (best < 0 || Plan.Heaps[h].At.magnitude < Plan.Heaps[best].At.magnitude)) best = h; return Mathf.Max(0, best); }
    static float Face(int h) => Mathf.Atan2(Plan.Heaps[h].At.x, Plan.Heaps[h].At.y) * Mathf.Rad2Deg;

    static IEnumerator Punch()
    {
        int h = Whole(0); float yaw = Face(h); var q = Plan.Heaps[h].At; var f = q.normalized; var at = q - f * (Plan.Heaps[h].R + 3); H.Put(On_(at.x, at.y, .1f), yaw); V.Eye.Yaw = yaw; V.Eye.Pitch = 8; G.S.chips = 0; G.S.patches[(int)P.Stuffing] = Mathf.Max(3, G.Level(P.Stuffing)); G.S.patches[(int)P.Crackle] = Mathf.Max(1, G.Level(P.Crackle)); G.Touch();
        for (int i = 0; i < 200 && V.Ice.Closest(H.Chest, 1.9f) < 0; i++) { Hands(false, 0, 1); yield return -1f; } for (int i = 0; i < 12; i++) { Hands(); yield return -1f; }
        while (true) { bool near = V.Ice.Closest(H.Chest, 2.1f) >= 0; Hands(true, 0, near ? 0 : .8f); float a = yaw + 98 - Clock * 9; var c = H.Chest; Cam(c + Turn(Vector3.forward, a) * 4.9f + Vector3.up * (.35f + Clock * .12f), c + Turn(Vector3.forward, yaw) * 1.5f + Vector3.up * .25f, 50); yield return 0f; }
    }

    static IEnumerator Kettle()
    {
        var k = V.Village.Kettle.At; H.Put(On_(k.x - 3.4f, k.z - 3.2f, .1f), 45); V.Eye.Yaw = 45; G.S.kettleQueue = 6000; for (int i = 0; i < 40; i++) { Hands(); yield return -1f; }
        while (true) { Hands(); var d = new Vector3(.62f + Clock * .05f, .24f, -1).normalized; Cam(k + d * 8.4f + Vector3.up * 1.2f, k + new Vector3(.5f, 2.3f, 0), 46); if (Random.value < .02f) H.Rig.Puff(); yield return 0f; }
    }

    static IEnumerator Stalk()
    {
        var k = V.Village.Stalk.At; H.Put(On_(k.x - 3.6f, k.z - 3.6f, .1f), 45); V.Eye.Yaw = 45; G.S.stalkQueue += 400; for (int i = 0; i < 10; i++) { Hands(); yield return -1f; }
        while (true) { Hands(); Cam(k + new Vector3(-5.6f + Clock * .5f, 1.5f + Clock * .9f, -7.2f), k + new Vector3(0, 3 + Clock * 1.6f, 0), 52); yield return 0f; }
    }

    static int Full() { int best = 0; for (int h = 0; h < Plan.Heaps.Count; h++) if (Plan.Heaps[h].Kind >= 2 && V.Ice.HeapLeft[h] >= V.Ice.HeapCount[h] * .9f && (best == 0 || Plan.Heaps[h].At.magnitude < Plan.Heaps[best].At.magnitude)) best = h; return best; }

    static IEnumerator Boom()
    {
        int h = Full(); var q = Plan.Heaps[h].At; var f = -q.normalized; float yaw = Mathf.Atan2(q.x, q.y) * Mathf.Rad2Deg; var at = q + f * (Plan.Heaps[h].R + 9); foreach (var p in new[] { P.Backdraft, P.Crackle, P.Popcorn }) G.S.patches[(int)p] = Patches.Get(p).Levels; G.Touch(); H.Put(On_(at.x, at.y, .1f), yaw); V.Eye.Yaw = yaw; V.Eye.Pitch = -6; var mid = On_(q.x, q.y, Plan.Heaps[h].H * .45f);
        for (int i = 0; i < 24; i++) { Hands(); yield return -1f; }
        while (true) { Hands(Clock > 1.3f, 0, Clock > 1.0f ? 1 : 0, true); if (Clock > 1.2f) { V.Eye.Yaw = yaw; } H.FireLeft = Mathf.Min(H.FireLeft, .55f); Hold(Act.Fire, Mathf.Repeat(Clock, .7f) > .35f); var c = H.Chest; var side = Turn(Vector3.right, yaw); var back = Turn(Vector3.back, yaw); Cam(c + side * (4.4f - Clock * .5f) + back * (5.8f + Clock * .5f) + Vector3.up * (1.5f + Clock * .5f), Vector3.Lerp(c, mid, .62f) + Vector3.up * .6f, 56); yield return 0f; }
    }

    static IEnumerator Flop()
    {
        int h = Full(); var q = Plan.Heaps[h].At; var f = -q.normalized; float yaw = Mathf.Atan2(q.x, q.y) * Mathf.Rad2Deg; foreach (var p in new[] { P.BellyFlop, P.Crackle }) G.S.patches[(int)p] = Patches.Get(p).Levels; G.Touch(); var top = On_(q.x, q.y, Plan.Heaps[h].H + 15); V.Eye.Yaw = yaw; H.Put(top + new Vector3(f.x, 0, f.y) * 4, yaw); bool down = false; float pull = 0;
        var side = Turn(Vector3.right, yaw); var back = Turn(Vector3.back, yaw); var mid = On_(q.x, q.y, Plan.Heaps[h].H * .6f);
        while (true) { Hands(Clock > .35f, 0, .4f); Controls.TouchHeld[(int)Act.Jump] = false; if (!down && H.Flopping) down = true; float k = Mathf.Clamp01(Clock / 1.5f); var c = H.Chest; float off = H.Flopping || Clock < .5f ? 0 : 1; pull = Mathf.MoveTowards(pull, off, 1 / 18f); Cam(new Vector3(c.x, Mathf.Max(c.y, mid.y), c.z) + (back * 6.4f + side * 4.2f) * (1 + pull * 1.7f) + Vector3.up * (.8f + pull * 3.4f), c + Vector3.up * (.4f - pull * 1.2f), 58); yield return 0f; }
    }

    static IEnumerator Glide()
    {
        DevStory.Top(Mathf.Max(G.S.stalkFed, 260)); var top = V.Village.Stalk.TopAt; H.Put(top + Quaternion.Euler(0, 240, 0) * Vector3.forward * 1.8f + Vector3.up * .3f, 250); H.HasDandelion = true; V.Eye.Yaw = 250; for (int i = 0; i < 8; i++) { Hands(); yield return -1f; }
        while (true) { Hands(false, 0, 1, true); V.Eye.Yaw = 250 - Clock * 6; Hold(Act.Jump, Clock < .25f || Clock > .55f); var c = H.Chest; float a = V.Eye.Yaw + 152 - Clock * 12; Cam(c + Turn(Vector3.forward, a) * 6.4f + Vector3.up * (4.6f - Clock * .2f), c + Turn(Vector3.forward, V.Eye.Yaw) * 3.4f + Vector3.down * .9f, 60); yield return 0f; }
    }

    static IEnumerator Crew()
    {
        // let everybody get to work first
        for (int i = 0; i < 420; i++) { Hands(); H.Put(On_(-2, -3), 0); yield return -1f; }
        while (true) { Hands(); Vector3 sum = Vector3.zero; int n = 0; foreach (var h in V.Crew.All) if (h.Kind == Helper.Sort.Toastie && h.Awake) { sum += h.At; n++; } var c = n > 0 ? V.Crew.All[0].At : Vector3.zero; foreach (var h in V.Crew.All) if (h.Kind == Helper.Sort.Toastie && h.Awake) { c = h.At; break; } if (Clock < .04f || (crewAt - c).magnitude > 12) crewAt = c; crewAt = Vector3.Lerp(crewAt, c, .06f); Cam(crewAt + Turn(Vector3.forward, 200 + Clock * 9) * 6.2f + Vector3.up * 2.3f, crewAt + Vector3.up * .9f, 50); yield return 0f; }
    }
    static Vector3 crewAt;

    static IEnumerator Square() { H.Put(On_(2.5f, -5.5f, .1f), 200); for (int i = 0; i < 60; i++) { Hands(); yield return -1f; } while (true) { Hands(); float a = 200 + Clock * 5; Cam(new Vector3(Mathf.Sin(a * Mathf.Deg2Rad) * 21, 5.4f, Mathf.Cos(a * Mathf.Deg2Rad) * 21), new Vector3(1, 4.4f, 2), 52); yield return 0f; } }

    static IEnumerator Quilt()
    {
        H.Put(On_(-3, -6, .1f), 215); G.S.seeds += 400; G.S.buttons += 30; G.Touch(); for (int i = 0; i < 4; i++) { Hands(); yield return -1f; } DevQuilt.Open(); var done = new System.Collections.Generic.HashSet<P>(); float next = 1.3f;
        while (true) { if (Clock > next && !V.UI.Quilt.Cloth.Busy) { P? best = null; foreach (var p in Patches.All) if (G.Ask(p.Id) == Game.Can.Yes && !done.Contains(p.Id) && (best == null || (int)p.Id * 7 % 11 < (int)best.Value * 7 % 11)) best = p.Id; if (best is P q) { done.Add(q); DevQuilt.Pick(q.ToString()); DevQuilt.Enter(); next = Clock + .9f; } } yield return 0f; }
    }

    static IEnumerator Geyser()
    {
        Geyser best = null; float most = 0; foreach (var t in V.Things) if (t is Geyser g) { float near = V.Ice.Near(g.At, 12).Count / (1 + g.At.magnitude * .01f); if (near > most) { most = near; best = g; } } G.S.seeds += 99; var q = best.At; float yaw = Mathf.Atan2(q.x, q.z) * Mathf.Rad2Deg; V.Eye.Yaw = yaw; H.Put(Ground.On(new Vector2(q.x, q.z) - new Vector2(q.x, q.z).normalized * 9 + new Vector2(2.4f, 0), .1f), yaw);
        for (int i = 0; i < 8; i++) { Hands(); yield return -1f; } best.Use(); while (true) { Hands(); if (Clock > .6f && Clock < .7f) H.Rig.Hop(2); var back = Turn(Vector3.back, yaw - 30 + Clock * 7); Cam(q + back * 15 + Vector3.up * (1.6f + Clock * .9f), q + Vector3.up * (3.6f + Clock * 1.0f), 60); yield return 0f; }
    }

    /// <summary>The story moves the camera itself.</summary>
    static IEnumerator Wake() { DevStory.EndNow(); while (true) yield return 0f; }
    static IEnumerator Party() { DevStory.EndNow(); DevStory.Next(); while (true) yield return 0f; }
    /// <summary>Whatever the robot is doing, as the player sees it.</summary>
    static IEnumerator Free() { while (true) yield return 0f; }

    [DefaultExecutionOrder(30000)]
    class Cameraman : MonoBehaviour
    {
        public string Name; public float Left, Clock; public IEnumerator Scene; int n; string folder;
        void Start() { folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../../build/film/" + Name)); if (Directory.Exists(folder)) Directory.Delete(folder, true); Directory.CreateDirectory(folder); Time.captureFramerate = 30; }
        void LateUpdate()
        {
            if (folder == null || !Scene.MoveNext()) return; if (Scene.Current is float f && f < 0) return; // still getting ready
            Dev.Shot($"../film/{Name}/{n++:00000}"); Clock += 1 / 30f; if ((Left -= 1 / 30f) <= 0) Destroy(gameObject);
        }
        void OnDestroy() { Time.captureFramerate = 0; Controls.Robot = false; Controls.TouchMove = default; Controls.TouchPunch = Controls.TouchRun = false; Array.Clear(Controls.TouchHeld, 0, Controls.TouchHeld.Length); if (V) V.Eye.Borrowed = false; }
    }
}
