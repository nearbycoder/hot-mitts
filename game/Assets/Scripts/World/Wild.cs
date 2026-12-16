using System.Collections.Generic;
using UnityEngine;

namespace HotMitts
{
    /// <summary>Everything that lives in the valley besides Coalby and his helpers: the Sun, the clouds, the animals and the neighbours who have been thawed out.</summary>
    public class Wild : MonoBehaviour
    {
        /// <summary>How awake the Sun should be; he eases towards it. 0 asleep, .3 one eye, .6 both half open, 1 up and about.</summary>
        public float Awake; public SunFace Sun; public Clouds Clouds; public Critters Critters; public readonly List<Folk> Folks = new List<Folk>(); Valley v; int frame;

        public void Build(Valley valley)
        {
            v = valley; T Add<T>(string name) where T : Component { var go = new GameObject(name); go.transform.SetParent(transform, false); return go.AddComponent<T>(); }
            Sun = Add<SunFace>("sun face"); Sun.Build(v); Clouds = Add<Clouds>("clouds"); Clouds.Build(v); Critters = Add<Critters>("critters"); Critters.Build(v); Physics.SyncTransforms(); foreach (var n in v.Finds.Neighbours) { var f = new Folk(v, n); Folks.Add(f); v.Things.Add(f); if (n.Free) FreeCount++; }
        }

        /// <summary>Little scenes for the Sun.</summary>
        public void Wink() => Sun.Wink(); public void Yawn() => Sun.Yawn(); public void Wave() => Sun.Wave();

        /// <summary>How many neighbours have been thawed out.</summary>
        public int FreeCount { get; private set; }
        /// <summary>Somebody has just been thawed out.</summary>
        public void Join(Neighbour n) { FreeCount++; Folks[n.Index].Join(); }

        /// <summary>Coalby has tooted: the neighbours wave, the birds would rather be elsewhere.</summary>
        public void Toot(Vector3 at) { foreach (var f in Folks) f.Toot(at); Critters.Toot(at); }

        float callWait = 12;
        void Gossip(float dt)
        {
            if (Dancing || FreeCount < 2 || (callWait -= dt) > 0) return; callWait = 2; if (v.Hero.Feet.Flat().sqrMagnitude > 40 * 40) return; var a = Folks[Random.Range(0, 16)]; var b = Folks[Random.Range(0, 16)]; if (a == b || !a.N.Free || !b.N.Free || !a.Social || !b.Social || !a.Roams) return; if (a.Call(b)) callWait = Random.Range(14f, 30f);
        }

        // ---- the dance around the hearth ----------------------------------------------------------------------

        /// <summary>Beats a minute of the dance, and where it is now. Set Beat to 0 on the first beat of the music.</summary>
        public float Tempo = 112, Beat; public bool Dancing { get; private set; } public int Dancers { get; private set; } public float RingTurn { get; private set; }
        /// <summary>Where the camera looks in from when the dance begins, as an angle round the hearth: both rings have a gap there, so that nobody hides Coalby.</summary>
        public const float Front = 207;
        /// <summary>The place of number k in the ring of the neighbours, before it starts to turn. The camera begins just outside of this ring, at 215: the gap is there, and two or three leave a wide one. One alone stands to the side, where the fire does not hide him.</summary>
        public float PlaceOf(int k) => 215 + (Dancers < 2 ? 118 : Dancers < 4 ? 80 + 200f / (Dancers - 1) * k : 360f / Dancers * (k + .5f));
        /// <summary>All thawed neighbours come to the hearth and dance around it, until they are sent home again.</summary>
        public void Dance(bool on) { if (Dancing == on) return; Dancing = on; Beat = 0; RingTurn = 0; Dancers = FreeCount; int k = 0; foreach (var f in Folks) if (f.N.Free) f.Dance(k++, Dancers, on); }
        /// <summary>So many of the dancers go up under their dandelions and come down again.</summary>
        public void Rise(int n) { for (int i = 0, from = Random.Range(0, 16); i < 16 && n > 0; i++) if (Folks[(from + i * 5) % 16].Rise()) n--; }
        public Vector3 RingAt(float angle) { float a = angle * Mathf.Deg2Rad; return Ground.On(new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * 5.5f, .01f); }

        // ---- notes in the air -----------------------------------------------------------------------------------

        class Tone { public Transform T; public Vector3 At; public float Age = 9, Turn; } readonly List<Tone> tones = new List<Tone>(); static Mesh note; static readonly string[] Ink = { "ff6f9c", "ffc145", "4fcf9d", "55b7f2" };
        /// <summary>A little musical note that drifts up and away.</summary>
        public void Note(Vector3 at)
        {
            Tone q = null; foreach (var x in tones) if (x.Age > 2.4f) { q = x; break; } if (q == null) { if (tones.Count > 23) return; var go = new GameObject("note"); go.transform.SetParent(transform, false); go.AddComponent<MeshFilter>().sharedMesh = Shape(); int c = tones.Count % Ink.Length; var m = go.AddComponent<MeshRenderer>(); m.sharedMaterial = Art.Shared("note " + c, "Toy", s => { s.SetFloat("_Snow", 0); s.SetFloat("_Fade", 0); s.SetFloat("_Glow", 1.5f); s.SetColor("_Tint", More.Hex(Ink[c]).linear); }); m.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; tones.Add(q = new Tone { T = go.transform }); }
            q.At = at; q.Age = 0; q.Turn = Random.Range(0f, 6.28f); q.T.gameObject.SetActive(true);
        }
        static Mesh Shape()
        {
            if (note) return note; var p = new List<Vector3>(); var t = new List<int>(); void Fan(Vector2[] o) { foreach (float z in new[] { .03f, -.03f }) { int b = p.Count; foreach (var q in o) p.Add(new Vector3(q.x, q.y, z)); for (int i = 1; i + 1 < o.Length; i++) { t.Add(b); t.Add(b + (z > 0 ? i : i + 1)); t.Add(b + (z > 0 ? i + 1 : i)); } } } var egg = new Vector2[12]; for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6, x = Mathf.Cos(a) * .15f, y = Mathf.Sin(a) * .105f; egg[i] = new Vector2(x * .94f - y * .34f - .12f, x * .34f + y * .94f - .28f); } Fan(egg);
            Fan(new[] { new Vector2(-.02f, -.26f), new Vector2(.03f, -.26f), new Vector2(.03f, .32f), new Vector2(-.02f, .32f) }); Fan(new[] { new Vector2(.03f, .32f), new Vector2(.03f, .16f), new Vector2(.12f, .08f), new Vector2(.17f, -.04f), new Vector2(.19f, .10f), new Vector2(.12f, .20f) }); var n = new Vector3[p.Count]; var c = new Color32[p.Count]; for (int i = 0; i < n.Length; i++) { n[i] = p[i].z > 0 ? Vector3.forward : Vector3.back; c[i] = new Color32(255, 255, 255, 255); } note = new Mesh { name = "note" }; note.SetVertices(p); note.SetNormals(n); note.SetColors(c); note.SetTriangles(t, 0); note.RecalculateBounds(); return note;
        }
        void Notes(float dt)
        {
            foreach (var q in tones) { if (q.Age > 2.4f) continue; q.Age += dt; if (q.Age > 2.4f) { q.T.gameObject.SetActive(false); continue; } float k = q.Age / 2.4f; q.At += new Vector3(Mathf.Sin(q.Age * 4 + q.Turn) * .5f, .9f, Mathf.Cos(q.Age * 3 + q.Turn) * .3f) * dt; q.T.position = q.At; q.T.rotation = Quaternion.LookRotation(v.Eye.T.position - q.At) * Quaternion.Euler(0, 0, Mathf.Sin(q.Age * 5 + q.Turn) * 16); q.T.localScale = Vector3.one * (.95f * Ease.OutBack(Mathf.Min(1, k * 6)) * (1 - Ease.Smooth(.7f, 1, k))); }
        }

        public void Tick(float dt)
        {
            frame++; if (Dancing) { float was = Beat; Beat += dt * Tempo / 60; if ((int)(Beat / 8) % 4 == 1) RingTurn += (Beat - was) * 11.25f; } Sun.Tick(dt); Clouds.Tick(dt); foreach (var f in Folks) f.Live(dt, frame); Gossip(dt); Critters.Tick(dt); Notes(dt);
        }
    }
}
