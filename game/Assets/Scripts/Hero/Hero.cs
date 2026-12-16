using System;
using UnityEngine;

namespace HotMitts
{
    /// <summary>Coalby: running, jumping, punching, tooting, cooling down and warming up.</summary>
    public class Hero : MonoBehaviour
    {
        Valley v; Game G => v.G; public Rig Rig; public CharacterController Body; public Vector3 Speed; public bool Ground_, Busy, Riding, Hidden; public float Breath = 5, Warmth = 42, Facing; float coyote, jumpWanted, sincePunch = 9, sinceTired, jabWait, punchCost = .6f; int side, hops; float airTop, stepWait, shiverWait; public float FlashLeft, FireLeft, HomeLeft, TootLeft; float mantle; Vector3 mantleTo, mantleFrom; bool climbing;
        public bool Gliding, Flopping, HasDandelion; Puppet dandelion; float glideT, flopFrom, glideStart; bool landedOnce; public bool Frozen; float frozenT; /// <summary>The last moment: 0 fine, 1 frozen. Starts when the coals are out.</summary>
        public float Chill; int pendingSide = -1; float pendingT; float throwT = 9; public float Combo; public bool Home; public bool Sprinting; public float Tired; int lastBlock = -1; public Vector3 Feet => transform.position; public Vector3 Chest => transform.position + Vector3.up * .95f;
        public event Action Jumped, Punched, Tooted, Flopped, Boiled, Fired; public event Action<int> Struck; public event Action<bool> Froze;

        public void Build(Valley valley)
        {
            v = valley; gameObject.layer = On.Hero; Body = gameObject.AddComponent<CharacterController>(); Body.radius = .40f; Body.height = 1.5f; Body.center = new Vector3(0, .80f, 0); Body.stepOffset = .48f; Body.slopeLimit = 52; Body.skinWidth = .04f; Body.minMoveDistance = 0; Rig = new Rig(transform); if (Art.Has("dandelion")) { dandelion = Art.Make("dandelion", transform, Art.ToyHero, On.Hero); dandelion.T.localPosition = new Vector3(0, 1.95f, .1f); dandelion.Go.SetActive(false); }
            Breath = G.BreathMax; Warmth = Mathf.Min(G.S.warmth, G.WarmthMax);
        }

        /// <summary>The dandelion that fetches him when he is frozen: 0 still high above, 1 it has him, 2 it has let go and is gone. Below 0: none.</summary>
        public float Seed = -1;
        /// <summary>The dandelion out of his hands, for pictures without a player: in play Show decides.</summary>
        public void LetGo() => dandelion?.Go.SetActive(false);
        public void Put(Vector3 p, float yaw) { Body.enabled = false; transform.position = p; Body.enabled = true; Speed = Vector3.zero; Facing = yaw; transform.rotation = Quaternion.Euler(0, yaw, 0); Gliding = Flopping = climbing = false; airTop = p.y; }
        /// <summary>Steam Hops that are left before he has to land.</summary>
        public int HopsLeft => Mathf.Max(0, G.Hops - hops); public bool InHome => (transform.position.Flat()).magnitude < v.HomeRadius;

        public void Tick(float dt)
        {
            if (dt <= 0) return; bool can = !Busy && !Frozen; var c = can ? Controls.Move : Vector2.zero; var wish = v.Eye.Right * c.x + v.Eye.Ahead * c.y; float top = G.RunSpeed; Sprinting = can && (Controls.Run || (Controls.Now == Controls.Kind.Touch && c.magnitude > .97f)) && Breath > .05f && wish.sqrMagnitude > .2f; if (Sprinting) { top *= 1.42f; if (Ground_) { Breath = Mathf.Max(0, Breath - 1.15f * dt); sinceTired = 0; } }
            if (v.IsWinter(transform.position)) top *= Mathf.Lerp(.90f, 1, Warmth / G.WarmthMax * 2);
            Warm(dt); Timers(dt); if (climbing) { Climb(dt); Show(dt, top); return; }
            // ---- along the ground
            float grip = Ground_ ? 11 : Gliding ? 2.2f : 4.2f; if (Gliding) { float far = 12.5f * (G.Has(K.Kite) ? 1.35f : 1); wish = (wish.sqrMagnitude > .04f ? wish.normalized : Quaternion.Euler(0, Facing, 0) * Vector3.forward * .75f); top = far; } if (Flopping) { wish = Vector3.zero; grip = 6; }
            var flat = Vector3.Lerp(Speed.Flat(), wish * top, Ease.Towards(grip, dt)); Speed = new Vector3(flat.x, Speed.y, flat.z);
            // ---- up and down
            coyote = Ground_ ? .13f : coyote - dt; jumpWanted = can && Controls.Down(Act.Jump) ? .14f : jumpWanted - dt; float g = 23; if (!Ground_ && Speed.y > 0 && !Controls.Held(Act.Jump) && !Gliding) g = 38;
            if (jumpWanted > 0 && coyote > 0) { jumpWanted = coyote = 0; Speed.y = 9.0f; Ground_ = false; Rig.Hop(1); v.Sound.Play("jump", .55f); v.Fx.Puff(Feet, Fx.SnowC, 4, 1.2f, .4f, .45f); Jumped?.Invoke(); airTop = Feet.y; }
            else if (jumpWanted > 0 && !Ground_ && hops < G.Hops && !Flopping) { jumpWanted = 0; hops++; Gliding = false; SteamHop(); }
            if (Flopping) Speed.y = Mathf.Max(Speed.y - 90 * dt, -38);
            else
            {
                Speed.y = Mathf.Max(Speed.y - g * dt, -46); bool may = HasDandelion || G.Has(K.Kite); float high = Feet.y - v.FloorAt(Feet);
                if (!Ground_ && can && may && Controls.Held(Act.Jump) && Speed.y < -1.5f && (Gliding || high > 3.2f)) { if (!Gliding) { Gliding = true; glideT = 0; glideStart = Feet.y; v.Sound.Play("rescue", .35f, 1.2f); v.Fx.Glitter(Feet + Vector3.up * 3, Fx.Gold, 10); } } else if (Gliding) { Gliding = false; if (Feet.y - v.FloorAt(Feet) > 2) { } }
                if (Gliding) { glideT += dt; Speed.y = Mathf.Lerp(Speed.y, G.Has(K.Kite) ? -1.25f : -1.9f, Ease.Towards(6, dt)); G.S.tally.longestGlide = Mathf.Max(G.S.tally.longestGlide, glideT); }
            }
            bool was = Ground_; float fall = Speed.y; var flags = Body.Move(Speed * dt); Ground_ = (flags & CollisionFlags.Below) != 0 && Speed.y <= 0; if ((flags & CollisionFlags.Above) != 0 && Speed.y > 0) Speed.y = 0;
            if (Ground_) { if (!was) Landed(fall); Speed.y = -3; hops = 0; airTop = Feet.y; } else { airTop = Mathf.Max(airTop, Feet.y); if (was && Speed.y < 0) Speed.y = 0; if ((flags & CollisionFlags.Sides) != 0 && can && wish.sqrMagnitude > .3f && Speed.y < 4.5f) TryMantle(wish.normalized); }
            float edge = Plan.Edge; var p = transform.position; float r = p.Flat().magnitude; if (r > edge) { var q = p.Flat() * (edge / r); Body.enabled = false; transform.position = new Vector3(q.x, Mathf.Max(p.y, Ground.At(q.x, q.z)), q.z); Body.enabled = true; } if (p.y < Ground.At(p.x, p.z) - 1.5f) { Body.enabled = false; transform.position = Ground.On(p.XZ(), .2f); Body.enabled = true; Speed.y = 0; }
            G.S.tally.highest = Mathf.Max(G.S.tally.highest, Feet.y);
            if (can) { Fists(dt); Tricks(dt); } else pendingSide = -1;
            // ---- turning
            var face = flat; if (sincePunch < .45f) face = v.Eye.Ahead; if (Gliding) face = flat; if (face.sqrMagnitude > .4f) Facing = Mathf.LerpAngle(Facing, Mathf.Atan2(face.x, face.z) * Mathf.Rad2Deg, Ease.Towards(sincePunch < .45f ? 22 : 13, dt)); transform.rotation = Quaternion.Euler(0, Facing, 0); Show(dt, top);
        }

        void Show(float dt, float top)
        {
            var local = Quaternion.Euler(0, -Facing, 0) * Speed.Flat() / Mathf.Max(1, top); Rig.Plump = 1 + .13f * G.Level(P.Stuffing) + (G.Has(P.GoldenMitts) ? .12f : 0); Rig.Golden = G.Has(P.GoldenMitts); Rig.Load = G.S.chips / (float)G.BasketRoom; Rig.Net = G.S.puffs / (float)G.NetRoom; Rig.Less = v.Eye.Less; Rig.Float = Gliding; Rig.Flop = Flopping; Rig.Throwing = throwT < .16f; float cold = Mathf.Clamp01(1 - Warmth / (G.WarmthMax * .28f)); Rig.Cold = Mathf.Lerp(Rig.Cold, cold, Ease.Towards(4, dt)); Rig.Frozen = Mathf.Lerp(Rig.Frozen, Frozen ? 1 : 0, Ease.Towards(Frozen ? 9 : 4, dt)); Rig.Heat = Warmth / G.WarmthMax; Rig.MittGlow = Mathf.Clamp01(Combo * .05f) * .35f;
            Rig.Tick(local, Speed.Flat().magnitude, top, Ground_ || climbing, Speed.y, Breath < G.BreathMax * .25f ? 1 : 0, Frozen ? 0 : dt); Rig.Skin(); if (dandelion != null) { bool fetch = Seed >= 0 && Seed < 2; if (dandelion.Go.activeSelf != (Gliding || fetch)) dandelion.Go.SetActive(Gliding || fetch); if (fetch) { float k = Ease.OutCubic(Seed), off = Ease.InCubic(Seed - 1); dandelion.T.localScale = Vector3.one * (1.15f * Mathf.Min(1, Seed * 4) * (1 - off * .7f)); dandelion.T.localPosition = new Vector3(.5f * off, 1.42f + 4.5f * (1 - k) + 5 * off, 0); dandelion.T.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 2.4f) * 5, Time.time * 40, Mathf.Sin(Time.time * 1.7f) * 7); } if (Gliding) { float k = Ease.OutBack(Mathf.Clamp01(glideT * 4)); dandelion.T.localPosition = Rig.Grip; dandelion.T.localScale = Vector3.one * k; dandelion.T.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 2) * 5 - 6, Time.time * 20, Mathf.Sin(Time.time * 1.3f) * 6); } }
            if (Ground_ && Speed.Flat().sqrMagnitude > 4) { stepWait -= dt * Speed.Flat().magnitude; if (stepWait < 0) { stepWait = 2.05f; Step(); } }
        }

        void Step()
        {
            var p = Feet; G.S.tally.steps++; float y = Ground.At(p.x, p.z); bool ice = p.y > y + .35f; string s = ice ? "step_ice" : v.Ground.PavedAt(p) && v.Ground.ThawAt(p) > .4f ? "step_stone" : v.Ground.BloomAt(p) > .35f ? "step_grass" : "step_snow"; v.Sound.Play(s, .28f, 1, .10f); if (s == "step_snow") v.Fx.Puff(p, Fx.SnowC, 2, .5f, .32f, .4f); else if (Sprinting) v.Fx.Puff(p, new Color(.8f, .7f, .6f, .6f), 1, .4f, .3f, .4f);
        }

        void Landed(float fall)
        {
            float from = airTop - Feet.y; Gliding = false; if (from > 3 || !v.OnStalk) HasDandelion = v.OnStalk; Rig.Land(-fall); if (Flopping) { Flop(from); return; } if (fall < -7) { v.Sound.Play("land", Mathf.Clamp01(-fall / 24) * .8f); v.Fx.Puff(Feet, Fx.SnowC, 6, 2, .5f, .5f); v.Eye.Jolt(Mathf.Clamp(-fall * .010f, 0, .3f)); } else v.Sound.Play("land", .22f);
        }

        // ---- climbing over edges -----------------------------------------------------------------------

        void TryMantle(Vector3 dir)
        {
            if (Physics.Raycast(Feet + Vector3.up * 1.95f, dir, 1.0f, On.Solid, QueryTriggerInteraction.Ignore)) return; if (!Physics.Raycast(Feet + dir * .85f + Vector3.up * 2.25f, Vector3.down, out var hit, 2.1f, On.Solid, QueryTriggerInteraction.Ignore) || hit.normal.y < .55f) return;
            float up = hit.point.y - Feet.y; if (up < .35f || up > 2.05f) return; if (Physics.CheckSphere(hit.point + Vector3.up * .75f, .34f, On.Solid, QueryTriggerInteraction.Ignore)) return; climbing = true; mantle = 0; mantleFrom = Feet; mantleTo = hit.point + Vector3.up * .06f; Rig.Hop(.5f); v.Sound.Play("jump", .3f, 1.2f);
        }
        void Climb(float dt) { mantle += dt / .19f; float k = Mathf.Clamp01(mantle); var p = Vector3.Lerp(mantleFrom, mantleTo, Ease.Smooth(.35f, 1, k)); p.y = Mathf.Lerp(mantleFrom.y, mantleTo.y, Ease.OutCubic(k * 1.25f)); Body.enabled = false; transform.position = p; Body.enabled = true; if (k >= 1) { climbing = false; Speed.y = 0; Ground_ = true; airTop = Feet.y; hops = 0; Rig.Land(5); } }

        // ---- punching ----------------------------------------------------------------------------------

        Vector3 AimDir() { var cam = v.Eye.T; var at = cam.position + cam.forward * (Vector3.Distance(cam.position, Chest) + 3.0f); return (at - Chest).normalized; }

        void Fists(float dt)
        {
            sincePunch += dt; jabWait -= dt; Combo = Mathf.Max(0, Combo - dt * (sincePunch > .6f ? 14 : 0)); if (pendingSide >= 0) { pendingT -= dt; if (pendingT <= 0) Land_(); }
            if (Controls.Punch && G.Has(P.BellyFlop) && !Ground_ && !Flopping && Controls.PunchDown && Feet.y - v.FloorAt(Feet) > 2.6f) { Flopping = true; Gliding = false; Speed = new Vector3(Speed.x * .3f, 5, Speed.z * .3f); flopFrom = Feet.y; v.Sound.Play("flop_fall", .5f); return; }
            if (Flopping || Gliding || !Controls.Punch || jabWait > 0 || pendingSide >= 0) return;
            bool tired = Breath <= .05f; float rate = G.PunchesPerSecond * (tired ? .45f : 1); float time = 1 / rate; jabWait = time; sincePunch = 0; side = 1 - side; if (!tired) { Breath = Mathf.Max(0, Breath - punchCost); sinceTired = 0; } Tired = tired ? 1 : 0;
            var dir = AimDir(); int b = Target(dir, out var point); var to = b >= 0 ? point : Chest + dir * 1.9f; var local = transform.InverseTransformPoint(to); var lv = Vector3.ClampMagnitude(local - new Vector3(0, .95f, 0), 2.35f) + new Vector3(0, .95f, 0); if (lv.z < .5f && b < 0) lv.z = 1.4f;
            Rig.Jab(side, lv, Mathf.Max(.15f, Mathf.Min(.34f, time * .98f)), G.PunchDamage > 12); v.Sound.Play("punch_whoosh", .25f, 1 + .02f * Combo); pendingSide = side; pendingT = Mathf.Max(.15f, Mathf.Min(.34f, time * .98f)) * .24f; G.S.tally.punches++; Punched?.Invoke();
        }

        /// <summary>What the next punch would hit.</summary>
        public int Target(Vector3 dir, out Vector3 point)
        {
            var from = Chest; int b = v.Ice.Aim(from, dir, 2.5f, .55f, out point); if (b >= 0) return b; var face = Quaternion.Euler(0, v.Eye.Yaw, 0) * Vector3.forward; b = v.Ice.Aim(from, face, 2.4f, .7f, out point); if (b >= 0) return b; b = v.Ice.Aim(from + Vector3.down * .5f, (face + Vector3.down * .5f).normalized, 2.2f, .6f, out point); if (b >= 0 || Controls.Now == Controls.Kind.Keys) return b; return v.Ice.Aim(from, transform.forward, 2.2f, 1.0f, out point);
        }

        void Land_()
        {
            pendingSide = -1; var dir = AimDir(); if (v.Punchable(Chest, dir)) { Combo++; v.Stop(.03f); return; } int b = Target(dir, out var at); if (b < 0) return;
            Combo = Mathf.Min(Combo + 1, 40); float dmg = G.PunchDamage; int kind = v.Ice.Kind[b]; var back = (Chest - at).normalized; float power = Mathf.Clamp01(Mathf.Log(dmg + 1, 2) / 6.5f); int jumps = G.CrackleJumps; var blockAt = v.Ice.At[b];
            v.Fx.Smack(at, back, kind, power); v.Look.Flare(at + back * .4f, 4 + power * 4, new Color(1, .55f, .2f), 1.5f + power * 2, .22f); v.Eye.Jolt(.10f + power * .14f, -back * .10f); v.Eye.Punch(1.0f + power * 1.6f); Rig.Recoil(.6f + power * .5f);
            float hurt = v.Ice.Hp[b]; bool broke = v.Ice.Hit(b, dmg, Chest, Cause.Punch); v.Stop(broke ? .045f + power * .03f : .028f); if (!broke) v.Sound.Play("ice_hit", .75f, Mathf.Lerp(1.12f, .86f, kind / 3f) * (1 + .012f * Mathf.Min(12, Combo)), .05f); Struck?.Invoke(b); lastBlock = b;
            if (jumps > 0) { v.Ice.Crackle(b, jumps, G.CrackleDamage, Cause.Crack); v.Sound.Play("crack", .35f); } if (G.Has(P.HeatWave)) Wave(at, dir, dmg); v.Nudge(at, dir, dmg);
        }

        void Wave(Vector3 at, Vector3 dir, float dmg) { v.Sound.Play("heatwave", .5f); for (int k = 1; k <= 6; k++) { var p = at + dir * (k * 1.5f); foreach (int i in v.Ice.Near(p, 1.5f + k * .16f)) v.Ice.HitLater(i, dmg * .65f, at, Cause.Wave, k * .045f); } v.Fx.Streaks(at, Fx.Ember, 18, 5, .4f, dir * 20); v.Fx.Shell(at + dir * 2.4f, 3.2f, new Color(1.8f, .7f, .2f, .5f), .35f); }

        // ---- tricks ------------------------------------------------------------------------------------

        void Timers(float dt)
        {
            FlashLeft = Mathf.Max(0, FlashLeft - dt); FireLeft = Mathf.Max(0, FireLeft - dt); HomeLeft = Mathf.Max(0, HomeLeft - dt); TootLeft = Mathf.Max(0, TootLeft - dt); throwT += dt; sinceTired += dt; float back = G.BreathBack; if (sinceTired > .42f) Breath = Mathf.Min(G.BreathMax, Breath + back * dt * Mathf.Lerp(.7f, 1.5f, Mathf.Clamp01(sinceTired - .4f)) * (sincePunch < .5f ? .5f : 1));
        }

        void Tricks(float dt)
        {
            if (Controls.Down(Act.Toot) && TootLeft <= 0) Toot(); if (Controls.Down(Act.Flash) && G.Has(P.FlashBoil)) Flash(); if (Controls.Down(Act.Fire) && G.Has(P.Backdraft)) Fire(); if (Controls.Down(Act.Home) && G.Has(K.SnowGlobe)) GoHome();
        }

        public void Toot()
        {
            TootLeft = 1.1f; Rig.Toot(); bool big = G.Has(P.BigToot); v.Sound.Play(big ? "toot_big" : "toot", .8f); var at = Rig.Chimney; v.Fx.SteamAt(at + Vector3.up * .3f, 8, .6f, Vector3.up * 2.6f); v.Fx.Shell(Chest, G.TootRange, new Color(1.0f, .85f, .5f, .55f), 1.5f, 3.4f, .5f); v.Fx.Ring(Feet, G.TootRange * .6f, new Color(1.2f, .9f, .4f, .5f), 1.2f); G.S.tally.toots++; v.Tooted(); Tooted?.Invoke();
        }

        void Flash()
        {
            int n = Mathf.Min(G.S.chips / Game.ChipsPerPuff, G.NetRoom - G.S.puffs); if (FlashLeft > 0 || n <= 0) { v.Nope(G.S.chips < Game.ChipsPerPuff ? "Flash Boil needs 10 chips." : n <= 0 ? "Your net is full of puffs." : null); return; } FlashLeft = G.FlashWait; G.S.chips -= n * Game.ChipsPerPuff; G.TakePuffs(n); Rig.Puff(); v.Sound.Play("flash_boil", .8f); v.Fx.SteamAt(Rig.Belly, 14, .8f, transform.forward * 2 + Vector3.up); v.Fx.Shell(Chest, 2.4f, new Color(1.4f, 1.2f, .9f, .7f), .4f); v.Look.Flare(Chest, 7, new Color(1, .6f, .25f), 2.5f); v.UI.Pop("puff", n); G.Touch(); Boiled?.Invoke();
        }

        void Fire()
        {
            if (FireLeft > 0) { v.Nope(null); return; } FireLeft = G.BackdraftWait; throwT = 0; Rig.Puff(); v.Sound.Play("throw", .7f); var dir = AimDir(); v.Shots.Throw(Chest + transform.forward * .7f + Vector3.up * .3f, dir * 23 + Vector3.up * 3.2f + Speed.Flat() * .4f); Speed -= transform.forward * 2; Fired?.Invoke();
        }

        public void GoHome() { if (HomeLeft > 0) { v.Nope($"The Snow Globe is ready again in {Mathf.CeilToInt(HomeLeft)} s."); return; } HomeLeft = Game.HomeWait; v.Fx.Glitter(Chest, Fx.Frost, 40, 5); v.Sound.Play("rescue", .6f); v.UI.Blink(.5f, () => { Put(v.HomeSpot, 0); v.Eye.Snap(Chest, 0); v.Fx.Glitter(Chest, Fx.Gold, 30, 4); }); }

        void SteamHop()
        {
            Speed.y = G.HopPower; airTop = Mathf.Max(airTop, Feet.y); Rig.Hop(1.4f); Rig.Puff(); v.Sound.Play("steam_hop", .7f); v.Fx.SteamAt(Feet, 9, .75f, Vector3.down * 3.5f); v.Fx.Ring(Feet, 2.2f, new Color(1.3f, 1, .6f, .8f), .35f); v.Look.Flare(Feet, 5, new Color(1, .6f, .25f), 1.8f, .3f); v.Ice.Blast(Feet, 1.7f, G.PunchDamage * .6f, Cause.Wave, .05f); Jumped?.Invoke();
        }

        void Flop(float fall)
        {
            Flopping = false; float r = Mathf.Clamp(2.4f + fall * .36f, 2.6f, 13), d = G.BlastDamage * (.45f + fall * .09f); v.Ice.Blast(Feet, r, d, Cause.Flop, .26f, .3f); v.Sound.Play("flop_boom", Mathf.Clamp(.5f + fall * .03f, .5f, 1)); v.Eye.Jolt(Mathf.Clamp(.4f + fall * .03f, .4f, 1)); v.Stop(.09f); v.Fx.Ring(Feet, r * 1.35f, new Color(2.2f, .9f, .25f, 1), .6f); v.Fx.Shell(Feet, r, new Color(2f, .8f, .2f, .8f), .45f); v.Fx.Puff(Feet, Fx.SnowC, 22, 5, 1.3f, 1.0f, Vector3.up); v.Fx.Embers(Feet, 30, 7); v.Look.Flare(Feet + Vector3.up, r * 1.6f, new Color(1, .5f, .15f), 4, .6f); Speed = Vector3.up * 5; Ground_ = false; airTop = Feet.y; G.S.tally.flops++; v.Flopped(Feet, r); Flopped?.Invoke();
        }

        // ---- warmth ------------------------------------------------------------------------------------

        void Warm(float dt)
        {
            if (Frozen) { frozenT += dt; return; } bool home = InHome && Feet.y < 70; if (home != Home) { Home = home; if (home && Warmth < G.WarmthMax * .9f) { v.Sound.Play("recharge", .55f); v.Fx.Ring(Feet, 2.4f, new Color(1.6f, .9f, .3f, .9f), .5f); } }
            if (Home || v.OnStalk) Warmth = Mathf.Min(G.WarmthMax, Warmth + dt * Mathf.Max(22, G.WarmthMax * .55f)); else { float warm = v.WarmthAt(Feet); Warmth = Mathf.Min(G.WarmthMax, Warmth + (warm > 0 ? warm * 30 : Busy ? 0 : -v.ColdNow) * dt); }
            G.S.warmth = Warmth; if (Ground_ && Feet.y < Ground.At(Feet.x, Feet.z) + .4f) v.Ground.Warm(Feet, 1.35f, dt * 4.5f);
            if (Warmth < G.WarmthMax * .25f && !Home) { shiverWait -= dt; if (shiverWait < 0) { shiverWait = Mathf.Lerp(1.1f, 2.6f, Warmth / (G.WarmthMax * .25f)); v.Sound.Play("shiver", .45f); } }
            Chill = Warmth > 0 || Busy ? Mathf.Max(0, Chill - dt * 2) : Chill + dt / 4.5f; if (Chill >= 1) { Chill = 0; Frozen = true; frozenT = 0; Speed = Vector3.zero; Gliding = Flopping = climbing = false; G.S.tally.frozen++; v.Sound.Play("freeze", .9f); v.Fx.Puff(Chest, Fx.SnowC, 14, 2, .8f, 1); v.Fx.Dots(Chest, Fx.Frost, 30, 4, .2f, .8f); v.Eye.Jolt(.4f); Froze?.Invoke(true); v.Froze(); }
        }
        public void Thaw() { Frozen = false; Chill = 0; Warmth = G.WarmthMax; Breath = G.BreathMax; Froze?.Invoke(false); }

        void OnControllerColliderHit(ControllerColliderHit h) { }
    }
}
