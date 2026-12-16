using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace HotMitts
{
    /// <summary>The small life of the valley: birds, butterflies, bees, bunnies, a duck with her ducklings, fireflies at dusk and geese on their way home. Only where the ground has thawed, only around Coalby, and always the same few.</summary>
    public class Critters : MonoBehaviour
    {
        enum Doing { Sit, Circle, Land }
        class Bird { public Puppet P; public Doing Do; public Vector3 At, V; public int Perch = -1; public float T, Wait, Chirp, Flap, Yaw, Want, Size, Hop = 9, Peck = 9, Way; public bool On; }
        class Wing { public Puppet P; public Vector3 At, V, Goal; public float T, Wait, Phase, Grown, Try; public bool Bee, Sits, On; }
        class Bunny { public Puppet P; public Vector3 At, From, To; public float T = 9, Long, Rest, Yaw, Grown, Try; public int Hops; public bool On, Afraid; }
        struct Perch { public Vector3 At; public int Heap; public bool Taken; }
        struct Fly { public Vector3 Home; public float Phase, Try, Light; }

        Valley v; readonly List<Bird> birds = new List<Bird>(); readonly List<Wing> wings = new List<Wing>(); readonly List<Bunny> bunnies = new List<Bunny>(); Perch[] perches; Vector3 hero, eye; bool low; float t;

        static Material Tinted(string name, float r, float g, float b) => Art.Shared("critter " + name, "Toy", m => { m.SetFloat("_Snow", 0); m.SetFloat("_Gloss", .25f); m.SetFloat("_Fade", 0); m.SetColor("_Tint", new Color(r, g, b)); });

        public void Build(Valley valley)
        {
            v = valley; low = v.Detail == Valley.Level.Low; Material[] coats = { Tinted("blue", 1, 1, 1), Tinted("robin", 2.1f, .74f, .42f), Tinted("yellow", 2.2f, 1.22f, .55f) }, silks = { coats[0], Tinted("sky silk", .55f, 1.1f, 3.4f), Tinted("rose silk", 1.1f, .70f, 2.2f), Tinted("pale silk", 1.0f, 1.25f, 2.4f) };
            for (int i = 0; i < (low ? 4 : 7); i++) birds.Add(new Bird { P = Make("bird", coats[i % 3], !low), Size = 1.5f + i % 3 * .14f, Way = i % 2 * 2 - 1, Wait = i * .7f });
            for (int i = 0; i < (low ? 6 : 11); i++) wings.Add(new Wing { P = Make("butterfly", silks[i % 4], false), Phase = i * 2.3f, Try = i * .1f }); for (int i = 0; i < (low ? 2 : 5); i++) wings.Add(new Wing { P = Make("bee", coats[0], false), Phase = i * 1.9f, Try = i * .13f, Bee = true });
            for (int i = 0; i < (low ? 3 : 5); i++) bunnies.Add(new Bunny { P = Make("bunny", coats[0], !low), Try = i * .2f }); Seats(); Pond(); Dusk(); Homing();
        }
        Puppet Make(string model, Material skin, bool shadows) { var p = Art.Make(model, transform, skin, On.Helper, shadows); p.Go.SetActive(false); return p; }

        // ---- where a bird likes to sit -------------------------------------------------------------------------

        void Seats()
        {
            var list = new List<Perch> { new Perch { Heap = -1 } }; var tops = new Dictionary<string, List<Vector3>>();
            foreach (var q in Plan.Props)
            {
                if (q.Model is not ("lantern_post" or "bench" or "mailbox" or "fence" or "signpost" or "snowman" or "scarecrow" or "beehive" or "arch" or "gate" or "stall" or "cottage_a" or "cottage_b" or "cottage_c" or "bakery" or "barn" or "clock_tower")) continue; if (!tops.TryGetValue(q.Model, out var at)) tops[q.Model] = at = Tops(q.Model);
                var turn = Quaternion.Euler(0, q.Turn, 0); foreach (var p in at) list.Add(new Perch { At = Ground.On(q.At) + turn * p * q.Size, Heap = q.Heap });
            }
            perches = list.ToArray();
        }
        /// <summary>The highest point of a model, and the highest one on its other end.</summary>
        static List<Vector3> Tops(string model)
        {
            var all = new List<Vector3>(); var nodes = Art.Nodes(model); var found = new List<Vector3>(); if (nodes == null) return found;
            foreach (var n in nodes) { if (!n.Mesh || n.Name is "snow" or "lit") continue; var m = Matrix4x4.TRS(n.At, n.Turn, Vector3.one); for (int k = n.Parent; k >= 0; k = nodes[k].Parent) m = Matrix4x4.TRS(nodes[k].At, nodes[k].Turn, Vector3.one) * m; foreach (var p in n.Mesh.vertices) all.Add(m.MultiplyPoint3x4(p)); }
            var best = Vector3.zero; foreach (var p in all) if (p.y > best.y) best = p; found.Add(best); var other = best; float far = 1; foreach (var p in all) if (p.y > best.y - .16f && (p - best).Flat().magnitude > far) { far = (p - best).Flat().magnitude; other = p; } if (far > 1) found.Add(other); return found;
        }
        Vector3 Seat(int i) => i == 0 ? v.Village.Stalk.TopAt + new Vector3(.95f, .42f, .35f) : perches[i].At;
        int Choose()
        {
            int best = -1; float score = 0; for (int k = 0; k < 14; k++) { int i = Random.Range(0, perches.Length); ref var q = ref perches[i]; if (q.Taken || q.Heap >= 0 && v.Ice.HeapGone[q.Heap] < .9f || i == 0 && v.Village.Stalk.Height < 5) continue; var at = Seat(i); float d = (at - hero).magnitude; if (d < 6.5f || d > 46 || (at - eye).sqrMagnitude < 40) continue; float s = Random.value + 8 / d + (i == 0 ? .6f : 0); if (s > score) { score = s; best = i; } } return best;
        }

        void Birds(float dt)
        {
            int many = Mathf.RoundToInt(Mathf.Lerp(2, birds.Count, Ease.Smooth(.10f, .55f, v.ThawShown))); if (v.Look.Night > .6f) many = Mathf.Min(many, 2);
            for (int i = 0; i < birds.Count; i++)
            {
                var b = birds[i]; if (!b.On) { if (i >= many) continue; b.On = true; b.P.Go.SetActive(true); Arrive(b); b.Wait = i * 1.3f; } b.T += dt; var to = hero - b.At; float far = to.Flat().magnitude; if (far > 78) { if (i >= many) { Rest(b); b.On = false; b.P.Go.SetActive(false); continue; } Arrive(b); }
                if (b.Do == Doing.Sit) Sitting(b, dt, far); else Flying(b, dt, i >= many);
                b.P.T.SetPositionAndRotation(b.At, b.Do == Doing.Sit ? Quaternion.Euler(b.Peck < .5f ? 44 * Ease.Hump(b.Peck * 2) : -8, b.Yaw, 0) : Quaternion.Euler(Mathf.Clamp(-b.V.y * 6, -40, 34), b.Yaw, Mathf.Clamp(Mathf.DeltaAngle(b.Yaw, b.Want) * -.7f, -38, 38))); b.P.T.localScale = Vector3.one * b.Size; Beat(b, dt);
            }
        }
        void Arrive(Bird b) { Rest(b); float a = Random.Range(0f, 6.28f); b.At = hero + new Vector3(Mathf.Sin(a) * 52, Random.Range(10f, 18f), Mathf.Cos(a) * 52); b.V = (hero - b.At).Flat().normalized * 7; b.Do = Doing.Circle; b.T = 0; b.Wait = Random.Range(1f, 7f); }
        void Rest(Bird b) { if (b.Perch >= 0) perches[b.Perch].Taken = false; b.Perch = -1; }
        void Up(Bird b, bool afraid)
        {
            Rest(b); b.Do = Doing.Circle; b.T = 0; b.Wait = Random.Range(5f, 12f); var away = (b.At - hero).Flat().normalized; b.V = afraid ? away * 4.5f + Vector3.up * 5.5f : Random.insideUnitSphere.Flat() * 3 + Vector3.up * 4; b.Want = Mathf.Atan2(b.V.x, b.V.z) * Mathf.Rad2Deg; b.Yaw = b.Want;
            if (!afraid || (b.At - eye).sqrMagnitude > 900) return; v.Sound.At("bird", b.At, .5f, Random.Range(1.25f, 1.5f), 30); v.Fx.Puff(b.At, new Color(.95f, .97f, 1, .7f), 2, 1, .16f, .6f);
        }
        void Sitting(Bird b, float dt, float far)
        {
            b.At = Seat(b.Perch); b.Hop += dt; b.Peck += dt; if (b.Hop < .22f) b.At.y += Ease.Hump(b.Hop / .22f) * .09f; if (far < 4.4f && Mathf.Abs(hero.y - b.At.y) < 7 || b.T > b.Wait || (b.At - eye).sqrMagnitude < 10) { Up(b, far < 8); return; }
            if (Random.value < dt * .9f) { b.Hop = 0; b.Want = b.Yaw + Random.Range(-75f, 75f); } else if (Random.value < dt * .35f) b.Peck = 0; b.Yaw = Mathf.MoveTowardsAngle(b.Yaw, b.Want, dt * 620); if ((b.Chirp -= dt) > 0) return; b.Chirp = Random.Range(4f, 15f); if ((b.At - eye).sqrMagnitude < 900) { v.Sound.At("bird", b.At, .30f, Random.Range(.92f, 1.22f), 28); b.Hop = 0; }
        }
        void Flying(Bird b, float dt, bool leaving)
        {
            Vector3 want; float nimble = 1.7f; if (b.Do == Doing.Circle)
            {
                var o = (b.At - hero).Flat(); float r = o.magnitude; var n = r < .1f ? Vector3.forward : o / r; var round = new Vector3(n.z, 0, -n.x) * b.Way; float height = Ground.At(b.At.x, b.At.z) + 8.5f + 2.5f * Mathf.Sin(t * .4f + b.Size * 40); want = leaving ? n : (round - n * Mathf.Clamp((r - 15) / 9, -1, 1)).normalized; want = want * 7.5f + Vector3.up * Mathf.Clamp(height - b.At.y, -3, 3.5f);
                if (b.T > b.Wait && !leaving) { int p = Choose(); if (p < 0) b.Wait = b.T + 3; else { b.Perch = p; perches[p].Taken = true; b.Do = Doing.Land; b.T = 0; } }
            }
            else
            {
                var to = Seat(b.Perch); var d = to + Vector3.up * .05f - b.At; float left = d.magnitude; if (left < .16f) { b.Do = Doing.Sit; b.At = to; b.T = 0; b.Wait = Random.Range(8f, 26f); b.Chirp = Random.Range(1f, 4f); b.Want = b.Yaw; b.Hop = 0; return; } if ((to - hero).Flat().magnitude < 4.6f && Mathf.Abs(to.y - hero.y) < 7 || b.T > 14) { Up(b, false); return; }
                var over = left > 5 ? d + Vector3.up * Mathf.Min(3, left * .25f) : d; want = over.normalized * Mathf.Min(7.5f, .8f + left * 1.9f); nimble = 1.8f + 14 / (left + .7f);
            }
            b.V = Vector3.Lerp(b.V, want, Ease.Towards(nimble, dt)); b.At += b.V * dt; if (b.V.Flat().sqrMagnitude > .2f) b.Want = Mathf.Atan2(b.V.x, b.V.z) * Mathf.Rad2Deg; b.Yaw = Mathf.LerpAngle(b.Yaw, b.Want, Ease.Towards(7, dt));
        }
        static readonly Quaternion FoldL = Quaternion.Euler(0, 0, 52) * Quaternion.Euler(0, -82, 0), FoldR = Quaternion.Euler(0, 0, -52) * Quaternion.Euler(0, 82, 0);
        void Beat(Bird b, float dt)
        {
            var l = b.P["wing_l"]; var r = b.P["wing_r"]; if (b.Do == Doing.Sit) { float k = Ease.Towards(16, dt); l.localRotation = Quaternion.Slerp(l.localRotation, FoldL, k); r.localRotation = Quaternion.Slerp(r.localRotation, FoldR, k); return; }
            bool glide = b.Do == Doing.Circle && b.V.y < .6f && Mathf.Sin(t * .9f + b.Size * 50) > .15f; b.Flap += dt * (glide ? 0 : b.Do == Doing.Land ? 30 : 24); float a = glide ? 9 : 8 + 46 * Mathf.Sin(b.Flap), e = glide ? Ease.Towards(8, dt) : 1; l.localRotation = Quaternion.Slerp(l.localRotation, Quaternion.Euler(0, 0, -a), e); r.localRotation = Quaternion.Slerp(r.localRotation, Quaternion.Euler(0, 0, a), e);
        }

        // ---- butterflies and bees ---------------------------------------------------------------------------------

        void Wings(float dt)
        {
            bool season = v.ThawShown > .5f && v.Look.Night < .5f && v.Look.Hush < .5f; foreach (var w in wings)
            {
                if (!w.On) { if (!season || (w.Try -= dt) > 0) continue; w.Try = .3f; if (!Flower(hero, w.Bee ? 16 : 22, out var p)) continue; w.On = true; w.At = w.Goal = p + Vector3.up * .8f; w.V = Vector3.zero; w.Grown = 0; w.T = 0; w.Sits = false; w.P.Go.SetActive(true); }
                float far = (w.At - hero).Flat().magnitude; w.Grown = Mathf.MoveTowards(w.Grown, season && far < 30 ? 1 : 0, dt * 1.6f); if (w.Grown <= 0 && (!season || far > 30)) { w.On = false; w.P.Go.SetActive(false); continue; }
                w.T += dt; var d = w.Goal - w.At; if (w.Sits ? w.T > w.Wait || (w.At - hero).magnitude < 1.7f : w.T > w.Wait || d.sqrMagnitude < .02f) { bool flower = !w.Sits && d.sqrMagnitude < .03f && w.Goal.y - Ground.At(w.Goal.x, w.Goal.z) < .75f && w.T <= w.Wait; w.T = 0; if (flower) { w.Sits = true; w.Wait = w.Bee ? Random.Range(.6f, 1.6f) : Random.Range(1.5f, 5f); w.V = Vector3.zero; } else { w.Sits = false; w.Wait = Random.Range(1.4f, 3.2f); if (Flower(w.At, w.Bee ? 5 : 4, out var p)) w.Goal = p + Vector3.up * (Random.value < .55f ? .52f : Random.Range(.8f, 2.1f)); else w.Goal = (hero + (w.At - hero) * .7f).With(y: hero.y + Random.Range(1.1f, 2.4f)); } }
                if (!w.Sits) { var want = Vector3.ClampMagnitude(d * 2.2f, w.Bee ? 3.2f : 1.7f); float near = Mathf.Clamp01(d.magnitude); if (w.Bee) want += new Vector3(Mathf.Sin(t * 7 + w.Phase), Mathf.Sin(t * 9 + w.Phase * 2) * .7f, Mathf.Cos(t * 6 + w.Phase)) * (.8f * near); else want += new Vector3(Mathf.Sin(t * 2.7f + w.Phase) * .8f, Mathf.Sin(t * 8 + w.Phase) * 1.3f, Mathf.Cos(t * 2.1f + w.Phase) * .8f) * near; w.V = Vector3.Lerp(w.V, want, Ease.Towards(w.Bee ? 7 : 4, dt)); w.At += w.V * dt; }
                float yaw = w.V.Flat().sqrMagnitude > .02f ? Mathf.Atan2(w.V.x, w.V.z) * Mathf.Rad2Deg : w.P.T.eulerAngles.y, a = w.Bee ? 30 + 34 * Mathf.Sin(t * 70 + w.Phase) : w.Sits ? 56 + 24 * Mathf.Sin(t * 2.2f + w.Phase) : 26 + 48 * Mathf.Sin(t * 19 + w.Phase); w.P.T.SetPositionAndRotation(w.At, Quaternion.Slerp(w.P.T.rotation, Quaternion.Euler(w.Bee ? 14 : -14, yaw, 0), Ease.Towards(8, dt))); w.P.T.localScale = Vector3.one * (w.Grown * (w.Bee ? 1.1f : 1.45f)); w.P["wing_l"].localRotation = Quaternion.Euler(0, 0, -a); w.P["wing_r"].localRotation = Quaternion.Euler(0, 0, a);
            }
        }
        bool Flower(Vector3 around, float r, out Vector3 p) { var q = Random.insideUnitCircle * r; p = Ground.On(new Vector2(around.x + q.x, around.z + q.y)); return Mathf.Abs(p.x) < 120 && Mathf.Abs(p.z) < 120 && p.y > Plan.WaterY + .25f && v.Ground.BloomAt(p) > .45f; }

        // ---- bunnies ------------------------------------------------------------------------------------------------

        bool Meadow(Vector3 p) => p.XZ().magnitude is > 17.5f and < 112 && p.y > Plan.WaterY + .35f && v.Ground.ThawAt(p) > .55f && !v.Ground.PavedAt(p) && !v.Ice.Covered(p.x, p.z) && !Physics.CheckSphere(p + Vector3.up * .5f, .38f, 1 << On.Props, QueryTriggerInteraction.Ignore);
        void Bunnies(float dt)
        {
            bool season = v.ThawShown > .33f; foreach (var b in bunnies)
            {
                if (!b.On) { if (!season || (b.Try -= dt) > 0) continue; b.Try = .5f; float a = Random.Range(0f, 6.28f), r = Random.Range(13f, 30f); var p = Ground.On(new Vector2(hero.x + Mathf.Sin(a) * r, hero.z + Mathf.Cos(a) * r)); if (!Meadow(p)) continue; b.On = true; b.At = p; b.T = 9; b.Rest = Random.Range(1f, 3f); b.Grown = 0; b.Yaw = Random.Range(0f, 360f); b.Hops = 0; b.P.Go.SetActive(true); }
                var to = hero - b.At; float far = to.Flat().magnitude; b.Grown = Mathf.MoveTowards(b.Grown, far > 44 || !season ? 0 : 1, dt * 3); if (b.Grown <= 0 && (far > 44 || !season)) { b.On = false; b.P.Go.SetActive(false); continue; } b.T += dt; float k = b.T / Mathf.Max(b.Long, .01f), up = 0, flat = 0, tip = 0;
                if (k < 1) { b.At = Vector3.Lerp(b.From, b.To, k); up = Ease.Hump(k); tip = -20 * Mathf.Cos(k * Mathf.PI); flat = -.10f * up; }
                else
                {
                    float since = b.T - b.Long; flat = since < .14f ? .16f * Ease.Hump(since / .14f) : 0; bool scared = far < (b.Afraid ? 10 : 5.2f); if (scared && !b.Afraid) { b.Hops = 5; b.Rest = 0; } b.Afraid = scared; if (b.Hops == 0 && b.T > b.Long + b.Rest) b.Hops = Random.Range(2, 6); else if (scared && b.Hops == 0) b.Hops = 2;
                    if (b.Hops > 0 && since > (scared ? .05f : .16f)) { b.Hops--; b.Rest = Random.Range(2f, 6.5f); float way = scared ? Mathf.Atan2(-to.x, -to.z) * Mathf.Rad2Deg + Random.Range(-34f, 34f) : b.Yaw + Random.Range(-48f, 48f), len = scared ? 1.7f : Random.Range(.6f, 1.05f); for (int n = 0; n < 4; n++) { float a = (way + (n + 1) / 2 * (n % 2 == 0 ? 55 : -55)) * Mathf.Deg2Rad; var p = Ground.On(new Vector2(b.At.x + Mathf.Sin(a) * len, b.At.z + Mathf.Cos(a) * len)); if (!Meadow(p)) continue; b.From = b.At; b.To = p; b.T = 0; b.Long = scared ? .30f : .38f; b.Yaw = a * Mathf.Rad2Deg; break; } if (b.T > 0) b.Hops = 0; else if (scared && far < 9) v.Sound.At("step_grass", b.At, .3f, 1.5f, 18); }
                }
                b.P.T.SetPositionAndRotation(b.At + Vector3.up * (up * (b.Afraid ? .55f : .34f)), Quaternion.Slerp(b.P.T.rotation, Quaternion.Euler(tip, b.Yaw + (k >= 1 && !b.Afraid ? 16 * Mathf.Sin(t * .8f + b.Rest * 9) : 0), 0), Ease.Towards(14, dt))); b.P.T.localScale = new Vector3(1 + flat * .5f, 1 - flat, 1 + flat * .5f) * (1.25f * Ease.OutBack(b.Grown));
                float twitch = Mathf.Sin(t * 1.3f + b.Rest * 5) > .9f ? Mathf.Sin(t * 34) * 12 : 0; b.P["ear_l"].localRotation = Quaternion.Euler(-up * 46 + twitch, 0, 4 * Mathf.Sin(t * 1.1f + b.Rest)); b.P["ear_r"].localRotation = Quaternion.Euler(-up * 46, 0, -4 * Mathf.Sin(t * 1.4f + b.Rest));
            }
        }

        // ---- the duck and her ducklings ------------------------------------------------------------------------------

        Puppet duck; Transform neck; readonly List<Puppet> chicks = new List<Puppet>(); readonly Vector3[] trail = new Vector3[160]; int trailAt; float swum, duckA, look, dive = 9, diveWait = 8; const int PondHeap = 20;
        void Pond() { duck = Make("valley/duck", Art.ToyClean, !low); neck = duck["head"]; duck.T.localScale = Vector3.one * 1.55f; for (int i = 0; i < (low ? 3 : 5); i++) { var c = Make("ducklet", Art.ToyClean, false); c.T.localScale = Vector3.one * (1.5f - i * .06f); chicks.Add(c); } }
        static Vector3 Lane(float a) => new Vector3(-61.2f + Mathf.Sin(a) * 4.4f + Mathf.Sin(a * 2.3f) * .5f, Plan.WaterY - .10f, -66.2f + Mathf.Cos(a) * 3.9f + Mathf.Cos(a * 1.7f) * .4f);
        Vector3 Behind(float metres) { float n = metres / .08f; int i = (int)n; var a = trail[(trailAt - i + 320) % 160]; var b = trail[(trailAt - i - 1 + 320) % 160]; return Vector3.Lerp(a, b, n - i); }
        void Ducks(float dt)
        {
            bool open = v.Ice.HeapGone[PondHeap] > .9f && (hero - new Vector3(-60, 0, -65)).Flat().sqrMagnitude < 75 * 75; if (duck.Go.activeSelf != open) { duck.Go.SetActive(open); foreach (var c in chicks) c.Go.SetActive(open); for (int i = 0; i < trail.Length; i++) trail[(trailAt + 160 - i) % 160] = Lane(duckA - i * .08f / 4.2f); } if (!open) return;
            dive += dt; diveWait -= dt; var to = hero - duck.T.position; bool near = to.magnitude < 8; if (diveWait < 0 && !near) { dive = 0; diveWait = Random.Range(9f, 20f); } float under = dive < 2.2f ? Ease.Smooth(0, .4f, dive) * (1 - Ease.Smooth(1.7f, 2.2f, dive)) : 0, pace = .85f * (1 - under) * (.75f + .25f * Mathf.Sin(t * .7f)); duckA += dt * pace / 4.2f; var at = Lane(duckA); swum += dt * pace; while (swum > .08f) { swum -= .08f; trailAt = (trailAt + 1) % 160; trail[trailAt] = at; }
            var way = Lane(duckA + .03f) - at; float yaw = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg; duck.T.SetPositionAndRotation(at + Vector3.up * (Mathf.Sin(t * 2.1f) * .018f - under * .05f), Quaternion.Euler(under * 78 + Mathf.Sin(dive * 12) * 5 * under, yaw, Mathf.Sin(t * 1.6f) * 3)); look = Mathf.LerpAngle(look, near ? Mathf.Clamp(Mathf.DeltaAngle(yaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg), -100, 100) : 26 * Mathf.Sin(t * .6f), Ease.Towards(4, dt)); neck.localRotation = Quaternion.Euler(4 * Mathf.Sin(t * 4.2f), look, 0); if (dive < .3f && dive + dt >= .3f) v.Fx.Dots(at, new Color(.7f, .95f, 1.1f), 6, 1.4f, .1f, .5f, Vector3.up);
            for (int i = 0; i < chicks.Count; i++) { bool last = i == chicks.Count - 1; float late = last ? .9f * Mathf.Max(0, Mathf.Sin(t * .45f)) : 0, back = .78f + i * .50f + late + .06f * Mathf.Sin(t * 1.3f + i); var p = Behind(back); var d = Behind(back - .3f) - p; float hurry = last && Mathf.Cos(t * .45f) < 0 && late > .1f ? 2 : 1; p.y += .012f + Mathf.Abs(Mathf.Sin(t * 4 * hurry + i * 1.7f)) * .035f * hurry; chicks[i].T.SetPositionAndRotation(p, Quaternion.Euler(0, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg + Mathf.Sin(t * 2.4f + i * 2) * 9, Mathf.Sin(t * 5 * hurry + i) * 6)); }
        }

        // ---- fireflies ---------------------------------------------------------------------------------------------------

        Fly[] flies; Mesh glow; GameObject glowGo; Vector3[] glowP; Color[] glowC;
        void Dusk()
        {
            int n = low ? 16 : 38; flies = new Fly[n]; for (int i = 0; i < n; i++) flies[i] = new Fly { Phase = i * 1.37f, Try = i * .05f, Home = new Vector3(0, -50, 0) }; glowP = new Vector3[n * 4]; glowC = new Color[n * 4]; var uv = new Vector2[n * 4]; var idx = new int[n * 6]; for (int i = 0; i < n; i++) { int b = i * 4, k = i * 6; uv[b] = new Vector2(0, 0); uv[b + 1] = new Vector2(1, 0); uv[b + 2] = new Vector2(1, 1); uv[b + 3] = new Vector2(0, 1); idx[k] = b; idx[k + 1] = b + 2; idx[k + 2] = b + 1; idx[k + 3] = b; idx[k + 4] = b + 3; idx[k + 5] = b + 2; }
            glow = new Mesh { name = "fireflies" }; glow.MarkDynamic(); glow.SetVertices(glowP); glow.SetColors(glowC); glow.SetUVs(0, uv); glow.SetTriangles(idx, 0); glow.bounds = new Bounds(Vector3.zero, Vector3.one * 600); glowGo = new GameObject("fireflies"); glowGo.transform.SetParent(transform, false); glowGo.AddComponent<MeshFilter>().sharedMesh = glow; var r = glowGo.AddComponent<MeshRenderer>(); r.sharedMaterial = Art.Shared("fireflies", "Spark", m => { m.SetFloat("_Shape", 0); m.SetFloat("_Add", 1); m.SetFloat("_Dst", (float)UnityEngine.Rendering.BlendMode.One); }); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        }
        void Fireflies(float dt)
        {
            float thaw = v.ThawShown, dusk = Mathf.Max(Ease.Smooth(.10f, .20f, thaw) * (1 - Ease.Smooth(.42f, .56f, thaw)), Mathf.Max(v.Look.Night, v.Look.Hush) * Ease.Smooth(.04f, .15f, thaw)); bool on = dusk > .01f; if (glowGo.activeSelf != on) glowGo.SetActive(on); if (!on) return; var cam = v.Eye.T; Vector3 x = cam.right, y = cam.up; var ink = new Color(3.4f, 2.3f, .28f);
            for (int i = 0; i < flies.Length; i++)
            {
                ref var f = ref flies[i]; var o = (f.Home - hero).Flat(); bool gone = o.sqrMagnitude > 19 * 19 || f.Home.y < -40; if (gone) { f.Light = 0; if ((f.Try -= dt) < 0) { f.Try = .4f; var q = Random.insideUnitCircle * 17; var p = Ground.On(new Vector2(hero.x + q.x, hero.z + q.y)); if (p.XZ().magnitude > 14.5f && v.Ground.ThawAt(p) > .3f && !v.Ice.Covered(p.x, p.z)) f.Home = p + Vector3.up * Random.Range(.5f, 2.4f); } } else f.Light = Mathf.MoveTowards(f.Light, 1, dt * .7f);
                float a = t * .5f + f.Phase * 3, blink = Mathf.Pow(Mathf.Max(0, Mathf.Sin(t * 1.5f + f.Phase * 5)), 2); var at = f.Home + new Vector3(Mathf.Sin(a) * 1.1f + Mathf.Sin(a * 2.7f) * .3f, Mathf.Sin(a * 1.9f + f.Phase) * .4f, Mathf.Cos(a * .8f + f.Phase) * 1.1f); var c = ink * (blink * f.Light * dusk); c.a = 1; float s = .05f + .09f * blink; var r = x * s; var u = y * s; int b = i * 4; glowP[b] = at - r - u; glowP[b + 1] = at + r - u; glowP[b + 2] = at + r + u; glowP[b + 3] = at - r + u; glowC[b] = glowC[b + 1] = glowC[b + 2] = glowC[b + 3] = c;
            }
            glow.SetVertices(glowP, 0, glowP.Length, UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds); glow.SetColors(glowC, 0, glowC.Length, UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds);
        }

        // ---- geese on their way home ---------------------------------------------------------------------------------------

        const int Flock = 9; Mesh geese; GameObject geeseGo; Vector3[] geeseP; Vector3 geeseAt, geeseV; float geeseWait = 6;
        void Homing()
        {
            geeseP = new Vector3[Flock * 8]; var n = new Vector3[Flock * 8]; var c = new Color32[Flock * 8]; var idx = new int[Flock * 18]; int[] one = { 0, 1, 2, 0, 2, 3, 0, 4, 1, 4, 5, 1, 0, 1, 6, 6, 1, 7 }; for (int i = 0; i < Flock; i++) { for (int k = 0; k < 8; k++) { n[i * 8 + k] = Vector3.up; c[i * 8 + k] = k is 5 or 7 ? new Color32(70, 74, 92, 255) : k == 2 ? new Color32(48, 50, 64, 255) : new Color32(188, 184, 188, 255); } for (int k = 0; k < 18; k++) idx[i * 18 + k] = i * 8 + one[k]; }
            geese = new Mesh { name = "geese" }; geese.MarkDynamic(); geese.SetVertices(geeseP); geese.SetNormals(n); geese.SetColors(c); geese.SetTriangles(idx, 0); geese.bounds = new Bounds(Vector3.zero, Vector3.one * 900); geeseGo = new GameObject("geese"); geeseGo.transform.SetParent(transform, false); geeseGo.AddComponent<MeshFilter>().sharedMesh = geese; var r = geeseGo.AddComponent<MeshRenderer>(); r.sharedMaterial = Art.Shared("geese", "Toy", m => { m.SetFloat("_Snow", 0); m.SetFloat("_Gloss", 0); m.SetFloat("_Fade", 0); m.SetFloat("_Cull", 0); m.SetFloat("_Fog", .55f); }); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; geeseGo.SetActive(false);
        }
        /// <summary>Sends a flock of geese across the sky.</summary>
        public void Geese() { float a = Random.Range(-.7f, .7f); geeseV = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * 12; var side = new Vector3(geeseV.z, 0, -geeseV.x).normalized; geeseAt = hero.Flat() - geeseV * 13 + side * Random.Range(-34f, 34f) + Vector3.up * Random.Range(40f, 52f); geeseGo.SetActive(true); }
        void Flying(float dt)
        {
            if (!geeseGo.activeSelf) { if (v.ThawShown < .42f || (geeseWait -= dt) > 0) return; geeseWait = Random.Range(50f, 110f); Geese(); } geeseAt += geeseV * dt; if ((geeseAt - hero).Flat().magnitude > 230 && Vector3.Dot(geeseAt - hero, geeseV) > 0) { geeseGo.SetActive(false); return; }
            var f = geeseV.normalized; var x = new Vector3(f.z, 0, -f.x); for (int i = 0; i < Flock; i++)
            {
                int rank = (i + 1) / 2, side = i % 2 == 0 ? 1 : -1; var at = geeseAt - f * (rank * 3.4f + Mathf.Sin(t * .7f + i) * .5f) + x * (side * rank * 3.0f + Mathf.Sin(t * .5f + i * 2) * .4f) + Vector3.up * (Mathf.Sin(t * .8f + i * 1.3f) * .5f); float w = Mathf.Sin(t * 6.5f - rank * .8f), up = w * .9f + .15f, tip = w * 1.5f - Mathf.Cos(t * 6.5f - rank * .8f) * .5f; int b = i * 8;
                geeseP[b] = at + f * .55f; geeseP[b + 1] = at - f * .45f; geeseP[b + 2] = at + f * 1.9f + Vector3.up * .12f; geeseP[b + 3] = at + f * .5f - Vector3.up * .22f; geeseP[b + 4] = at + f * .42f + x * 1.1f + Vector3.up * up; geeseP[b + 5] = at - f * .25f + x * 2.3f + Vector3.up * tip; geeseP[b + 6] = at + f * .42f - x * 1.1f + Vector3.up * up; geeseP[b + 7] = at - f * .25f - x * 2.3f + Vector3.up * tip;
            }
            geese.SetVertices(geeseP, 0, geeseP.Length, UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds);
        }

        /// <summary>A toot sends the birds up and the bunnies off.</summary>
        public void Toot(Vector3 at) { foreach (var b in birds) if (b.On && b.Do == Doing.Sit && (b.At - at).sqrMagnitude < 18 * 18) Up(b, true); foreach (var b in bunnies) if (b.On && (b.At - at).sqrMagnitude < 15 * 15) { b.Hops = Mathf.Max(b.Hops, 4); b.Rest = 0; b.Yaw = Mathf.Atan2(b.At.x - at.x, b.At.z - at.z) * Mathf.Rad2Deg; } }

        public void Tick(float dt) { t += dt; hero = v.Hero.Feet; eye = v.Eye.T.position; Birds(dt); Wings(dt); Bunnies(dt); Ducks(dt); Fireflies(dt); Flying(dt); }
    }
}
