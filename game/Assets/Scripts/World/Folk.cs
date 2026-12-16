using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace HotMitts
{
    /// <summary>A neighbour who has been thawed out: shakes off the ice, finds a spot in the village, does what he or she does best, and likes a chat.</summary>
    public class Folk : Thing
    {
        enum Doing { Ice, Shake, Joy, Walk, Fly, Stay, Dance }
        enum Gait { Step, Waddle, Hop, Roll }
        struct Pose { public Quaternion Body, Head, R, L; public float LegR, LegL, Up, Flat, Lids, Wink, Follow; public Vector3 Prop; }
        class Place { public Vector3 At; public float Yaw; public bool Sit, Wet, Home; }

        public readonly Neighbour N; public readonly int Id; readonly Puppet p; readonly string ask; Doing doing; float t, yaw, waveT = 9, waveWait, talkT = 9, jolt = 9, hail, sylWait, checkWait, blink = 9, blinkWait, lookYaw, lookPitch, lookW, gait, speed, act, wheel, skipped; int syl, route; uint said; int last = -1;
        Vector3 pos, from, push; float flyLen, flyHigh; Place place, home, spot, visit; Folk chat; float sayT = 9, stayLeft; Puppet seed; Pose now, ice; Quaternion propIce, hold; readonly Quaternion[] lidRest = new Quaternion[2]; readonly Transform root, body, head, armR, armL, legR, legL, prop, tail, ring, beard, tassel, wheelsF, wheelsB; readonly Transform[] lid = new Transform[2], ears = new Transform[2], braids = new Transform[2]; Quaternion tailRest, tasselRest; readonly Quaternion[] earRest = new Quaternion[2]; float hip; int ringAt, beatSeen; bool told; const float Trip = 4.9f; float trip = 9;
        Wild Wild => V.Wild; bool Busy => talkT < 2.6f;
        public bool Settled => doing is Doing.Stay or Doing.Dance;

        // the same order as Neighbour.All
        static readonly Gait[] Gaits = { Gait.Step, Gait.Waddle, Gait.Waddle, Gait.Step, Gait.Step, Gait.Waddle, Gait.Hop, Gait.Step, Gait.Hop, Gait.Waddle, Gait.Roll, Gait.Waddle, Gait.Waddle, Gait.Step, Gait.Waddle, Gait.Step };
        static readonly float[] Voice = { .80f, 1.25f, .92f, 1.32f, 1.0f, 1.38f, .95f, .70f, 1.30f, .58f, 1.62f, .86f, 1.10f, 1.06f, 1.20f, 1.02f };
        const int Thistle = 0, Henrietta = 1, Gus = 2, Prickle = 3, Vesper = 4, Dot = 5, Lilo = 6, Barnaby = 7, Clementine = 8, Tam = 9, Pim = 10, Hoot = 11, Rosalind = 12, Scraps = 13, Mabel = 14, Duchess = 15;

        // where they stand in the square (x, z, turn), and the place that is really theirs: which heap has to go, where, and which way to look
        static readonly Vector3[] InSquare = { new(-4, 12.2f, 160), new(-7.6f, -5.2f, 55), new(3.8f, 13.0f, 12), new(2.4f, 7.8f, 195), new(-3.2f, 9.4f, 165), new(-6.8f, 12.2f, 150), new(3.4f, -11.6f, -15), new(-13.2f, -4.5f, 70), new(-11.4f, -8.6f, 52), new(12.2f, -4.2f, -72), new(0, 6, 90), new(8.2f, 12.4f, 212), new(.6f, 11.0f, 180), new(-12.3f, 1.6f, 52), new(11.5f, 8.2f, 225), new(13.6f, 1.2f, -95) };
        static readonly (int heap, float x, float z, float turn)[] Homes = { (-1, 0, 0, 0), (5, -31.3f, 6.5f, 105), (20, -52.1f, -62, 285), (-1, 0, 0, 0), (15, 56.0f, 32.2f, -120), (16, .8f, 58.0f, 170), (20, -54.6f, -66.4f, 40), (-1, 0, 0, 0), (19, -79.4f, -10.2f, 88), (13, 44.1f, -53.7f, 40), (-1, 0, 0, 0), (10, -30.3f, 47.0f, 150), (11, 13.7f, -65, -12), (17, 78.0f, 8.0f, 100), (12, 52.4f, -3.0f, 215), (-1, 0, 0, 0) };
        static readonly string[] Off = { null, "My bakery is free. Follow the smell.", "Open water. The fleet sails at once.", null, "A market needs a magician. Watch closely.", "A tree with nobody under it. Excuse me.", "The pond. The pond. The pond.", null, "Glass. Soil. Warm soil. I must run.", "Is that hay? That looks like lying down.", null, "The tower is clear. Lectures resume at once.", "They have dug out my stage. Be still, my heart.", "That windmill squeaks. I can hear it from here.", "Flowers near the well. Dry ones. I am coming.", null };
        static readonly Vector2[] Round = { new(-4, 12.0f), new(6.2f, 10.4f), new(12.0f, 4.0f), new(11.2f, -1.8f), new(5.6f, -11.6f), new(-1.6f, -11.2f), new(-9.6f, -5.6f), new(-12.4f, -1.2f), new(-8.0f, 8.8f) };
        // what nobody can walk through
        static readonly Vector3[] Solid = { new(0, 0, 2.5f), new(-9.6f, 3.6f, 2.6f), new(8.8f, 5.6f, 2.4f), new(-5.2f, -9.6f, 2.2f), new(8.6f, -8.2f, 2.9f), new(0, -14.4f, 2.2f), new(-13.2f, -4.5f, 1.2f), new(13.6f, 1.2f, 1.2f), new(12.8f, 9.8f, .6f), new(-14.4f, 6, 1.2f), new(13.5f, -10.6f, .9f) };

        public Folk(Valley v, Neighbour n)
        {
            V = v; N = n; Id = n.Index; p = n.P; ask = "Talk to " + Neighbour.All[Id].name; Reach = Id == Lilo ? 5.4f : Id == Gus ? 3.2f : 2.7f; At = new Vector3(0, -999, 0); root = p["root"]; body = p["body"]; head = p["head"]; armR = p["arm_r"]; armL = p["arm_l"]; legR = p["leg_r"]; legL = p["leg_l"]; prop = p["prop"]; tail = p["tail"]; ring = p["ring"]; beard = p["beard"]; tassel = p["tassel"]; wheelsF = p["wheels_front"]; wheelsB = p["wheels_back"];
            for (int i = 0; i < 2; i++) { string s = i == 0 ? "_l" : "_r"; lid[i] = p["lid" + s]; lidRest[i] = lid[i].localRotation; ears[i] = p["ear" + s]; if (ears[i]) earRest[i] = ears[i].localRotation; braids[i] = p["braid" + s]; } if (tail) tailRest = tail.localRotation; if (tassel) tasselRest = tassel.localRotation; hip = legR.localPosition.y;
            ice = new Pose { Body = body.localRotation, Head = head.localRotation, R = armR.localRotation, L = armL.localRotation, LegR = -Signed(legR), LegL = -Signed(legL) }; now = ice; propIce = prop.localRotation; hold = ice.R * propIce; pos = p.T.position; yaw = p.T.eulerAngles.y; act = Id * 1.7f; blinkWait = 1 + Id * .31f; now.Follow = ice.Follow = 1;
            foreach (var part in new[] { "eye_l", "eye_r", "pupil_l", "pupil_r", "lid_l", "lid_r" }) if (p.Skins.TryGetValue(part, out var s)) s.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; foreach (var part in new[] { "lid_l", "lid_r" }) if (p.Skins.TryGetValue(part, out var s)) s.sharedMaterial = Art.Shared("folk lid", "Toy", m => { m.SetFloat("_Snow", 0); m.SetFloat("_Gloss", .3f); m.SetColor("_Tint", new Color(1.75f, 1.75f, 1.75f)); }); if (v.Detail == Valley.Level.Low) p.Shadows(false); if (n.Free) { V.Fx.Shade(p.T, Wide, .5f); Settle(Want()); }
        }
        static float Signed(Transform x) { float a = x.localEulerAngles.x; return a > 180 ? a - 360 : a; }
        float Wide => Id is Tam or Pim ? .72f : .56f;

        // ---- joining, places ---------------------------------------------------------------------------------

        /// <summary>The ice is gone. First things first: a good shake.</summary>
        public void Join() { if (doing != Doing.Ice) return; doing = Doing.Shake; t = 0; pos = p.T.position; yaw = p.T.eulerAngles.y; V.Fx.Shade(p.T, Wide, .5f); At = pos; }

        Place Want()
        {
            if (Homes[Id].heap >= 0) { home ??= Find(Homes[Id]); if (home != null) return home; } if (visit != null && stayLeft > 0) return visit; if (spot != null) return spot; var q = InSquare[Id]; bool sit = Id is Barnaby or Duchess; var at = Ground.On(new Vector2(q.x, q.y)); float y = q.z; if (sit) at += Quaternion.Euler(0, y, 0) * Vector3.forward * .06f; return spot = new Place { At = at, Yaw = y, Sit = sit };
        }
        /// <summary>Somebody's own place, once the ice there is gone and the ground is warm.</summary>
        Place Find((int heap, float x, float z, float turn) h)
        {
            if (V.Ice.HeapGone[h.heap] < .97f && !V.Ice.HeapSwept[h.heap]) return null; var at = Ground.On(new Vector2(h.x, h.z)); if (V.Ground.ThawAt(at) < .3f && V.Ready) return null; if (Id == Lilo) return new Place { At = at.With(y: Plan.WaterY - .30f), Yaw = h.turn, Wet = true, Home = true };
            if (Physics.Raycast(at + Vector3.up * 2.4f, Vector3.down, out var hit, 6, 1 << On.Ground | 1 << On.Props, QueryTriggerInteraction.Ignore)) at.y = hit.point.y; return new Place { At = at, Yaw = h.turn, Home = true, Sit = Id == Tam };
        }
        /// <summary>Those who stand about in the square call on each other now and then.</summary>
        public bool Social => doing == Doing.Stay && !place.Home && Id is not (Thistle or Pim) && chat == null && visit == null && !Busy && t > 8;
        public bool Roams => !place.Sit && Id != Prickle;
        public bool Call(Folk on)
        {
            var d = (pos - on.pos).Flat(); float a = Mathf.MoveTowardsAngle(on.place.Yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 50); var at = on.pos + Quaternion.Euler(0, a, 0) * Vector3.forward * (on.Id == Prickle ? 1.9f : 1.5f); at.y = Ground.At(at.x, at.z); foreach (var s in Solid) if ((at.Flat() - new Vector3(s.x, 0, s.y)).magnitude < s.z * .85f) return false; if (d.magnitude > 21 || !Clear(pos, at)) return false;
            visit = new Place { At = at, Yaw = a + 180 }; stayLeft = 11; chat = on; on.chat = this; on.stayLeft = 40; Leave(visit); return true;
        }
        void Part() { if (chat != null) { chat.chat = null; chat.waveT = 0; waveT = 0; } chat = null; visit = null; }

        void Settle(Place q) { place = q; N.HomeAt = q.At; pos = q.At; yaw = q.Yaw; doing = Doing.Stay; t = 0; speed = 0; if (seed != null) seed.Go.SetActive(false); }

        void Leave(Place q)
        {
            if (q != visit && chat != null) Part(); bool first = place == null; place = q; N.HomeAt = q.At; from = pos; t = 0; float d = (q.At - pos).Flat().magnitude; if (!first && q.Home && !told) { told = true; if (Near(16)) Speak(Off[Id]); }
            if (d < 24 && Clear(pos, q.At)) { doing = Doing.Walk; return; } doing = Doing.Fly; flyLen = 2.6f + d / 13; flyHigh = 9 + d * .10f; if (Near(60)) { V.Sound.At("rescue", pos, .7f, 1.15f); V.Fx.Puff(pos, Fx.SnowC, 6, 1.6f, .6f, .6f); }
        }
        bool Clear(Vector3 a, Vector3 b) { if (Mathf.Abs(a.y - b.y) > 1.6f || pos.y > Ground.At(a.x, a.z) + .4f) return false; float d = (b - a).Flat().magnitude; for (float k = 1; k < d; k += 1) { var q = Vector3.Lerp(a, b, k / d); if (V.Ice.Covered(q.x, q.z) || Ground.At(q.x, q.z) < Plan.WaterY + .2f) return false; } return true; }
        bool Near(float r) => (V.Hero.Feet - pos).sqrMagnitude < r * r;

        // ---- talking -------------------------------------------------------------------------------------------

        public override string Ask() => Settled && !Wild.Dancing && talkT > .7f ? ask : null;
        public override void Use() { Speak(Pick()); waveT = 9; }
        void Speak(string text) { talkT = 0; syl = Mathf.Clamp(text.Length / 9, 3, 9); sylWait = 0; V.UI.Bubble(p.T, text); }

        static readonly string[] Ow = { "I am thawed already, thank you.", "Mind the outfit.", "That tickled. Do not do it again. Well. Once more.", "Other people shake hands.", "Is that how stoves say hello? Hello.", "I shall remember this until lunch." }; static int ow;
        public override bool Punch(Vector3 from, Vector3 dir)
        {
            if (!Settled || !Under(from, dir, pos + push + Vector3.up * .8f, .75f)) return false; if (jolt < .35f) return true; jolt = 0; V.Sound.At("popcorn", pos, .5f, .8f); V.Sound.At("talk", pos, .7f, Voice[Id] * 1.25f, 34); V.Fx.Puff(pos + Vector3.up, Fx.SnowC, 5, 1.8f, .3f, .4f); V.Fx.Star(pos + Vector3.up * 1.1f, Fx.Gold, 1.1f, .14f);
            if (chat != null) Part(); if (talkT > 4 && !Wild.Dancing) { Speak(Ow[ow++ % Ow.Length]); syl = 2; } return true;
        }
        /// <summary>Coalby has tooted. One wants to be polite.</summary>
        public void Toot(Vector3 at) { float d = (at - pos).magnitude; if (doing == Doing.Stay && d < 24 && !Wild.Dancing) hail = .25f + d * .035f + Id % 3 * .09f; }

        string Pick()
        {
            var lines = Says.All[Id]; int best = -1; for (int round = 0; round < 2 && best < 0; round++) { for (int pass = 0; pass < 2 && best < 0; pass++) for (int i = 0; i < lines.Length; i++) { bool special = lines[i].If != null; if (special != (pass == 0) || (said & 1u << i) != 0 || i == last || special && !lines[i].If(V)) continue; best = i; break; } if (best < 0) said = 0; }
            if (best < 0) best = 0; said |= 1u << best; last = best; var text = lines[best].Text; return text.IndexOf('{') < 0 ? text : text.Replace("{thaw}", Mathf.FloorToInt(V.Thaw * 100).ToString()).Replace("{free}", Wild.FreeCount.ToString()).Replace("{size}", G.S.size.ToString());
        }

        // ---- every frame -----------------------------------------------------------------------------------------

        public void Live(float dt, int frame)
        {
            if (doing == Doing.Ice) return; t += dt; act += dt; talkT += dt; sayT += dt; waveT += dt; waveWait -= dt; blink += dt; var eye = V.Eye.T.position; float far = (pos - eye).magnitude;
            if ((checkWait -= dt) < 0) { checkWait = 1.1f + Id * .03f; if (doing == Doing.Stay && !Busy) { var q = Want(); if (q != place) Leave(q); } }
            if (syl > 0 && (sylWait -= dt) < 0) { sylWait = Random.Range(.11f, .19f); syl--; V.Sound.At("talk", pos + Vector3.up, .55f, Voice[Id] * Random.Range(.94f, 1.08f), 34); }
            float was = speed; switch (doing) { case Doing.Shake: Shaking(dt); break; case Doing.Joy: if (t > 2.3f) Leave(Want()); break; case Doing.Walk: Walk(dt); break; case Doing.Fly: Fly(dt); break; case Doing.Stay: Stay(dt); break; case Doing.Dance: Ring(dt); break; }
            jolt += dt; if (hail > 0 && (hail -= dt) <= 0) { waveT = 0; waveWait = 20; jolt = .12f; }
            bool seeMe = doing == Doing.Fly || far < (V.Detail == Valley.Level.Low ? 62 : 92); if (p.Go.activeSelf != seeMe) p.Go.SetActive(seeMe); At = pos; if (!seeMe) return; p.T.SetPositionAndRotation(pos + push, Quaternion.Euler(0, yaw, 0)); skipped += dt; if (far > 42 && (frame + Id) % 3 != 0) return; Move(skipped); skipped = 0;
        }

        void Shaking(float dt) { if (t < 1 && Random.value < dt * 34) V.Fx.Dots(pos + Vector3.up * .8f, Fx.Frost, 2, 3.4f, .13f, .5f); Turn(To(V.Hero.Feet), t > .7f ? 6 : 0, dt); if (t < 1.15f) return; doing = Doing.Joy; t = 0; }
        static float To(Vector3 a, Vector3 b) => Mathf.Atan2(b.x - a.x, b.z - a.z) * Mathf.Rad2Deg; float To(Vector3 b) => To(pos, b);
        void Turn(float to, float fast, float dt) { if (fast > 0) yaw = Mathf.LerpAngle(yaw, to, Ease.Towards(fast, dt)); }

        void Walk(float dt)
        {
            var d = (place.At - pos).Flat(); float left = d.magnitude; if (left < .14f || t > 22) { bool sit = place.Sit; pos = place.At; doing = Wild.Dancing ? Doing.Dance : Doing.Stay; t = 0; speed = 0; if (sit && Near(30)) V.Sound.At("land", pos, .25f, 1.3f); return; } Steer(place.At, Id == Tam ? 2.0f : 2.5f, dt); if (place.Sit && left < 1.2f) pos = new Vector3(pos.x, Mathf.Lerp(pos.y, place.At.y, Ease.Towards(6, dt)), pos.z);
        }

        /// <summary>Goes towards a point, around whatever stands in the way.</summary>
        void Steer(Vector3 to, float top, float dt)
        {
            var d = (to - pos).Flat(); float left = d.magnitude; var way = d / Mathf.Max(left, .01f); if (left > 1.4f) foreach (var s in Solid) { var o = new Vector3(s.x, 0, s.y) - pos.Flat(); float along = Vector3.Dot(o, way); if (along < -.2f || along > s.z + 2.2f || (new Vector3(s.x, 0, s.y) - to.Flat()).magnitude < s.z * .7f) continue; var side = o - way * along; float gap = side.magnitude, room = s.z + .45f; if (gap > room) continue; var turn = gap < .05f ? new Vector3(way.z, 0, -way.x) : -side / gap; way = (way + turn * ((room - gap) / room * 1.9f)).normalized; float deep = room - o.magnitude; if (deep > 0) pos -= o.normalized * (deep * Mathf.Min(1, dt * 4)); }
            speed = Mathf.MoveTowards(speed, top * Mathf.Clamp01(left * 1.2f + .15f), dt * 6); float step = speed * dt; if (Gaits[Id] == Gait.Hop) step *= .35f + 1.15f * Mathf.Abs(Mathf.Sin(gait * Mathf.PI)); pos += way * Mathf.Min(step, left); pos.y = Ground.At(pos.x, pos.z) + .01f; Turn(Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, 8, dt); gait += dt * speed * (Gaits[Id] == Gait.Hop ? .72f : Id == Tam ? .70f : 1.05f); wheel += step / .085f * Mathf.Rad2Deg;
        }

        void Fly(float dt)
        {
            float k = Mathf.Clamp01(t / flyLen); var to = place.At; var was = pos; float up = Ease.Smooth(0, .30f, k) * (1 - Ease.Smooth(.62f, 1, k)); var flat = Vector3.Lerp(from, to, Ease.InOut(Mathf.Clamp01(k * 1.06f - .03f))); pos = flat.With(y: Mathf.Lerp(from.y, to.y, k) + flyHigh * up + Mathf.Sin(t * 2.3f + Id) * .25f * up); var d = (pos - was).Flat(); if (d.sqrMagnitude > 1e-5f) Turn(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 5, dt);
            Hang(Ease.OutBack(Mathf.Clamp01(t * 3)) * (1 - Ease.Smooth(.96f, 1, k)), t);
            if (k < 1) return; pos = to; doing = place == null ? Doing.Stay : Wild.Dancing ? Doing.Dance : Doing.Stay; t = 0; seed.Go.SetActive(false); now.Flat = .22f; if (!Near(50)) return; V.Fx.Puff(pos, place.Wet ? new Color(.7f, .9f, 1, .8f) : Fx.SnowC, 7, 1.8f, .5f, .5f); V.Sound.At(place.Wet ? "stalk_drink" : "land", pos, .5f, 1.2f); waveWait = 0;
        }

        /// <summary>The dandelion over the left hand.</summary>
        void Hang(float grown, float t) { if (seed == null) { seed = Art.Make("dandelion", p.T, Art.ToyClean, On.Helper); seed.T.localPosition = armL.position - p.T.position; } if (!seed.Go.activeSelf) seed.Go.SetActive(true); seed.T.localScale = Vector3.one * (.85f * grown); seed.T.localPosition = new Vector3(-.25f, hip + .95f, .05f); seed.T.localRotation = Quaternion.Euler(Mathf.Sin(t * 2) * 6, t * 24, Mathf.Sin(t * 1.4f) * 7 + 6); }

        void Stay(float dt)
        {
            var hero = V.Hero.Feet; float d = (hero - pos).magnitude; bool near = d < 6.5f && !V.Hero.Frozen; if (near && waveWait < 0 && !Busy && V.Playing) { waveT = 0; waveWait = 26; }
            if (chat != null && d > 3.4f)
            {
                Turn(place.Sit ? place.Yaw : To(chat.pos), 5, dt); push = Vector3.Lerp(push, Vector3.zero, Ease.Towards(4, dt)); stayLeft -= dt; bool mine = (int)(act / 1.7f) % 2 == 0; if (visit != null && stayLeft < 0 || chat.doing != Doing.Stay && chat.visit == null) { Part(); return; }
                if (chat.doing == Doing.Stay && sayT > 3.1f && mine && chat.sayT > 1.5f) { sayT = 0; if (near || d < 22) { syl = Random.Range(2, 6); sylWait = 0; } } return;
            }
            // two of them are always on the way somewhere
            if (Id == Pim && !place.Home) { Rolling(dt, d); return; } if (Id == Thistle) { Delivering(dt, d); return; }
            if (place.Sit) Turn(place.Yaw, 5, dt); else { bool turn = d < 4.2f || Busy || waveT < 1.9f; if (Id == Lilo && place.Wet) { pos = place.At + new Vector3(Mathf.Sin(act * .31f) * .5f, Mathf.Sin(act * 1.6f) * .05f, Mathf.Cos(act * .23f) * .5f); Turn(turn ? To(hero) : place.Yaw + Mathf.Sin(act * .2f) * 70, 2, dt); } else Turn(turn ? To(hero) : place.Yaw + Wander(), turn ? 5 : 2.5f, dt); }
            if (!place.Sit && !place.Wet) Room(hero, d, dt);
        }
        /// <summary>A step aside for a stove.</summary>
        void Room(Vector3 hero, float d, float dt)
        {
            const float Gap = 1.05f; var off = Vector3.zero; if (d < Gap && Mathf.Abs(hero.y - pos.y) < 1) { var o = (pos + push - hero).Flat(); off = Vector3.ClampMagnitude(push + (o.sqrMagnitude < .01f ? Vector3.right : o.normalized) * (Gap - Mathf.Min(Gap, o.magnitude)), .9f); } push = Vector3.Lerp(push, d < 2 && push.sqrMagnitude > off.sqrMagnitude ? push : off, Ease.Towards(9, dt));
        }
        float Wander() => Id switch { Gus => Mathf.Sin(act * .33f) * 34, Mabel => Mathf.Sin(act * .5f) * 24, Hoot => Mathf.Sin(act * .4f) * 16, Rosalind => Mathf.Sin(act * .6f) * 14, Vesper => Mathf.Sin(act * .45f) * 12, _ => 0 };

        /// <summary>The crier goes round and round the hearth on his cheese, and stops to ring.</summary>
        void Rolling(float dt, float d)
        {
            var o = pos.Flat(); float a = Mathf.Atan2(o.x, o.z), k = act % 15; bool stop = d < 2.3f || Busy || waveT < 1.8f || k < 2.8f; var ahead = new Vector3(Mathf.Sin(a + .3f), 0, Mathf.Cos(a + .3f)) * 6.1f; if (stop) { speed = Mathf.MoveTowards(speed, 0, dt * 5); Turn(To(V.Hero.Feet), d < 7 ? 4 : 0, dt); pos += Quaternion.Euler(0, yaw, 0) * Vector3.forward * (speed * dt * .3f); } else Steer(ahead, 1.5f, dt);
            if (k < 2.6f && d < 24 && V.Playing && (int)((act - dt) % 15 * 5) != (int)(k * 5) && (int)(k * 5) % 4 == 1) V.Sound.At("cup_clink", pos, .32f, 1.5f, 24); pos.y = Ground.At(pos.x, pos.z) + .01f;
        }

        /// <summary>The post: a few steps, a look at the address, a few steps more.</summary>
        void Delivering(float dt, float d)
        {
            var to = Ground.On(Round[route]); if (d < 2.6f || Busy || waveT < 1.9f) { speed = Mathf.MoveTowards(speed, 0, dt * 8); Turn(To(V.Hero.Feet), 5, dt); return; } if ((to - pos).Flat().magnitude < .4f) { speed = 0; if (gait >= 0) { gait = -1; act = 0; } Turn(To(Vector3.zero), 2.5f, dt); if (act > 5.5f) { route = (route + 1) % Round.Length; gait = 0; } return; } if (gait < 0) gait = 0; Steer(to, 1.7f, dt);
        }

        // ---- the dance ------------------------------------------------------------------------------------------

        /// <summary>Number k of n comes to the ring around the hearth, or everybody goes back to where they were.</summary>
        public void Dance(int k, int n, bool on)
        {
            if (doing == Doing.Ice) return; push = Vector3.zero; told = true; Part(); waveT = 9; if (!on) { var q = Want(); place = new Place { At = pos }; Leave(q); return; } ringAt = k; float a = 360f / n * k; var to = Wild.RingAt(a); place = new Place { At = to, Yaw = a + 180 }; t = 0; speed = 0; from = pos; float d = (to - pos).Flat().magnitude;
            if (d < 14 && Clear(pos, to)) { doing = Doing.Walk; return; } if (d > 40) from = to.normalized * 34 + new Vector3(0, Ground.At(to.normalized.x * 34, to.normalized.z * 34) + 7, 0); flyLen = 2.4f + (from - to).magnitude / 15 + k * .07f; flyHigh = 7; doing = Doing.Fly;
        }

        /// <summary>Up over the heads of the others under a dandelion, and down again in time for the next part. False: not dancing, or up there already.</summary>
        public bool Rise() { if (doing != Doing.Dance || trip < Trip) return false; trip = 0; V.Sound.At("rescue", pos, .3f, 1.3f); return true; }

        void Ring(float dt)
        {
            float up = 0; if (trip < Trip) { trip += dt; float k = Mathf.Clamp01(trip / Trip); up = (2.9f + ringAt % 3 * .8f) * Ease.Smooth(.04f, .42f, k) * (1 - Ease.Smooth(.60f, .98f, k)); Hang(Ease.OutBack(Mathf.Clamp01(trip * 3)) * (1 - Ease.Smooth(.97f, 1, k)), trip); if (k >= 1) seed.Go.SetActive(false); }
            float b = Wild.Beat; int part = (int)(b / 8) % 4; float a = 360f / Mathf.Max(1, Wild.Dancers) * ringAt + Wild.RingTurn; pos = Vector3.Lerp(pos, Wild.RingAt(a) + Vector3.up * up, Ease.Towards(14, dt)); float look = a + 180; if (part == 1) look = a + 90; else if (part == 3) look += 360 * Ease.InOut(Mathf.Clamp01(b % 8 / 4)) * (ringAt % 2 == 0 ? 1 : -1); Turn(look, 16, dt); Room(V.Hero.Feet, (V.Hero.Feet - pos).magnitude, dt); wheel += dt * (part == 1 ? 420 : 60); int beat = (int)b; if (beat != beatSeen) { beatSeen = beat; if (beat % 8 == ringAt % 8 && Near(40)) Wild.Note(pos + Vector3.up * 1.7f); }
        }

        Pose Dancing(Pose o)
        {
            float b = Wild.Beat, f = b % 1, hop = Mathf.Abs(Mathf.Sin(b * Mathf.PI)), side = Mathf.Sin(b * Mathf.PI * .5f + .4f) * (ringAt % 2 == 0 ? 1 : -1); int part = (int)(b / 8) % 4; o.Up += hop * (Id == Tam ? .12f : .20f); o.Flat = .10f * (1 - hop) - .04f * hop; o.Lids = .25f + .5f * (part == 2 ? hop : 0); o.Follow = .6f; float leg = Mathf.Sin(b * Mathf.PI) * 30; o.LegR = leg; o.LegL = -leg;
            if (part == 0) { o.Body = Quaternion.Euler(0, side * 14, side * -13); o.R = Arm(70 + 50 * side, 46, 1); o.L = Arm(70 - 50 * side, 46, -1); o.Head = Quaternion.Euler(-4, 0, side * 12); }
            else if (part == 1) { o.Body = Quaternion.Euler(8, 0, side * -8); o.R = Arm(50 + 40 * Mathf.Sin(b * Mathf.PI), 24, 1); o.L = Arm(50 - 40 * Mathf.Sin(b * Mathf.PI), 24, -1); o.Head = Quaternion.Euler(-8, 0, side * 8); }
            else if (part == 2) { float clap = Mathf.Pow(1 - f, 2); o.Body = Quaternion.Euler(-6 + 8 * clap, 0, 0); o.R = Arm(150, Mathf.Lerp(42, -8, clap), 1); o.L = Arm(150, Mathf.Lerp(42, -8, clap), -1); o.Head = Quaternion.Euler(-14 + 8 * clap, 0, side * 6); o.Up += (int)b % 2 == 1 ? hop * .18f : 0; }
            else { bool jump = b % 8 > 6; o.Body = Quaternion.Euler(jump ? -10 : 4, 0, side * 6); o.R = Arm(jump ? 165 : 88, jump ? 24 : 74, 1); o.L = Arm(jump ? 165 : 88, jump ? 24 : 74, -1); o.Head = Quaternion.Euler(jump ? -18 : 0, 0, 0); if (jump) o.Up += hop * .42f; }
            return o;
        }

        // ---- poses --------------------------------------------------------------------------------------------------

        /// <summary>An arm: how far forward (90 is level, 180 straight up), how far out to its side. side: 1 right, -1 left.</summary>
        static Quaternion Arm(float forward, float out_, int side) => Quaternion.Euler(-forward, 0, out_ * side);
        static float Now_(float t, float every, float length) { float k = t % every; return k < length ? k / length : -1; }
        static float Hold(float k, float edge = .18f) => k < 0 ? 0 : Ease.Smooth(0, edge, k) * (1 - Ease.Smooth(1 - edge, 1, k));

        void Move(float dt)
        {
            var o = new Pose { Body = Quaternion.Euler(0, 0, Mathf.Sin(act * 1.1f) * 1.4f), Head = Quaternion.Euler(0, 0, Mathf.Sin(act * .9f) * 3), R = Arm(46, 14, 1), L = Arm(6 + Mathf.Sin(act * 1.3f) * 4, 13, -1), Flat = .012f * Mathf.Sin(act * 2.2f) }; float quick = 11;
            if (doing == Doing.Shake) { float k = 1 - Ease.Smooth(.6f, 1.1f, t), w = Mathf.Sin(t * 52) * k; o = ice; o.Body *= Quaternion.Euler(0, w * 24, w * 7); o.Head *= Quaternion.Euler(0, -w * 34, 0); o.Flat = .06f * Mathf.Sin(t * 40) * k; quick = 40; }
            else if (doing == Doing.Joy) { float k = t * 1.75f, h = Mathf.Abs(Mathf.Sin(Mathf.Min(k, 4) * Mathf.PI)); o.Up = h * .42f; o.Flat = .13f * (1 - h) - .05f * h; o.R = Arm(160, 20 + 14 * h, 1); o.L = Arm(160, 20 + 14 * h, -1); o.Head = Quaternion.Euler(-12, 0, Mathf.Sin(k * Mathf.PI) * 10); o.LegR = 22 * h; o.LegL = -22 * h; o.Lids = .35f; o.Follow = .7f; if (k is > 2 and < 3) yaw += dt * 360 * 1.75f; quick = 20; }
            else if (doing == Doing.Fly || doing == Doing.Dance && trip < Trip) { float k = Mathf.Sin(act * 5); o.L = Arm(172, 8, -1); o.R = Arm(52, 34, 1); o.Body = Quaternion.Euler(12, 0, Mathf.Sin(act * 1.9f) * 9); o.Head = Quaternion.Euler(-6, 0, 0); o.LegR = 16 + k * 14; o.LegL = 16 - k * 14; }
            else if (doing == Doing.Dance) { o = Dancing(o); quick = 24; }
            else { if (speed > .12f) o = Going(o); else if (doing == Doing.Stay) { o = Acting(o, ref quick); if (place.Sit) Sitting(ref o); } float say = Mathf.Min(talkT, sayT); if (say < 2.6f) { float k = Hold(say / 2.6f), g = Mathf.Sin(say * 9) * k; o.Head *= Quaternion.Euler(g * 6, Mathf.Sin(say * 4) * 5 * k, g * 3); if (!place.Sit) o.L = Quaternion.Slerp(o.L, Arm(62 + 24 * Mathf.Sin(say * 5.2f), 36, -1), k); o.Lids *= 1 - k; } }
            if (doing is Doing.Stay or Doing.Walk && waveT < 1.8f && talkT > .4f) { float k = Hold(waveT / 1.8f); o.L = Quaternion.Slerp(o.L, Arm(158, 30 + 24 * Mathf.Sin(waveT * 13), -1), k); o.Lids *= 1 - k; if (!place.Sit && !place.Wet) o.Up += Mathf.Abs(Mathf.Sin(waveT * 6)) * .07f * k; o.Body *= Quaternion.Euler(0, 0, 5 * k); }
            Apply(o, quick, dt);
        }

        Pose Going(Pose o)
        {
            float k = speed / 2.4f, s = Mathf.Sin(gait * Mathf.PI * 2); switch (Gaits[Id])
            {
                case Gait.Roll: o.Body = Quaternion.Euler(8, 0, Mathf.Sin(act * 5) * 4); o.L = Arm(60, 50, -1); o.R = Arm(70, 24, 1); break;
                case Gait.Hop: { float h = Mathf.Abs(Mathf.Sin(gait * Mathf.PI)); o.Up = h * .34f * k; o.Flat = (.12f * (1 - h) - .06f * h) * k; o.Body = Quaternion.Euler(14 - 16 * h, 0, 0); o.LegR = o.LegL = -30 * h + 16; o.L = Arm(20 + 50 * h, 30, -1); o.R = Arm(40 + 20 * h, 20, 1); break; }
                default: { float roll = Gaits[Id] == Gait.Waddle ? 9 : 3.5f; o.Up = Mathf.Abs(s) * .055f * k; o.Body = Quaternion.Euler(6, s * 6, s * roll * k); o.Head = Quaternion.Euler(-4, -s * 6, -s * roll * .5f * k); o.LegR = s * 38 * k; o.LegL = -s * 38 * k; o.L = Arm(s * 34 * k + 8, 14, -1); o.R = Arm(44 - s * 12 * k, 14, 1); break; }
            }
            return o;
        }

        void Sitting(ref Pose o) { bool hay = Id == Tam; o.LegR = hay ? 78 : 82 + Mathf.Sin(act * 1.1f) * 5; o.LegL = hay ? 82 : Id == Duchess ? 98 : 80 - Mathf.Sin(act * 1.1f) * 5; o.Up = hay ? .10f - hip : .56f - hip; if (hay) o.Body *= Quaternion.Euler(-13, 0, 0); }

        /// <summary>What everybody does all day.</summary>
        Pose Acting(Pose o, ref float quick)
        {
            float a = act, k; switch (Id)
            {
                case Thistle: k = Hold(Now_(a, 5.5f, 4.6f), .12f); o.R = Quaternion.Slerp(o.R, Arm(96, 2, 1), k); o.Prop = new Vector3(0, -18 * k, 0); o.Head = Quaternion.Euler(12 * k, 14 * k + Mathf.Sin(a * 3) * 5 * k, 0); { float s = Hold(Now_(a + 1.2f, 5.5f, 1.3f)); o.L = Quaternion.Slerp(o.L, Arm(150, -14, -1), s); } break;
                case Henrietta: k = Mathf.Sin(a * 5.2f); o.Body = Quaternion.Euler(13 + 6 * k, 0, 0); o.Head = Quaternion.Euler(6 - 4 * k, 0, 0); o.R = Arm(66 + 15 * k, 10, 1); o.L = Arm(66 + 15 * k, 10, -1); o.Prop = new Vector3(0, 0, 74); k = Hold(Now_(a, 9, 2)); if (k > 0) { o.Body = Quaternion.Slerp(o.Body, Quaternion.Euler(-4, 0, 0), k); o.R = Quaternion.Slerp(o.R, ice.R * Quaternion.Euler(Mathf.Sin(a * 14) * 16, 0, 0), k); o.Prop *= 1 - k; } break;
                case Gus: o.R = ice.R * Quaternion.Euler(Mathf.Sin(a * .8f) * 3, 0, 0); o.L = Arm(-10, 34, -1); o.Head = Quaternion.Euler(Mathf.Sin(a * .5f) * 5 - 2, 4, 0); o.Wink = 1; k = Hold(Now_(a, 12, 2.6f)); if (k > 0) { o.R = Quaternion.Slerp(o.R, Arm(40, 20, 1), k); o.L = Quaternion.Slerp(o.L, Arm(148, -6, -1), k); o.Wink = 1 - k; o.Head = Quaternion.Euler(-8 * k, 0, 0); } break;
                case Prickle: { float x = Mathf.Sin(a * 10), y = Mathf.Cos(a * 10); o.R = ice.R * Quaternion.Euler(7 * x, 6 * y, 0); o.L = ice.L * Quaternion.Euler(-7 * x, 6 * y, 0); o.Head = Quaternion.Euler(15 + 1.5f * x, Mathf.Sin(a * .7f) * 8, 0); o.Body = Quaternion.Euler(3, 0, Mathf.Sin(a * 1.2f) * 2.5f); o.Lids = .22f; quick = 22; k = Hold(Now_(a, 13, 2.4f)); if (k > 0) { o.R = Quaternion.Slerp(o.R, Arm(112, 4, 1), k); o.L = Quaternion.Slerp(o.L, Arm(112, 4, -1), k); o.Head = Quaternion.Slerp(o.Head, Quaternion.Euler(-6, 0, Mathf.Sin(a * 2.6f) * 14), k); } break; }
                case Vesper: { float c = a % 8; float up = Hold(c < 4 ? c / 4 : -1, .1f), bow = Hold(Now_(a - 4.6f + 8, 8, 2.1f), .3f); o.R = Quaternion.Slerp(o.R, Arm(112 + 22 * Mathf.Sin(a * 6), 16 + 22 * Mathf.Cos(a * 6), 1), up); o.L = Quaternion.Slerp(o.L, Arm(70, 60, -1), Mathf.Max(up * .6f, bow)); if (bow > 0) { o.Body = Quaternion.Euler(42 * bow, 0, 0); o.Head = Quaternion.Euler(12 * bow, 0, 0); o.R = Quaternion.Slerp(o.R, Arm(20, 64, 1), bow); } o.Prop = new Vector3(30 * up, 0, 0); if (Beat(c, 3.75f)) { var w = prop.position + prop.up * .35f; V.Fx.Star(w, Fx.Gold, 1.6f, .3f); V.Fx.Dots(w, Random.value < .5f ? Fx.Rose : Fx.Mint, 14, 3.2f, .16f, .8f, Vector3.up * 2); if (Near(14)) V.Sound.At("seed_drop", w, .35f, 1.4f, 20); } quick = 14; break; }
                case Dot: o.R = ice.R; o.L = ice.L; o.Head = Quaternion.Euler(13, Mathf.PingPong(a * 7, 18) - 9, Mathf.Sin(a * .4f) * 5); o.Lids = .28f; k = Now_(a, 7, .7f); if (k >= 0) o.L = ice.L * Quaternion.Euler(0, 46 * Ease.Hump(k), 0); k = Hold(Now_(a + 3, 14, 1.2f)); if (k > 0) { o.Up = Mathf.Abs(Mathf.Sin(a * 16)) * .03f * k; o.Lids = Mathf.Lerp(.28f, .9f, k); o.Head *= Quaternion.Euler(-12 * k, 0, 0); } break;
                case Lilo: k = Hold(Now_(a, 5, 1.7f)); if (place.Wet) { o.Body = Quaternion.Euler(-16 + Mathf.Sin(a * 1.6f) * 3, 0, Mathf.Sin(a * 1.1f) * 5); o.LegR = 62 + 18 * Mathf.Sin(a * 4); o.LegL = 62 - 18 * Mathf.Sin(a * 4); o.L = Arm(38, 66, -1); o.R = Quaternion.Slerp(Arm(50, 50, 1), Arm(128, -16, 1), k); o.Head = Quaternion.Euler(10, 0, Mathf.Sin(a * .8f) * 7); } else { o.Body = Quaternion.Euler(9 * Mathf.Sin(a * 4.4f), 0, 9 * Mathf.Cos(a * 4.4f)); o.Head = Quaternion.Euler(-7 * Mathf.Sin(a * 4.4f), 0, -8 * Mathf.Cos(a * 4.4f)); o.L = Arm(80, 62, -1); o.R = Quaternion.Slerp(Arm(80, 56, 1), Arm(128, -14, 1), k); o.Up = .02f * Mathf.Abs(Mathf.Sin(a * 4.4f)); } break;
                case Barnaby: { float doze = Ease.Smooth(.25f, .85f, a % 9 / 9), up = a % 9 < .5f ? 1 : 0; o.Body = Quaternion.Euler(7 + 6 * doze, 0, 0); o.Head = Quaternion.Euler(Mathf.Lerp(-2, 26, doze) + Mathf.Sin(a * 1.4f) * 2 * doze, 0, 5 * doze); o.Lids = Mathf.Lerp(.15f, 1, doze); o.R = Arm(52, -4, 1); o.L = Arm(54, -20, -1); if (up > 0) quick = 20; k = Hold(Now_(a, 18, 2.2f)); if (k > 0) o.Head = Quaternion.Euler(2, Mathf.Sin(a * 7) * 15 * k, 0); break; }
                case Clementine: k = Hold(Now_(a, 4.5f, 2.1f)); o.R = Quaternion.Slerp(Arm(58, 20, 1), Arm(116, -20, 1), k); o.L = Arm(-6, 34, -1); o.Head = Quaternion.Euler(4 + (k > .5f ? Mathf.Sin(a * 30) * 3.5f : 0), 0, Mathf.Sin(a * .8f) * 5); k = Hold(Now_(a + 4, 11, 2.8f), .2f); if (k > 0) { o.Body = Quaternion.Euler(40 * k, 0, 0); o.Head = Quaternion.Euler(-8 * k, 0, 0); o.L = Quaternion.Slerp(o.L, Arm(64 + 16 * Mathf.Sin(a * 11), 4, -1), k); o.R = Quaternion.Slerp(o.R, Arm(20, 46, 1), k); o.Flat = .06f * k; } break;
                case Tam: { float c = a % 10; k = Hold(c < 3.4f ? c / 3.4f : -1, .28f); o.Body = Quaternion.Euler(-9 * k, 0, Mathf.Sin(a * .8f) * 4); o.Head = Quaternion.Euler(Mathf.Lerp(13 + Mathf.Sin(a * 1.3f) * 4, -24, k), 0, 7 * Mathf.Sin(a * .5f)); o.Lids = Mathf.Lerp(.72f, 1, k); o.Flat = -.07f * k + .02f * Mathf.Sin(a * 1.3f); o.L = Quaternion.Slerp(Arm(10, 14, -1), Arm(132, -14 + 5 * Mathf.Sin(a * 5), -1), k); o.R = Arm(128, 12, 1); if (Beat(c, .5f) && Near(13)) V.Sound.At("sun_yawn", pos, .22f, 1.75f, 18); break; }
                case Pim: { float c = a % 15; k = Hold(c < 2.6f ? c / 2.6f : -1, .12f); o.R = Quaternion.Slerp(Arm(66, 22, 1), ice.R * Quaternion.Euler(0, 0, Mathf.Sin(a * 22) * 26), k); o.L = Quaternion.Slerp(Arm(16, 28, -1), Arm(138, 12, -1), k); o.Head = Quaternion.Euler(-12 * k, Mathf.Sin(a * 2) * 12 * (1 - k), 0); o.Follow = .5f * k; o.Flat = .03f * Mathf.Sin(a * 12) * k; quick = 24; break; }
                case Hoot: { float c = a % 12; float tap = c < 5 ? Mathf.Abs(Mathf.Sin(c * 2.5f)) : 0; o.R = Quaternion.Slerp(Arm(84, 34, 1), Arm(122, 22, 1), tap); o.L = Arm(24, 30, -1); o.Body = Quaternion.Euler(3, 0, 0); float round = Ease.InOut((c - 7) / 1.6f) - Ease.InOut((c - 9.6f) / 1.0f); o.Head = Quaternion.Euler(0, 172 * round * ((int)(a / 12) % 2 == 0 ? 1 : -1), Mathf.Sin(a * .9f) * 8); o.Lids = .1f; break; }
                case Rosalind: { float c = a % 6.5f, sing = c < 5 ? Ease.Smooth(0, 1.2f, c) * (1 - Ease.Smooth(4.4f, 5, c)) : 0, deep = Hold(c > 5 ? (c - 5) / 1.5f : -1, .4f), vib = Mathf.Sin(a * 36) * sing; o.Body = Quaternion.Euler(-7 * sing + 6 * deep, Mathf.Sin(a * .9f) * 10 * sing, 0); o.Head = Quaternion.Euler(-14 * sing + vib * .9f + 10 * deep, 0, Mathf.Sin(a * .9f) * 9 * sing); o.Flat = -.06f * sing + .07f * deep; o.R = Arm(Mathf.Lerp(40, 96, sing), Mathf.Lerp(26, 58, sing), 1); o.L = Arm(Mathf.Lerp(30, 120, sing), Mathf.Lerp(20, 46, sing), -1); o.Lids = .75f * sing; o.Prop = new Vector3(0, Mathf.Sin(a * 9) * 22, 0); if (sing > .4f && Beat(a % .85f, .42f) && Near(38)) { Wild.Note(head.position + p.T.forward * .5f + Vector3.up * .3f); if (Near(15)) V.Sound.At("talk", pos, .16f, 1.5f + .25f * Mathf.Sin(a * 1.9f), 16, 0, 2); } break; }
                case Scraps: { float c = a % 6, h = c * 2 % 1; if (c < 3.5f) { float lift = h < .6f ? Ease.InOut(h / .6f) : 1 - Ease.InCubic(Mathf.Min(1, (h - .6f) / .16f)); o.R = Arm(Mathf.Lerp(62, 142, lift), 6, 1); o.Body = Quaternion.Euler(Mathf.Lerp(15, -2, lift), 8 - 16 * lift, 0); o.L = Arm(52, 4, -1); o.Head = Quaternion.Euler(8, 0, 0); o.Follow = 1; quick = 40; if (Beat(h, .74f)) { var w = pos + p.T.forward * .75f + Vector3.up * .62f; V.Fx.Dots(w, Fx.Ember, 4, 2.6f, .10f, .35f); if (Near(20)) V.Sound.At("cup_clink", w, .34f, .72f, 24); } } else { k = Hold((c - 3.5f) / 2.5f); o.Head = Quaternion.Euler(-4, 10 * k, 16 * k); o.L = Quaternion.Slerp(o.L, Arm(150 + 8 * Mathf.Sin(a * 16), -24, -1), k); } break; }
                case Mabel: { float c = a % 6, pour = Hold(c < 4.2f ? c / 4.2f : -1, .14f); o.R = Arm(74 + 6 * pour, 10, 1); o.Prop = new Vector3(44 * pour, 0, 0); o.L = Arm(-8, 40, -1); o.Body = Quaternion.Euler(10 * pour, 0, 0); o.Head = Quaternion.Euler(14 * pour, 0, Mathf.Sin(a * 1.2f) * 6); if (pour > .8f && Random.value < .5f && Near(40)) V.Fx.Dots(prop.TransformPoint(new Vector3(0, -.02f, .42f)), new Color(.55f, .85f, 1.1f), 1, .5f, .09f, .7f, p.T.forward * 1.1f); break; }
                case Duchess: k = Hold(Now_(a, 7, 2.2f), .25f); o.Body = Quaternion.Euler(-7, 0, 0); o.R = Quaternion.Slerp(Arm(62, 8, 1), Arm(112, -22, 1), k); o.L = Arm(40, 78, -1); o.Head = Quaternion.Euler(Mathf.Lerp(-6, -13, k), 0, 6 * (1 - k)); o.Prop = new Vector3(-34 * k, 0, 0); o.Lids = .45f; break;
            }
            return o;
        }
        float beatWas; bool Beat(float k, float at) { bool hit = beatWas < at && k >= at; beatWas = k; return hit; }

        void Apply(Pose o, float quick, float dt)
        {
            float e = Ease.Towards(quick, dt); now.Body = Quaternion.Slerp(now.Body, o.Body, e); now.Head = Quaternion.Slerp(now.Head, o.Head, e); now.R = Quaternion.Slerp(now.R, o.R, e); now.L = Quaternion.Slerp(now.L, o.L, e); now.LegR = Mathf.Lerp(now.LegR, o.LegR, e); now.LegL = Mathf.Lerp(now.LegL, o.LegL, e); now.Up = Mathf.Lerp(now.Up, o.Up, e); now.Flat = Mathf.Lerp(now.Flat, o.Flat, e); now.Lids = Mathf.Lerp(now.Lids, o.Lids, e); now.Wink = Mathf.Lerp(now.Wink, o.Wink, e); now.Prop = Vector3.Lerp(now.Prop, o.Prop, e); now.Follow = Mathf.Lerp(now.Follow, o.Follow, e);
            // eyes on the stove
            var hero = V.Hero.Chest - (pos + Vector3.up * (hip + .8f)); float d = hero.magnitude; bool mind = doing != Doing.Dance && doing != Doing.Shake && !V.Hero.Frozen && d < (Busy || waveT < 2 ? 12 : chat != null || Id is Dot or Prickle or Barnaby or Gus ? 3.4f : 7.5f); float side = Mathf.DeltaAngle(yaw, Mathf.Atan2(hero.x, hero.z) * Mathf.Rad2Deg), lift = -Mathf.Atan2(hero.y, hero.Flat().magnitude) * Mathf.Rad2Deg; if (Mathf.Abs(side) > 115) mind = false; float le = Ease.Towards(6, dt); lookW = Mathf.Lerp(lookW, mind ? 1 : 0, le); lookYaw = Mathf.Lerp(lookYaw, mind ? Mathf.Clamp(side, -72, 72) : 0, le); lookPitch = Mathf.Lerp(lookPitch, mind ? Mathf.Clamp(lift, -24, 20) : 0, le);
            float f = now.Flat + (jolt < .8f ? .30f * Mathf.Exp(-jolt * 5) * Mathf.Cos(jolt * 24) : 0); root.localScale = new Vector3(1 + f * .55f, 1 - f, 1 + f * .55f); root.localPosition = new Vector3(0, now.Up, 0); body.localRotation = now.Body; head.localRotation = Quaternion.Slerp(now.Head, Quaternion.Euler(lookPitch, lookYaw, 4 * Mathf.Sin(act)) * Quaternion.Slerp(Quaternion.identity, now.Head, .25f), lookW); armR.localRotation = now.R; armL.localRotation = now.L; legR.localRotation = Quaternion.Euler(-now.LegR, 0, 0); legL.localRotation = Quaternion.Euler(-now.LegL, 0, 0); prop.localRotation = Quaternion.Slerp(Quaternion.Inverse(now.R) * Quaternion.Euler(now.Prop) * hold, propIce, now.Follow);
            if ((blinkWait -= dt) < 0) { blinkWait = Random.Range(1.8f, 5); blink = 0; } float shut = blink < .17f ? Ease.Hump(blink / .17f) : 0, lids = Mathf.Max(shut, now.Lids * (1 - lookW * .6f)); for (int i = 0; i < 2; i++) lid[i].localRotation = Quaternion.Slerp(lidRest[i], Quaternion.Euler(75, 0, 0), i == 0 ? Mathf.Max(lids, now.Wink * (1 - lookW)) : lids);
            // tails, ears and the rest of the luggage
            float busy = doing is Doing.Joy or Doing.Dance ? 2.6f : waveT < 2 ? 2 : 1, w = Mathf.Sin(act * 2.6f * busy), w2 = Mathf.Sin(act * 2.6f * busy - 1); if (tail) tail.localRotation = tailRest * Quaternion.Euler(w2 * 3, w * 9 * busy, 0); for (int i = 0; i < 2; i++) { float s = i == 0 ? 1 : -1; if (ears[i]) ears[i].localRotation = earRest[i] * Quaternion.Euler(Mathf.Sin(act * 1.7f + i) * 5 - now.Up * 90, 0, s * (w2 * 3 - now.Up * 22)); if (braids[i]) braids[i].localRotation = Quaternion.Euler(w * 6, 0, s * (-5 - 4 * w2 - now.Up * 70)); }
            if (ring) ring.localRotation = Quaternion.Euler(6 + 9 * Mathf.Sin(act * 4.4f + 1.5f) * (place is { Wet: true } ? .15f : 1), place is { Wet: true } ? 0 : act * -60, 8 * Mathf.Cos(act * 4.4f + 1.5f) * (place is { Wet: true } ? .15f : 1)); if (beard) beard.localRotation = Quaternion.Euler(-w2 * 7 - 4, 0, w * 5); if (tassel) tassel.localRotation = tasselRest * Quaternion.Euler(w * 10, 0, w2 * 12); if (wheelsF) { wheelsF.localRotation = wheelsB.localRotation = Quaternion.Euler(wheel % 360, 0, 0); }
        }
    }

    /// <summary>What the neighbours say. Lines with a condition come first when it is true; {thaw}, {free} and {size} are filled in.</summary>
    static class Says
    {
        public readonly struct Line { public readonly string Text; public readonly Func<Valley, bool> If; public Line(string text, Func<Valley, bool> when = null) { Text = text; If = when; } public static implicit operator Line(string s) => new Line(s); }
        static Line When(Func<Valley, bool> when, string text) => new Line(text, when);
        static bool Free(Valley v, int heap) => v.Ice.HeapGone[heap] > .96f; static int Crew(Valley v) => v.G.Toasties + v.G.Cuppas + v.G.Mokas + v.G.Picnics; static bool Night(Valley v) => v.G.S.mode == Mode.LongNight; static bool Summer(Valley v) => v.G.S.mode == Mode.HighSummer;

        public static readonly Line[][] All =
        {
            new Line[] { "Forty letters, all of them late. The stamps have frozen on.", When(v => !v.G.S.finished, "This one is for the Sun. It says: final reminder."), "Neither snow nor ice stops the post. Well. Ice did.", "I have a parcel for you. It is empty, but it is from all of us.", "Somebody in this valley writes to himself. I am not allowed to say which goat.",
                When(v => v.Thaw > .55f, "The lanes are clear again. I may even deliver something."), When(v => v.G.Cuppas > 0, "That teacup asked me for a job. It has better legs than I do."), When(v => v.G.S.size >= 4, "Your quilt no longer fits through a letter box. I tried."), When(Night, "Night post is double pay. Nobody has told me who pays.") },
            new Line[] { "A bun wants three things. Flour, patience, and nobody touching it.", "I was frozen with my oven on. Imagine the bill.", "You are a stove with good manners. That is rare in my trade.", "Come closer to the dough. No, closer. Perfect. Stay.", "Never trust a thin baker or a cold stove.",
                When(v => !Free(v, 5), "My bakery is under the ice, just west of here. Do mind the window."), When(v => Free(v, 5), "Smell that? Fresh bread. Well, it is last autumn's, but it kept."), When(v => v.G.Toasties > 0, "A toaster that throws its toast. Where was it when I needed it."), When(v => v.G.S.size >= 5, "That quilt would make a splendid tablecloth. I am only saying.") },
            new Line[] { When(v => !v.G.S.finished, "I have sighted the Sun. He is snoring at four knots."), "My fleet is one rowing boat. She is a very good one.", "In the navy we punch nothing. We write it a stern letter.", "A captain goes down with his ship. I went up with my iceberg.", "That way is north. I have checked it twice.",
                When(v => v.Thaw < .4f, "Ice on the port side. Ice on the other port side, too."), When(v => Free(v, 20), "The pond is open water again. All hands on deck, which is me."), When(v => v.Thaw > .75f, "Warm wind, clear sky, no icebergs. I hardly know what to shout."), When(v => v.G.S.size >= 3, "If that quilt gets any bigger I shall rig it as a sail.") },
            new Line[] { "Row four hundred and twelve. We do not talk about row four hundred and eleven.", "I only meant to make it long enough for me. Then it was winter.", "Purl, purl, knit, toot. You have put me off.", "It is not too long. The valley is too short.", "If you find a red button, it is mine. If you find a blue one, it is also mine.",
                When(v => v.G.S.size >= 7, "Six borders. I have never been so proud of somebody else's wool."), When(v => v.G.S.size >= 3, "Your stitches are a bit loose. It is charming. Do not change it."), When(v => v.Thaw > .6f, "Too warm for a scarf. I shall call it a summer scarf."), When(v => Crew(v) >= 4, "I am knitting cosies for your helpers. The toaster keeps toasting his.") },
            new Line[] { "Pick a snowflake, any snowflake. Is it this one? It is always this one.", "I vanished for a whole winter. My best trick, and nobody clapped.", "Nothing up my sleeve. It is far too cold up there.", "I can saw a lady in half. Putting her back is the second lesson.", "Watch the hat. Nothing will happen, but you will have watched the hat.",
                When(v => v.Thaw > .5f, "You make a glacier disappear, and you do not even own a cape."), When(v => v.G.Has(P.Backdraft), "A ball of fire from the mouth. We should talk about a double act."), When(v => v.G.S.signals > 0, "When the Sun opened an eye, I was holding the wand. I mention it only once."), When(Night, "Night is the best stage. It is the audience that freezes.") },
            new Line[] { "Hush. The butler did it. No. The butler's boots did it.", "I have read this one twice. It gets better from very close.", "This book is upside down. It makes the sad parts funnier.", "Are you the stove from chapter three? You are taller in print.", "Please do not lick your mitts to turn the pages. I know you want to.",
                When(v => v.Thaw > .5f, "I can see the library from here. Or a large cow."), When(v => v.G.S.size >= 4, "I counted your patches. Then I lost count. Then I had a biscuit."), When(v => v.G.S.tally.frozen > 1, "It says here that stoves should not be left out in the cold. Page nine."), When(v => Free(v, 16), "A tree, some shade, eleven chapters to go. Do not rescue me.") },
            new Line[] { "Swimming in October. Everybody said no. I said splash.", "The ring is for safety. The duck on it is for company.", "I can hold my breath for five months. I know that now.", "Cold? This is not cold. This is brisk with a hat on.", "Never swim straight after a glacier.",
                When(v => v.Thaw < .35f, "My lolly has not melted once. Best winter of its life."), When(v => Free(v, 20), "Come in, the water is only slightly terrible."), When(v => !Free(v, 20), "My pond is in the south west. It is the flat one with no frog in it."), When(v => v.G.Has(P.SteamHop), "You jump twice. Respect, from somebody who knows about jumping.") },
            new Line[] { "In my day winters lasted all year. And we were grateful.", "This bench and I have an understanding. I sit, it holds.", "I have seen worse. I have not enjoyed worse.", "When I was your age I was a kid.", "They say patience is a virtue. They say it very slowly.",
                When(v => v.Thaw > .6f, "Flowers. Already. No patience, the young ones."), When(v => v.G.Toasties > 0, "Toasters that walk. We used to carry ours."), When(v => v.G.S.size >= 6, "That quilt is bigger than the house I was born in."), When(Night, "Twelve nights, you say. I once did fourteen. Uphill.") },
            new Line[] { "First prize at the fair, 1931. They have not let me enter since.", "A carrot wants quiet, water, and a compliment before bed.", "There are bulbs down there. They know what to do. They are waiting for you.", "I talk to my plants. They are better listeners than the goat.", "This is the small one.",
                When(v => v.Thaw > .4f, "Look, green. I had forgotten how many sorts it comes in."), When(v => Free(v, 19), "The greenhouse is warm again. The tomatoes pretend nothing happened."), When(v => !Free(v, 19), "My greenhouse is in the far west, under the ice. Punch gently, it is glass."), When(v => v.Thaw > .8f, "Everything is growing at once. I shall never sit down again.") },
            new Line[] { When(v => !v.G.S.finished, "I set the alarm for spring. It has not rung yet. Good night."), "The umbrella is small. But I only have two ears.", "I knitted this myself. It fitted until lunch.", "Mmh? No, I was not asleep. I was resting my whole outside.", "You are very warm. Stand there. Yes. Now stay for a week.",
                When(v => v.Thaw > .6f, "Is it spring? Five more minutes. Or months."), When(v => v.G.Has(P.NeverNap), "Your helpers never nap. That is the saddest thing I ever heard."), When(v => v.G.Toasties > 0 && v.G.HelpersNap, "I saw a toaster asleep in the snow. One of us."), When(Night, "Twelve nights in a row. At last, somebody is taking this seriously.") },
            new Line[] { When(v => v.Thaw < .6f, "Hear ye, hear ye. It is still cold. Thank you."), "The cheese is not for eating. It is public transport.", "I ring, and people look up. Then they look down. Then they see me.", "Hear ye. Lost: one winter. Please do not return it.", "I used to be a quiet mouse. Then I found the bell.",
                When(v => v.Thaw > .05f && !v.G.S.finished, "Hear ye. The valley is {thaw} percent free of ice. I rounded nothing."), When(v => v.Wild.FreeCount >= 4, "Hear ye. {free} neighbours thawed. The square is officially a crowd."), When(v => v.G.S.finished, "Hear ye. Winter is cancelled. Applause is allowed."), When(v => v.G.S.size >= 2, "Hear ye. The quilt has reached size {size}. That is all. I just like it.") },
            new Line[] { "I have a theory about warm fronts. You are one.", "Ice is only water that has stopped listening.", "My head turns all the way round. Half of my students left. I saw them go.", "Blue ice is tougher than white, deep ice tougher than blue. The purple sort is just showing off.", "Question one. Why does it snow? Question two. Why does it never stop?",
                When(v => v.G.NeedsSignal && !v.G.S.finished, "Climb the Sunstalk and toot at him. It is not polite, but it is science."), When(v => v.Thaw > .6f, "Temperature rising, lecture hall outdoors. This is what we studied for."), When(v => v.G.GeysersOpen > 0, "You opened a geyser. I gave a talk on those. It was drier."), When(v => Free(v, 10), "The clock is running again. It says ten past. Nobody knows ten past what.") },
            new Line[] { "I held that note for five months. The critics were moved. Slightly.", "Is there an orchestra under this ice? There had better be.", "Toot again. A little flat, but the feeling is there.", "The helmet is from act three. I refuse to say what happened to act four.", "When I sing, the windows tremble. Out of respect.",
                When(v => !Free(v, 11), "There is a bandstand in the south. It is wearing far too much ice."), When(v => Free(v, 11), "My stage. A little damp, but so am I."), When(v => v.Thaw > .75f, "Birds, in the second act. I did not ask for birds. They may stay."), When(Summer, "A summer season at last. I shall need more fans. The other kind, too.") },
            new Line[] { "It was not broken when I started. That is how I know I am good.", "Found three screws in the ice. No idea what has fallen apart. Be careful.", "Never throw anything away. Throw it to me.", "I can fix your chimney. Is something wrong with your chimney? I can fix that, too.", "This is a spanner. It is also a hammer. Everything is also a hammer.",
                When(v => v.G.Has(P.BigKettle), "I had a look at the Kettle. Somebody has made it bigger. Respect."), When(v => Free(v, 17), "The sails are turning. I only hit it once."), When(v => !Free(v, 17), "There is a windmill in the east. I would like to hit it with this."), When(v => Crew(v) >= 3, "Your helpers rattle a bit. It is a good rattle. Leave it.") },
            new Line[] { "I water them when it rains, too. It would be rude to stop.", "These were snowdrops. Then they were ice drops. Now they are confused.", "A little drizzle never hurt anybody. I am the proof.", "One for you, one for you, and none for the goat's hat.", "If you stand still long enough I shall water you as well.",
                When(v => v.Thaw < .3f, "Nothing to water yet. I am practising on the paving."), When(v => v.Thaw is > .5f and < .8f, "Look at that rainbow. It has not paid for any of this water."), When(v => v.Thaw > .85f, "Not a drop of rain all day. I have to do everything myself."), When(v => v.G.S.size >= 3, "Your quilt could do with a wash. I have a can.") },
            new Line[] { When(v => !v.G.S.finished, "I came for the sun. I was told there would be a sun."), "This iced tea was only tea when I ordered it.", "You may put me down near the hearth. I am already here? Good.", "I do not melt. I soften, for people I like.", "You have big hands. Can you carry a towel? Think about it.",
                When(v => v.G.S.signals >= 1 && !v.G.S.finished, "One eye open. That is a start. I expect the other one by Thursday."), When(v => v.Thaw < .4f, "I wrote to the management about the weather. The management is asleep behind a hill."), When(v => v.Thaw > .75f, "Finally. You may tell the Sun that I forgive him."), When(Summer, "Now this. This is acceptable.") },
        };
    }
}
