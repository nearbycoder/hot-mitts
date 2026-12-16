using System.Collections.Generic;
using UnityEngine;

namespace HotMitts
{
    /// <summary>The map of Dapplebrook: what stands where. Everything else asks here.</summary>
    public static class Plan
    {
        public const float Edge = 112;                   // how far Coalby can walk
        public const float Square = 16;                  // the paved village square

        public struct Heap { public string Name; public Vector2 At; public float R, H, Block; public int Kind; public float HollowR, HollowH; public string Holds; public float Face; }
        public struct Prop { public string Model; public Vector2 At; public float Turn, Size; public int Heap; public bool Solid; }
        public struct Stone { public string Model; public Vector2 At; public float Turn, Size, Sink; }
        public struct Spot { public Vector2 At; public float Up, Turn; public int Heap; }

        public static readonly List<Heap> Heaps = new List<Heap>(); public static readonly List<Prop> Props = new List<Prop>();
        public static readonly Spot[] Neighbours = new Spot[16]; public static readonly List<Spot> Hampers = new List<Spot>(), Geysers = new List<Spot>(); public static readonly Spot[] Keeps = new Spot[(int)K.Count];
        public static readonly Vector2[] Stream = { new(-14, 112), new(-24, 92), new(-40, 74), new(-52, 52), new(-58, 30), new(-62, 8), new(-61, -14), new(-57, -34), new(-58, -52) };
        public static readonly Vector2 Pond = new(-59, -64); public const float PondR = 11.5f, WaterY = -1.15f;
        public static readonly List<Vector2[]> Paths = new List<Vector2[]>();
        /// <summary>Where the valley ends: crags, boulders and pines on the slope. Nobody gets there, so they are only a picture (see Scenery.Rim).</summary>
        public static readonly List<Stone> Edges = new List<Stone>(); static readonly Vector2[] Road = { new(24, -72), new(21, -84), new(18.5f, -98), new(19.2f, -112), new(21.6f, -126) };   // the one road that leaves

        // where the machines of the square stand
        public static readonly Vector2 Kettle = new(-9.6f, 3.6f), Planter = new(8.8f, 5.6f), Quilt = new(-5.2f, -9.6f), Bellows = new(8.6f, -8.2f), Mantel = new(0, -14.4f), Start = new(2.5f, -4.4f);

        /// <summary>The name of a place inside a sentence: cottages, hills and glaciers go by their names, the others are the Barn and the Bakery. first: at the start of one.</summary>
        public static string The(int heap, bool first = false) { var n = Heaps[heap].Name; return n.StartsWith("Glacier ") || n is "Teapot Cottage" or "Butter Cottage" or "Salmon House" or "Sledge Hill" or "North Corner" ? n : (first ? "The " : "the ") + n; }
        /// <summary>The Barn is, the Beehives are.</summary>
        public static string Is(int heap) => Heaps[heap].Name.EndsWith("s") ? "are" : "is";

        static int Add(string name, float x, float z, float r, float h, int kind, float block, string holds = null, float hollowR = 0, float hollowH = 0, float face = 0)
        { Heaps.Add(new Heap { Name = name, At = new Vector2(x, z), R = r, H = h, Kind = kind, Block = block, Holds = holds, HollowR = hollowR, HollowH = hollowH, Face = face }); return Heaps.Count - 1; }
        static void Put(string model, float x, float z, float turn = 0, float size = 1, int heap = -1, bool solid = true) => Props.Add(new Prop { Model = model, At = new Vector2(x, z), Turn = turn, Size = size, Heap = heap, Solid = solid });

        static Plan()
        {
            // ---- ring 1: Frost
            Add("First Heap", 1.5f, 27, 5.6f, 3.6f, 0, 1.08f);
            Add("Butter Cottage", 33.5f, 17.9f, 8.4f, 7.2f, 0, 1.17f, "cottage_a", 3.9f, 6.0f, -118);
            Add("Wood Pile", 13, -27, 5.2f, 3.6f, 0, 1.11f);
            Add("Salmon House", 28.5f, -22, 8.2f, 8.2f, 0, 1.19f, "cottage_b", 3.4f, 7.2f, -52);
            Add("Teapot Cottage", -15, -36.3f, 8.4f, 7.0f, 0, 1.19f, "cottage_c", 3.9f, 5.8f, 22);
            Add("Bakery", -36, 9.6f, 9.2f, 7.8f, 0, 1.22f, "bakery", 4.6f, 6.2f, 105);
            Add("Snowball", -20, 27, 5.6f, 3.9f, 0, 1.11f);
            Add("North Corner", 17, 40, 6.2f, 4.6f, 0, 1.17f);
            Add("Sledge Hill", -31, -13, 5.4f, 4.0f, 0, 1.15f);
            // ---- ring 2: Blue Ice
            Add("Orchard", 35, 60, 10.5f, 6.2f, 1, 1.59f);
            Add("Clock Tower", -31, 52, 10.5f, 10.5f, 1, 1.64f, "clock_tower", 3.0f, 10.0f, 150);
            Add("Bandstand", 13.7f, -65, 10.5f, 7.4f, 1, 1.61f, "bandstand", 3.8f, 5.6f, -12);
            Add("Well Garden", 55, -5, 9.0f, 6.4f, 1, 1.57f, "well", 1.5f, 2.6f, -85);
            Add("Hay Field", 47, -50, 9.4f, 6.6f, 1, 1.59f);
            Add("Reed Bank", -37, -46, 7.6f, 5.8f, 1, 1.54f);
            Add("Market", 59, 34, 9.0f, 6.8f, 1, 1.59f, "stall", 2.2f, 3.0f, -120);
            Add("Old Oak", -2, 61, 8.8f, 6.4f, 1, 1.59f, "willow", 1.0f, 5.5f);
            // ---- ring 3: Deep Ice
            Add("Windmill", 82, 6, 11.5f, 11.5f, 2, 2.13f, "windmill", 3.4f, 9.6f, -90);
            Add("Barn", 77, -42, 11.5f, 9.0f, 2, 2.11f, "barn", 5.0f, 7.0f, -60);
            Add("Greenhouse", -86, -8, 11.0f, 8.0f, 2, 2.08f, "greenhouse", 4.4f, 5.0f, 88);
            Add("Duck Pond", -59, -66, 11.0f, 4.4f, 2, 1.99f);
            Add("South Wall", 41, -86, 11.5f, 9.0f, 2, 2.11f);
            Add("Hollow", -13, -92, 11.5f, 9.6f, 2, 2.13f);
            Add("East Shoulder", 85, 50, 11.5f, 10.0f, 2, 2.13f);
            Add("Beehives", -86, 34, 10.5f, 8.6f, 2, 2.11f);
            // ---- the Glacier: Old Ice
            Add("Glacier Heart", 4, 96, 15, 15.0f, 3, 2.75f);
            Add("Glacier West", -34, 94, 11.5f, 11.5f, 3, 2.69f);
            Add("Glacier East", 36, 93, 12.5f, 12.5f, 3, 2.71f);
            Add("Glacier Shoulder", 64, 78, 10.5f, 10.0f, 3, 2.63f);
            Add("Glacier Spur", -68, 76, 10.5f, 10.0f, 3, 2.63f);

            for (int i = 0; i < Heaps.Count; i++) if (Heaps[i].Holds != null) Put(Heaps[i].Holds, Heaps[i].At.x, Heaps[i].At.y, Heaps[i].Face, 1, i);

            // ---- paths from the square to the houses
            void Path(params float[] xz) { var p = new Vector2[xz.Length / 2]; for (int i = 0; i < p.Length; i++) p[i] = new Vector2(xz[i * 2], xz[i * 2 + 1]); Paths.Add(p); }
            Path(10, 9, 20, 14, 29, 16); Path(29, 16, 42, 25, 56, 31); Path(56, 31, 70, 22, 79, 8); Path(11, -10, 20, -17, 26, -20); Path(26, -20, 42, -12, 53, -6); Path(53, -6, 66, 0, 79, 5); Path(-6, -14, -11, -25, -14, -32); Path(-14, -32, 0, -48, 11, -60); Path(-15, 3, -24, 6, -31, 8); Path(-31, 8, -46, -4, -61, -8, -80, -8); Path(0, 16, 1, 28, -1, 44, -2, 55); Path(-1, 44, -16, 48, -27, 50); Path(4, 40, 18, 52, 31, 58); Path(11, -60, 24, -72, 37, -82); Path(26, -20, 40, -40, 58, -44, 72, -42); Path(-2, 60, 3, 78, 4, 92);

            // ---- loose props
            Put("signpost", 12.8f, 9.8f, -140, 1, -1, false); Put("bench", -13.2f, -4.5f, 70); Put("bench", 13.6f, 1.2f, -95); Put("barrel", -14.2f, 6.8f, 20); Put("crate", -14.6f, 5.3f, 40); Put("crate", 13.5f, -10.6f, 12); Put("mailbox", 25.5f, 12.5f, -130, 1, 1); Put("mailbox", -9.5f, -29.5f, 20, 1, 4); Put("fence", 41, 12.5f, 60, 1, 1); Put("fence", 42.3f, 15.3f, 70, 1, 1);
            Put("fence", 34, -28.8f, -35, 1, 3); Put("fence", 36.6f, -26.6f, -45, 1, 3); Put("snowman", -16.5f, 18.5f, 150, 1, 6); Put("wheelbarrow", 16.5f, -22.5f, 35, 1, 2); Put("swing", 8, -56, 60, 1, 11); Put("beehive", -81, 40, 160, 1, 24); Put("beehive", -84, 43, 190, 1, 24); Put("beehive", -90, 41, 140, 1, 24); Put("haystack", 43, -55, 0, 1.2f, 13); Put("haystack", 51, -53, 80, 1, 13); Put("haystack", 49, -45, 30, .9f, 13); Put("scarecrow", 44, -47, -60, 1, 13);
            Put("bridge", -61.6f, -9.2f, 90, 1, 19); Put("jetty", -50, -62, 90, 1, 20); Put("rowboat", -57, -60, 40, 1, 20, false); Put("birdbath", 60, 2, 0, 1, 12); Put("arch", 48.5f, -7.5f, 80, 1, 12); Put("gate", 69, -38.5f, -60, 1, 18); Put("fence", 66.6f, -41.4f, 30, 1, 18); Put("fence", 70.5f, -35.6f, 30, 1, 18); Put("stones", -58, 20, 90, 1.3f, 19, false); Put("stall", -27, 17, 130, 1, 5); Put("barrel", -30.5f, 2.6f, 0, 1, 5); Put("crate", 64, 30, 33, 1, 15); Put("barrel", 65.5f, 31, 0, 1, 15); Put("rowboat", -66, -46, 110, 1, 20, false);
            for (int i = 0; i < 8; i++) { float a = (i * 45 + 22.5f) * Mathf.Deg2Rad; Put("lantern_post", Mathf.Sin(a) * 15.6f, Mathf.Cos(a) * 15.6f, i * 45 + 202.5f, 1, -1); }
            foreach (var (x, z, h) in new[] { (27.5f, 10.5f, 1), (22f, -14f, 3), (-10.5f, -24f, 4), (-25f, 4f, 5), (3.5f, 46f, 16), (50f, 27f, 15), (46f, -10f, 12), (6f, -55f, 11), (-24f, 46f, 10), (72f, 2f, 17), (66f, -44f, 18), (-76f, -11f, 19) }) Put("lantern_post", x, z, x * 7, 1, h);

            // ---- trees: an orchard, pines along the valley edge, single trees in between
            var rnd = new Rnd(4242); void Tree(string m, float x, float z, float size, int heap = -1) => Put(m, x, z, rnd.Range(0f, 360f), size, heap);
            foreach (var (x, z) in new[] { (28f, 55f), (33f, 53f), (39f, 56f), (30f, 61f), (36f, 62f), (42f, 62f), (32f, 67f), (39f, 68f) }) Tree(rnd.Chance(.5f) ? "tree_b" : "tree_c", x, z, rnd.Range(.85f, 1.05f), 9);
            Tree("willow", -48, -56, 1, 20); Tree("willow", -70, -70, 1.1f, 20); Tree("tree_c", 22, 25, 1, 1); Tree("tree_a", 41.5f, 22, 1, 1); Tree("tree_a", 21, -29, .95f, 3); Tree("tree_c", -23.5f, -34, 1, 4); Tree("tree_b", -8, -42, 1, 4); Tree("tree_a", -43, 16, 1.05f, 5); Tree("tree_c", -41, 2, .9f, 5); Tree("tree_a", 5, -74, 1, 11); Tree("tree_c", 23, -60, 1, 11); Tree("tree_a", 63, -10, 1.1f, 12); Tree("tree_b", 52, -13, .9f, 12); Tree("tree_a", -39, 45, 1.1f, 10); Tree("tree_c", -24, 60, 1, 10); Tree("tree_a", 67, 40, 1, 15);
            for (int i = 0; i < 190; i++)
            {
                float a = rnd.Range(0f, 6.2832f), r = Mathf.Sqrt(rnd.Range(.16f, 1.28f)) * 106; var p = new Vector2(Mathf.Sin(a) * r, Mathf.Cos(a) * r); bool rim = r > 98;
                if (!Free(p, rim ? 2.0f : 3.4f, rim ? .85f : 1.12f)) continue; int near = Nearest(p);
                Tree(rim || rnd.Chance(.55f) ? (rnd.Chance(.4f) ? "pine_a" : rnd.Chance(.5f) ? "pine_b" : "pine_c") : rnd.Chance(.6f) ? "tree_a" : "tree_c", p.x, p.y, rnd.Range(.8f, 1.25f) * (rim ? 1.15f : .9f), near);
            }
            for (int i = 0; i < 130; i++) { float a = rnd.Range(0f, 6.2832f), r = Mathf.Sqrt(rnd.Range(.04f, 1f)) * 104; var p = new Vector2(Mathf.Sin(a) * r, Mathf.Cos(a) * r); if (Free(p, 1.6f, 1.05f)) Put(rnd.Chance(.5f) ? "bush_a" : "bush_b", p.x, p.y, rnd.Range(0f, 360f), rnd.Range(.8f, 1.3f), Nearest(p), false); }
            for (int i = 0; i < 90; i++) { float a = rnd.Range(0f, 6.2832f), r = Mathf.Sqrt(rnd.Range(.06f, 1.3f)) * 104; var p = new Vector2(Mathf.Sin(a) * r, Mathf.Cos(a) * r); if (Free(p, 2f, 1.05f)) Put("rock_" + (r > 96 ? rnd.Range(1, 4) : rnd.Range(0, 2)), p.x, p.y, rnd.Range(0f, 360f), rnd.Range(.7f, 1.2f), Nearest(p)); }
            Rim();

            // ---- neighbours: deep in the heaps, easy ice first. Angle 0 is the side away from the square, part: 0 the middle, 1 the rim
            int who = 0; void Folk(int heap, float angle, float part) { var h = Heaps[heap]; var at = h.At + Turned(h.At.normalized, angle) * (h.R * part); Neighbours[who] = new Spot { At = at, Turn = Mathf.Atan2(-at.x, -at.y) * Mathf.Rad2Deg + (who * 37 % 50 - 25), Heap = heap }; who++; }
            Folk(0, 30, .22f); Folk(1, 40, .70f); Folk(2, -60, .25f); Folk(8, 20, .20f); Folk(7, 180, .30f); Folk(5, -35, .72f); Folk(3, 45, .66f); Folk(4, -40, .70f); Folk(12, 60, .50f); Folk(16, -70, .42f); Folk(14, 180, .35f); Folk(11, 70, .62f); Folk(15, -60, .55f); Folk(19, 50, .66f); Folk(21, 120, .45f); Folk(29, 180, .40f);

            // ---- hampers: frozen into heaps. up: height above the ground
            void Hamper(int heap, float dx, float dz, float up = 0) { var h = Heaps[heap]; Hampers.Add(new Spot { At = h.At + new Vector2(dx, dz), Up = up, Turn = (heap * 73) % 360, Heap = heap }); }
            Hamper(2, .4f, .3f); Hamper(6, -.5f, .6f); Hamper(8, .3f, -.5f); Hamper(7, 0, .4f); Hamper(13, -3.6f, 2.4f); Hamper(14, .6f, 0); Hamper(11, 5.2f, 3.4f); Hamper(10, -5.2f, -3.2f); Hamper(12, 4.4f, 3f); Hamper(16, 4.6f, -2.2f); Hamper(9, .4f, -1.4f); Hamper(21, 0, .6f); Hamper(22, 1.2f, -1); Hamper(23, -.8f, 0); Hamper(20, 4.2f, -3); Hamper(24, 2, 1.4f); Hamper(18, -7f, 3.4f); Hamper(17, 5.8f, -3.6f); Hamper(25, 2, -4); Hamper(27, -1.4f, -2.2f);

            // ---- geysers: between the heaps, so that a blast reaches two or three of them
            void Geyser(float x, float z, int heap) => Geysers.Add(new Spot { At = new Vector2(x, z), Turn = x * 11, Heap = heap });
            Geyser(22, 28.5f, 1); Geyser(-27.5f, 20, 5); Geyser(21, -38, 3); Geyser(47, 46, 15); Geyser(-46, -36, 14); Geyser(68, -20, 18);

            // ---- keepsakes: on top of heaps, behind houses, out on the rim. up > 0: that high in the ice
            void Keep(K k, float x, float z, float up, int heap) => Keeps[(int)k] = new Spot { At = new Vector2(x, z), Up = up, Turn = (int)k * 51, Heap = heap };
            Keep(K.Lantern, 1.2f, 27.6f, 3.2f, 0); Keep(K.SnowGlobe, 19, -13.5f, 0, 3); Keep(K.Bell, 40.5f, 27.5f, 0, 1); Keep(K.Sock, -27, 33.5f, 0, 6); Keep(K.Skate, -24.5f, -42, 0, 4); Keep(K.Marble, 16.6f, 40.4f, 4.0f, 7); Keep(K.Spoon, -44, 8, 0, 5); Keep(K.Duck, 26, -70, 0, 11); Keep(K.Horseshoe, 47.4f, -50.5f, 5.6f, 13); Keep(K.Jam, 63, 42.5f, 0, 15);
            Keep(K.Harmonica, 2.5f, 71, 0, 16); Keep(K.Watch, -39, 60.5f, 0, 10); Keep(K.Teapot, 88, -50, 0, 18); Keep(K.Kite, 92, 14, 0, 17); Keep(K.Soldier, 40.6f, -86.4f, 8.0f, 21); Keep(K.MusicBox, -12.6f, -92.4f, 8.6f, 22); Keep(K.Gnome, -93, -2, 0, 19); Keep(K.Whisk, 4.2f, 95.6f, 13.4f, 25);
        }

        static Vector2 Round(float degrees, float r) => new Vector2(Mathf.Sin(degrees * Mathf.Deg2Rad) * r, Mathf.Cos(degrees * Mathf.Deg2Rad) * r);

        /// <summary>Rock in clusters all around: a giant far back in the slope, two that lean on it, small ones at their feet. Only the road and the stream come through.</summary>
        static void Rim()
        {
            // the road out. What grew there makes way
            Paths.Add(Road); Props.RemoveAll(q => ToLine(Road, q.At) < 2.6f);
            var rnd = new Rnd(618); float road = Mathf.Atan2(19.6f, -115) * Mathf.Rad2Deg, stream = Mathf.Atan2(-14, 112) * Mathf.Rad2Deg; string last = "";
            float Gap(float a) => Mathf.Min(Mathf.Abs(Mathf.DeltaAngle(a, road)) - 1.5f, Mathf.Abs(Mathf.DeltaAngle(a, stream)));
            void Crag(string kind, float a, float size, float back, float sink) { float wide = 4.6f * size, r = Edge + 1.5f + 3.3f * size + back; if (Gap(a) * Mathf.Deg2Rad * r < wide + 2.2f) return; Edges.Add(new Stone { Model = kind, At = Round(a, r), Turn = a + 180 + rnd.Range(-26f, 26f), Size = size, Sink = sink }); }
            string Any(params string[] of) { string k; do k = of[rnd.Range(0, of.Length)]; while (k == last); return last = k; }
            for (float a = 0; a < 358;)
            {
                float big = rnd.Range(1.75f, 2.6f), half = big * 2.5f; float mid = a + half; Crag(Any("crag_0", "crag_1", "crag_2", "crag_4"), mid, big, rnd.Range(1f, 8f), rnd.Range(.28f, .48f));
                foreach (int s in new[] { -1, 1 }) { float q = rnd.Range(1.25f, 1.8f); Crag(Any("crag_0", "crag_2", "crag_3", "crag_4"), mid + s * half * rnd.Range(.72f, .95f), q, rnd.Range(0f, 4f), rnd.Range(.22f, .42f)); if (rnd.Chance(.6f)) Crag(Any("crag_3", "crag_2"), mid + s * half * rnd.Range(.2f, 1.2f), rnd.Range(1.0f, 1.3f), rnd.Range(-.6f, 1f), rnd.Range(.30f, .5f)); }
                a += half * 2 + rnd.Range(-.5f, 2.5f);
            }
            bool InBed(float a) => Mathf.Abs(Mathf.DeltaAngle(a, SunFace.Side)) < 19;     // nothing stands in front of the Sun's bed
            for (int i = 0; i < 11; i++) if (!InBed(i * 32.7f)) Crag(Any("crag_0", "crag_2", "crag_3"), i * 32.7f + rnd.Range(-9f, 9f), rnd.Range(1.1f, 2.0f), rnd.Range(22f, 38f), rnd.Range(.35f, .55f));     // and a few alone, high in the meadows
            int rocks = Edges.Count; bool Room(Vector2 p, float k) { if (InBed(Mathf.Atan2(p.x, p.y) * Mathf.Rad2Deg) && p.magnitude > 124) return false; for (int i = 0; i < rocks; i++) if ((Edges[i].At - p).magnitude < Edges[i].Size * k) return false; return ToLine(Road, p) > 3.4f && Mathf.Abs(Mathf.DeltaAngle(Mathf.Atan2(p.x, p.y) * Mathf.Rad2Deg, road)) * p.magnitude > 260; }
            // boulders that have come down, and woods that climb the slope
            for (int i = 0; i < 70; i++) { var p = Round(rnd.Range(0f, 360f), rnd.Range(113.5f, 122f)); if (Room(p, 3.2f) && ToStream(p) > 4) Edges.Add(new Stone { Model = "rock_" + rnd.Range(1, 4), At = p, Turn = rnd.Range(0f, 360f), Size = rnd.Range(.7f, 1.5f), Sink = .2f }); }
            for (int i = 0; i < 62; i++) { float a = rnd.Range(0f, 360f), r = 116 + 44 * Mathf.Pow(rnd.Value, 1.3f); int n = rnd.Range(3, 8); for (int k = 0; k < n; k++) { var p = Round(a, r) + Round(rnd.Range(0f, 360f), rnd.Range(1.5f, 7f)); if (p.magnitude > Edge + 2 && Room(p, 3.0f) && ToStream(p) > 5) Edges.Add(new Stone { Model = "fir", At = p, Turn = rnd.Range(0f, 360f), Size = rnd.Range(.75f, 1.35f) }); } }
        }

        /// <summary>The rim is low where the road goes over it.</summary>
        public static float Pass(Vector2 p) { float a = Mathf.DeltaAngle(Mathf.Atan2(p.x, p.y) * Mathf.Rad2Deg, 170.2f) / 9; return 1 - .42f * Mathf.Exp(-a * a) * Ease.Smooth(Edge, Edge + 20, p.magnitude); }

        /// <summary>The land is drawn up around the crags, like snow that has blown against them.</summary>
        public static float Bank(Vector2 p) { float h = 0; foreach (var q in Edges) { if (q.Model[0] != 'c') break; float d = (q.At - p).sqrMagnitude, w = 6.4f * q.Size; if (d < w * w) h = Mathf.Max(h, Ease.Smooth(1, .25f, Mathf.Sqrt(d) / w) * (.5f + q.Size)); } return h; }

        static Vector2 Turned(Vector2 v, float degrees) { float a = degrees * Mathf.Deg2Rad, c = Mathf.Cos(a), q = Mathf.Sin(a); return new Vector2(v.x * c + v.y * q, v.y * c - v.x * q); }
        static int Nearest(Vector2 p) { int best = -1; float d = 1e9f; for (int i = 0; i < Heaps.Count; i++) { float q = (Heaps[i].At - p).magnitude - Heaps[i].R; if (q < d) { d = q; best = i; } } return best; }

        static bool Free(Vector2 p, float room, float heapRoom)
        {
            if (p.magnitude < Square + 4) return false;
            foreach (var h in Heaps) if ((h.At - p).magnitude < h.R * heapRoom) return false;
            foreach (var q in Props) if ((q.At - p).magnitude < room) return false;
            if (ToStream(p) < 5 || (Pond - p).magnitude < PondR + 2) return false;
            foreach (var path in Paths) if (ToLine(path, p) < 2.4f) return false;
            return true;
        }

        public static float ToStream(Vector2 p) => ToLine(Stream, p);
        public static float ToLine(Vector2[] line, Vector2 p)
        {
            float best = 1e9f;
            for (int i = 0; i + 1 < line.Length; i++) { var a = line[i]; var d = line[i + 1] - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, d) / d.sqrMagnitude); best = Mathf.Min(best, (a + d * t - p).sqrMagnitude); }
            return Mathf.Sqrt(best);
        }
    }
}
