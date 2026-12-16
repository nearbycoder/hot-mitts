using System.Collections.Generic;
using UnityEngine;

namespace HotMitts
{
    /// <summary>A kitchen thing that woke up. Walks, hops, gets tired, naps and wants hugs; what it works at is up to each sort.</summary>
    public abstract class Helper : Thing
    {
        protected enum Do { Arrive, Idle, Walk, Work, Yawn, Nap, Hug, Home, Dance }
        public enum Sort { Toastie, Cuppa, Moka, Picnic }
        public readonly Sort Kind; public readonly int Nr; public readonly Puppet Doll; protected readonly Crew Crew; protected Way Way => Crew.Way; protected readonly Transform root, body, eyeR, eyeL, pupR, pupL, lidR, lidL; readonly Vector3 bodyAt; readonly Quaternion eyeRTurn, eyeLTurn, lidTurn;
        protected Do now = Do.Idle; protected float since, think, yaw, run, stride, beat; protected Vector3 flat; protected Vector2 wish; protected float vy; protected bool air; float floor, wantYaw; protected readonly Route route = new Route(); protected readonly float luck;
        protected Spring squash, pitch, roll; protected float lift, napK, lids, joy; float snow, blink, blinkT, frost = -1, shownFrost, lazyDt; Vector2 gaze; Vector3 gazeAt; float gazeLeft, stuck, zzz, steps, hugged = 99, hugYaw, swing, tumble; Vector3 wasAt, bump, hugFrom, arriveFrom, arriveTo; bool retried, seen = true, sharp = true; readonly bool low; readonly List<MeshRenderer> small = new List<MeshRenderer>(10); int frame;
        public float Warm; public bool Asleep => now == Do.Nap; public bool Awake => now != Do.Nap && now != Do.Yawn; public float Speed => flat.magnitude;

        static readonly string[] Icons = { "h_toastie", "h_cuppa", "h_moka", "h_picnic" }, Hugs = { "Give Toastie a hug", "Give Cuppa a hug", "Give Moka a hug", "Give Picnic a hug" };
        public string Name => Kind.ToString(); public string Icon => Icons[(int)Kind];

        protected Helper(Crew crew, Valley v, Sort kind, int nr)
        {
            Crew = crew; V = v; Kind = kind; Nr = nr; luck = Mathf.Repeat(nr * .618f + (int)kind * .27f, 1); Doll = Art.Make(kind.ToString().ToLowerInvariant(), crew.transform, Art.ToyClean, On.Helper); Coat.Wear(Doll, kind, nr); low = v.Detail == Valley.Level.Low; foreach (var s in Doll.Skins) if (s.Key is "pupil_r" or "pupil_l" or "lid_r" or "lid_l" or "foot_r" or "foot_l" or "lever") small.Add(s.Value); if (low) Doll.Shadows(false); else foreach (var s in Doll.Skins) if (s.Key != "body" && !s.Key.StartsWith("toast") && s.Key != "saucer") s.Value.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            root = Part("root"); body = Part("body"); eyeR = Part("eye_r"); eyeL = Part("eye_l"); pupR = Part("pupil_r"); pupL = Part("pupil_l"); lidR = Part("lid_r"); lidL = Part("lid_l"); bodyAt = body.localPosition; lidTurn = lidR.localRotation; eyeRTurn = eyeR.localRotation; eyeLTurn = eyeL.localRotation;
            Reach = 2.7f; Warm = G.HelperSeconds; think = .3f + luck * 1.2f; beat = luck; v.Fx.Shade(Doll.T, kind == Sort.Picnic ? .85f : .68f, .5f, _ => floor);
        }
        protected Transform Part(string name) => Doll[name] ? Doll[name] : Doll.T;
        public void Gone() { V.Things.Remove(this); V.Fx.Unshade(Doll.T); V.Marks.RemoveAll(m => m.Of == this); V.Fx.SteamAt(At + Vector3.up * .5f, 8, .7f, Vector3.up); Object.Destroy(Doll.Go); }

        // ---- hugs --------------------------------------------------------------------------------------

        /// <summary>Asleep: always. Awake: just for fun, when nothing else is close and Coalby stands still.</summary>
        public override string Ask()
        {
            if (now == Do.Nap) return Hugs[(int)Kind]; if (now is Do.Hug or Do.Arrive or Do.Yawn or Do.Dance || hugged < 12 || V.Hero.Speed.Flat().sqrMagnitude > 2 || (At - V.Hero.Feet).sqrMagnitude > 2.6f) return null;
            foreach (var t in V.Things) if (!(t is Helper h && !h.Asleep) && (t.At - V.Hero.Feet).magnitude < t.Reach && t.Ask() != null) return null; return Hugs[(int)Kind];
        }
        public override void Use() => Crew.Hug(this);

        /// <summary>Jumps into Coalby's arms and is warm again.</summary>
        public void Hugged() { Wake(); now = Do.Hug; since = 0; zzz = 0; hugFrom = At; hugYaw = V.Hero.Facing; hugged = 0; flat = Vector3.zero; air = false; }
        /// <summary>Wide awake, with a jump.</summary>
        public void Wake() { bool was = now == Do.Nap || now == Do.Yawn; Warm = G.HelperSeconds; V.Marks.RemoveAll(m => m.Of == this); if (!was) return; V.Sound.At("helper_wake", At, .8f); V.Fx.Shatter(At + Vector3.up * .5f, .7f, 0, Vector3.up * 2, .7f); Rest(.5f); Hop(5.5f); joy = 1; }

        /// <summary>Pops out of the hearth and lands at a spot.</summary>
        public void Arrive(Vector3 to)
        {
            now = Do.Arrive; since = 0; arriveFrom = new Vector3(0, Ground.At(0, 0) + .4f, 0); arriveTo = to; At = arriveFrom; yaw = wantYaw = Mathf.Atan2(V.Hero.Feet.x - to.x, V.Hero.Feet.z - to.z) * Mathf.Rad2Deg; joy = 1; V.Sound.At("helper_wake", At, 1); V.Sound.At("steam_hop", At, .5f, 1.3f);
            var fire = At + Vector3.up; V.Fx.Embers(fire, 60, 8); V.Fx.Streaks(fire, Fx.Ember, 18, 8, .5f, Vector3.up * 6); V.Fx.SteamAt(fire, 12, 1.1f, Vector3.up * 3); V.Fx.Shell(fire, 3.2f, new Color(2.4f, 1.1f, .3f, .7f), .45f); V.Look.Flare(fire, 16, new Color(1, .55f, .2f), 5, .9f);
        }
        public void Stand(Vector3 p, float turn) { At = p; yaw = turn; floor = p.y; wasAt = p; Doll.T.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0)); }
        public void Jump(float power) { if (!(now is Do.Nap or Do.Hug or Do.Arrive or Do.Dance) && !air) Hop(power); }
        public void LookAt(Vector3 p, float seconds) { gazeAt = p; gazeLeft = seconds; }

        /// <summary>How many chips (Picnic: puffs) it has on it, for the save.</summary>
        public virtual int Load => 0;

        // ---- for the sorts -----------------------------------------------------------------------------

        /// <summary>Nothing to do: find something. Called now and then, one helper per frame.</summary>
        protected abstract void Think();
        /// <summary>The way has come to its end. found: it ends where it should.</summary>
        protected abstract void Reached(bool found);
        protected abstract void Work(float dt);
        /// <summary>Moves the parts that only this sort has. yawn: 0..1..0 while it yawns.</summary>
        protected abstract void Pose(float dt, float yawn);
        /// <summary>Draws what it carries.</summary>
        public virtual void Carry() { }
        /// <summary>Drops what it was doing, because it got tired or was called.</summary>
        protected virtual void Forget() { }
        /// <summary>Where it likes to wait.</summary>
        protected virtual Vector3 Corner { get { float a = (luck + (int)Kind * .25f) * 6.2832f; return new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * (4.4f + luck * 2.4f); } }
        protected virtual float Pace => 1;
        /// <summary>How much faster it runs when it has far to go.</summary>
        protected virtual float Sprint => .8f;

        protected void Start(Do what) { now = what; since = stuck = tumble = swing = 0; wasAt = At; retried = false; wish = Vector2.zero; }
        protected void Rest(float seconds) { Start(Do.Idle); think = seconds; }
        protected void Go(Vector3 to, float near, float tall = 99) { Start(Do.Walk); Way.Ask(route, At, to, near, tall); }
        protected void Hop(float power) { vy = power; air = true; squash.V += power * .55f; if (Close(22)) V.Sound.At("helper_hop", At, .30f, Kind == Sort.Moka ? .8f : Kind == Sort.Picnic ? .9f : 1.1f); }
        protected void Face(Vector3 p) { var d = p - At; if (d.Flat().sqrMagnitude > .04f) wantYaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; }
        protected bool Close(float far) => (At - V.Eye.T.position).sqrMagnitude < far * far;
        protected bool InRing(Vector3 p, float less = 0) => p.Flat().magnitude < V.HomeRadius - less;
        /// <summary>Would Coalby rather have this himself?</summary>
        protected bool Coalbys(Vector3 p, bool full) => !full && (p - V.Hero.Feet).magnitude < G.PickRadius + 1.6f;

        // ---- every frame -------------------------------------------------------------------------------

        public void Run(float dt)
        {
            since += dt; hugged += dt; joy = Mathf.Max(0, joy - dt * .5f); Warmth(dt);
            switch (now)
            {
                case Do.Idle: Idle(dt); break;
                case Do.Walk: case Do.Home: Walk(dt); break;
                case Do.Work: Work(dt); break;
                case Do.Yawn: if (since > 1.9f) Nap(); break;
                case Do.Nap: Sleep(dt); break;
                case Do.Hug: Squeeze(dt); break;
                case Do.Arrive: Fly(dt); break;
                case Do.Dance: Round(dt); break;
            }
            if (!(now is Do.Hug or Do.Arrive or Do.Dance)) Move(dt);
            // warm feet melt the snow, and stand a little higher where it is deep
            if (frame % 3 == 0 && !air && now != Do.Nap && OnLand && Close(60)) { V.Ground.Warm(At, 1.2f, dt * 18); snow = Mathf.Lerp(snow, Mathf.Clamp01(1 - V.Ground.ThawAt(At) * 1.6f) * .11f, .3f); } else if (now == Do.Nap || air) snow *= .97f;
            // far away or out of sight fewer frames are enough
            frame++; lazyDt += dt; var d = At - V.Eye.T.position; float far = d.sqrMagnitude; Sight(far); int every = far > 8100 ? 8 : Vector3.Dot(d, V.Eye.T.forward) < -1.5f ? 5 : far > 2500 ? 3 : 1; if ((frame + Nr) % every == 0) { Show(Mathf.Min(lazyDt, .1f), far < 1300); lazyDt = 0; } else Doll.T.position = At;
        }

        /// <summary>From far away the small parts are not drawn, and from very far nothing at all.</summary>
        void Sight(float far)
        {
            bool see = far < (low ? 62 * 62 : 110 * 110), near = far < (low ? 42 * 42 : 60 * 60); if (see != seen) Doll.Go.SetActive(seen = see); if (near != sharp) { sharp = near; foreach (var r in small) r.enabled = near; }
        }

        void Warmth(float dt)
        {
            if (!G.HelpersNap) { Warm = G.HelperSeconds; if (now == Do.Nap) Wake(); return; } if (now is Do.Hug or Do.Arrive or Do.Dance) return;
            if (InRing(At)) { Warm = Mathf.Min(G.HelperSeconds, Warm + dt * G.HelperSeconds * .16f); if (now == Do.Nap && Warm > G.HelperSeconds * .6f) Wake(); return; } if (!V.Playing || now == Do.Nap) return; Warm -= dt;
            // home is close: go by itself. Otherwise work on, yawn, and drop off in the end
            if (Warm < Mathf.Min(20, G.HelperSeconds * .16f)) { float way = At.Flat().magnitude - V.HomeRadius; if (now is Do.Idle or Do.Walk or Do.Work && way < 15 && !air) { Forget(); Go(At.Flat().normalized * (V.HomeRadius - 4), 2.5f); now = Do.Home; } else if (Warm <= 0 && now != Do.Yawn && now != Do.Home && !air) { Forget(); Start(Do.Yawn); V.Sound.At("sun_yawn", At, .5f, 2.1f, 34); } }
            if (Warm < -25 && now == Do.Home) Start(Do.Yawn);
        }

        void Idle(float dt)
        {
            think -= dt; if (think > 0) return; if (V.Playing && Way.Ready && Crew.Turn(this)) { think = .6f; Think(); } else if (!V.Playing) Wander();
        }

        /// <summary>Strolls to its corner, looks about, hops, has a chat with the fire.</summary>
        protected void Wander()
        {
            think = Random.Range(1.2f, 3.6f); if (!Way.Ready) return; float c = Random.value; var home = Corner; home.y = Ground.At(home.x, home.z); float far = (home - At).Flat().magnitude;
            // the picture on the title screen: nobody in front of Coalby
            if (!V.Playing && Hides(home)) home = new Vector3(-home.x, home.y, -home.z); if (!V.Playing && Hides(At)) far = 9;
            if (far > 5 || c < .28f) { Go(home + new Vector3(Random.Range(-1.6f, 1.6f), 0, Random.Range(-1.6f, 1.6f)), .9f, 3); return; }
            if (c < .45f) Hop(3.2f); else if (c < .72f) Face(Vector3.zero); else if (c < .86f) { var o = Crew.Neighbour(this, 7); if (o != null) { Face(o.At); LookAt(o.At + Vector3.up * .6f, 2); } } else if ((V.Hero.Feet - At).magnitude < 12) { Face(V.Hero.Feet); LookAt(V.Hero.Chest, 2.5f); }
        }

        /// <summary>Is this between the camera and Coalby?</summary>
        bool Hides(Vector3 p) { var eye = V.Eye.T.position.Flat(); var d = V.Hero.Feet.Flat() - eye; p = p.Flat() - eye; float m = d.magnitude, along = Vector3.Dot(p, d) / Mathf.Max(m, .1f); return along > 0 && along < m + 1 && (p - d / m * along).magnitude < 2.2f; }

        void Walk(float dt)
        {
            if (route.Waiting) { wish = Vector2.zero; return; } if (route.At >= route.Count) { bool ok = route.Found; wish = Vector2.zero; if (now == Do.Home) { Rest(1.5f); if (InRing(At, 1)) { Face(Vector3.zero); think = G.HelperSeconds * .02f + 3; } } else { Rest(.15f + luck * .2f); Reached(ok); } return; }
            var d = route.P[route.At] - At.XZ(); float m = d.magnitude; bool last = route.At == route.Count - 1; if (m < (last ? .30f : .75f) || last && route.Found && Vector2.Distance(At.XZ(), route.To.XZ()) < route.Near) { route.At++; return; }
            float tired = now == Do.Home || Warm < 12 && G.HelpersNap ? .72f : 1; float far = Vector2.Distance(At.XZ(), route.To.XZ()); wish = d / m * (G.HelperSpeed * Pace * tired * (1 + (tired < 1 ? 0 : Sprint) * Ease.Smooth(8, 26, far)));
            // nothing holds it up for long
            if ((At - wasAt).sqrMagnitude > .3f) { wasAt = At; stuck = 0; } else stuck += dt; if (stuck > 1 && !retried) { retried = true; if ((bump - At).sqrMagnitude < 4) Way.Block(bump); Way.Ask(route, At, route.To, route.Near, route.Tall); } else if (stuck > 2.7f) Poof(Way.Free(At, 1.5f, 5), false);
        }

        /// <summary>Gone in a puff of steam, and there again somewhere else. high: drops in from above.</summary>
        protected void Poof(Vector3 to, bool high) { V.Fx.SteamAt(At + Vector3.up * .5f, 9, .8f, Vector3.up * 1.4f); V.Sound.At("puff_pick", At, .7f, .8f); At = to + Vector3.up * (high ? 5.5f : .1f); floor = to.y; V.Fx.SteamAt(At + Vector3.up * .5f, 9, .8f, Vector3.up); V.Fx.Glitter(At + Vector3.up * .5f, Fx.Gold, 8); V.Sound.At("puff_pick", At, .7f, 1.2f); flat = Vector3.zero; vy = high ? -1 : 2.5f; air = true; stuck = 0; wasAt = At; route.Count = route.At = 0; if (!high) Rest(.6f); }

        void Move(float dt)
        {
            if (now == Do.Nap) { float y = Way.Floor(At, .6f); if (Mathf.Abs(y - At.y) > .01f) { floor = y; At = new Vector3(At.x, Mathf.MoveTowards(At.y, y, dt * 7), At.z); } flat = Vector3.zero; return; }
            var push = Crew.Elbow(this); var want = new Vector3(wish.x + push.x, 0, wish.y + push.y); flat = Vector3.Lerp(flat, want, Ease.Towards(air ? 2.4f : 8, dt)); if (flat.sqrMagnitude < .0004f && !air) { flat = Vector3.zero; if ((frame + Nr) % 12 != 0) return; }
            var step = flat * dt; float speed = flat.magnitude;
            if (speed > .05f)
            {
                // a house or a wall of ice ahead: slide along it
                if (!Open(step, out float up)) { if (Mathf.Abs(step.x) > .001f && Open(new Vector3(step.x, 0, 0), out up)) step.z = 0; else if (Mathf.Abs(step.z) > .001f && Open(new Vector3(0, 0, step.z), out up)) step.x = 0; else { bump = At + step.normalized * .7f; step = Vector3.zero; flat *= .5f; up = 0; } }
                // a ledge: hop up
                if (!air) { if (up > .30f) Hop(Mathf.Sqrt(2 * 24 * (up + .28f))); } else if (up > .12f) step = Vector3.zero;
                if (wish.sqrMagnitude > .1f) wantYaw = Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg;
            }
            var to = At + step;
            floor = Way.Floor(to, .55f); if (air) { vy -= 24 * dt; to.y = At.y + vy * dt; if (to.y <= floor && vy <= 0) { to.y = floor; Land(-vy); } } else if (floor < At.y - .32f) { air = true; vy = 0; } else to.y = Mathf.Lerp(At.y, floor, Ease.Towards(20, dt));
            At = to; if (!air && speed > .6f && (steps -= speed * dt) < 0) { steps = 1.7f; if (Close(28)) { if (Way.Wades(to)) V.Fx.Dots(to + Vector3.up * .24f, new Color(1.1f, 1.4f, 1.7f), 4, 1.5f, .11f, .45f, Vector3.up * 1.2f); else if (OnLand && V.IsWinter(to)) V.Fx.Puff(to, Fx.SnowC, 1, .4f, .26f, .4f); } }
        }

        /// <summary>Can it go there? up: how much higher it is just ahead.</summary>
        bool Open(Vector3 step, out float up) { var to = At + step; up = Way.Floor(to + step.normalized * .42f, 3) - At.y; return up < Way.Climb + .12f && (!Way.Shut(to) || Way.Shut(At)); }

        bool OnLand => At.y < Ground.At(At.x, At.z) + .3f;

        protected virtual void Land(float speed) { air = false; vy = 0; squash.V -= Mathf.Clamp(speed * .5f, .6f, 4.2f); if (speed > 6) { V.Fx.Puff(At, Fx.SnowC, 3, 1.2f, .4f, .5f); if (Close(24)) V.Sound.At("helper_hop", At, .22f, .8f); } }

        // ---- arriving, sleeping, being hugged ------------------------------------------------------------

        void Fly(float dt)
        {
            const float time = 1.25f; float k = since / time; At = Vector3.Lerp(arriveFrom, arriveTo, k) + Vector3.up * (3.9f * 4 * k * (1 - k)); floor = Ground.At(At.x, At.z); var mid = At + Vector3.up * .5f; tumble = -720 * Ease.InOut(Mathf.Clamp01(k * 1.12f));
            if (k < 1) { if ((zzz -= dt) < 0) { zzz = .025f; V.Fx.Dots(mid, Random.value < .6f ? Fx.Ember : Fx.Gold, 2, .7f, .22f, .9f); } return; }
            At = arriveTo; Rest(1.6f); Land(10); joy = 1; V.Fx.Glitter(mid, Fx.Gold, 34, 5); V.Fx.Puff(At, Fx.Steam, 8, 2.4f, .5f, .6f); V.Fx.Ring(At, 3.2f, new Color(2.2f, 1.4f, .5f, .9f), .6f); V.Sound.At("badge", At, .4f, 1.2f); LookAt(V.Hero.Chest, 2); Crew.Hello(this);
        }

        void Nap() { Start(Do.Nap); think = 0; zzz = .8f; V.Sound.At("helper_nap", At, .8f); Crew.Dozed(this); }

        void Sleep(float dt) { zzz -= dt; if (zzz < 0) { zzz = 1.25f; if (Close(55)) Crew.Zed(At + Quaternion.Euler(0, yaw, 0) * new Vector3(.25f, .85f, .1f)); } }

        void Squeeze(float dt)
        {
            // a leap into his arms, once round in a circle, and down again
            const float leap = .22f, hold = 1.0f, down = 1.3f; var h = V.Hero; float turn = Ease.InOut((since - leap * .6f) / (hold - leap * .6f)); if (since < hold && h.Speed.Flat().sqrMagnitude < 3) h.Facing = hugYaw + turn * 360 * (Nr % 2 == 0 ? 1 : -1);
            var ahead = Quaternion.Euler(0, h.Facing, 0); var arms = h.Feet + ahead * new Vector3(0, .34f, 1.0f); yaw = wantYaw = h.Facing + 180; floor = Way.Floor(At, .5f); joy = 1; swing = since > leap * .5f && since < hold ? Ease.Hump((since - leap * .5f) / (hold - leap * .5f)) : 0;
            if (since < leap) { float k = since / leap; At = Vector3.Lerp(hugFrom, arms, Ease.InOut(k)) + Vector3.up * Ease.Hump(k) * .5f; }
            else if (since < hold) { At = arms + Vector3.up * .12f * swing; squash.X = .10f + .05f * Mathf.Sin(since * 19); squash.V = 0; if ((zzz -= dt) < 0) { zzz = .085f; Crew.Heart(At + Vector3.up * .95f); } }
            else { float k = (since - hold) / (down - hold); var to = h.Feet + ahead * new Vector3(0, 0, 1.4f); to.y = Way.Floor(to + Vector3.up * .5f, .6f); if (k < 1) At = Vector3.Lerp(arms, to, k) + Vector3.up * Ease.Hump(k) * .45f; else if (V.Wild.Dancing) { At = to; Land(5); Start(Do.Dance); } else { At = to; Rest(.5f); Land(5); Hop(4.6f); } }
        }

        /// <summary>The party at the end: the helpers have a ring of their own between the hearth and the neighbours. turn: their place in it.</summary>
        public void Dance(float turn)
        {
            Wake(); Forget(); if ((At - Ring(turn)).magnitude > 9) { V.Fx.SteamAt(At + Vector3.up * .5f, 6, .7f, Vector3.up); At = Ring(turn); V.Fx.SteamAt(At + Vector3.up * .5f, 8, .7f, Vector3.up); } Start(Do.Dance); place = turn; air = false;
        }
        public void DanceOver() { flat = Vector3.zero; air = false; Rest(1 + luck); }
        static Vector3 Ring(float turn) => Ground.On(new Vector2(Mathf.Sin(turn * Mathf.Deg2Rad), Mathf.Cos(turn * Mathf.Deg2Rad)) * 3.6f);
        float place;

        void Round(float dt)
        {
            // eight beats on the spot, eight beats round the fire against the neighbours, eight high jumps, and a turn
            float b = V.Wild.Beat + (Nr & 1) * .5f, phase = b % 1; int part = (int)(b / 8) % 4; float turn = place - V.Wild.RingTurn * 2; var to = Ring(turn); float up = 4 * phase * (1 - phase) * (part == 2 ? .85f : .38f); joy = 1; floor = to.y;
            var side = Quaternion.Euler(0, turn - 90, 0) * Vector3.forward; flat = part == 1 ? side * 2.6f : Vector3.zero; wantYaw = part == 1 ? turn - 90 : turn + 180 + (part == 3 ? 360 * Ease.InOut(Mathf.Clamp01(b % 8 / 4)) : 0);
            At = Vector3.Lerp(At, to, Ease.Towards(8, dt)); At.y = to.y + up; bool was = air; air = up > .12f; if (was && !air) squash.V -= part == 2 ? 3.4f : 2; gazeAt = new Vector3(0, 2, 0); gazeLeft = 1;
        }

        // ---- how it looks ------------------------------------------------------------------------------

        void Show(float dt, bool close)
        {
            float speed = now is Do.Hug or Do.Arrive ? 0 : flat.magnitude; run = Mathf.Lerp(run, Mathf.Clamp01(speed / 3), Ease.Towards(10, dt)); napK = Mathf.Lerp(napK, now == Do.Nap ? 1 : 0, Ease.Towards(now == Do.Nap ? 4 : 12, dt)); float turnBy = Mathf.DeltaAngle(yaw, wantYaw); if (now != Do.Nap) yaw += turnBy * Ease.Towards(9, dt);
            float yawn = now == Do.Yawn ? Ease.Hump(since / 1.7f) : 0; float breathe = Mathf.Sin(V.Clock * (now == Do.Nap ? 1.7f : 2.6f) + luck * 6);
            squash.Tick(0, 230, 13, dt); pitch.Tick(0, 130, 12, dt); roll.Tick(Mathf.Clamp(-turnBy, -40, 40) * .12f, 120, 12, dt); lift = 0; float q = Mathf.Clamp(squash.X, -.32f, .32f) + breathe * Mathf.Lerp(.010f, .030f, napK) + yawn * .13f; if (air) q += Mathf.Clamp(vy * .012f, -.06f, .12f);
            bodyPitch = bodyRoll = bodyYaw = 0; Pose(dt, yawn); var head = Quaternion.Euler(tumble, 0, 0); root.localRotation = head; root.localPosition = Vector3.up * (lift + snow + .5f) - head * Vector3.up * .5f; root.localScale = new Vector3(1 - q * .55f, 1 + q, 1 - q * .55f); body.localPosition = bodyAt; body.localRotation = Quaternion.Euler(bodyPitch + pitch.X - yawn * 14 - swing * 24, bodyYaw, bodyRoll + roll.X); Doll.T.SetPositionAndRotation(At, Quaternion.Euler(0, yaw, 0)); if (close) Face(dt, yawn);
            frost = now == Do.Nap ? Mathf.MoveTowards(Mathf.Max(0, frost), .78f, dt * .45f) : Mathf.MoveTowards(Mathf.Max(0, frost), 0, dt * 3); if (Mathf.Abs(frost - shownFrost) > .02f || frost == 0 && shownFrost > 0) { shownFrost = frost; if (frost == 0) Doll.Clean(); else Doll.Paint("_Frost", frost); }
        }
        protected float bodyPitch, bodyRoll, bodyYaw;

        /// <summary>One leg of a walk: swings, lifts its foot, dangles in the air and lies flat while napping.</summary>
        protected void Leg(Transform leg, Transform foot, Vector3 at, Vector3 footAt, float phase, float swing, float raise)
        {
            float a = Mathf.Sin(phase), b = Mathf.Max(0, Mathf.Cos(phase)), k = air ? 0 : run; leg.localPosition = at + Vector3.up * (b * raise * k); leg.localRotation = Quaternion.Euler(Mathf.Lerp(a * swing * k + (air ? 26 * Mathf.Sin(phase * .5f + 1) : 0), -80, napK), 0, 0); if (foot) { foot.localPosition = footAt; foot.localRotation = Quaternion.Euler((-a * swing * .5f + b * 16) * k + (air ? 24 : 0), 0, 0); }
        }

        void Face(float dt, float yawn)
        {
            blink -= dt; if (blink < 0) { blink = Random.Range(1.4f, 4.4f); blinkT = .13f; } blinkT -= dt; gazeLeft -= dt; Vector2 want;
            if (gazeLeft < 0) { gazeLeft = Random.Range(.7f, 2.4f); gazeAt = Vector3.zero; gazeIdle = Random.value < .5f ? Vector2.zero : new Vector2(Random.Range(-1f, 1f), Random.Range(-.5f, .7f)); if (now != Do.Work && (V.Hero.Feet - At).sqrMagnitude < 50 && Random.value < .6f) gazeAt = V.Hero.Chest; }
            if (gazeAt != Vector3.zero) { var d = Quaternion.Euler(0, -yaw, 0) * (gazeAt - (At + Vector3.up * .55f)).normalized; want = d.z < -.3f ? gazeIdle : new Vector2(Mathf.Clamp(d.x * 1.7f, -1, 1), Mathf.Clamp(d.y * 1.6f, -1, 1)); } else want = gazeIdle; gaze = Vector2.Lerp(gaze, want, Ease.Towards(13, dt));
            float sleepy = G.HelpersNap ? Mathf.Clamp01(1 - Warm / Mathf.Min(22, G.HelperSeconds * .2f)) * .62f : 0, lid = Mathf.Max(Mathf.Max(blinkT > 0 ? 1 : 0, sleepy), Mathf.Max(lids, Mathf.Max(yawn * .96f, napK * 1.02f))); if (now == Do.Hug) lid = .72f; else if (joy > .3f && now != Do.Nap) lid = Mathf.Max(lids * .4f, blinkT > 0 ? 1 : 0); shut = Mathf.Lerp(shut, lid, Ease.Towards(30, dt)); var turn = lidTurn * Quaternion.Euler(shut * 112, 0, 0); lidR.localRotation = turn; lidL.localRotation = turn;
            var e = Quaternion.Euler(-gaze.y * 15, gaze.x * 17, 0); pupR.localRotation = e; pupL.localRotation = e; float big = 1 + joy * .10f; eyeR.localScale = eyeL.localScale = new Vector3(big, big, 1); float wide = now == Do.Hug ? 5 : 0; eyeR.localRotation = eyeRTurn * Quaternion.Euler(0, 0, wide); eyeL.localRotation = eyeLTurn * Quaternion.Euler(0, 0, -wide);
        }
        Vector2 gazeIdle; float shut;
    }
}
