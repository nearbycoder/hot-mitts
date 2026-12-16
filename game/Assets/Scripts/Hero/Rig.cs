using System;
using UnityEngine;

namespace HotMitts
{
    /// <summary>Coalby's body: everything about how he looks while he walks, punches, freezes and floats. No clips: springs and sines.</summary>
    public class Rig
    {
        public readonly Puppet P; readonly Transform root, body, eyeR, eyeL, pupilR, pupilL, lidR, lidL, browR, browL, fire, door, hat, legR, legL, footR, footL, mittR, mittL, basket; readonly Transform[] pipe = new Transform[3]; readonly Puppet cap;
        readonly Vector3 bodyAt, mittRAt, mittLAt, legRAt, legLAt, footRAt, footLAt, browRAt, browLAt; readonly Quaternion lidTurn, hatTurn; readonly Quaternion[] pipeTurn = new Quaternion[3];
        Spring squash, leanX, leanZ, wag, wagZ, doorSpring; Spring3 mr, ml; float stride, blink = 2, blinkT, speak, mood, look; Vector2 gaze, gazeWant; float gazeWait; float[] jab = { 9, 9 }; Vector3[] jabTo = new Vector3[2]; float[] jabTime = { .22f, .22f }; bool[] jabBig = new bool[2]; float fling;
        public float Plump = 1, Frozen, Cold, Load, Heat = 1, Cheer; public bool Float, Flop, Throwing, Golden; public float MittGlow; float tootT = 9, hugT = 9, landV; public Vector3 MittR => mittR.position; public Vector3 MittL => mittL.position; public Vector3 Belly => body.TransformPoint(new Vector3(0, .62f, .45f)); public Vector3 Chimney => hat ? hat.position : body.position + Vector3.up * 1.7f; Material mittSkin;

        public Rig(Transform parent)
        {
            P = Art.Make("coalby", parent, Art.ToyHero, On.Hero); Transform G(string n) => P[n] ? P[n] : P.T;
            root = G("root"); body = G("body"); eyeR = G("eye_r"); eyeL = G("eye_l"); pupilR = G("pupil_r"); pupilL = G("pupil_l"); lidR = G("lid_r"); lidL = G("lid_l"); browR = G("brow_r"); browL = G("brow_l"); fire = G("fire"); door = G("door"); hat = G("hat"); legR = G("leg_r"); legL = G("leg_l"); footR = G("foot_r"); footL = G("foot_l"); mittR = G("mitt_r"); mittL = G("mitt_l"); basket = G("basket"); for (int i = 0; i < 3; i++) { pipe[i] = G("pipe" + (i + 1)); pipeTurn[i] = pipe[i].localRotation; }
            bodyAt = body.localPosition; mittRAt = mittR.localPosition; mittLAt = mittL.localPosition; legRAt = legR.localPosition; legLAt = legL.localPosition; footRAt = footR.localPosition; footLAt = footL.localPosition; browRAt = browR.localPosition; browLAt = browL.localPosition; lidTurn = lidR.localRotation; hatTurn = hat.localRotation; mr.X = mittRAt; ml.X = mittLAt;
            if (Art.Has("cap")) { cap = Art.Make("cap", hat, Art.ToyHero, On.Hero); cap.Go.SetActive(false); }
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
            float bob = Mathf.Abs(s) * .085f * k; root.localPosition = new Vector3(shiver, 0, 0); root.localScale = new Vector3(1 - q * .55f, 1 + q, 1 - q * .55f);
            body.localPosition = bodyAt + new Vector3(0, bob, 0); body.localRotation = Quaternion.Euler(leanX.X + (tootT < .5f ? Ease.Hump(tootT / .5f) * -13 : 0), c * 3.5f * k, leanZ.X + s * 5.5f * k + shiver * 60);
            // legs: small circles; they dangle in the air
            void Leg(Transform leg, Transform foot, Vector3 legAt, Vector3 footAt, float phase) { float a = Mathf.Sin(phase), b = Mathf.Max(0, Mathf.Cos(phase)); var air = ground ? 0 : 1; leg.localPosition = legAt + new Vector3(0, bob * .6f, 0); leg.localRotation = Quaternion.Euler(a * 34 * k + air * (Float ? 12 + Mathf.Sin(t * 3 + phase) * 16 : 22 * Mathf.Sign(a + .01f)), 0, 0); foot.localRotation = Quaternion.Euler(-a * 18 * k + b * 14 * k + air * 18, 0, 0); foot.localPosition = footAt + new Vector3(0, b * .10f * k, 0); }
            Leg(legR, footR, legRAt, footRAt, stride); Leg(legL, footL, legLAt, footLAt, stride + Mathf.PI);
            // the chimney wags behind
            wag.Tick(run * 7 + rise * -.9f, 90, 6.5f, dt); wagZ.Tick(-local.x * 7 - s * 5 * k, 80, 6, dt); for (int i = 0; i < 3; i++) pipe[i].localRotation = pipeTurn[i] * Quaternion.Euler(Mathf.Clamp(wag.X, -60, 60) * (.35f + .22f * i) * -1, 0, wagZ.X * (.4f + .2f * i)); hat.localRotation = hatTurn * Quaternion.Euler(-wag.X * .7f + (tootT < .5f ? -38 * Ease.Hump(tootT / .5f) : 0), Mathf.Sin(t * 1.7f) * 6, wagZ.X * .6f);
            Mitt(0, mittR, mittRAt, ref mr, s, k, t, dt, ground, rise); Mitt(1, mittL, mittLAt, ref ml, -s, k, t, dt, ground, rise);
            Face(t, dt, breath); tootT += dt; hugT += dt;
            float flick = .85f + .10f * Mathf.Sin(t * 17) + .08f * Mathf.Sin(t * 29.3f); fire.localScale = new Vector3(1, flick * Mathf.Lerp(.35f, 1.1f, Heat), 1); doorSpring.Tick(0, 160, 9, dt); door.localRotation = Quaternion.Euler(0, Mathf.Clamp(doorSpring.X, -8, 105), 0);
            basket.localRotation = Quaternion.Euler(wag.X * .25f, 0, wagZ.X * .3f); basket.localScale = Vector3.one * (1 + .14f * Load);
        }

        void Mitt(int side, Transform m, Vector3 rest, ref Spring3 sp, float s, float k, float t, float dt, bool ground, float rise)
        {
            float side1 = Mathf.Sign(rest.x); var want = rest + new Vector3(side1 * .02f, -.10f + Mathf.Sin(t * 2.3f + side) * .03f, .05f) + new Vector3(0, .05f * Mathf.Abs(s) * k, s * .30f * k); var turn = Quaternion.Euler(-62 - s * 30 * k, side1 * -10, side1 * -16); jab[side] += dt; float j = jab[side] / jabTime[side]; float size = Plump;
            if (Float) { want = new Vector3(side1 * .13f, 1.98f, .10f); turn = Quaternion.Euler(-10, 0, side1 * 28); }
            else if (!ground && !Flop) { want += new Vector3(side1 * .16f, .22f - Mathf.Clamp(rise * .02f, -.35f, .12f), 0); turn *= Quaternion.Euler(0, 0, side1 * 38); }
            if (Flop) { want = new Vector3(side1 * .24f, 1.75f, .42f); turn = Quaternion.Euler(60, 0, 0); size *= 1.25f; }
            if (Throwing) { want = new Vector3(side1 * .22f, 1.55f, .15f); turn = Quaternion.Euler(-50, 0, 0); }
            if (tootT < .5f) want += new Vector3(side1 * .10f, .30f * Ease.Hump(tootT / .5f), .1f); if (hugT < .9f) { float h = Ease.Hump(hugT / .9f); want = Vector3.Lerp(want, new Vector3(side1 * .30f, .80f, .80f), h); turn = Quaternion.Slerp(turn, Quaternion.Euler(0, side1 * -70, 0), h); }
            if (Cheer > 0) { want += new Vector3(side1 * .05f, .75f + .12f * Mathf.Sin(t * 16 + side * 2), 0); turn = Quaternion.Euler(0, 0, side1 * 20 * Mathf.Sin(t * 16)); }
            if (Cold > .5f && j > 1 && k < .2f && !Float) want = Vector3.Lerp(want, new Vector3(side1 * .26f, .78f, .52f), Cold);
            if (j < 1)
            {
                // wind up a little, shoot out, hang there for a moment, come back
                var to = jabTo[side]; float outT = .26f; Vector3 p; if (j < outT) { float a = j / outT; p = Vector3.LerpUnclamped(rest + new Vector3(side1 * .10f, .05f, -.28f) * (1 - a), to, a * a * (3 - 2 * a) * 1.06f); } else if (j < .50f) p = to * 1.02f; else p = Vector3.Lerp(to, want, Ease.InOut((j - .50f) / .50f));
                sp.X = p; sp.V = Vector3.zero; m.localPosition = p; float fist = j < .6f ? 1 : 1 - (j - .6f) / .4f; m.localRotation = Quaternion.Slerp(turn, Quaternion.LookRotation((to - rest * .4f).normalized + Vector3.up * .01f) * Quaternion.Euler(82, side1 * 12, 0), fist); float stretch = j < outT ? 1 + .35f * Ease.Hump(j / outT) : 1 + .18f * Mathf.Exp(-(j - outT) * 22); m.localScale = new Vector3(1 + (stretch - 1) * .3f, stretch, 1 + (stretch - 1) * .3f) * size * (jabBig[side] ? 1.35f : 1.08f);
            }
            else { m.localPosition = sp.Tick(want, 170, 19, dt); m.localRotation = Quaternion.Slerp(m.localRotation, turn, Ease.Towards(15, dt)); m.localScale = Vector3.Lerp(m.localScale, Vector3.one * size, Ease.Towards(12, dt)); }
        }

        public void LookAt(Vector2 g) { gazeWant = g; gazeWait = .6f; }
        void Face(float t, float dt, float breath)
        {
            blink -= dt; if (blink < 0) { blink = UnityEngine.Random.Range(1.6f, 4.6f); blinkT = .16f; } blinkT -= dt; gazeWait -= dt; if (gazeWait < 0) { gazeWait = UnityEngine.Random.Range(.8f, 2.6f); gazeWant = UnityEngine.Random.value < .55f ? Vector2.zero : new Vector2(UnityEngine.Random.Range(-1f, 1f), UnityEngine.Random.Range(-.6f, .7f)); } gaze = Vector2.Lerp(gaze, gazeWant, Ease.Towards(14, dt));
            float hit = Mathf.Min(jab[0] / jabTime[0], jab[1] / jabTime[1]) < .7f ? 1 : 0; float shut = blinkT > 0 ? 1 : 0; float narrow = Mathf.Max(hit * .22f, Cold * .35f, breath * .25f, Cheer > 0 ? .55f : 0); if (hugT < .9f) narrow = .8f; float lid = Mathf.Max(shut, narrow, Frozen * .55f); if (Flop) lid = 0;
            foreach (var l in new[] { lidR, lidL }) l.localRotation = Quaternion.Slerp(l.localRotation, lidTurn * Quaternion.Euler(Mathf.Lerp(0, 62, lid), 0, 0), Ease.Towards(40, dt));
            var e = Quaternion.Euler(-gaze.y * 15, gaze.x * 17, 0); pupilR.localRotation = pupilL.localRotation = e; float angry = hit * 15 + (Flop ? 18 : 0) - Cold * 16 - (Cheer > 0 ? 10 : 0) - breath * 12, up = Cheer > 0 || Flop ? .06f : -hit * .02f + Cold * .02f;
            browR.localPosition = Vector3.Lerp(browR.localPosition, browRAt + Vector3.up * up, Ease.Towards(18, dt)); browL.localPosition = Vector3.Lerp(browL.localPosition, browLAt + Vector3.up * up, Ease.Towards(18, dt)); float sr = Mathf.Sign(browRAt.x); browR.localRotation = Quaternion.Slerp(browR.localRotation, Quaternion.Euler(0, 0, angry * sr), Ease.Towards(18, dt)); browL.localRotation = Quaternion.Slerp(browL.localRotation, Quaternion.Euler(0, 0, -angry * sr), Ease.Towards(18, dt));
        }

        public void Skin() { P.Paint("_Frost", Mathf.Max(Frozen, Cold * .25f)); foreach (var m in new[] { "mitt_r", "mitt_l" }) { P.Paint("_Tint", Golden ? new Vector4(1.35f, 1.05f, .35f, 1) : Vector4.one, m); P.Paint("_Flash", new Vector4(1f, .45f, .12f, MittGlow), m); } }
    }
}
