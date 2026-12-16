using System.Collections.Generic;
using UnityEngine;

namespace HotMitts
{
    /// <summary>No two Toasties come out of the same box: the first of each sort keeps its colours, the others get their enamel, china or gingham dyed.</summary>
    public static class Coat
    {
        /// <summary>Every paint whose hue lies between From and To gets another hue, and so much more or less colour and light.</summary>
        readonly struct Dye { public readonly float Hue, Sat, Val; public Dye(float hue, float sat, float val) { Hue = hue; Sat = sat; Val = val; } }

        static readonly Dye[][] Dyes =
        {
            new[] { new Dye(.108f, 1.28f, 1.4f), new Dye(.975f, 1.15f, 1.26f), new Dye(.57f, 1.12f, 1.16f), new Dye(.75f, .82f, 1.12f), new Dye(.055f, 1.2f, 1.22f) },
            new[] { new Dye(.56f, 1.15f, 1), new Dye(.40f, 1.0f, .92f), new Dye(.75f, 1.0f, 1), new Dye(.11f, 1.35f, 1), new Dye(.03f, 1.35f, 1) },
            new[] { new Dye(.985f, 1.1f, .88f), new Dye(.49f, .95f, .72f), new Dye(.63f, .85f, .78f), new Dye(.33f, .72f, .74f) },
            new[] { new Dye(.58f, .95f, .92f), new Dye(.37f, .85f, .78f), new Dye(.12f, 1.0f, 1), new Dye(.79f, .7f, .85f) }
        };
        static readonly (float from, float to)[] Band = { (.38f, .52f), (.90f, 1.0f), (.035f, .095f), (.97f, 1.045f) };
        static readonly string[][] Parts = { new[] { "body", "lid_r", "lid_l" }, new[] { "saucer", "lid_r", "lid_l", "handle_l", "leg_r", "leg_l" }, new[] { "body", "lid", "spout", "lid_r", "lid_l" }, new[] { "cloth", "leg_0", "leg_1", "leg_2", "leg_3" } };
        static readonly Dictionary<(Mesh, int), Mesh> made = new Dictionary<(Mesh, int), Mesh>();

        public static void Wear(Puppet doll, Helper.Sort kind, int nr)
        {
            if (nr == 0) return; int which = (nr - 1) % Dyes[(int)kind].Length;
            foreach (var part in Parts[(int)kind]) if (doll.Skins.TryGetValue(part, out var skin)) { var f = skin.GetComponent<MeshFilter>(); f.sharedMesh = Dyed(f.sharedMesh, which, Dyes[(int)kind][which], Band[(int)kind]); }
        }

        static Mesh Dyed(Mesh old, int which, Dye dye, (float from, float to) band)
        {
            if (made.TryGetValue((old, which), out var m) && m) return m; m = Object.Instantiate(old); m.name = old.name + " " + which; var c = m.colors32;
            for (int i = 0; i < c.Length; i++) { Color.RGBToHSV(c[i], out float h, out float s, out float v); if (s < .2f || !(h >= band.from && h <= band.to || h + 1 >= band.from && h + 1 <= band.to)) continue; Color32 n = Color.HSVToRGB(dye.Hue, Mathf.Min(1, s * dye.Sat), Mathf.Min(1, v * dye.Val)); n.a = c[i].a; c[i] = n; }
            m.colors32 = c; return made[(old, which)] = m;
        }
    }
}
