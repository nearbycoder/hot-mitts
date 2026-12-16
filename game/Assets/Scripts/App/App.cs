using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;

namespace HotMitts
{
    /// <summary>Keeps saves: one per mode, as files, or in the browser's storage.</summary>
    public static class Store
    {
        static bool Web => Application.platform == RuntimePlatform.WebGLPlayer;
        // This Unity beta files Linux games under "unknown", so Linux gets a folder of its own
        static string Folder { get { var d = Application.platform is RuntimePlatform.LinuxPlayer or RuntimePlatform.LinuxEditor ? Path.Combine(Environment.GetEnvironmentVariable("XDG_DATA_HOME") is { Length: > 0 } x ? x : Path.Combine(Environment.GetEnvironmentVariable("HOME") ?? ".", ".local/share"), Application.isEditor ? "hot-mitts-editor-" + Environment.GetEnvironmentVariable("HOTMITTS_REMOTE") : "hot-mitts") : Application.persistentDataPath; Directory.CreateDirectory(d); return d; } }
        public static T Load<T>(string name) where T : class, new()
        {
            T Read(string end) { try { string s; if (Web) s = Browser.Get(name) ?? PlayerPrefs.GetString(name, ""); else { var f = Path.Combine(Folder, name + end); s = File.Exists(f) ? File.ReadAllText(f) : ""; } return string.IsNullOrEmpty(s) ? null : JsonUtility.FromJson<T>(s); } catch (Exception e) { Debug.LogWarning("Could not read " + name + end + ": " + e.Message); return null; } }
            Finish(); var now = Read(".json"); if (now != null || Web) return now;
            // missing or damaged: the one before it takes its place, or the next save would push the damaged one over it
            var old = Read(".json.old"); if (old != null) try { var f = Path.Combine(Folder, name + ".json"); File.Copy(f + ".old", f, true); } catch (Exception e) { Debug.LogWarning("Could not repair " + name + ": " + e.Message); } return old;
        }
        static Task disk = Task.CompletedTask; static readonly Dictionary<string, string> waiting = new Dictionary<string, string>();
        public static void Write(string name, object what)
        {
            try { var s = JsonUtility.ToJson(what); if (Web) { if (Browser.Put(name, s)) return; PlayerPrefs.SetString(name, s); PlayerPrefs.Save(); return; } var f = Path.Combine(Folder, name + ".json"); lock (waiting) { if (!waiting.ContainsKey(f)) disk = disk.ContinueWith(_ => Put(f)); waiting[f] = s; } } catch (Exception e) { Debug.LogWarning("Could not write " + name + ": " + e.Message); }
        }
        /// <summary>Runs beside the game, because waiting for the disk can take a tenth of a second. The old file only goes once the new one is really there, so that a power cut never takes both.</summary>
        static void Put(string f)
        {
            string s; lock (waiting) { s = waiting[f]; waiting.Remove(f); } try { using (var o = File.Create(f + ".new")) { var b = System.Text.Encoding.UTF8.GetBytes(s); o.Write(b, 0, b.Length); o.Flush(true); } if (File.Exists(f)) { File.Delete(f + ".old"); File.Move(f, f + ".old"); } File.Move(f + ".new", f); } catch (Exception e) { Debug.LogWarning("Could not write " + f + ": " + e.Message); }
        }
        /// <summary>Waits until everything is on the disk.</summary>
        public static void Finish() { if (!Web) disk.Wait(); }
        public static void Delete(string name) { if (Web) { Browser.Drop(name); PlayerPrefs.DeleteKey(name); PlayerPrefs.Save(); return; } Finish(); foreach (var end in new[] { ".json", ".json.old" }) File.Delete(Path.Combine(Folder, name + end)); }
    }

    /// <summary>The whole program: loading, title, playing, pausing. One valley at a time; the title looks at the valley of the last save.</summary>
    public class App : MonoBehaviour
    {
        public static App Me; public Profile Profile; public Valley V; public Sound Sound; public Music Music; public Ui Ui; public bool Loading { get; private set; } public bool Playing => V && V.Playing; public bool Phone => Application.isMobilePlatform || Browser.Thumbs; bool wasLocked, refused, held; float lockWait;
        static string File(Mode m) => m switch { Mode.Cosy => "cosy", Mode.HighSummer => "summer", _ => "night" };

        void Awake()
        {
            Me = this; QualitySettings.vSyncCount = 1; Screen.sleepTimeout = SleepTimeout.NeverSleep; Profile = Store.Load<Profile>("profile") ?? new Profile(); Sound = gameObject.AddComponent<Sound>(); Sound.Build(); Music = gameObject.AddComponent<Music>(); Ui = gameObject.AddComponent<Ui>(); Ui.Build(this); Press.Sound = s => Sound.Play(s, .5f); if (Phone) Controls.Now = Controls.Kind.Touch; Apply();
        }
        void Start() => StartCoroutine(Open((Application.isEditor && Application.isBatchMode ? null : Latest()) ?? new Save(), false));

        // ---- what the menus ask for --------------------------------------------------------------------

        /// <summary>The save of a mode, or null.</summary>
        public Save Read(Mode m) { var s = V && V.G != null && V.G.S.mode == m && V.G.S.seconds > 0 ? V.G.S : Store.Load<Save>(File(m)); return s != null && s.seconds > 0 ? s : null; }
        /// <summary>The save that "Continue" goes on with, or null: the last one played, or else any other.</summary>
        public Save Latest() => Read((Mode)Profile.last) ?? Read(Mode.Cosy) ?? Read(Mode.HighSummer) ?? Read(Mode.LongNight);
        /// <summary>Is this mode open yet?</summary>
        public bool Allowed(Mode m) => m == Mode.Cosy || Profile.cleared;
        /// <summary>Goes on with a save, or starts from the beginning.</summary>
        public void Begin(Mode m, bool fresh) { if (Loading) return; if (!fresh && V && V.Ready && V.G.S.mode == m && (V.G.S.seconds > 0 || Read(m) == null)) { Play(); return; } if (fresh) Store.Delete(File(m)); StartCoroutine(Open(fresh ? new Save { mode = m } : Read(m) ?? new Save { mode = m }, true)); }
        // while he is frozen the dandelion is on its way: nobody leaves before it has been there
        public void Pause(bool on) { if (!V || !V.Playing || on && V.Hero.Frozen) return; V.Paused = on; Ui.Menus.Pause(on); if (!on) Controls.Quiet(); }
        public void ToTitle() { if (V && V.Playing) { V.Paused = false; V.Playing = false; V.Keep(); } Cursor.lockState = CursorLockMode.None; Cursor.visible = true; Ui.ShowTitle(); Music.Set("title"); }
        /// <summary>Reads a save from disk again, even if that valley is standing there already.</summary>
        public void Reload(Mode m) => StartCoroutine(Open(Store.Load<Save>(File(m)) ?? new Save { mode = m }, true));
        public void Forget(Mode m) { Store.Delete(File(m)); Profile.last = 0; Store.Write("profile", Profile); }
        /// <summary>The Long Night is lost: nothing of it stays, and the title looks at the cosy valley again.</summary>
        public void Lose() { var m = V.G.S.mode; V.Playing = false; V.G.S.seconds = 0; Forget(m); StartCoroutine(Open(Store.Load<Save>(File(Mode.Cosy)) ?? new Save(), false)); }
        public void Quit() { Keep(); Application.Quit(); }

        /// <summary>Puts the settings to work.</summary>
        public void Apply()
        {
            var p = Profile; Sound.Volume = p.sounds; Music.Volume = p.music; Controls.Sensitivity = p.look; Controls.InvertY = p.invertY; if (V && V.Eye) V.Eye.Shake = p.shake; Ui.LessMotion = p.lessMotion; Ui.Scale(p.scale); var d = Detail; QualitySettings.SetQualityLevel(d == Valley.Level.Full ? 1 : 0, true); if (V && V.Look) V.Look.Suit(d); Shader.SetGlobalFloat("_Samples", QualitySettings.renderPipeline is UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset pipe ? pipe.msaaSampleCount : 1); Store.Write("profile", p);
        }
        public Valley.Level Detail => Profile.quality >= 0 ? (Valley.Level)Mathf.Clamp(Profile.quality, 0, 2) : Phone ? Valley.Level.Low : Application.platform == RuntimePlatform.WebGLPlayer ? Valley.Level.Middle : Valley.Level.Full;

        // ---- opening a valley ---------------------------------------------------------------------------

        IEnumerator Open(Save s, bool play)
        {
            Loading = true; Ui.Wait(0); yield return null; yield return null; if (V) { Destroy(V.gameObject); yield return null; yield return Resources.UnloadUnusedAssets(); /* its meshes and materials would stay for ever */ } var v = new GameObject("valley").AddComponent<Valley>(); V = v; yield return v.Build(s, Sound, Music, Ui, Detail, k => Ui.Wait(k)); v.Saved += () => { Store.Write(File(s.mode), s); if (Profile.last != (int)s.mode) { Profile.last = (int)s.mode; Store.Write("profile", Profile); } }; v.Eye.Shake = Profile.shake; Ui.Enter(v); Loading = false; yield return null; Ui.Wait(-1); if (play) Play(); else { Ui.ShowTitle(); Music.Set("title"); }
        }
        void Play() { V.Playing = true; V.Paused = false; V.Eye.Borrowed = false; Music.Set(V.G.S.mode == Mode.LongNight ? "night" : "valley", V.Thaw); Ui.ShowPlay(); Controls.Quiet(); }

        /// <summary>Sews a badge on, once.</summary>
        public void Badge(string id) { if (Profile.badges.Contains(id)) return; Profile.badges.Add(id); Store.Write("profile", Profile); Sound.Play("badge", .8f); Ui.Menus.NewBadge(id); }

        static Vector4 insets;
        /// <summary>The part of the screen without notches and round corners, in pixels from the bottom left.</summary>
        public static Rect Safe => Application.platform == RuntimePlatform.WebGLPlayer ? new Rect(insets.x, insets.w, Screen.width - insets.x - insets.z, Screen.height - insets.y - insets.w) : Screen.safeArea;
        /// <summary>Called by the web page: left, top, right and bottom in pixels. Builds for the web drop every method that no code calls, unless it says so.</summary>
        [UnityEngine.Scripting.Preserve] public void Insets(string s) { var f = s.Split(' '); if (f.Length == 4) insets = new Vector4(int.Parse(f[0]), int.Parse(f[1]), int.Parse(f[2]), int.Parse(f[3])); }

        /// <summary>Called by the web page: the browser keeps the pointer to itself. Now only a click helps.</summary>
        [UnityEngine.Scripting.Preserve] public void Refused() { refused = true; wasLocked = false; Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
        /// <summary>Called by the web page: whether the pointer really is with the game. Unity already says so while it still waits for a click.</summary>
        [UnityEngine.Scripting.Preserve] public void Held(int on) => held = on != 0;

        public void Keep() { if (V && V.Ready && V.Playing) V.Keep(); Store.Write("profile", Profile); Store.Finish(); }
        /// <summary>Called by the web page while a phone is held upright.</summary>
        [UnityEngine.Scripting.Preserve] public void Rest() => OnApplicationPause(true);
        void OnApplicationPause(bool on) { if (!on) return; Keep(); if (Playing && !Ui.Busy) Pause(true); } void OnApplicationFocus(bool on) { if (!on) Keep(); } void OnApplicationQuit() => Keep();

        void Update()
        {
            if (!V || !V.Ready) { Controls.Read(Time.unscaledDeltaTime); Sound.Tick(Time.unscaledDeltaTime); Music.Tick(Time.unscaledDeltaTime); return; }
            // the pointer belongs to the game while nothing is open
            bool web = Application.platform == RuntimePlatform.WebGLPlayer, want = V.Playing && !V.Paused && !Ui.Busy && Controls.Now == Controls.Kind.Keys && !Application.isBatchMode, locked = Cursor.lockState == CursorLockMode.Locked; lockWait -= Time.unscaledDeltaTime; var mouse = UnityEngine.InputSystem.Mouse.current;
            // a browser hands it over for some seconds after every click or key, but not right after Escape has taken it away
            if (want && !locked) { if (wasLocked && lockWait < 0) { wasLocked = false; lockWait = 1.4f; Pause(true); } else if (!web || lockWait < 0 && (!refused || mouse != null && mouse.leftButton.wasPressedThisFrame)) { refused = false; Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; lockWait = .6f; } } else if (!want && locked) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; wasLocked = false; } if (want && locked) wasLocked = true; if (!want) wasLocked = refused = false; Controls.WantLock = web && want && !held;
        }
    }
}
