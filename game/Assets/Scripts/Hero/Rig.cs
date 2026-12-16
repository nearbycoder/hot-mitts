using System;
using UnityEngine;

namespace HotMitts
{
    /// <summary>Coalby's body: everything about how he looks while he walks, punches, freezes and floats. No clips: springs and sines.</summary>
    public class Rig
    {
        public readonly Puppet P; readonly Transform root, body, eyeR, eyeL, pupilR, pupilL, lidR, lidL, browR, browL, fire, door, hat, legR, legL, footR, footL, mittR, mittL, basket; readonly Transform[] pipe = new Transform[3]; readonly Puppet cap;
        readonly Vector3 bodyAt, mittRAt, mittLAt, legRAt, legLAt, footRAt, footLAt, browRAt, browLAt; readonly Quaternion lidTurn, hatTurn; readonly Quaternion[] pipeTurn = new Quaternion[3];
        Spring squash, leanX, leanZ, wag, wagZ, doorSpring; Spring3 mr, ml; float stride, blink = 2, blinkT, speak, mood, look; Vector2 gaze, gazeWant; float gazeWait; float[] jab = { 9, 9 }; Vector3[] jabTo = new Vector3[2]; float[] jabTime = { .22f, .22f }; bool[] jabBig = new bool[2]; readonly Cargo heap;
        public float Plump = 1, Frozen, Cold, Load, Net, Heat = 1, Cheer; public bool Float, Flop, Throwing, Golden, Less; public float MittGlow; float tootT = 9, hugT = 9, landV; public Vector3 MittR => mittR.position; public Vector3 MittL => mittL.position; public Vector3 Belly => body.TransformPoint(new Vector3(0, .62f, .45f)); public Vector3 Chimney => hat ? hat.position : body.position + Vector3.up * 1.7f; 
        /// <summary>How big the mitts look. Every Stuffing makes them grow, but at rest only two thirds as much as their punch, so that there is still a stove to be seen between them.</summary>
        float Size => 1 + (Plump - 1) * .64f; /// <summary>Where he holds the dandelion, seen from his feet.</summary>
        public Vector3 Grip => root.localPosition + root.localRotation * new Vector3(0, 2.04f + .30f * (Mathf.Min(Size, 1.25f) - 1), .20f); float tip; bool gilt; static readonly string[] Mitts = { "mitt_r", "mitt_l" };

        public Rig(Transform parent)
        {
            P = Art.Make("coalby", parent, Art.ToyHero, On.Hero); Transform G(string n) => P[n] ? P[n] : P.T;
            root = G("root"); body = G("body"); eyeR = G("eye_r"); eyeL = G("eye_l"); pupilR = G("pupil_r"); pupilL = G("pupil_l"); lidR = G("lid_r"); lidL = G("lid_l"); browR = G("brow_r"); browL = G("brow_l"); fire = G("fire"); door = G("door"); hat = G("hat"); legR = G("leg_r"); legL = G("leg_l"); footR = G("foot_r"); footL = G("foot_l"); mittR = G("mitt_r"); mittL = G("mitt_l"); basket = G("basket"); for (int i = 0; i < 3; i++) { pipe[i] = G("pipe" + (i + 1)); pipeTurn[i] = pipe[i].localRotation; }
            bodyAt = body.localPosition; mittRAt = mittR.localPosition; mittLAt = mittL.localPosition; legRAt = legR.localPosition; legLAt = legL.localPosition; footRAt = footR.localPosition; footLAt = footL.localPosition; browRAt = browR.localPosition; browLAt = browL.localPosition; lidTurn = lidR.localRotation; hatTurn = hat.localRotation; mr.X = mittRAt; ml.X = mittLAt;
            if (Art.Has("cap")) { cap = Art.Make("cap", hat, Art.ToyHero, On.Hero); cap.Go.SetActive(false); } heap = new Cargo(basket);
        }

        public void Cap(bool on) { if (cap != null) cap.Go.SetActive(on); }
        /// <summary>side 0 = right. to: where the mitt goes, seen from the root.</summary>
        public void Jab(int side, Vector3 to, float time, bool big = false) { jab[side] = 0; jabTo[side] = to; jabTime[side] = time; jabBig[side] = big; leanX.V += big ? 5 : 2.4f; squash.V += 1.2f; leanZ.V += side == 0 ? -2.2f : 2.2f; }
        public void Recoil(float k) { squash.V -= 2.6f * k; wag.V += 260 * k; }
        public void Hop(float k) { squash.V += 3.6f * k; wag.V -= 160; } public void Land(float speed) { squash.V -= Mathf.Clamp(speed * .42f, 1, 7); wag.V += speed * 22; }
        public void Toot() { tootT = 0; squash.V -= 3; } public void Hug() { hugT = 0; } public void Puff() { doorSpring.V += 700; squash.V += 2.5f; }

        public void Tick(Vector3 local, float speed, float top, bool ground, float rise, float breath, float dt)
        {
            float t = Time.time, run = Mathf.Clamp01(speed / Mathf.Max(1, top)), k = ground ? run : 0; stride += dt * (speed * 1.55f + .01f); float s = Mathf.Sin(stride), c = Mathf.Cos(stride), idle = Mathf.Sin(t * 2.1f);
            float shiver = Cold * .022f * Mathf.Sin(t * 61) + Frozen * 0;
            squash.Tick(0, 210, 15, dt); float q = Mathf.Clamp(squash.X, -.35f, .35f); if (!ground && !Float) q += Mathf.Clamp(rise * .009f, -.05f, .10f); q += idle * .010f * (1 - run) + breath * .03f * Mathf.Sin(t * 13);
            leanX.Tick(k * 9 + (Float ? -6 : 0), 120, 13, dt); leanZ.Tick(-local.x * 5 * k, 120, 12, dt);
            float bob = Mathf.Abs(s) * .085f * k;
            // belly first when he flops; he swings a little below the dandelion
            float lean = Flop ? 58 : Float ? -7 + (Less ? 0 : Mathf.Sin(t * 1.9f) * 3.5f) : 0; tip = Mathf.Lerp(tip, lean, Ease.Towards(Flop ? 16 : 9, dt)); var about = new Vector3(0, tip < 0 ? 2.04f : .75f, 0); root.localRotation = Quaternion.Euler(tip, 0, Float && !Less ? Mathf.Sin(t * 1.4f) * 4 : 0); root.localPosition = new Vector3(shiver, 0, 0) + about - root.localRotation * about; root.localScale = new Vector3(1 - q * .55f, 1 + q, 1 - q * .55f);
            body.localPosition = bodyAt + new Vector3(0, bob, 0); body.localRotation = Quaternion.Euler(leanX.X + (tootT < .5f ? Ease.Hump(tootT / .5f) * -13 : 0), c * 3.5f * k, leanZ.X + s * 5.5f * k + shiver * 60);
            // legs: small circles; they dangle in the air
            void Leg(Transform leg, Transform foot, Vector3 legAt, Vector3 footAt, float phase) { float a = Mathf.Sin(phase), b = Mathf.Max(0, Mathf.Cos(phase)); var air = ground ? 0 : 1; leg.localPosition = legAt + new Vector3(0, bob * .6f, 0); leg.localRotation = Quaternion.Euler(a * 34 * k + air * (Float ? 12 + Mathf.Sin(t * 3 + phase) * 16 : 22 * Mathf.Sign(a + .01f)), 0, 0); foot.localRotation = Quaternion.Euler(-a * 18 * k + b * 14 * k + air * 18, 0, 0); foot.localPosition = footAt + new Vector3(0, b * .10f * k, 0); }
            Leg(legR, footR, legRAt, footRAt, stride); Leg(legL, footL, legLAt, footLAt, stride + Mathf.PI);
            // the chimney wags behind
            wag.Tick(run * 7 + rise * -.9f, 90, 6.5f, dt); wagZ.Tick(-local.x * 7 - s * 5 * k, 80, 6, dt); for (int i = 0; i < 3; i++) pipe[i].localRotation = pipeTurn[i] * Quaternion.Euler(Mathf.Clamp(wag.X, -60, 60) * (.35f + .22f * i) * -1, 0, wagZ.X * (.4f + .2f * i)); hat.localRotation = hatTurn * Quaternion.Euler(-wag.X * .7f + (tootT < .5f ? -38 * Ease.Hump(tootT / .5f) : 0), Mathf.Sin(t * 1.7f) * 6, wagZ.X * .6f);
            Mitt(0, mittR, mittRAt, ref mr, s, k, t, dt, ground, rise); Mitt(1, mittL, mittLAt, ref ml, -s, k, t, dt, ground, rise);
            Face(t, dt, breath); tootT += dt; hugT += dt;
            float flick = .85f + .10f * Mathf.Sin(t * 17) + .08f * Mathf.Sin(t * 29.3f); fire.localScale = new Vector3(1, flick * Mathf.Lerp(.35f, 1.1f, Heat), 1); doorSpring.Tick(0, 160, 9, dt); door.localRotation = Quaternion.Euler(0, Mathf.Clamp(doorSpring.X, -8, 105), 0);
            basket.localRotation = Quaternion.Euler(wag.X * .25f, 0, wagZ.X * .3f); heap.Tick(Load, Net, t, dt); basket.localScale = new Vector3(1 + .12f * Load - heap.Hop * .35f, 1 + .12f * Load + heap.Hop, 1 + .12f * Load - heap.Hop * .35f);
        }

        void Mitt(int side, Transform m, Vector3 rest, ref Spring3 sp, float s, float k, float t, float dt, bool ground, float rise)
        {
            // everything is said for mitts of size 1, and for how much more they are
            float side1 = Mathf.Sign(rest.x), size = Size, more = size - 1; Quaternion Turn(float x, float y, float z) => Quaternion.Euler(x, side1 * y, side1 * z); Vector3 At(float x, float y, float z) => new Vector3(side1 * x, y, z);
            // fingers up and a little apart, the star to the back and the side, the heart in the palm to the front: so the thumb rests on the pot and never goes into it or through the lid
            var want = rest + At(.12f + .05f * k + .58f * more, -.10f + .30f * more + Mathf.Sin(t * 2.3f + side) * .03f, .05f) + new Vector3(0, .05f * Mathf.Abs(s) * k, s * .30f * k); var turn = Turn(0, 0, -19) * Turn(-60 - s * 30 / size * k, -10, -25); jab[side] += dt; float j = jab[side] / jabTime[side];
            if (Float) { size = Mathf.Min(size, 1.25f); more = size - 1; want = At(.43f + .42f * more, 1.96f + .30f * more + side * .15f, .22f); turn = Turn(0, 0, 9) * Turn(-76, 0, -50); }
            else if (!ground && !Flop) { want += At(.10f, .24f - Mathf.Clamp(rise * .02f, -.35f, .12f), 0); turn = Turn(0, 0, -18) * turn; }
            if (Flop) { size *= 1.15f; var up = Quaternion.Inverse(root.localRotation); want = up * (At(1.16f + .80f * more, 1.22f + .15f * more, .20f) - root.localPosition); turn = up * Turn(0, 0, -42 + (Less ? 0 : 5) * Mathf.Sin(t * 23 + side * 2)) * Turn(-52, 0, 0); } // arms out, like somebody who jumps into a lake
            if (Throwing) { want = At(.66f + .45f * more, 1.74f + .25f * more, .30f); turn = Turn(-50, 0, 0); }
            if (tootT < .5f) want += At(.10f, .30f * Ease.Hump(tootT / .5f), .1f);
            if (hugT < .9f) { float h = Ease.Hump(hugT / .9f); want = Vector3.Lerp(want, At(.58f + .34f * more, .80f + .15f * more, .72f + .20f * more), h); turn = Quaternion.Slerp(turn, Turn(0, -36, 0) * Turn(-8, 0, -78), h); }
            if (Cheer > 0) { want = rest + At(.06f + .62f * more, .84f + .24f * more + .12f * Mathf.Sin(t * 16 + side * 2), 0); turn = Turn(0, 0, -14 + 15 * Mathf.Sin(t * 16 + side * 2)) * Turn(-82, 0, 0); }
            if (Cold > .5f && j > 1 && k < .2f && !Float && !Flop) { want = Vector3.Lerp(want, At(.84f + .44f * more, .72f + .20f * more, .36f), Cold); turn = Quaternion.Slerp(turn, Turn(0, 0, 10) * Turn(-74, 0, -66), Cold); }
            if (j < 1)
            {
                // wind up a little, shoot out, hang there for a moment, come back. The mitt swells while it flies. It leans back, swings forward and hits palm first with the fingers up: from behind the player sees the star on it and never looks into the cuff
                var to = jabTo[side]; float outT = .26f, swell; Vector3 p; if (j < outT) { float a = j / outT; swell = a; p = Vector3.LerpUnclamped(want + At(.06f, .05f, -.28f) * (1 - a), to, a * a * (3 - 2 * a) * 1.06f); } else if (j < .50f) { swell = 1; p = to * 1.02f; } else { swell = 1 - Ease.InOut((j - .50f) / .50f); p = Vector3.Lerp(to, want, 1 - swell); }
                sp.X = p; sp.V = Vector3.zero; m.localPosition = p; float fist = j < .6f ? 1 : 1 - (j - .6f) / .4f; float tilt = j < outT ? Mathf.Lerp(-112, -48, j / outT) : -48 - 16 * Mathf.Clamp01((j - outT) * 4); m.localRotation = Quaternion.Slerp(turn, Quaternion.LookRotation(new Vector3(to.x - rest.x * .4f, (to.y - rest.y) * .4f, Mathf.Max(to.z, .8f))) * Turn(0, 0, 10) * Quaternion.Euler(tilt, 0, 0), fist); float stretch = j < outT ? 1 + .35f * Ease.Hump(j / outT) : 1 + .18f * Mathf.Exp(-(j - outT) * 22); m.localScale = new Vector3(1 + (stretch - 1) * .3f, stretch, 1 + (stretch - 1) * .3f) * Mathf.Lerp(size, Plump * (jabBig[side] ? 1.3f : 1.08f), swell);
            }
            else { m.localPosition = sp.Tick(want, 170, 19, dt); m.localRotation = Quaternion.Slerp(m.localRotation, turn, Ease.Towards(15, dt)); m.localScale = Vector3.Lerp(m.localScale, Vector3.one * size, Ease.Towards(12, dt)); }
        }

        public void LookAt(Vector2 g) { gazeWant = g; gazeWait = .6f; }
        void Face(float t, float dt, float breath)
        {
            blink -= dt; if (blink < 0) { blink = UnityEngine.Random.Range(1.6f, 4.6f); blinkT = .16f; } blinkT -= dt; gazeWait -= dt; if (gazeWait < 0) { gazeWait = UnityEngine.Random.Range(.8f, 2.6f); gazeWant = UnityEngine.Random.value < .55f ? Vector2.zero : new Vector2(UnityEngine.Random.Range(-1f, 1f), UnityEngine.Random.Range(-.6f, .7f)); } gaze = Vector2.Lerp(gaze, gazeWant, Ease.Towards(14, dt));
            float hit = Mathf.Min(jab[0] / jabTime[0], jab[1] / jabTime[1]) < .7f ? 1 : 0; float shut = blinkT > 0 ? 1 : 0; float narrow = Mathf.Max(hit * .22f, Cold * .35f, breath * .25f, Cheer > 0 ? .12f : 0); if (hugT < .9f) narrow = .8f; float lid = Mathf.Max(shut, narrow, Frozen * .55f); if (Flop) lid = 0;
            lidR.localRotation = lidL.localRotation = Quaternion.Slerp(lidR.localRotation, lidTurn * Quaternion.Euler(Mathf.Lerp(0, 62, lid), 0, 0), Ease.Towards(40, dt));
            var e = Quaternion.Euler(-gaze.y * 15, gaze.x * 17, 0); pupilR.localRotation = pupilL.localRotation = e; float angry = hit * 15 + (Flop ? 18 : 0) - Cold * 16 - (Cheer > 0 ? 10 : 0) - breath * 12, up = Cheer > 0 || Flop ? .06f : -hit * .02f + Cold * .02f;
            browR.localPosition = Vector3.Lerp(browR.localPosition, browRAt + Vector3.up * up, Ease.Towards(18, dt)); browL.localPosition = Vector3.Lerp(browL.localPosition, browLAt + Vector3.up * up, Ease.Towards(18, dt)); float sr = Mathf.Sign(browRAt.x); browR.localRotation = Quaternion.Slerp(browR.localRotation, Quaternion.Euler(0, 0, angry * sr), Ease.Towards(18, dt)); browL.localRotation = Quaternion.Slerp(browL.localRotation, Quaternion.Euler(0, 0, -angry * sr), Ease.Towards(18, dt));
        }

        public void Skin() { P.Paint("_Frost", Mathf.Max(Frozen, Cold * .25f)); if (Golden != gilt) { gilt = Golden; foreach (var m in Mitts) if (P.Skins.TryGetValue(m, out var skin)) { var f = skin.GetComponent<MeshFilter>(); f.sharedMesh = Gilding.Swap(f.sharedMesh, gilt); P.Paint("_Gloss", gilt ? .95f : .45f, m); P.Paint("_Gilt", default(Vector4), m); } } if (gilt) foreach (var m in Mitts) P.Paint("_Gilt", new Vector4(.31f, .42f, Less ? 0 : .75f, 0), m); foreach (var m in Mitts) P.Paint("_Flash", new Vector4(1f, .45f, .12f, MittGlow), m); }

        /// <summary>Golden Mitts: what was red is gold, and shines a little (see _Gilt in Toy.shader), and what was yellow is red.</summary>
        static class Gilding
        {
            static readonly System.Collections.Generic.Dictionary<Mesh, Mesh> other = new System.Collections.Generic.Dictionary<Mesh, Mesh>();
            public static Mesh Swap(Mesh old, bool gold)
            {
                if (other.TryGetValue(old, out var m) && m) return m; if (!gold) return old; m = UnityEngine.Object.Instantiate(old); m.name = old.name + " gold"; var c = m.colors32;
                for (int i = 0; i < c.Length; i++) { Color.RGBToHSV(c[i], out float h, out float s, out float v); if (s < .35f) continue; bool red = h < .045f || h > .9f; if (!red && h > .2f) continue; v = red ? 1 - Mathf.Max(0, 1 - v * 1.12f) * .78f : v * .92f; Color32 n = red ? Color.HSVToRGB(Mathf.Lerp(.020f, .101f, v), Mathf.Lerp(.96f, .88f, v), v) : Color.HSVToRGB(.995f, .74f, v); n.a = red ? (byte)255 : c[i].a; c[i] = n; }
                m.colors32 = c; other[old] = m; other[m] = old; return m;
            }
        }

        /// <summary>What lies in the basket: ice that rises and grows with the load, and puffs that look over the rim when the net is more than half full.</summary>
        class Cargo
        {
            // where a chunk lies when the basket is full, seen from the rim, and its size; then the load at which it turns up
            static readonly Vector4[] Ice = { new(.04f, -.02f, .07f, 1.05f), new(-.20f, -.02f, .03f, .95f), new(.23f, -.01f, -.01f, .92f), new(.0f, .02f, -.10f, .85f), new(-.12f, .18f, .03f, .90f), new(.14f, .18f, -.01f, .85f), new(.01f, .35f, .02f, .85f) }; static readonly float[] From = { .02f, .13f, .25f, .38f, .54f, .68f, .84f };
            static readonly Vector4[] Puffs = { new(-.35f, .17f, -.06f, .52f), new(.36f, .14f, -.03f, .48f), new(.07f, .16f, -.20f, .42f) }; static readonly float[] Over = { .5f, .7f, .9f };
            readonly Transform[] ice = new Transform[Ice.Length], puffs = new Transform[Puffs.Length]; float was, shown, net; Spring hop; public float Hop => hop.X;

            public Cargo(Transform basket)
            {
                for (int i = 0; i < ice.Length; i++) ice[i] = Put(basket, Art.Mesh("lump_" + i % 3), Art.ToyHero, Quaternion.Euler(i * 37 % 50 - 25, i * 131 + 20, i * 53 % 44 - 22)); for (int i = 0; i < puffs.Length; i++) puffs[i] = Put(basket, Art.Mesh("puff"), Art.ToyHero, Quaternion.Euler(-10, 180 + (i == 0 ? 24 : i == 1 ? -24 : 4), i == 0 ? 8 : -8));
            }
            static Transform Put(Transform basket, Mesh mesh, Material skin, Quaternion turn) { var go = new GameObject("load") { layer = On.Hero }; go.transform.SetParent(basket, false); go.transform.localRotation = turn; go.AddComponent<MeshFilter>().sharedMesh = mesh; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = skin; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; go.SetActive(false); return go.transform; }
            public void Tick(float load, float nets, float t, float dt)
            {
                if (load > was) hop.V = Mathf.Max(hop.V, 1.5f); was = load; hop.Tick(0, 260, 11, dt); shown = load > shown ? Mathf.Lerp(shown, load, Ease.Towards(9, dt)) : Mathf.MoveTowards(shown, load, dt * 2.4f); net = Mathf.MoveTowards(net, nets, dt * 1.6f);
                float up = .26f + Mathf.Lerp(-.20f, .04f, Ease.Smooth(0, .85f, shown));
                for (int i = 0; i < ice.Length; i++) { float k = Ease.Smooth(From[i], From[i] + .12f, shown + (i == 0 && load > 0 ? .06f : 0)); bool on = k > .01f; if (ice[i].gameObject.activeSelf != on) ice[i].gameObject.SetActive(on); if (!on) continue; var h = Ice[i]; ice[i].localPosition = new Vector3(h.x, up + h.y + hop.X * (.5f + h.y * 2), h.z); ice[i].localScale = Vector3.one * (h.w * (.55f + .45f * k)); }
                for (int i = 0; i < puffs.Length; i++) { float k = Ease.Smooth(Over[i], Over[i] + .1f, net); bool on = k > .01f; if (puffs[i].gameObject.activeSelf != on) puffs[i].gameObject.SetActive(on); if (!on) continue; var h = Puffs[i]; float side = Ease.Smooth(.45f, 1, k); puffs[i].localPosition = new Vector3(h.x * (.35f + .65f * side), h.y - .30f * (1 - Ease.Smooth(0, .6f, k)) + hop.X * .6f + Mathf.Sin(t * 2.2f + i * 2) * .012f, h.z * side); puffs[i].localScale = Vector3.one * (h.w * (.3f + .7f * k)); }
            }
        }
    }
}
