using System;
using System.Collections;
using System.IO;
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
            try { string s; if (Web) s = PlayerPrefs.GetString(name, ""); else { var f = Path.Combine(Folder, name + ".json"); if (!File.Exists(f)) f += ".old"; s = File.Exists(f) ? File.ReadAllText(f) : ""; } return string.IsNullOrEmpty(s) ? null : JsonUtility.FromJson<T>(s); } catch (Exception e) { Debug.LogWarning("Could not read " + name + ": " + e.Message); return null; }
        }
        public static void Write(string name, object what)
        {
            try { var s = JsonUtility.ToJson(what); if (Web) { PlayerPrefs.SetString(name, s); PlayerPrefs.Save(); return; } var f = Path.Combine(Folder, name + ".json"); File.WriteAllText(f + ".new", s); if (File.Exists(f)) { File.Delete(f + ".old"); File.Move(f, f + ".old"); } File.Move(f + ".new", f); } catch (Exception e) { Debug.LogWarning("Could not write " + name + ": " + e.Message); }
        }
        public static void Delete(string name) { if (Web) { PlayerPrefs.DeleteKey(name); PlayerPrefs.Save(); return; } foreach (var end in new[] { ".json", ".json.old" }) File.Delete(Path.Combine(Folder, name + end)); }
    }

    /// <summary>The whole program: loading, title, playing, pausing. One valley at a time; the title looks at the valley of the last save.</summary>
    public class App : MonoBehaviour
    {
        public static App Me; public Profile Profile; public Valley V; public Sound Sound; public Music Music; public Ui Ui; public bool Loading { get; private set; } public bool Playing => V && V.Playing; public bool Phone => Application.isMobilePlatform; bool wasLocked; float lockWait;
        static string File(Mode m) => m switch { Mode.Cosy => "cosy", Mode.HighSummer => "summer", _ => "night" };

        void Awake()
        {
            Me = this; QualitySettings.vSyncCount = 1; Screen.sleepTimeout = SleepTimeout.NeverSleep; Profile = Store.Load<Profile>("profile") ?? new Profile(); Sound = gameObject.AddComponent<Sound>(); Sound.Build(); Music = gameObject.AddComponent<Music>(); Ui = gameObject.AddComponent<Ui>(); Ui.Build(this); Press.Sound = s => Sound.Play(s, .5f); if (Phone) Controls.Now = Controls.Kind.Touch; Apply();
        }
        void Start() { var m = (Mode)Profile.last; StartCoroutine(Open((Application.isEditor && Application.isBatchMode ? null : Read(m)) ?? new Save { mode = m == Mode.LongNight ? Mode.Cosy : m }, false)); }

        // ---- what the menus ask for --------------------------------------------------------------------

        /// <summary>The save of a mode, or null.</summary>
        public Save Read(Mode m) { var s = V && V.G != null && V.G.S.mode == m && V.G.S.seconds > 0 ? V.G.S : Store.Load<Save>(File(m)); return s != null && s.seconds > 0 ? s : null; }
        /// <summary>Is this mode open yet?</summary>
        public bool Allowed(Mode m) => m == Mode.Cosy || Profile.cleared;
        /// <summary>Goes on with a save, or starts from the beginning.</summary>
        public void Begin(Mode m, bool fresh) { if (Loading) return; if (!fresh && V && V.Ready && V.G.S.mode == m) { Play(); return; } if (fresh) Store.Delete(File(m)); StartCoroutine(Open(fresh ? new Save { mode = m } : Read(m) ?? new Save { mode = m }, true)); }
        public void Pause(bool on) { if (!V || !V.Playing) return; V.Paused = on; Ui.Menus.Pause(on); if (!on) Controls.Quiet(); }
        public void ToTitle() { if (V && V.Playing) { V.Paused = false; V.Playing = false; V.Keep(); } Cursor.lockState = CursorLockMode.None; Cursor.visible = true; Ui.ShowTitle(); Music.Set("title"); }
        /// <summary>Reads a save from disk again, even if that valley is standing there already.</summary>
        public void Reload(Mode m) => StartCoroutine(Open(Store.Load<Save>(File(m)) ?? new Save { mode = m }, true));
        public void Forget(Mode m) { Store.Delete(File(m)); }
        /// <summary>The Long Night is lost: nothing of it stays, and the title looks at the cosy valley again.</summary>
        public void Lose() { var m = V.G.S.mode; V.Playing = false; V.G.S.seconds = 0; Forget(m); Profile.last = 0; Store.Write("profile", Profile); StartCoroutine(Open(Store.Load<Save>(File(Mode.Cosy)) ?? new Save(), false)); }
        public void Quit() { Keep(); Application.Quit(); }

        /// <summary>Puts the settings to work.</summary>
        public void Apply()
        {
            var p = Profile; Sound.Volume = p.sounds; Music.Volume = p.music; Controls.Sensitivity = p.look; Controls.InvertY = p.invertY; if (V && V.Eye) V.Eye.Shake = p.shake; Ui.LessMotion = p.lessMotion; Ui.Scale(p.scale); var d = Detail; QualitySettings.SetQualityLevel(d == Valley.Level.Full ? 1 : 0, true); Store.Write("profile", p);
        }
        public Valley.Level Detail => Profile.quality >= 0 ? (Valley.Level)Mathf.Clamp(Profile.quality, 0, 2) : Phone ? Valley.Level.Low : Application.platform == RuntimePlatform.WebGLPlayer ? Valley.Level.Middle : Valley.Level.Full;

        // ---- opening a valley ---------------------------------------------------------------------------

        IEnumerator Open(Save s, bool play)
        {
            Loading = true; Ui.Wait(0); yield return null; yield return null; if (V) { Destroy(V.gameObject); yield return null; } var v = new GameObject("valley").AddComponent<Valley>(); V = v; yield return v.Build(s, Sound, Music, Ui, Detail, k => Ui.Wait(k)); v.Saved += () => { Store.Write(File(s.mode), s); if (Profile.last != (int)s.mode) { Profile.last = (int)s.mode; Store.Write("profile", Profile); } }; v.Eye.Shake = Profile.shake; Ui.Enter(v); Loading = false; yield return null; Ui.Wait(-1); if (play) Play(); else { Ui.ShowTitle(); Music.Set("title"); }
        }
        void Play() { V.Playing = true; V.Paused = false; V.Eye.Borrowed = false; Music.Set(V.G.S.mode == Mode.LongNight ? "night" : "valley", V.Thaw); Ui.ShowPlay(); Controls.Quiet(); }

        /// <summary>Sews a badge on, once.</summary>
        public void Badge(string id) { if (Profile.badges.Contains(id)) return; Profile.badges.Add(id); Store.Write("profile", Profile); Sound.Play("badge", .8f); Ui.Menus.NewBadge(id); }

        static Vector4 insets;
        /// <summary>The part of the screen without notches and round corners, in pixels from the bottom left.</summary>
        public static Rect Safe => Application.platform == RuntimePlatform.WebGLPlayer ? new Rect(insets.x, insets.w, Screen.width - insets.x - insets.z, Screen.height - insets.y - insets.w) : Screen.safeArea;
        /// <summary>Called by the web page: left, top, right and bottom in pixels.</summary>
        public void Insets(string s) { var f = s.Split(' '); if (f.Length == 4) insets = new Vector4(int.Parse(f[0]), int.Parse(f[1]), int.Parse(f[2]), int.Parse(f[3])); }

        public void Keep() { if (V && V.Ready && V.Playing) V.Keep(); Store.Write("profile", Profile); }
        void OnApplicationPause(bool on) { if (!on) return; Keep(); if (Playing && !Ui.Busy) Pause(true); } void OnApplicationFocus(bool on) { if (!on) Keep(); } void OnApplicationQuit() => Keep();

        void Update()
        {
            if (!V || !V.Ready) { Controls.Read(Time.unscaledDeltaTime); Sound.Tick(Time.unscaledDeltaTime); Music.Tick(Time.unscaledDeltaTime); return; }
            // the pointer belongs to the game while nothing is open
            bool want = V.Playing && !V.Paused && !Ui.Busy && Controls.Now == Controls.Kind.Keys && !Application.isBatchMode, locked = Cursor.lockState == CursorLockMode.Locked; lockWait -= Time.unscaledDeltaTime; var mouse = UnityEngine.InputSystem.Mouse.current;
            if (want && !locked) { if (wasLocked && lockWait < 0) { wasLocked = false; Pause(true); } else if (Application.platform != RuntimePlatform.WebGLPlayer || mouse != null && mouse.leftButton.wasPressedThisFrame) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; lockWait = .6f; } } else if (!want && locked) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; wasLocked = false; } if (want && locked) wasLocked = true; if (!want) wasLocked = false;
        }
    }
}
