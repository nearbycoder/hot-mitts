using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using HotMitts;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>Tries the camera: in hard places, in falls, and at hundreds of spots at once. For example tools/look.sh "DevEye.Wide 1.78" "DevEye.At 5.97 14.41 22 -20" "Shot one", or STAGE=25 tools/look.sh "DevEye.Survey 400 1".</summary>
public static class DevEye
{
    static Valley V => Valley.Now; static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
    static Holder hold; static Holder Hold => hold ? hold : hold = new GameObject("hold").AddComponent<Holder>();

    /// <summary>The shape of the picture for the camera, as on a screen of that shape.</summary>
    public static void Wide(string aspect) => Hold.Aspect = F(aspect);
    /// <summary>Coalby at a spot, on the ground, and the view as the player would have turned it.</summary>
    public static string At(string x, string z, string yaw, string pitch) { var p = Ground.On(new Vector2(F(x), F(z)), .1f); V.Hero.Put(p, F(yaw)); Physics.SyncTransforms(); V.Eye.Want = 7.4f; V.Eye.Snap(V.Hero.Chest + Vector3.up * .95f, F(yaw), F(pitch)); return Say(); }
    /// <summary>The picture level: 0 light, 1 middle, 2 full. The meadows follow with the next valley.</summary>
    public static void Level(int n) { App.Me.Profile.quality = n; App.Me.Apply(); }
    /// <summary>Turns the view the way a hand does, over so many seconds.</summary>
    public static void Turn(string yaw, string pitch, string seconds) { Hold.Yaw0 = V.Eye.Yaw; Hold.Pitch0 = V.Eye.Pitch; Hold.Yaw1 = F(yaw); Hold.Pitch1 = F(pitch); Hold.Len = F(seconds); Hold.T = 0; }
    /// <summary>Where the camera is and where Coalby is in the picture: (0, 0) is the bottom left, (1, 1) the top right.</summary>
    public static string Say()
    {
        var c = V.Eye.Cam; var p = V.Eye.T.position; c.aspect = Hold.Aspect; var head = c.WorldToViewportPoint(V.Hero.Chest + Vector3.up * .5f); var feet = c.WorldToViewportPoint(V.Hero.Feet);
        return $"far {(p - V.Hero.Chest).magnitude:0.00} arm {V.Eye.Arm:0.00} over ground {p.y - Ground.At(p.x, p.z):0.00} head {head.x:0.00} {head.y:0.00} feet {feet.x:0.00} {feet.y:0.00} in {Inside(p)} pitch {V.Eye.Pitch:0} real {Mathf.DeltaAngle(0, V.Eye.T.eulerAngles.x):0} y {V.Hero.Feet.y:0.0} vy {V.Hero.Speed.y:0.0} ground {V.Hero.Ground_}";
    }
    static readonly Collider[] hits = new Collider[16];
    /// <summary>What the camera is stuck in; ~ marks things it may look through.</summary>
    static string Inside(Vector3 p)
    {
        if (p.y < Ground.At(p.x, p.z) + .1f) return "earth"; foreach (int i in V.Ice.Near(p, 3.2f)) if (V.Ice.State[i] == 1 && V.Ice.Gap(i, p) < .02f) return "ice";
        Physics.queriesHitBackfaces = true; string o = "-"; int n = Physics.OverlapSphereNonAlloc(p, .12f, hits, On.Things, QueryTriggerInteraction.Ignore); if (n > 0) o = Name(hits[0]);
        // in a closed house there is a wall in every direction, seen from behind
        else { int back = 0; string who = null; foreach (var d in Ways) if (Physics.Raycast(p, d, out var h, 12, On.Things, QueryTriggerInteraction.Ignore) && Vector3.Dot(h.normal, d) > 0) { back++; who = Name(h.collider); } if (back >= 5) o = who; }
        Physics.queriesHitBackfaces = false; return o;
    }
    /// <summary>How big everything solid is.</summary>
    public static string Sizes() { var seen = new Dictionary<string, string>(); foreach (var c in UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsSortMode.None)) if (c.gameObject.layer is On.Props or On.Slim) { var n = Name(c); var b = c.bounds; if (!seen.ContainsKey(n)) seen[n] = $"{n,-14} {c.GetType().Name,-16} {b.size.x:0.0} {b.size.y:0.0} {b.size.z:0.0} layer {c.gameObject.layer}"; } return string.Join("\n", seen.Values.OrderBy(q => q)); }
    static readonly Vector3[] Ways = { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back };
    static string Name(Collider c) => (c.gameObject.layer == On.Slim ? "~" : "") + (c.transform.parent && c.transform.parent.name is not ("scenery" or "valley") ? c.transform.parent : c.transform).name;

    /// <summary>Puts Coalby at so many spots, looks in a random direction at six heights, and counts what goes wrong.</summary>
    public static string Survey(int n, int seed)
    {
        var r = new Rnd(seed); int all = 0, near = 0, close = 0, earth = 0, ice = 0, wall = 0, off = 0, big = 0; var worst = new List<(float, string)>(); var what = new Dictionary<string, int>(); var c = V.Eye.Cam; float sum = 0; V.Eye.Want = 7.4f;
        for (int i = 0; i < n; i++)
        {
            float a = r.Range(0f, 360f), d = i % 3 == 0 ? r.Range(2f, 19f) : r.Range(10f, 100f); var p = Quaternion.Euler(0, a, 0) * Vector3.forward * d; bool low = r.Chance(.5f); p.y = (low ? Ground.At(p.x, p.z) : V.FloorAt(new Vector3(p.x, 60, p.z))) + .1f; if (Physics.CheckSphere(p + Vector3.up * .8f, .5f, On.Solid, QueryTriggerInteraction.Ignore)) { i--; if (r.Chance(.002f)) i++; continue; }
            V.Hero.Put(p, 0); Physics.SyncTransforms(); float yaw = r.Range(0f, 360f);
            foreach (float pitch in new[] { -38f, -22, -5, 14, 32, 60 })
            {
                V.Eye.Snap(V.Hero.Chest + Vector3.up * .95f, yaw, pitch); c.aspect = Hold.Aspect; var at = V.Eye.T.position; float far = (at - V.Hero.Chest).magnitude; sum += far; all++; var head = c.WorldToViewportPoint(V.Hero.Chest + Vector3.up * .5f); var chest = c.WorldToViewportPoint(V.Hero.Chest); string inside = Inside(at);
                if (far < 2.2f) close++; if (far < 3.2f) near++; if (head.z < 0 || head.y < .04f || head.y > 1 || head.x < 0 || head.x > 1) off++; if (inside == "earth") earth++; else if (inside == "ice") ice++; else if (inside != "-") { if (inside[0] != '~') wall++; what[inside] = what.TryGetValue(inside, out int k) ? k + 1 : 1; }
                worst.Add((inside[0] is '-' or '~' or 'i' ? far : far - 99, $"{p.x:0.0} {p.z:0.0} y {p.y:0.0} yaw {yaw:0} pitch {pitch:0} far {far:0.00} head {head.x:0.00} {head.y:0.00} in {inside}"));
            }
        }
        var o = new StringBuilder($"{all} looks: mean {sum / all:0.00} m, nearer than 3.2 m {100f * near / all:0.0} %, nearer than 2.2 m {100f * close / all:0.0} %, Coalby out of the picture {100f * off / all:0.0} %, in the earth {earth}, in ice {ice}, in walls {wall} ({string.Join(", ", what.OrderByDescending(q => q.Value).Take(8).Select(q => q.Key + " " + q.Value))})\n");
        foreach (var (_, s) in worst.OrderBy(q => q.Item1).Take(14)) o.Append(s).Append('\n'); return o.ToString();
    }

    /// <summary>Writes down what the camera does, every so many seconds: read it with DevEye.Log.</summary>
    public static void Note(string every) { Hold.Every = F(every); Hold.Lines.Clear(); Hold.Next = 0; }
    public static string Log() { Hold.Every = 0; return string.Join("\n", Hold.Lines); }

    /// <summary>Digs a way into the ice, from one spot to another, so many metres wide, and leaves Coalby at its end.</summary>
    public static string Dig(string x0, string z0, string x1, string z1, string wide, string yaw, string pitch)
    {
        var a = new Vector2(F(x0), F(z0)); var b = new Vector2(F(x1), F(z1)); float w = F(wide); int gone = 0; for (float k = 0; k <= 1; k += .5f / (b - a).magnitude) { var q = Ground.On(Vector2.Lerp(a, b, k), 1.1f); foreach (int i in V.Ice.Near(q, 4).ToArray()) if (V.Ice.Gap(i, q) < w && V.Ice.Hit(i, 99999, q, Cause.Own)) gone++; }
        V.Hero.Put(Ground.On(b, .1f), F(yaw)); Physics.SyncTransforms(); V.Eye.Want = 7.4f; V.Eye.Snap(V.Hero.Chest + Vector3.up * .95f, F(yaw), F(pitch)); return gone + " blocks; " + Say();
    }

    /// <summary>Counts, for as long as it runs, what the camera goes through while somebody plays: read it with DevEye.Seen.</summary>
    public static void Watch() { var h = Hold; h.Frames = h.Close = h.Ice = h.Wall = h.Earth = h.Off = 0; h.Rises.Clear(); h.Nods.Clear(); h.Lines.Clear(); h.Seeing = true; h.WasY = float.NaN; }
    public static string Seen() { var h = Hold; h.Seeing = false; float n = Mathf.Max(1, h.Frames) / 100f; return $"{h.Frames} frames: nearer than 2.5 m {h.Close / n:0.0} %, Coalby out of the picture {h.Off / n:0.0} %, in ice {h.Ice / n:0.0} %, in walls {h.Wall / n:0.0} %, in the earth {h.Earth / n:0.0} %, lifts in m/s (middle / 95 % / 99 % / most) {Holder.Spread(h.Rises)}, tilts in degrees/s {Holder.Spread(h.Nods)}"; }

    /// <summary>How long one picture of this size takes from the order to the finished picture, in milliseconds: the middle of so many.</summary>
    public static string Cost(int width, int height, int times)
    {
        int msaa = QualitySettings.renderPipeline is UniversalRenderPipelineAsset pipe ? pipe.msaaSampleCount : 1; var c = V.Eye.Cam; var rt = RenderTexture.GetTemporary(new RenderTextureDescriptor(width, height, RenderTextureFormat.ARGB32, 24) { sRGB = true, msaaSamples = msaa }); c.aspect = width / (float)height; var req = new UniversalRenderPipeline.SingleCameraRequest { destination = rt }; var one = new Texture2D(1, 1, TextureFormat.RGBA32, false); var took = new List<double>(); var w = new System.Diagnostics.Stopwatch();
        for (int i = 0; i < times + 5; i++) { w.Restart(); RenderPipeline.SubmitRenderRequest(c, req); RenderTexture.active = rt; one.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); RenderTexture.active = null; if (i >= 5) took.Add(w.Elapsed.TotalMilliseconds); }
        RenderTexture.ReleaseTemporary(rt); UnityEngine.Object.DestroyImmediate(one); took.Sort(); return $"{width} x {height}, {msaa} samples: best {took[0]:0.00}, a tenth under {took[took.Count / 10]:0.00}, half under {took[took.Count / 2]:0.00} ms";
    }
    /// <summary>What the camera's own thinking costs in a frame, in microseconds, and the garbage it leaves.</summary>
    public static string Think(int times) { var e = V.Eye; var at = V.Hero.Chest + Vector3.up * .95f; e.Tick(at, Vector3.zero, true, .0001f); long mem = GC.GetAllocatedBytesForCurrentThread(); var w = System.Diagnostics.Stopwatch.StartNew(); for (int i = 0; i < times; i++) e.Tick(at, Vector3.zero, true, .0001f); return $"{w.Elapsed.TotalMilliseconds * 1000 / times:0.0} us, {(GC.GetAllocatedBytesForCurrentThread() - mem) / (float)times:0.0} bytes"; }
    /// <summary>Where Coalby stands on top of the Sunstalk, as seen from the camera: 90 is right of the bud, 180 in front of it.</summary>
    public static string Crown() { var d = (V.Hero.Feet - GameObject.Find("stalk top").transform.position).Flat(); return $"{d.magnitude:0.00} m from the stem, at {Mathf.DeltaAngle(0, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg - V.Eye.Yaw):0} to a view of {V.Eye.Yaw:0}, {V.Hero.Feet.y - V.Village.Stalk.TopAt.y:0.00} m above it"; }

    /// <summary>Coalby so many metres from a geyser (0 to 5), which blows as if the clockwork had done it; byHand: as if he had knocked on the lid.</summary>
    public static string Blow(int i, string far, string side, string pitch, int byHand) { var g = V.Finds.Geysers[i]; var d = Quaternion.Euler(0, F(side), 0) * -g.At.Flat().normalized; var p = g.At + d * F(far); At(p.x.ToString(CultureInfo.InvariantCulture), p.z.ToString(CultureInfo.InvariantCulture), (Mathf.Atan2(-d.x, -d.z) * Mathf.Rad2Deg).ToString(CultureInfo.InvariantCulture), pitch); g.Opened = true; g.Wait = 0; V.Eye.Rest = 0; if (byHand != 0) g.Use(); else g.Blow(); return Say(); }
    /// <summary>Coalby beside the trunk of the n-th prop whose name starts like this, looking past it.</summary>
    public static string Under(string model, int n, string far, string yaw, string pitch) { var q = Plan.Props.Where(o => o.Model.StartsWith(model) && o.At.magnitude < 95).OrderBy(o => o.At.magnitude).ElementAt(n); var p = q.At + (Quaternion.Euler(0, F(yaw), 0) * Vector3.back * F(far)).XZ(); return $"{q.Model} {q.At} " + At(p.x.ToString(CultureInfo.InvariantCulture), p.y.ToString(CultureInfo.InvariantCulture), yaw, pitch); }
    /// <summary>Coalby high up in the air beside the Sunstalk or over a spot.</summary>
    public static string Drop(string x, string y, string z, string yaw, string pitch) { var p = new Vector3(F(x), Ground.At(F(x), F(z)) + F(y), F(z)); V.Hero.Put(p, F(yaw)); V.Eye.Want = 7.4f; V.Eye.Snap(V.Hero.Chest + Vector3.up * .95f, F(yaw), F(pitch)); return Say(); }

    [DefaultExecutionOrder(-20000)]
    class Holder : MonoBehaviour
    {
        public float Aspect = 1600 / 900f, Yaw0, Yaw1, Pitch0, Pitch1, Len, T, Every, Next, WasY, WasNod; public int Frames, Close, Ice, Wall, Earth, Off; public bool Seeing; public readonly List<string> Lines = new List<string>(); float clock;
        void LateUpdate() { if (!V || !V.Ready) return; V.Eye.Cam.aspect = Aspect; float dt = Mathf.Min(Time.unscaledDeltaTime, .05f); if (Len > 0) { T += dt / Len; V.Eye.Yaw = Mathf.Lerp(Yaw0, Yaw1, Mathf.Clamp01(T)); V.Eye.Pitch = Mathf.Lerp(Pitch0, Pitch1, Mathf.Clamp01(T)); if (T >= 1) Len = 0; } clock += dt; if (Seeing) See(dt); if (Every > 0 && clock > Next) { Next = clock + Every; Lines.Add($"{clock:0.00} " + Say()); } }
        void See(float dt)
        {
            var e = V.Eye; if (e.Borrowed || !V.Playing || V.Paused || dt <= 0) { WasY = float.NaN; return; } var p = e.T.position; Frames++; if ((p - V.Hero.Chest).magnitude < 2.5f) Close++; var c = e.Cam.WorldToViewportPoint(V.Hero.Chest + Vector3.up * .5f); if (c.z < 0 || c.y < .02f || c.y > 1 || c.x < 0 || c.x > 1) Off++; string i = Inside(p); if (i == "ice") Ice++; else if (i == "earth") Earth++; else if (i != "-" && i[0] != '~') Wall++; if (i == "earth" || i != "-" && i != "ice" && i[0] != '~') if (Lines.Count < 12) Lines.Add($"{i} {p} land {Ground.At(p.x, p.z):0.00} Coalby {V.Hero.Feet} yaw {e.Yaw:0} " + Say());
            // how restless it is: by how many metres and degrees the ground, the ice and the falls move the view, in steps of a tenth of a second
            window += dt; if (window < .1f) return; float up = Of("lift"), nod = Of("tilt") + Of("fall"); if (!float.IsNaN(WasY) && window < .2f) { Rises.Add(Mathf.Abs(up - WasY) / window); Nods.Add(Mathf.Abs(nod - WasNod) / window); } WasY = up; WasNod = nod; window = 0;
        }
        float window; public readonly List<float> Rises = new List<float>(), Nods = new List<float>(); static float Of(string field) => (float)typeof(Eye).GetField(field, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(V.Eye);
        public static string Spread(List<float> l) { if (l.Count == 0) return "-"; l.Sort(); return $"{l[l.Count / 2]:0.0} / {l[l.Count * 19 / 20]:0.0} / {l[l.Count * 99 / 100]:0.0} / {l[^1]:0.0}"; }
    }
}
