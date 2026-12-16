using System.Collections.Generic;
using UnityEngine;

namespace HotMitts
{
    /// <summary>Plays sounds by name. "ice_hit" picks one of ice_hit_0, ice_hit_1 and so on; the same sound never plays too often at once.</summary>
    public class Sound : MonoBehaviour
    {
        class Set { public AudioClip[] Clips; public float Last = -9; public int Prev = -1; }
        readonly Dictionary<string, Set> sets = new Dictionary<string, Set>(); readonly List<AudioSource> voices = new List<AudioSource>(); readonly Dictionary<string, AudioSource> loops = new Dictionary<string, AudioSource>(); readonly Dictionary<string, float> want = new Dictionary<string, float>(); public float Volume = .9f; int turn; public float Muffle;
        static readonly Dictionary<string, float> Gap = new Dictionary<string, float> { { "ice_break", .035f }, { "ice_break_big", .12f }, { "crack", .05f }, { "ice_fall", .06f }, { "chip_pick", .028f }, { "puff_pick", .04f }, { "ice_hit", .03f }, { "coin_count", .03f }, { "toast_pop", .05f }, { "kettle_pop", .05f }, { "stalk_drink", .06f }, { "helper_hop", .05f }, { "kettle_load", .05f } };

        public void Build() { if (Application.platform == RuntimePlatform.WebGLPlayer) Resources.LoadAll<AudioClip>("Audio/Sfx"); /* a browser needs a moment to unpack a sound */ for (int i = 0; i < 26; i++) { var a = gameObject.AddComponent<AudioSource>(); a.playOnAwake = false; a.spatialBlend = 0; voices.Add(a); } }

        Set Find(string name)
        {
            if (sets.TryGetValue(name, out var s)) return s; var list = new List<AudioClip>(); var one = Resources.Load<AudioClip>("Audio/Sfx/" + name); if (one) list.Add(one); else for (int i = 0; i < 12; i++) { var c = Resources.Load<AudioClip>("Audio/Sfx/" + name + "_" + i); if (!c) break; list.Add(c); }
            return sets[name] = new Set { Clips = list.ToArray() };
        }

        public float Play(string name, float volume = 1, float pitch = 1, float spread = .05f, int variant = -1)
        {
            var s = Find(name); if (s.Clips.Length == 0 || volume <= .004f) return 0; float now = Time.unscaledTime; if (now - s.Last < (Gap.TryGetValue(name, out var g) ? g : .015f)) return 0; s.Last = now; int k = variant >= 0 ? variant % s.Clips.Length : s.Clips.Length == 1 ? 0 : Random.Range(0, s.Clips.Length); if (variant < 0 && k == s.Prev) k = (k + 1) % s.Clips.Length; s.Prev = k;
            AudioSource v = null; for (int i = 0; i < voices.Count; i++) { turn = (turn + 1) % voices.Count; if (!voices[turn].isPlaying) { v = voices[turn]; break; } } if (!v) { v = voices[turn = (turn + 1) % voices.Count]; v.Stop(); }
            v.clip = s.Clips[k]; v.volume = volume * Volume * (1 - Muffle * .6f); v.pitch = pitch * Random.Range(1 - spread, 1 + spread) * Mathf.Lerp(1, .82f, Muffle); v.panStereo = 0; v.Play(); return Mathf.Max(.05f, v.clip.length) / Mathf.Max(.1f, v.pitch);
        }

        public Transform Ear;
        /// <summary>Quieter with distance, and from the right side.</summary>
        public void At(string name, Vector3 p, float volume = 1, float pitch = 1, float far = 46, float spread = .05f, int variant = -1)
        {
            if (!Ear) return; var d = p - Ear.position; float m = d.magnitude; if (m > far) return; float k = 1 - m / far; float v = volume * k * k; float before = turn; if (Play(name, v, pitch, spread, variant) > 0) voices[turn].panStereo = Mathf.Clamp(Vector3.Dot(d / Mathf.Max(m, 1), Ear.right), -1, 1) * .6f;
        }

        /// <summary>Keeps a loop going at this volume; asks for 0 fade it out.</summary>
        public void Loop(string name, float volume, float pitch = 1) { want[name] = volume; if (!loops.TryGetValue(name, out var a)) { if (volume <= 0) return; var s = Find(name); if (s.Clips.Length == 0) return; a = loops[name] = gameObject.AddComponent<AudioSource>(); a.clip = s.Clips[0]; a.loop = true; a.volume = 0; a.Play(); if (a.clip.loadState == AudioDataLoadState.Loaded) a.time = Random.value * a.clip.length * .9f; } a.pitch = pitch; }

        public void Tick(float dt) { foreach (var l in loops) { float w = want[l.Key] * Volume * (1 - Muffle * .7f); var a = l.Value; a.volume = Mathf.MoveTowards(a.volume, w, dt * 1.6f); if (a.volume <= 0 && a.isPlaying && w <= 0) a.Pause(); else if (w > 0 && !a.isPlaying) a.UnPause(); if (w > 0 && !a.isPlaying) a.Play(); } }
        public void Hush() { foreach (var k in new List<string>(want.Keys)) want[k] = 0; foreach (var v in voices) v.Stop(); }
    }

    /// <summary>Music: layers of one tune that run in step and fade in as the valley thaws, plus single tracks.</summary>
    public class Music : MonoBehaviour
    {
        static readonly string[] Layers = { "valley_0_frost", "valley_1_ember", "valley_2_drizzle", "valley_3_bloom", "valley_4_sun", "valley_5_summer" }; static readonly float[] From = { -1, .10f, .30f, .50f, .72f, .93f };
        readonly Dictionary<string, AudioSource> all = new Dictionary<string, AudioSource>(); readonly Dictionary<string, float> target = new Dictionary<string, float>(); public float Volume = .8f, Duck = 1; float duck = 1; string mode = ""; bool started; float sting;

        // A browser keeps music unpacked, 20 to 40 MB for a layer. So there a layer is fetched shortly before it is first heard, and a piece that has faded out is dropped.
        static bool Thrifty => Application.platform == RuntimePlatform.WebGLPlayer; static bool Due(int i, float thaw) => !Thrifty || thaw > From[i] - .03f;
        /// <summary>Lets a layer fall in with the first one. A browser starts it some time later in the frame, so it is put in step in the next one, before anybody can hear it.</summary>
        void Join(string name) { AudioSource a = Get(name), first = Get(Layers[0]); if (late || !a || a.isPlaying || !first || !first.isPlaying) return; if (a.clip.loadState != AudioDataLoadState.Loaded) { Warm(name); return; } a.volume = 0; a.Play(); late = a; tries = 8; since = Time.frameCount; }
        void InStep() { if (Time.frameCount == since) return; since = Time.frameCount; var first = Get(Layers[0]); if (!late.isPlaying || Mathf.Abs(late.timeSamples - first.timeSamples) < 200 || tries-- <= 0) late = null; else late.timeSamples = first.timeSamples; }
        AudioSource late; int since, tries;

        AudioSource Get(string name) { if (all.TryGetValue(name, out var a)) return a; var c = Resources.Load<AudioClip>("Audio/Music/" + name); if (!c) { all[name] = null; return null; } a = gameObject.AddComponent<AudioSource>(); a.clip = c; a.loop = true; a.playOnAwake = false; a.volume = 0; a.priority = 0; return all[name] = a; }
        public void Set(string next, float thaw = 0, float danger = 0)
        {
            target.Clear(); if (next == "valley") { if (mode != "valley" && mode != "puzzle") started = false; for (int i = 0; i < Layers.Length; i++) { target[Layers[i]] = Ease.Smooth(From[i], From[i] + .06f, thaw); if (started && Thrifty && Due(i, thaw)) Join(Layers[i]); } if (!started) { for (int i = 0; i < Layers.Length; i++) if (all.TryGetValue(Layers[i], out var l) && l) { l.Stop(); if (!Due(i, thaw)) l.clip.UnloadAudioData(); } Start_(System.Array.FindAll(Layers, n => Due(System.Array.IndexOf(Layers, n), thaw))); } }
            else if (next == "night") { var n = new[] { "night_0", "night_1" }; target[n[0]] = 1; target[n[1]] = danger; if (mode != "night") Start_(n); } else if (next == "puzzle") { target["puzzle"] = 1; for (int i = 0; i < Layers.Length; i++) target[Layers[i]] = 0; if (mode != "puzzle") Start_(new[] { "puzzle" }); } else if (next != "") { target[next] = 1; if (mode != next) { var a = Get(next); if (a) { a.loop = next != "ending"; Start_(new[] { next }); } } } mode = next;
        }
        /// <summary>The second a piece is at, and how to move it somewhere else.</summary>
        public float At(string name) => Get(name) is var a && a && a.isPlaying ? a.time : -1; public void Seek(string name, float second) { var a = Get(name); if (a) a.time = second; }
        /// <summary>Pieces that start together, as soon as all of them are unpacked: a browser takes a moment for that.</summary>
        void Start_(string[] names) { started = true; foreach (var n in names) if (Get(n) is var a && a) a.Stop(); soon.Add(names); Begin(); }
        readonly List<string[]> soon = new List<string[]>();
        void Begin()
        {
            for (int i = 0; i < soon.Count; i++)
            {
                bool ready = true; foreach (var n in soon[i]) { var a = Get(n); if (!a) continue; var s = a.clip.loadState; if (s == AudioDataLoadState.Unloaded) a.clip.LoadAudioData(); if (s == AudioDataLoadState.Unloaded || s == AudioDataLoadState.Loading) ready = false; } if (!ready) continue;
                double at = AudioSettings.dspTime + .12; foreach (var n in soon[i]) { var a = Get(n); if (!a) continue; a.timeSamples = 0; a.PlayScheduled(at); } soon.RemoveAt(i--);
            }
        }
        /// <summary>Unpacks a piece that will be needed soon.</summary>
        public void Warm(string name) { var a = Get(name); if (a && a.clip.loadState == AudioDataLoadState.Unloaded) a.clip.LoadAudioData(); }
        public void Sting(string name) { var a = Get(name); if (!a) return; a.loop = false; a.volume = Volume; Start_(new[] { name }); sting = Mathf.Max(2, a.clip.length * .8f); target[name] = 1; }
        public void Tick(float dt) { if (soon.Count > 0) Begin(); if (late) InStep(); sting -= dt; duck = Mathf.MoveTowards(duck, Duck * (sting > 0 ? .25f : 1), dt * 1.5f); foreach (var k in all) { if (!k.Value) continue; bool st = k.Key.StartsWith("stinger"); float w = st ? Volume : (target.TryGetValue(k.Key, out var t) ? t : 0) * Volume * duck; k.Value.volume = Mathf.MoveTowards(k.Value.volume, w, dt * (w < k.Value.volume ? .6f : .4f)); if (Thrifty && !st && mode != "puzzle" && k.Value.volume <= 0 && k.Value.isPlaying && !target.ContainsKey(k.Key)) { k.Value.Stop(); k.Value.clip.UnloadAudioData(); } } }
    }
}
