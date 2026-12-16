using System.Collections.Generic;
using UnityEngine;

namespace HotMitts
{
    /// <summary>A toaster. Eager and jumpy: runs up to the ice and pops it with toast, one slice a second.</summary>
    public class Toastie : Helper
    {
        const float Range = 7.4f; readonly Transform[] slice = new Transform[2]; readonly Vector3[] sliceAt = new Vector3[2]; readonly Transform lever, plug, legR, legL, footR, footL; readonly Vector3 leverAt, legRAt, legLAt, footRAt, footLAt; readonly Spring[] pop = new Spring[2]; readonly float[] fill = { 1, 1 }; Spring tail, tailZ;
        int side, popped; float press, t = -1; bool called; readonly List<int> bad = new List<int>(16); readonly System.Func<int, bool> but; public int Target = -1;

        public Toastie(Crew crew, Valley v, int nr) : base(crew, v, Sort.Toastie, nr)
        {
            slice[0] = Part("toast_r"); slice[1] = Part("toast_l"); for (int i = 0; i < 2; i++) sliceAt[i] = slice[i].localPosition; lever = Part("lever"); plug = Part("plug"); legR = Part("leg_r"); legL = Part("leg_l"); footR = Part("foot_r"); footL = Part("foot_l"); leverAt = lever.localPosition; legRAt = legR.localPosition; legLAt = legL.localPosition; footRAt = footR.localPosition; footLAt = footL.localPosition;
            but = i => bad.Contains(i) || Crew.Aimed(i, this);
        }

        /// <summary>Coalby whistled: leave everything and come to his side.</summary>
        public void Call() { if (!Awake || now is Do.Hug or Do.Arrive or Do.Home) return; called = true; Target = -1; t = -1; Rest(.25f + luck * .3f); }
        protected override void Forget() { Target = -1; t = -1; }

        /// <summary>Which block next: one close by as long as there is one, else one near Coalby's work, else the edge of what is left around the square.</summary>
        int Seek()
        {
            var ice = V.Ice; var hero = V.Hero.Feet; float a = luck * 6.2832f; var off = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)); if (bad.Count > 12) bad.Clear(); int c;
            if (called) { called = false; if ((c = ice.Closest(hero + off * 2 + Vector3.up * .8f, 24, but)) >= 0) return c; }
            if (popped > 0 && (c = ice.Closest(At + Vector3.up * .7f, 18, but)) >= 0) return c; popped = 0;
            if (!V.Hero.InHome && (c = ice.Closest(hero + off * 5 + Vector3.up * .6f, 24, but)) >= 0) return c;
            if ((c = ice.Closest(off * Plan.Square, 34, but)) >= 0 || (c = ice.Closest(off * 45, 40, but)) >= 0) return c; return ice.Closest(Vector3.zero, Plan.Edge, but);
        }

        bool Hits(int i) { var p = V.Ice.At[i]; float d = (p - At).Flat().magnitude; return d < Range && Mathf.Abs(p.y - At.y) < 9 && Way.Clear(At, p); }

        protected override void Think()
        {
            Target = Seek(); if (Target < 0) { popped = 0; Wander(); return; } if (Hits(Target)) { Start(Do.Work); t = 0; } else { var p = V.Ice.At[Target]; Go(p, 5.2f); }
        }

        protected override void Reached(bool found) { if (Target < 0) return; if (V.Ice.State[Target] != 0 && Hits(Target)) { Start(Do.Work); t = 0; } else { bad.Add(Target); Target = -1; } }

        protected override void Work(float dt)
        {
            const float ready = .56f, beat = 1.0f; if (t < 0) { Rest(.1f); return; } bool alive = Target >= 0 && V.Ice.State[Target] != 0; var p = alive ? V.Ice.At[Target] : At; if (alive) { Face(p); LookAt(p, .5f); } float was = t; t += dt * (.94f + luck * .12f);
            if (was < ready && !alive) { // somebody else was faster
                if (Crew.Turn(this)) { popped = Mathf.Max(1, popped); int n = Seek(); if (n < 0) { Rest(.3f); return; } Target = n; if (!Hits(n)) { t = -1; Go(V.Ice.At[n], 5.2f); } } else t = Mathf.Min(t, ready - .02f); return; }
            if (was < ready && t >= ready) Pop(p); if (t < beat) return; side = 1 - side; fill[side] = 0; t = 0; popped++; if (popped % 8 == 0) { joy = 1; Hop(5); Rest(1.1f); t = -1; Target = -1; }
        }

        void Pop(Vector3 at)
        {
            var from = body.TransformPoint(sliceAt[side] + Vector3.up * .42f); fill[side] = -1; pop[1 - side].V += 2.6f; press = 0; squash.V += 4.4f; pitch.V += 60; if (!air) Hop(3.4f); tail.V += 260; Crew.Toss(from, Target, G.ToastDamage, G.ToastJumps, luck); V.Sound.At("toast_pop", At, .62f, 1.08f - luck * .16f, 52); if (Close(45)) { V.Fx.Dots(from, Fx.Ember, 3, 1.2f, .10f, .4f, Vector3.up * 2); V.Fx.SteamAt(from, 1, .3f, Vector3.up); }
        }

        protected override void Pose(float dt, float yawn)
        {
            stride += dt * run * (6 + Speed * 1.5f); float s = Mathf.Sin(stride), up = Mathf.Abs(s); bool work = now == Do.Work && t >= 0; float load = work && t < .56f ? Ease.Smooth(.16f, .54f, t) : 0; press = Mathf.Lerp(press, Mathf.Max(load, yawn), Ease.Towards(load > 0 ? 24 : 30, dt));
            lift = up * .17f * run - .15f * napK; squash.X -= (1 - up) * .55f * run * dt; bodyPitch = run * 11 + Mathf.Clamp(Speed - 4, 0, 5) * 2 + load * -7 - napK * 8; bodyRoll = s * 7 * run + (load > 0 ? Mathf.Sin(V.Clock * 55) * 1.1f * load : 0) + napK * 7; bodyYaw = Mathf.Cos(stride) * 6 * run;
            lever.localPosition = leverAt + Vector3.down * (.16f * press); tail.Tick(run * 14 * Mathf.Sin(stride * 2), 90, 6, dt); tailZ.Tick(Mathf.Sin(V.Clock * 2.3f + luck * 9) * 10 + joy * 26 * Mathf.Sin(V.Clock * 19), 120, 9, dt); plug.localRotation = Quaternion.Euler(Mathf.Clamp(tail.X, -40, 60) * -1, tailZ.X, 0);
            for (int i = 0; i < 2; i++)
            {
                if (fill[i] < 1 && fill[i] >= 0 || fill[i] < 0 && !work) fill[i] = Mathf.Min(1, Mathf.Max(0, fill[i]) + dt * 5.5f); pop[i].Tick(0, 260, 10, dt); float f = fill[i], size = f < 0 ? 0 : Mathf.Min(1, .3f + f), drop = f < 0 ? 0 : (1 - f) * (1 - f) * .5f; float y = drop + Mathf.Max(-.10f, pop[i].X) - press * .13f + up * run * .07f + yawn * .30f - napK * .06f; slice[i].localPosition = sliceAt[i] + Vector3.up * y; slice[i].localScale = Vector3.one * Mathf.Max(.001f, size); slice[i].localRotation = Quaternion.Euler(0, 0, (i == 0 ? -1 : 1) * 5 * yawn);
            }
            Leg(legR, footR, legRAt, footRAt, stride, 40, .10f); Leg(legL, footL, legLAt, footLAt, stride + 3.1416f, 40, .10f);
        }
        protected override void Land(float speed) { base.Land(speed); pop[0].V += speed * .28f; pop[1].V += speed * .34f; }
    }

    /// <summary>Something that runs to a pile, fills up and brings it home.</summary>
    public abstract class Carrier : Helper
    {
        protected int load; public override int Load => load; protected abstract int Room { get; } protected abstract Bit What { get; } protected abstract Vector3 Goal { get; } protected abstract int GoalNr { get; } protected float nothing, tick, pour; protected Vector3 pile; protected bool home; Vector3 bad; float badFor; float waited; protected Spring slosh, sloshZ; public bool Seeks(Vector3 p) => now == Do.Walk && !home && (pile - p).sqrMagnitude < 5; protected float share => Mathf.Clamp01(load / (float)Room);
        protected Carrier(Crew crew, Valley v, Sort kind, int nr) : base(crew, v, kind, nr) { }
        protected abstract bool Fits(Vector3 p); protected virtual int Looks => 110; protected virtual float Patience => 1.2f; protected virtual float Bite => 2.1f;

        protected override void Think()
        {
            if (load >= Room) { Home(); return; } if (V.Loose.Pile(What, At + Vector3.up * .3f, 110, out var p, Looks) && Fits(p) && !(V.Clock < badFor && (p - bad).sqrMagnitude < 16) && !Crew.Sought(p, this)) { if (Way.Reachable(p)) { waited = 0; home = false; pile = p; Go(p, 1.1f, 1.8f); return; } bad = p; badFor = V.Clock + 25; think = .25f; return; }
            waited += .6f; if (load > 0 && waited > Patience) { waited = 0; Home(); } else if (load == 0 && waited > 2.4f) { waited = 1.2f; Wander(); }
        }

        void Home() { home = true; if (G.Has(P.Homeward) && load >= Room && (At - Goal).Flat().magnitude > 14) { Poof(Way.Free(Goal.Flat() * .62f, .5f, 2.4f), true); Rest(.9f); } else Go(Goal, 3.3f, 9); }

        protected override void Reached(bool found)
        {
            if (home) { if ((At - Goal).Flat().magnitude > 6) { think = .5f; return; } Start(Do.Work); pour = 0; tick = 0; return; } if (!found && (pile - At).Flat().magnitude > 2.4f) { bad = pile; badFor = V.Clock + 40; return; } Start(Do.Work); nothing = tick = 0;
        }

        protected override void Work(float dt)
        {
            if (home) { Pour(dt); return; } Face(pile); LookAt(pile, .4f); tick -= dt; nothing += dt; if (tick <= 0) { tick = .15f; int n = V.Loose.Eat(What, Vector3.Lerp(At, pile, .4f), Bite, Mathf.Min(Room - load, Mathf.Max(5, Room / 5)), Fetched ??= (p, k) => Crew.Suck(What, p, this)); if (n > 0) { load += n; nothing = 0; Ate(n); } } if (load >= Room) { Full(); Rest(.35f); } else if (nothing > .45f) Rest(.05f);
        }
        System.Action<Vector3, int> Fetched;

        void Pour(float dt)
        {
            Face(Goal); LookAt(Goal, .4f); pour += dt; if (pour < .28f) return; tick -= dt; if (tick <= 0 && load > 0) { tick = .075f; int n = Mathf.Min(load, Mathf.Max(1, Mathf.CeilToInt(Room / 9f))); load -= n; var at = Mouth; V.Loose.Throw(What, at, (Goal - at).normalized * 3.5f + Vector3.up * Random.Range(4f, 6.5f) + Random.insideUnitSphere * .8f, n, 0, .05f, GoalNr); Threw(); } if (load == 0 && pour > .75f) { home = false; joy = 1; Hop(4.2f); Rest(.7f); Done(); }
        }
        protected abstract Vector3 Mouth { get; } public Vector3 Opening => Mouth; protected virtual void Ate(int n) { } protected virtual void Full() { joy = .8f; Hop(3.4f); } protected virtual void Threw() { } protected virtual void Done() { }
        protected void Slosh(float dt) { slosh.Tick(-pitch.X * .4f + Speed * .8f * Mathf.Sin(stride * 2), 160, 7, dt); sloshZ.Tick(Speed * 1.2f * Mathf.Sin(stride), 160, 7, dt); }
    }

    /// <summary>A teacup. Carries chips to the Kettle on tiptoe and hates to spill.</summary>
    public class Cuppa : Carrier
    {
        readonly Transform saucer, arm, legR, legL, footR, footL, bowl; readonly Vector3 legRAt, legLAt, footRAt, footLAt; readonly Quaternion saucerTurn; float close, sip; Spring hat;
        static readonly Vector4[] Heap = { new(.0f, -.02f, .0f, 1.5f), new(.20f, .0f, .08f, 1.3f), new(-.18f, .0f, .12f, 1.4f), new(.06f, .0f, -.21f, 1.35f), new(-.15f, .01f, -.14f, 1.25f), new(.22f, .02f, -.12f, 1.2f), new(.04f, .02f, .24f, 1.3f), new(.07f, .13f, .05f, 1.35f), new(-.11f, .14f, -.02f, 1.3f), new(.02f, .13f, -.13f, 1.25f), new(-.03f, .15f, .15f, 1.2f), new(.0f, .25f, .02f, 1.3f) };
        public Cuppa(Crew crew, Valley v, int nr) : base(crew, v, Sort.Cuppa, nr) { saucer = Part("saucer"); arm = Part("handle_l"); legR = Part("leg_r"); legL = Part("leg_l"); footR = Part("foot_r"); footL = Part("foot_l"); bowl = Part("load"); legRAt = legR.localPosition; legLAt = legL.localPosition; footRAt = footR.localPosition; footLAt = footL.localPosition; saucerTurn = saucer.localRotation; }
        protected override int Room => G.CuppaRoom; protected override Bit What => Bit.Chip; protected override Vector3 Goal => V.Loose.Goals[V.KettleGoal].Where(); protected override int GoalNr => V.KettleGoal; protected override Vector3 Mouth => bowl.position + Vector3.up * .15f; protected override float Pace => load > 0 ? .92f : 1.06f; protected override float Sprint => load > 0 ? .25f : .8f;
        protected override bool Fits(Vector3 p) => !Coalbys(p, G.S.chips >= G.BasketRoom); protected override Vector3 Corner => new Vector3(Plan.Kettle.x, 0, Plan.Kettle.y) * .45f + new Vector3(Mathf.Sin(luck * 6.28f), 0, Mathf.Cos(luck * 6.28f)) * 2;
        protected override void Ate(int n) { sip = 1; if (since > .05f && Random.value < .5f) V.Sound.At("stalk_drink", At, .28f, 1.75f, 30); } protected override void Full() { base.Full(); V.Sound.At("cup_clink", At, .5f); hat.V += 300; } protected override void Threw() { pitch.V += 16; } protected override void Done() => V.Sound.At("cup_clink", At, .4f, 1.1f);

        protected override void Pose(float dt, float yawn)
        {
            stride += dt * run * (7 + Speed * 2.1f); float s = Mathf.Sin(stride), c = Mathf.Cos(stride); sip = Mathf.Max(0, sip - dt * 4); Slosh(dt); bool busy = now == Do.Work; lift = (.055f + Mathf.Abs(c) * .06f) * run - .14f * napK; squash.X -= (1 - Mathf.Abs(c)) * .30f * run * dt; bodyPitch = run * 5 + (busy && !home ? 16 + Mathf.Sin(V.Clock * 17) * 2.5f * sip : 0) + (busy && home ? Ease.Smooth(0, .28f, pour) * 30 : 0) - napK * 6; bodyRoll = s * (load > 0 ? 2.5f : 6) * run - napK * 9; bodyYaw = c * 9 * run;
            // the saucer closes on the way home, so that nothing is spilled
            float want = now == Do.Walk && load > 0 ? 50 : busy ? -12 : yawn > 0 ? -20 : napK * 50; close = Mathf.Lerp(close, want, Ease.Towards(9, dt)); hat.Tick(run * Mathf.Abs(c) * 5, 170, 8, dt); saucer.localRotation = saucerTurn * Quaternion.Euler(close - Mathf.Clamp(hat.X, -30, 30), 0, 0); arm.localRotation = Quaternion.Euler(c * 14 * run, 0, s * 16 * run - 10 * run + sip * 8 + joy * 10 * Mathf.Sin(V.Clock * 15));
            Leg(legR, footR, legRAt, footRAt, stride, 40, .05f); Leg(legL, footL, legLAt, footLAt, stride + 3.1416f, 40, .05f);
            // on tiptoe: long legs, toes down
            var tall = new Vector3(1, 1 + .42f * run, 1); legR.localScale = legL.localScale = tall; var toes = Quaternion.Euler(30 * run, 0, 0); footR.localRotation *= toes; footL.localRotation *= toes; footR.localScale = footL.localScale = new Vector3(1, 1 / tall.y, 1);
        }

        public override void Carry()
        {
            if (load <= 0) return; int n = Mathf.Clamp(Mathf.CeilToInt(share * Heap.Length), 1, Heap.Length); var m = bowl.localToWorldMatrix; var lean = Quaternion.Euler(Mathf.Clamp(slosh.X, -12, 12), 0, Mathf.Clamp(sloshZ.X, -12, 12)); for (int i = 0; i < n; i++) { var h = Heap[i]; Crew.Put(Bit.Chip, m * Matrix4x4.TRS(lean * new Vector3(h.x, h.y, h.z), Quaternion.Euler(i * 77, i * 131, i * 53) * lean, Vector3.one * h.w), new Vector4((i % 3 == 0 ? 1 : 0) / 3f, 0, i * .083f, .12f)); }
        }
    }

    /// <summary>A coffee pot with a moustache. Boils chips into puffs where they lie and does not smile about it.</summary>
    public class Moka : Helper
    {
        readonly Transform lid, spout, tache, handle, legR, legL, footR, footL; readonly Vector3 legRAt, legLAt, footRAt, footLAt; readonly Quaternion lidTurn_; int water, round; float cook, tick, nothing, waited, badFor, rattle, burp; Vector3 pile, bad; Spring top, tacheZ;
        public Moka(Crew crew, Valley v, int nr) : base(crew, v, Sort.Moka, nr) { lid = Part("lid"); spout = Part("spout"); tache = Part("moustache"); handle = Part("handle"); legR = Part("leg_r"); legL = Part("leg_l"); footR = Part("foot_r"); footL = Part("foot_l"); legRAt = legR.localPosition; legLAt = legL.localPosition; footRAt = footR.localPosition; footLAt = footL.localPosition; lidTurn_ = lid.localRotation; }
        public override int Load => water; int Room => G.Has(P.Espresso) ? 120 : 40; protected override float Pace => .88f; public bool Seeks(Vector3 p) => now is Do.Walk or Do.Work && (pile - p).sqrMagnitude < 16; public bool Boils(Vector3 p) => now == Do.Work && (pile - p).sqrMagnitude < 9;

        protected override void Think()
        {
            // the cups look after the square: rather go out to where nobody else collects
            if (V.Loose.Pile(Bit.Chip, At + Vector3.up * .3f, 110, out var p) && !Coalbys(p, G.S.chips >= G.BasketRoom) && !(V.Clock < badFor && (p - bad).sqrMagnitude < 16) && !Crew.Sought(p, this) && (++round % 4 == 0 || G.Cuppas == 0 || !InRing(p, -4))) { if (Way.Reachable(p)) { waited = 0; pile = p; Go(p, 1.2f, 1.8f); return; } bad = p; badFor = V.Clock + 25; think = .25f; return; } waited += .6f; if (waited > 2.4f) { waited = 1; Wander(); }
        }
        protected override void Reached(bool found) { if (!found && (pile - At).Flat().magnitude > 2.6f) { bad = pile; badFor = V.Clock + 40; return; } Start(Do.Work); nothing = tick = 0; }

        protected override void Work(float dt)
        {
            LookAt(pile, .4f); tick -= dt; nothing += dt; if (tick <= 0 && water < Room) { tick = .3f; int n = V.Loose.Eat(Bit.Chip, Vector3.Lerp(At, pile, .4f), 2.5f, Mathf.Min(Room - water, 20), Fetched ??= (p, k) => Crew.Suck(Bit.Chip, p, this)); if (n > 0) { water += n; nothing = 0; top.V -= 220; } }
            if (water >= Game.ChipsPerPuff) { if (cook == 0) V.Sound.At("moka_bubble", At, .45f, 1, 34); rattle = 1; cook += dt / G.MokaSeconds; if (Close(50) && Random.value < dt * 9) V.Fx.SteamAt(Opening + Vector3.up * .2f, 1, .32f, Vector3.up * 1.4f); if (cook >= 1) { cook = 0; water -= Game.ChipsPerPuff; Puff(); } } else if (nothing > .5f) { cook = 0; Rest(.2f); }
        }
        System.Action<Vector3, int> Fetched; public Vector3 Opening => spout.TransformPoint(new Vector3(.16f, .08f, 0));

        void Puff() { var at = Opening; burp = 1; squash.V += 2.4f; top.V += 420; var side = Quaternion.Euler(0, yaw + 90, 0) * Vector3.forward; V.Loose.Throw(Bit.Puff, at, side * Random.Range(1.2f, 2.4f) + Vector3.up * Random.Range(3.4f, 5f) + Random.insideUnitSphere * .6f, 1, 0, .8f); V.Sound.At("kettle_pop", at, .35f, 1.5f, 34); if (Close(50)) V.Fx.SteamAt(at, 3, .45f, side * 1.5f + Vector3.up); }

        protected override void Pose(float dt, float yawn)
        {
            stride += dt * run * (4 + Speed * 1.7f); float s = Mathf.Sin(stride), c = Mathf.Cos(stride), t = V.Clock; rattle = Mathf.Max(0, rattle - dt * 3); burp = Mathf.Max(0, burp - dt * 4); lids = napK > .1f ? 0 : .26f; lift = Mathf.Abs(c) * .045f * run - .13f * napK; bodyPitch = -3 * run - napK * 5 + (water > 0 && now == Do.Work ? Mathf.Sin(t * 31) * .8f * rattle : 0); bodyRoll = s * 3 * run + Mathf.Sin(t * 37) * 1.1f * rattle + napK * 8; bodyYaw = s * 5 * run;
            top.Tick(rattle * (6 + 5 * Mathf.Sin(t * 43)) + yawn * 48, 260, 11, dt); lid.localRotation = lidTurn_ * Quaternion.Euler(-Mathf.Clamp(top.X, 0, 62), 0, 0); tacheZ.Tick(run * s * 7 + rattle * 5 * Mathf.Sin(t * 13) + joy * 12 * Mathf.Sin(t * 18) + Mathf.Max(0, Mathf.Sin(t * .9f + luck * 9) - .93f) * 90, 220, 9, dt); tache.localRotation = Quaternion.Euler(-burp * 12, 0, tacheZ.X); float b = Ease.Hump(burp); spout.localScale = new Vector3(1 + b * .35f, 1 + b * .25f, 1 + b * .35f); handle.localRotation = Quaternion.Euler(s * 4 * run, 0, rattle * 2 * Mathf.Sin(t * 29));
            Leg(legR, footR, legRAt, footRAt, stride, 46, .05f); Leg(legL, footL, legLAt, footLAt, stride + 3.1416f, 46, .05f);
        }
    }

    /// <summary>A basket on four legs. Fetches puffs for the Sunstalk and would like to be told that it is a good basket.</summary>
    public class Picnic : Carrier
    {
        readonly Transform lidL_, lidR_, cloth, basket; readonly Transform[] leg = new Transform[4]; readonly Vector3[] legAt = new Vector3[4]; Spring flap; float open, sit, chew;
        static readonly Vector4[] Heap = { new(-.24f, -.06f, .02f, .66f), new(.24f, -.05f, -.02f, .66f), new(.0f, .02f, .05f, .70f), new(-.16f, .18f, -.03f, .62f), new(.18f, .20f, .03f, .62f), new(.0f, .34f, .0f, .60f) };
        public Picnic(Crew crew, Valley v, int nr) : base(crew, v, Sort.Picnic, nr) { lidL_ = Part("lid_l2"); lidR_ = Part("lid_r2"); cloth = Part("cloth"); basket = Part("load"); for (int i = 0; i < 4; i++) { leg[i] = Part("leg_" + i); legAt[i] = leg[i].localPosition; } }
        protected override int Room => G.PicnicRoom; protected override Bit What => Bit.Puff; protected override Vector3 Goal => V.Loose.Goals[V.PlanterGoal].Where(); protected override int GoalNr => V.PlanterGoal; protected override Vector3 Mouth => basket.position + Vector3.up * .25f; protected override float Pace => 1.12f; protected override int Looks => 420; protected override float Patience => 2.4f;
        protected override bool Fits(Vector3 p) => !Coalbys(p, G.S.puffs >= G.NetRoom); protected override Vector3 Corner => new Vector3(Plan.Kettle.x, 0, Plan.Kettle.y) * .5f + new Vector3(2.2f + Nr * .9f, 0, 3.4f - Nr * 1.5f);
        protected override void Ate(int n) { chew = 1; flap.V += 260; V.Sound.At("puff_pick", At, .4f, 1.1f); if (!air) Hop(2.6f); } protected override void Full() { base.Full(); V.Sound.At("basket_creak", At, .6f); } protected override void Threw() { flap.V += 90; } protected override void Done() => V.Sound.At("basket_creak", At, .4f, 1.2f);

        protected override void Pose(float dt, float yawn)
        {
            stride += dt * run * (6.5f + Speed * 1.75f); float s = Mathf.Sin(stride), c = Mathf.Cos(stride), t = V.Clock; chew = Mathf.Max(0, chew - dt * 3); Slosh(dt); sit = Mathf.Lerp(sit, now == Do.Idle && run < .08f && !air && since > .9f ? 1 : 0, Ease.Towards(7, dt)); float wag = (Mathf.Max(joy, sit * .55f) * (1 - napK)) * Mathf.Sin(t * 15);
            lift = Mathf.Abs(c) * .075f * run - .15f * napK - sit * .05f; bodyPitch = Mathf.Sin(stride * 2) * 4 * run - sit * 15 + (now == Do.Work && home ? Ease.Smooth(0, .28f, pour) * 24 : now == Do.Work ? 10 : 0); bodyRoll = s * 3.5f * run + napK * 5 + wag * 2; bodyYaw = wag * 8 + c * 4 * run;
            float want = now == Do.Work ? 78 : load > 0 ? Mathf.Lerp(22, 52, share) : yawn * 70; open = Mathf.Lerp(open, want, Ease.Towards(10, dt)); flap.Tick(run * Mathf.Abs(s) * 13, 190, 8, dt); float a = Mathf.Clamp(open + flap.X, 0, 100), b = Mathf.Clamp(open + flap.X * .7f + run * c * 4, 0, 100); lidL_.localRotation = Quaternion.Euler(0, 0, -a); lidR_.localRotation = Quaternion.Euler(0, 0, b); cloth.localScale = new Vector3(1, 1 + Mathf.Clamp(flap.X * .006f, -.12f, .2f), 1);
            // trots like a small dog: the legs go in pairs, crosswise
            for (int i = 0; i < 4; i++) { bool pair = i == 0 || i == 3, rear = i > 1; float ph = stride + (pair ? 0 : 3.1416f), sw = Mathf.Sin(ph), hi = Mathf.Max(0, Mathf.Cos(ph)), k = air ? 0 : run; leg[i].localPosition = legAt[i] + Vector3.up * (hi * .08f * k + (rear ? -.02f * sit : .05f * sit)); float flat_ = rear ? 70 : -80; leg[i].localRotation = Quaternion.Euler(Mathf.Lerp(sw * 38 * k + (air ? (rear ? 34 : -34) : 0) + (rear ? -58 * sit : 4 * sit), flat_, napK), 0, 0); }
        }

        public override void Carry()
        {
            if (load <= 0) return; int n = Mathf.Clamp(Mathf.CeilToInt(share * Heap.Length), 1, Heap.Length); var m = basket.localToWorldMatrix; for (int i = 0; i < n; i++) { var h = Heap[i]; float w = 1 + .06f * Mathf.Sin(V.Clock * 3 + i * 2); Crew.Put(Bit.Puff, m * Matrix4x4.TRS(new Vector3(h.x, h.y + Mathf.Clamp(slosh.X, -10, 10) * .004f * (i % 2 * 2 - 1), h.z), Quaternion.Euler(Mathf.Clamp(sloshZ.X, -9, 9), i * 67 % 90 - 45, 0), new Vector3(h.w * w, h.w / w, h.w * w)), new Vector4(1, 1, 1, .03f)); }
        }
    }
}
