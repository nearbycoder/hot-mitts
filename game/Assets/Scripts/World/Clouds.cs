using UnityEngine;
using UnityEngine.Rendering;

namespace HotMitts
{
    /// <summary>Clouds: dark and full of snow in winter, fat and white in spring, a few small ones around the top of the Sunstalk. And a rainbow while it drizzles.</summary>
    public class Clouds : MonoBehaviour
    {
        class One { public Transform T; public Vector3 At; public float Size, Pace, Turn, Wave; public bool Low; }
        const float Reach = 430, Near = 120; Valley v; One[] all; Material skin, lowSkin, bow; Mesh arch; float shown = -1, t; Color32[] arcCol;
        static readonly Vector3 Wind = new Vector3(.83f, 0, .55f);

        public void Build(Valley valley)
        {
            v = valley; skin = Skin(); lowSkin = Skin(); bool lite = v.Detail == Valley.Level.Low; int high = lite ? 9 : 17, low = lite ? 4 : 8; all = new One[high + low]; var rnd = new Rnd(91);
            for (int i = 0; i < all.Length; i++)
            {
                bool small = i >= high; var p = Art.Make("cloud_" + (small ? rnd.Chance(.5f) ? 2 : 0 : rnd.Range(0, 4)), transform, small ? lowSkin : skin, On.Props, false); float a = rnd.Range(0f, 6.2832f), r = small ? rnd.Range(26f, Near) : Mathf.Sqrt(rnd.Range(.06f, 1f)) * Reach;
                all[i] = new One { T = p.T, Low = small, At = new Vector3(Mathf.Sin(a) * r, small ? rnd.Range(34f, 58f) : rnd.Range(88f, 150f), Mathf.Cos(a) * r), Size = small ? rnd.Range(1.1f, 2.3f) : rnd.Range(5.5f, 10f), Pace = rnd.Range(.7f, 1.3f), Turn = rnd.Range(0f, 360f), Wave = rnd.Range(0f, 6.28f) };
            }
            Arch(); Tick(0);
        }
        static Material Skin() { var m = Art.New("Toy"); m.SetFloat("_Snow", 0); m.SetFloat("_Fade", 0); m.SetFloat("_Gloss", .02f); return m; }

        // ---- the rainbow: half a ring that stands in the south ----------------------------------------------

        static readonly Color[] Bands = { More.Hex("ff5a5a"), More.Hex("ff9a3c"), More.Hex("ffe14d"), More.Hex("62e07a"), More.Hex("4fb8ff"), More.Hex("6a78ff"), More.Hex("b56bff") };
        void Arch()
        {
            const int seg = 48; int rows = Bands.Length + 2; var pos = new Vector3[(seg + 1) * rows]; var uv = new Vector2[pos.Length]; var tri = new int[seg * (rows - 1) * 6]; arcCol = new Color32[pos.Length]; int n = 0;
            for (int i = 0; i <= seg; i++) for (int k = 0; k < rows; k++) { float a = Mathf.PI * i / seg, r = 1 - k * .020f; pos[i * rows + k] = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0); uv[i * rows + k] = new Vector2(.5f, .5f); if (i < seg && k < rows - 1) { int b = i * rows + k; tri[n++] = b; tri[n++] = b + rows; tri[n++] = b + 1; tri[n++] = b + 1; tri[n++] = b + rows; tri[n++] = b + rows + 1; } }
            arch = new Mesh { name = "rainbow", vertices = pos, uv = uv, colors32 = arcCol, triangles = tri }; bow = Art.New("Spark"); bow.SetFloat("_Shape", 5); bow.SetFloat("_Add", 1); bow.SetFloat("_Dst", (float)BlendMode.One); var go = new GameObject("rainbow"); go.transform.SetParent(transform, false); go.transform.position = new Vector3(-30, -22, -215); go.transform.localScale = new Vector3(165, 150, 1); go.AddComponent<MeshFilter>().sharedMesh = arch; var m = go.AddComponent<MeshRenderer>(); m.sharedMaterial = bow; m.shadowCastingMode = ShadowCastingMode.Off; bowSkin = m; m.enabled = false;
        }
        MeshRenderer bowSkin;
        /// <summary>Tests and scenes can ask for a rainbow whatever the weather: 0..1, below 0 lets the weather decide.</summary>
        public float Bow = -1;

        void Rainbow()
        {
            float wet = v.Look.Now.Wet, k = Bow >= 0 ? Bow : Ease.Smooth(.52f, .60f, v.ThawShown) * Ease.Smooth(.12f, .7f, wet) * Mathf.Clamp01(.75f + .6f * Mathf.Sin(t * .05f)); k *= 1 - v.Look.Night; if (Mathf.Abs(k - shown) < .012f) return; shown = k; bowSkin.enabled = k > .01f; if (k <= .01f) return; int rows = Bands.Length + 2;
            for (int i = 0; i < arcCol.Length; i++) { int b = i % rows; float end = Ease.Smooth(0, .22f, Mathf.Sin(Mathf.PI * (i / rows) / 48f)); var c = b == 0 ? Bands[0] : b == rows - 1 ? Bands[^1] : Bands[b - 1]; c.a = b == 0 || b == rows - 1 ? 0 : .34f * k * Mathf.Lerp(.35f, 1, end); arcCol[i] = c; } arch.colors32 = arcCol;
        }

        // ---- every frame -------------------------------------------------------------------------------------

        public void Tick(float dt)
        {
            t += dt; float thaw = v.ThawShown, spring = Ease.Smooth(.30f, .80f, thaw), night = v.Look.Night; var m = v.Look.Now; float speed = Mathf.Lerp(3.4f, 1.1f, Ease.Smooth(.1f, .7f, thaw)); var sun = v.Wild && v.Wild.Sun ? v.Wild.Sun.At : Vector3.forward * 260; float sunTurn = Mathf.Atan2(sun.x, sun.z); var eye = v.Eye ? v.Eye.T.position : Vector3.up * 3;
            foreach (var c in all)
            {
                float reach = c.Low ? Near : Reach; c.At += Wind * (speed * c.Pace * (c.Low ? .45f : 1) * dt); float along = c.At.x * Wind.x + c.At.z * Wind.z; if (along > reach) c.At -= Wind * (2 * reach); float edge = Mathf.Clamp01((reach - Mathf.Abs(along)) / (reach * .22f)), k = Ease.OutBack(edge, 1.1f);
                // they make way for the Sun and for the stalk
                var at = c.At; float away = Mathf.DeltaAngle(Mathf.Atan2(at.x, at.z) * Mathf.Rad2Deg, sunTurn * Mathf.Rad2Deg); if (at.z > 0) at.y += (c.Low ? 30 : 46) * Mathf.Exp(-away * away / (c.Low ? 260 : 420)); if (c.Low) { var q = at.XZ() - Plan.Planter; float d = q.magnitude; if (d < 17) { q *= 17 / Mathf.Max(d, .1f); at.x = Plan.Planter.x + q.x; at.z = Plan.Planter.y + q.y; } } at.y += Mathf.Sin(t * .21f + c.Wave) * (c.Low ? 1.1f : 3);
                // and melt away in front of his face
                k *= Ease.Smooth(11, 18, Vector3.Angle(at - eye, sun - eye)); float puff = c.Size * k * (c.Low ? Mathf.Lerp(.8f, 1, spring) : Mathf.Lerp(1.15f, .85f, spring)); c.T.position = at; c.T.rotation = Quaternion.Euler(0, c.Turn + Mathf.Sin(t * .07f + c.Wave) * 8, 0); c.T.localScale = new Vector3(puff * (1 + .03f * Mathf.Sin(t * .6f + c.Wave)), puff * Mathf.Lerp(.72f, 1, spring), puff);
            }
            var heavy = new Color(.46f, .50f, .78f); var tint = Color.Lerp(Color.Lerp(heavy, new Color(1, .86f, .90f), Ease.Smooth(.10f, .36f, thaw)), new Color(1.75f, 1.70f, 1.72f), spring); tint = Color.Lerp(tint, heavy * .7f, night); float most = Mathf.Lerp(12, 2.6f, spring); Paint(skin, tint, Mathf.Lerp(.5f, 1.5f, spring), Mathf.Lerp(.86f, .34f, spring), most); Paint(lowSkin, tint, Mathf.Lerp(.6f, 1.5f, spring), Mathf.Lerp(.70f, .22f, spring), most); Rainbow();
        }
        static void Paint(Material m, Color tint, float glow, float fog, float most) { m.SetFloat("_Most", most); m.SetColor("_Tint", tint); m.SetFloat("_Glow", glow); m.SetFloat("_Fog", fog); }
    }
}
