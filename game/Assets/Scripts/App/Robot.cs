#if UNITY_EDITOR || ROBOT
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace HotMitts
{
    /// <summary>
    /// Plays the game from the first punch to the end, with the same buttons as a person, to test it and to measure its pace. Development only.
    /// tools/editor.sh call Dev.Robot 8     (8 times as fast) writes build/robot.csv
    /// </summary>
    public class Robot : MonoBehaviour
    {
        Valley v; Game G => v.G; Hero H => v.Hero; Vector3 was; float stuck, think, pause, jumpFor, logWait, hop; int heap = -1; readonly StringBuilder log = new StringBuilder("minute,thaw,size,seeds_ever,chips_ever,patches,stalk,note,broken\n"); public string File, Doing = ""; float ever; readonly List<string> notes = new List<string>(); int lastSize, stalls; Vector3 goal; bool hasGoal; float tired, idle, skipBits; int target = -1; readonly HashSet<int> bad = new HashSet<int>(); Neighbour solving; readonly HashSet<int> skip = new HashSet<int>(); float skipT; public bool Done; Thing thing; float thingT;
        readonly Dictionary<Cause, int> broke = new Dictionary<Cause, int>(); readonly Dictionary<string, float> spent = new Dictionary<string, float>();

        public static Robot Run(string file) { var r = new GameObject("robot").AddComponent<Robot>(); r.File = file; r.v = Valley.Now; r.was = r.H.Feet; r.lastSize = r.G.S.size; Controls.Robot = true; r.v.Ice.Broken += (i, c, f) => { r.broke.TryGetValue(c, out int n); r.broke[c] = n + 1; }; r.G.Sewn += p => r.Note($"{Patches.Get(p).Name} {r.G.Level(p)}"); r.G.Found += k => r.Note("keepsake " + k); r.G.Grown += n => r.Note("SIZE " + n); return r; }
        void Note(string s) => notes.Add(s);
        void Line() { var s = G.S; log.Append((s.seconds / 60).ToString("0.00")).Append(',').Append(v.Thaw.ToString("0.0000")).Append(',').Append(s.size).Append(',').Append(s.tally.seeds).Append(',').Append(s.tally.chips).Append(',').Append(G.Owned).Append(',').Append(v.Village.Stalk.Height.ToString("0.0")).Append(',').Append(string.Join("; ", notes)).Append(','); foreach (var k in broke) log.Append(k.Key).Append(' ').Append(k.Value).Append("  "); broke.Clear(); log.Append('\n'); notes.Clear(); System.IO.File.WriteAllText(File, log.ToString()); }
        public string Report() { var b = new StringBuilder(); foreach (var k in spent) b.Append(k.Key).Append(' ').Append((k.Value / 60).ToString("0.0")).Append("  "); return $"{G.S.seconds / 60:0.0} min, thaw {v.Thaw:P1}, size {G.S.size}, seeds ever {G.S.tally.seeds}, patches {G.Owned}, frozen {G.S.tally.frozen}, stalls {stalls}, now: {Doing} | {b}"; }

        /// <summary>A development player started with ROBOT_FILE=file.csv [ROBOT_MINUTES=120] [ROBOT_MODE=0] plays by itself as fast as the processor can, and leaves when it is done. See tools/sim.sh.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void FromCommandLine()
        {
            string Arg(string name, string or) => System.Environment.GetEnvironmentVariable("ROBOT_" + name) is { Length: > 0 } x ? x : or; Application.SetStackTraceLogType(LogType.Log, StackTraceLogType.None); Debug.Log("[robot] args " + string.Join(" ", System.Environment.GetCommandLineArgs())); var file = Arg("FILE", null); if (file == null) return; Application.runInBackground = true; Application.SetStackTraceLogType(LogType.Log, StackTraceLogType.None); Debug.Log("[robot] hello");
            App.Me.StartCoroutine(Alone(file, float.Parse(Arg("MINUTES", "150")), (Mode)int.Parse(Arg("MODE", "0"))));
        }
        static readonly int[] Stages = { 2, 10, 25, 40, 55, 70, 85, 97 };
        static System.Collections.IEnumerator Alone(string file, float most, Mode mode)
        {
            while (App.Me.Loading || App.Me.V == null || !App.Me.V.Ready) yield return null; App.Me.Profile.cleared = true; App.Me.Begin(mode, true); yield return null; while (App.Me.Loading || !App.Me.Playing) yield return null;
            QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; Time.captureDeltaTime = 1 / 30f; Valley.Haste = 1.5f; var r = Run(file); float next = 1; var began = System.Diagnostics.Stopwatch.StartNew(); float ended = -1; int shots = 0; Debug.Log("[robot] starts");
            while (true) { float m = (float)(r.G.S.seconds / 60); if (m >= next) { next = Mathf.Floor(m) + 1; Debug.Log($"[robot] {began.Elapsed.TotalSeconds:0}s {r.Report()}"); } if (r.G.S.finished && ended < 0) ended = m + 1; while (shots < Stages.Length && App.Me.V.Thaw * 100 >= Stages[shots]) { App.Me.V.Keep(); System.IO.File.WriteAllText($"{file}.{Stages[shots++]}.json", JsonUtility.ToJson(r.G.S)); } if (m > most || ended > 0 && m > ended) break; if (App.Me.V.Paused) App.Me.Pause(false); yield return null; }
            r.Line(); System.IO.File.WriteAllText(file, r.log.ToString()); Debug.Log("[robot] done " + r.Report()); Application.Quit();
        }

        void Press(Act a, bool on) => Controls.TouchHeld[(int)a] = on;
        void OnDestroy() { Controls.Robot = false; Controls.TouchMove = default; Controls.TouchPunch = Controls.TouchRun = false; for (int i = 0; i < Controls.TouchHeld.Length; i++) Controls.TouchHeld[i] = false; }

        void Update()
        {
            if (!v || !v.Ready || !v.Playing || v.Paused) return; float dt = Mathf.Min(Time.deltaTime, .05f); if (dt <= 0) return;
            skipBits -= dt; logWait -= dt; if (logWait < 0) { logWait = 15; Line(); } spent.TryGetValue(Doing, out var q); spent[Doing] = q + dt;
            Controls.TouchMove = default; Controls.TouchPunch = Controls.TouchRun = false; for (int i = 0; i < Controls.TouchHeld.Length; i++) Controls.TouchHeld[i] = false; skipT -= dt; if (skipT < 0) { skipT = 200; skip.Clear(); }
            if (v.UI.Busy && !v.UI.Table.Open) { if (v.UI.Quilt.Open) v.UI.Quilt.Close(); return; } if (H.Frozen || H.Riding) { Doing = "frozen or riding"; return; } if (pause > 0) { pause -= dt; if (solving != null) H.Warmth += v.ColdNow * dt; /* a puzzle keeps the cold away */ if (pause <= 0 && solving != null) { solving.Thaw(); Note("free " + Neighbour.All[solving.Index].name); solving = null; } return; }
            if (Shop()) return; Choose(); if (hasGoal) Walk(goal, dt); Tricks();
        }

        // ---- shopping: what a sensible player would buy next ---------------------------------------------

        static readonly Dictionary<P, float> Taste = new Dictionary<P, float> { { P.Stuffing, .45f }, { P.Crackle, .75f }, { P.Basket, .7f }, { P.Net, .8f }, { P.Coal, .9f }, { P.Breath, 1.0f }, { P.Quick, .9f }, { P.Backdraft, .6f }, { P.PocketSun, .5f }, { P.SecondHelping, .6f }, { P.Popcorn, .8f }, { P.Toastie, .6f }, { P.Cuppa, .9f }, { P.HeatWave, .7f }, { P.Bellows, .6f }, { P.BigToot, 1.8f }, { P.SteamHop, 1.1f } };
        bool Shop()
        {
            if (!H.Home) return false; bool any = false;
            if (v.Night.On && !v.Night.Fed && v.Night.Enough && (v.Night.Left < v.Night.Length * .5f || G.Purse(v.Night.Wants) > v.Night.Need * 2)) { Note($"{v.Night.Title} paid with {v.Night.Left:0} s left"); v.Night.Feed(); pause = 2; return true; } if ((Keep(Coin.Spool) == 0 || G.S.spools - G.NextSizePrice >= Keep(Coin.Spool)) && G.Grow()) { pause = 4; return true; }
            for (int c = 0; c < 2; c++)
            {
                P best = P.Count; float cost = 1e9f; foreach (var p in Patches.All) { if ((p.Coin == Coin.Seed) != (c == 0)) continue; var can = G.Ask(p.Id); if (can is Game.Can.Full or Game.Can.Small or Game.Can.Locked) continue; float k = p.Price[G.Level(p.Id)] * (Taste.TryGetValue(p.Id, out var t) ? t : 1.2f); if (k < cost) { cost = k; best = p.Id; } }
                if (best != P.Count && Patches.Get(best) is var q && G.Purse(q.Coin) - q.Price[G.Level(best)] < Keep(q.Coin)) continue; if (best != P.Count && G.Ask(best) == Game.Can.Yes && (c == 1 || !WantGeyser())) { G.Sew(best); pause = 2.5f; any = true; }
            }
            return any;
        }
        /// <summary>What the hearth will want tonight.</summary>
        int Keep(Coin c) => v.Night.On && !v.Night.Fed && v.Night.Wants == c && v.Night.Left < v.Night.Length * .8f ? v.Night.Need : 0;
        bool WantSpool => Keep(Coin.Spool) > G.S.spools || G.S.size >= 7 || G.S.spools < G.NextSizePrice && G.Owned >= G.NextSizePatches - 4;
        bool WantGeyser() { if (G.S.size < 3 || G.GeysersOpen >= 6) return false; int price = Game.GeyserPrice[G.GeysersOpen]; return G.S.seeds >= price && G.S.seeds < price * 2.5f && G.S.size * 1.2f > G.GeysersOpen + 2; }

        // ---- what to do now ------------------------------------------------------------------------------

        void Choose()
        {
            var me = H.Feet; hasGoal = false; float home = me.Flat().magnitude, back = Mathf.Max(0, home - v.HomeRadius) / G.RunSpeed * 1.25f + 5 + me.y * .08f; back *= Mathf.Max(1, v.ColdNow) * (G.S.mode == Mode.LongNight ? 1.7f : 1); var s = G.S;
            if (!H.Home && H.Warmth < 7 && G.Has(K.SnowGlobe) && H.HomeLeft <= 0) Press(Act.Home, Time.frameCount % 2 == 0); if (!H.Home && H.Warmth < back) { To("going home: cold", v.HomeSpot); return; }
            if (H.Home && H.Warmth < G.WarmthMax * .97f && s.chips == 0 && s.puffs == 0) { Doing = "warming up"; if (v.Loose.Lying(Bit.Seed) == 0) return; }
            if (H.Home)
            {
                if (s.chips >= Game.ChipsPerPuff || s.chips > 0 && s.kettleQueue % 10 != 0) { To("to the Kettle", v.Loose.Goals[v.KettleGoal].Where().Flat() * .93f); return; }
                if (s.puffs > 0 && (s.puffs >= G.NetRoom || s.puffs + s.stalkQueue >= 3 || !Find(Bit.Puff, 24, out _))) { To("to the stalk", Ground.On(Plan.Planter).Flat() * .78f); return; }
                if (Find(Bit.Seed, 30, out var p) || Find(Bit.Button, 30, out p) || Find(Bit.Spool, 30, out p)) { To("picking up seeds", p); return; }
                if (s.puffs < G.NetRoom && Find(Bit.Puff, 26, out p)) { To("picking up puffs", p); return; }
                if (s.kettleQueue >= 10 && G.Cuppas == 0 && s.kettleQueue / G.BatchChips * G.BoilSeconds < 6 && s.puffs < G.NetRoom) { Doing = "waiting for the Kettle"; return; }
                if (G.NeedsSignal && s.spools >= G.NextSizePrice && v.Village.Stalk.Height > 4) { if (v.OnStalk) { Doing = "tooting at the Sun"; Press(Act.Toot, Time.frameCount % 2 == 0); return; } To("to the stalk", Ground.On(Plan.Planter).Flat() * .78f); if ((me - v.Village.Stalk.At).magnitude < 4.4f) v.Village.Stalk.Use(); return; }
                if (v.OnStalk && (v.Ice.Alive > 0 || s.finished)) { To("off the stalk", v.HomeSpot); return; }
            }
            if (Find(Bit.Button, 40, out var b) || Find(Bit.Spool, 40, out b) || Find(Bit.Seed, 14, out b)) { To("picking up finds", b); return; }
            // finds that lie open
            foreach (var t in v.Things)
            {
                float d = (t.At - me).magnitude, trip = (((t.At - me).magnitude + t.At.Flat().magnitude) / G.RunSpeed * 1.2f + 8) * Mathf.Max(1, v.ColdNow) * (G.S.mode == Mode.LongNight ? 1.4f : 1); if (trip > H.Warmth || d > (t is Neighbour ? 45 : 24) || G.S.seconds < 240 || s.chips > G.BasketRoom * .6f && !H.Home) continue; bool open = t is Hamper h && !h.Done && v.Ice.Near(t.At, 2.6f).Count < 3 || t is Keepsake k && !k.Done && v.Ice.Near(t.At, 1.8f).Count < 4 || t is Neighbour n && !n.Free && !n.Buried && WantSpool || t is Geyser g && !g.Opened && WantGeyser() && v.Ice.Near(t.At, 2).Count < 5 || t is Geyser g2 && g2.Opened && g2.Wait <= 0 && !G.Has(P.Clockwork) && d < 45 && v.Ice.Closest(t.At, 18) >= 0; if (!open || skip.Contains(v.Things.IndexOf(t))) continue;
                if (t != thing) { thing = t; thingT = 0; } thingT += Time.deltaTime; if (thingT > 5 + d / G.RunSpeed * 2.5f + (t is Hamper ? 2 : 0)) { skip.Add(v.Things.IndexOf(t)); thing = null; continue; }
                To("to a " + t.GetType().Name, t.At); if (d < t.Reach * .9f) { if (t is Neighbour who) { solving = who; pause = 22; Doing = "solving a puzzle"; } else { t.Use(); pause = .35f; } } return;
            }
            if (s.chips >= G.BasketRoom * .92f && G.Mokas < 2 && !(G.Has(P.FlashBoil) && H.FlashLeft < 4 && s.puffs < G.NetRoom * .6f)) { To("going home: full", v.HomeSpot); return; } if (s.puffs >= G.NetRoom && s.chips >= G.BasketRoom * .9f) { To("going home: full", v.HomeSpot); return; }
            if (s.chips < G.BasketRoom * .9f && Find(Bit.Chip, 7, out var c) && (c - me).magnitude > G.PickRadius) { To("picking up chips", c); Controls.TouchPunch = v.Ice.Closest(H.Chest, 2.3f) >= 0; return; }
            Mine(back);
        }

        bool Find(Bit what, float most, out Vector3 at) { at = default; return (skipBits <= 0 || H.Home) && v.Loose.Pile(what, H.Feet, most, out at, 2000); }

        void Mine(float back)
        {
            var me = H.Feet; think -= .02f; if (heap < 0 || v.Ice.HeapLeft[heap] == 0 || think < 0)
            {
                think = 6; float best = -1; int was = heap; for (int h = 0; h < Plan.Heaps.Count; h++) { if (v.Ice.HeapLeft[h] == 0) continue; var H_ = Plan.Heaps[h]; float far = Mathf.Max(0, H_.At.magnitude - v.HomeRadius - H_.R * .7f), time = G.WarmthMax - 2 * far / G.RunSpeed - 4; if (time < 6 && G.WarmthMax < 100) continue; float hp = IceField.Toughness[H_.Kind] * H_.Block, hits = Mathf.Ceil(hp / G.PunchDamage), per = hits / G.PunchesPerSecond + .25f; float rate = IceField.Worth[H_.Kind] * (1 + G.CrackleJumps * .7f) / per; float fill = G.BasketRoom / rate, trip = Mathf.Min(fill, time) + 2 * far / G.RunSpeed + 8; float score = Mathf.Min(G.BasketRoom, rate * Mathf.Min(fill, time)) / trip * (h == was ? 1.25f : 1) * (Guest(h) != null && G.S.size < 7 ? 1.7f : 1) / (1 + (H_.At - me.XZ()).magnitude / 160f); if (score > best) { best = score; heap = h; } }
                if (best < 0) { best = 1e9f; for (int h = 0; h < Plan.Heaps.Count; h++) if (v.Ice.HeapLeft[h] > 0 && Plan.Heaps[h].At.magnitude < best) { best = Plan.Heaps[h].At.magnitude; heap = h; } }
            }
            if (v.Ice.Alive <= 0) { Doing = "waking the Sun"; if (v.OnStalk) Press(Act.Toot, Time.frameCount % 2 == 0); else { To("to the stalk", Ground.On(Plan.Planter).Flat() * .78f); if ((me - v.Village.Stalk.At).magnitude < 4.4f) v.Village.Stalk.Use(); } if (G.S.finished && !Done) { Done = true; Note("THE END"); Line(); } return; }
            var guest = WantSpool && G.S.size < 7 ? Guest(heap) : null; var toward = guest == null ? default : (guest.At + Vector3.up - H.Chest).normalized; target = v.Ice.Closest(H.Chest, 60, i => v.Ice.Heap[i] == heap && !bad.Contains(i) && (guest == null || Vector3.Dot((v.Ice.At[i] - H.Chest).normalized, toward) > .35f)); if (target < 0) target = v.Ice.Closest(H.Chest, 60, i => v.Ice.Heap[i] == heap); if (target < 0) { var q = Plan.Heaps[heap].At; To("to " + Plan.Heaps[heap].Name, Ground.On(q)); return; }
            var at = v.Ice.At[target]; float gap = v.Ice.Gap(target, H.Chest); Doing = "punching"; Aim(at); if (gap > 1.7f) { To(gap > 12 ? "walking to the ice" : "punching", at); Doing = gap > 12 ? "walking to the ice" : "punching"; } if (gap < 2.6f) { Controls.TouchPunch = true; Tire(); } if (at.y - H.Chest.y > 1.6f && (at - H.Chest).Flat().magnitude < 3.2f) Press(Act.Jump, Time.frameCount % 10 < 5);
        }
        Neighbour Guest(int h) { foreach (var n in v.Finds.Neighbours) if (!n.Free && Plan.Neighbours[n.Index].Heap == h) return n; return null; }
        void Tire() { if (H.Breath < .3f) tired = 1; if (tired > 0) { tired -= .02f; Controls.TouchPunch = H.Breath > G.BreathMax * .5f; if (H.Breath > G.BreathMax * .7f) tired = 0; } }

        void Tricks()
        {
            var s = G.S; if (G.Has(P.FlashBoil) && H.FlashLeft <= 0 && s.chips >= Mathf.Min(G.BasketRoom * .6f, (G.NetRoom - s.puffs) * 10) && G.NetRoom - s.puffs >= Mathf.Min(3, G.NetRoom) && s.chips >= 10) Press(Act.Flash, true);
            if (G.Has(P.Backdraft) && H.FireLeft <= 0 && heap >= 0 && v.Ice.HeapLeft[heap] > 25) { int i = v.Ice.Closest(H.Chest, 14, k => v.Ice.Heap[k] == heap); if (i >= 0 && v.Ice.Gap(i, H.Chest) > 3) { Aim(v.Ice.At[i] + Vector3.up); Press(Act.Fire, true); } }
            if (H.TootLeft <= 0 && Random.value < .0004f) Press(Act.Toot, true); if (H.Home && v.Near != null && v.Near.Ask() != null && v.Near.Ask().Contains("hug")) Press(Act.Use, true);
        }

        // ---- walking -------------------------------------------------------------------------------------

        void To(string why, Vector3 p) { Doing = why; goal = p; hasGoal = true; }
        void Aim(Vector3 p) { var d = p - H.Chest; float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, pitch = Mathf.Clamp(-Mathf.Atan2(d.y, d.Flat().magnitude) * Mathf.Rad2Deg + 6, -30, 60); v.Eye.Yaw = Mathf.LerpAngle(v.Eye.Yaw, yaw, .3f); v.Eye.Pitch = Mathf.Lerp(v.Eye.Pitch, pitch, .3f); }

        void Walk(Vector3 to, float dt)
        {
            var d = (to - H.Feet).Flat(); float far = d.magnitude; if (far < .6f && (idle += dt) > 6) { idle = 0; Note($"LOST {Doing}: {to} me {H.Feet} chest {H.Chest} reach {v.Loose.Reach} net {G.S.puffs}/{G.NetRoom}".Replace(',', ' ')); skipBits = 12; if (target >= 0 && Doing == "punching") { bad.Add(target); Note(Physics.Raycast(v.Ice.At[target] - Vector3.up * v.Ice.Half[target].y * .5f, Vector3.down, out var under, 50, ~0, QueryTriggerInteraction.Ignore) ? $"BLOCK over {under.collider.name} by {under.distance - v.Ice.Half[target].y * .5f:0.00}" : "BLOCK over nothing"); } } else if (far >= .6f) idle = 0; if (far < .35f) return; var dir = d / far;
            // round the big things that stand in the way: a few feelers, the freest one nearest to the goal wins
            float best = -9; var go = dir; for (int i = 0; i < 9; i++) { float a = (i + 1) / 2 * 24f * (i % 2 == 0 ? 1 : -1); var t = Quaternion.Euler(0, a, 0) * dir; float free = Mathf.Min(far, Physics.SphereCast(H.Feet + Vector3.up * .95f, .42f, t, out var h, 3.4f, On.Things | 1 << On.Ground, QueryTriggerInteraction.Ignore) ? h.distance : 3.4f); float score = free / Mathf.Min(far, 3.4f) - Mathf.Abs(a) / 130; if (score > best) { best = score; go = t; } }
            if (!Controls.TouchPunch && Doing != "punching") { float yaw = Mathf.Atan2(go.x, go.z) * Mathf.Rad2Deg; v.Eye.Yaw = Mathf.LerpAngle(v.Eye.Yaw, yaw, .2f); v.Eye.Pitch = Mathf.Lerp(v.Eye.Pitch, 14, .1f); }
            Controls.TouchMove = new Vector2(Vector3.Dot(go, v.Eye.Right), Vector3.Dot(go, v.Eye.Ahead)); Controls.TouchRun = far > 8 && H.Breath > 1.5f;
            if (stuck > .35f && !Controls.TouchPunch) { int wall = v.Ice.Closest(H.Chest, 2.2f, i => Vector3.Dot((v.Ice.At[i] - H.Chest).Flat().normalized, dir) > .3f && v.Ice.At[i].y > H.Feet.y - .3f); if (wall >= 0) { Aim(v.Ice.At[wall]); Controls.TouchPunch = true; stuck = Mathf.Min(stuck, 1); } }
            hop -= dt; if (hop > 0) Press(Act.Jump, true); if ((H.Feet - was).Flat().magnitude < 1.2f) { stuck += dt; if (stuck > 1.3f && stuck % 1.0f < .06f) { hop = .25f; } if (stuck > 2.2f) Controls.TouchPunch = true; if (stuck > 9) { stuck = 0; stalls++; was = H.Feet; Note($"STUCK {Doing} at {H.Feet.x:0} {H.Feet.z:0}"); for (int i = 0; i < v.Things.Count; i++) if ((v.Things[i].At - to).sqrMagnitude < 1) skip.Add(i); H.Put(Ground.On(H.Feet.XZ() + new Vector2(dir.x, dir.z) * 3, v.Ice.Top(H.Feet.x + dir.x * 3, H.Feet.z + dir.z * 3) - Ground.At(H.Feet.x + dir.x * 3, H.Feet.z + dir.z * 3) + .4f), H.Facing); } } else { stuck = 0; was = H.Feet; }
        }
    }
}
#endif
