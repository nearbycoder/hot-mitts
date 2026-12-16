using System.Globalization;
using System.Reflection;
using HotMitts;
using UnityEngine;

/// <summary>Coalby's poses from all sides, to look at them: a pose is held for one picture, without waiting for the game. For example tools/look.sh "Size 640 640" "DevHero.Stand 1 -6 200" DevHero.Alone "DevHero.Dress 1.65 0 .5 1" "DevHero.Pic one cheer 5 180 8 8".</summary>
public static class DevHero
{
    static Valley V => Valley.Now; static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
    static float plump = 1, load = 0, puffs = 0, yaw0 = 180; static bool gold;
    /// <summary>Plump (1 to 1.77), golden or not, how full the basket and the net are.</summary>
    public static string Dress(string p, string g, string l, string n) { plump = F(p); gold = g == "1"; load = F(l); puffs = F(n); return "ok"; }
    public static string Stand(string x, string z, string yaw) { yaw0 = F(yaw); V.Hero.Put(Ground.On(new Vector2(F(x), F(z)), .05f), yaw0); return "ok"; }

    /// <summary>Helpers out of the picture.</summary>
    public static string Alone() { foreach (var h in V.Crew.All) h.Doll.Go.SetActive(false); foreach (var n in V.Finds.Neighbours) if (n.P != null) n.P.Go.SetActive(false); return "ok"; }
    static void Old(Rig r, string f) => typeof(Rig).GetField(f, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).SetValue(r, 9f);
    static void Pose(string pose, float at)
    {
        var r = V.Hero.Rig; r.Plump = plump; r.Golden = gold; r.Load = load; r.Net = puffs; r.Float = r.Flop = r.Throwing = false; r.Cheer = 0; r.Cold = 0; r.Frozen = 0; r.Heat = 1; Old(r, "tootT"); Old(r, "hugT"); r.MittGlow = 0; const float d = 1 / 60f;
        void Go(int n, Vector3 local, float speed, bool ground, float rise) { for (int i = 0; i < n; i++) r.Tick(local, speed, 6, ground, rise, 0, d); }
        Go(90, default, 0, true, 0); var ahead = new Vector3(0, 0, 1);
        switch (pose)
        {
            case "run": Go(60 + (int)at, ahead, 6, true, 0); break;
            case "jump": r.Hop(1); for (int i = 0; i < (int)at; i++) r.Tick(ahead * .6f, 4, 6, false, 9 - 23 * d * i, 0, d); break;
            case "glide": r.Float = true; Go(70, ahead, 12, false, -1.9f); break;
            case "flop": r.Flop = true; for (int i = 0; i < (int)at; i++) r.Tick(default, 1, 6, false, Mathf.Max(-38, 5 - 90 * d * i), 0, d); break;
            case "cheer": r.Cheer = 1; Go(60 + (int)at, default, 0, true, 0); break;
            case "hug": r.Hug(); Go((int)at, default, 0, true, 0); break;
            case "toot": r.Toot(); Go((int)at, default, 0, true, 0); break;
            case "cold": r.Cold = 1; Go(60, default, 0, true, 0); break;
            case "frozen": r.Cold = 1; r.Frozen = 1; Go(60, default, 0, true, 0); break;
            case "throw": r.Throwing = true; Go(9, default, 0, true, 0); break;
            case "jab": r.Jab(0, new Vector3(-.1f, 1.0f, 2.2f), .30f, plump > 1.45f); Go((int)at, default, 0, true, 0); break;
            case "jab2": r.Jab(1, new Vector3(.1f, 1.3f, 2.2f), .30f, plump > 1.45f); Go((int)at, ahead, 5, true, 0); break;
        }
        r.Skin(); if (V.Hero.transform.Find("dandelion") is Transform t) { t.gameObject.SetActive(pose == "glide"); t.localPosition = r.Grip; t.localScale = Vector3.one; t.localRotation = Quaternion.Euler(-4, 20, 3); }
    }
    // the outline of pot, lid and rail, turned around his middle: height, radius
    static readonly Vector2[] pot = { new(0, .45f), new(.14f, .48f), new(.30f, .625f), new(.46f, .675f), new(.62f, .665f), new(.77f, .60f), new(.86f, .55f), new(.94f, .56f), new(.965f, .628f), new(1.015f, .628f), new(1.05f, .57f), new(1.052f, 0) };
    static float Wide(float y) { if (y < 0 || y > 1.052f) return 0; for (int i = 1; i < pot.Length; i++) if (y <= pot[i].x) { var a = pot[i - 1]; var b = pot[i]; return Mathf.Lerp(a.y, b.y, Mathf.InverseLerp(a.x, b.x, y)); } return 0; }
    /// <summary>How deep the mitts are inside pot and lid, in hundredths, the worst moment of each pose for all sizes; below 0 they are free by that much.</summary>
    public static string Clash()
    {
        var o = new System.Text.StringBuilder(); var r = V.Hero.Rig; var body = r.P["body"]; var was = (plump, gold, load, puffs);
        foreach (var (p, g) in new[] { (1f, false), (1.13f, false), (1.26f, false), (1.39f, false), (1.52f, false), (1.65f, false), (1.77f, true) })
        {
            plump = p; gold = g; load = 1; puffs = 1; o.Append($"{p:0.00} ");
            foreach (var pose in new[] { "idle", "run", "jump", "cheer", "throw", "hug", "cold", "glide", "flop" })
            {
                float worst = -9; string where = ""; int n = pose == "run" ? 14 : pose is "jump" or "hug" or "flop" ? 12 : pose == "cheer" ? 10 : 1;
                for (int f = 0; f < n; f++)
                {
                    Pose(pose, pose == "run" ? f * 3 : pose == "cheer" ? f * 2 : 2 + f * 3);
                    foreach (var name in new[] { "mitt_r", "mitt_l" })
                    {
                        var m = r.P[name]; var to = body.worldToLocalMatrix * m.localToWorldMatrix; float now = Mathf.Sin(Time.time * 2.3f + (name == "mitt_r" ? 0 : 1)) * .03f;
                        foreach (var v in m.GetComponent<MeshFilter>().sharedMesh.vertices) { var q = to.MultiplyPoint3x4(v); for (int k = -1; k < 2; k += 2) { float y = q.y + (pose is "idle" or "run" ? k * .03f - now : 0), w = Wide(y); if (w == 0) continue; float d = w - new Vector2(q.x, q.z).magnitude; if (y > .95f) d = Mathf.Min(d, 1.052f - y + (d > 0 ? 0 : 9)); if (d > worst) { worst = d; where = y > .93f ? "lid" : "pot"; } } }
                    }
                }
                o.Append($"  {pose} {worst * 100:0} {where}");
            }
            o.Append('\n');
        }
        (plump, gold, load, puffs) = was; return o.ToString();
    }
    static void Look(float yaw, float pitch, float arm, float up, float fov, float side = 0) { var c = V.Hero.Feet + Vector3.up * up; var q = Quaternion.Euler(pitch, yaw0 + yaw, 0); V.Eye.T.SetPositionAndRotation(c - q * Vector3.forward * arm + q * Vector3.right * side, q); V.Eye.Cam.fieldOfView = fov; }

    /// <summary>One picture: pose, moment, angle (0 = from behind, 180 = face), height and distance of the camera.</summary>
    public static string Pic(string name, string pose, string at, string yaw, string pitch, string arm)
    {
        V.Hero.transform.rotation = Quaternion.Euler(0, yaw0, 0); Pose(pose, F(at)); bool high = pose == "glide" || pose == "flop" || pose == "cheer"; Look(F(yaw), F(pitch), F(arm), high ? 1.5f : .95f, 30); var o = Dev.Shot(name); V.Hero.Rig.Cheer = 0; return o;
    }
    /// <summary>As the player sees him.</summary>
    public static string Play(string name, string pose, string at) { V.Hero.transform.rotation = Quaternion.Euler(0, yaw0, 0); Pose(pose, F(at)); Look(0, 14, 7.4f, 1.9f, 58, .95f); var o = Dev.Shot(name); V.Hero.Rig.Cheer = 0; return o; }

    /// <summary>Up in the air with a dandelion, seen from where the player sees him.</summary>
    public static string Air(string yaw, string pitch) { float y = F(yaw); V.Hero.Put(new Vector3(0, 26, 0) + Quaternion.Euler(0, y, 0) * Vector3.forward * 24, y); V.Hero.HasDandelion = true; V.Eye.Snap(V.Hero.Chest + Vector3.up * .95f, y, F(pitch)); Dev.Press("Jump", 1); Dev.Move("0", "1"); return "ok"; }
    /// <summary>Fills basket and net bit by bit and empties them again, with the camera close behind him.</summary>
    public static string Fill(string seconds) { var f = new GameObject("fill").AddComponent<Filler>(); f.Last = F(seconds); return "ok"; }
    [DefaultExecutionOrder(20000)]
    class Filler : MonoBehaviour { public float Last; float t, step; void Update() { var g = V.G; t += Time.deltaTime; if (t < Last) { if (t > step) { step += .12f; g.S.chips = Mathf.Min(g.BasketRoom, g.S.chips + g.BasketRoom / Mathf.Max(1, (int)(Last / .13f))); g.S.puffs = Mathf.Min(g.NetRoom, Mathf.RoundToInt(g.NetRoom * Mathf.Min(1, t / Last * 1.05f))); } } else { g.S.chips = 0; if (t > Last + .6f) g.S.puffs = 0; if (t > Last + 2) Destroy(gameObject); } } void LateUpdate() { var h = V.Hero; var q = Quaternion.Euler(16, h.Facing + 8, 0); V.Eye.T.SetPositionAndRotation(h.Feet + Vector3.up * 1.15f - q * Vector3.forward * 5, q); V.Eye.Cam.fieldOfView = 34; } }
}
