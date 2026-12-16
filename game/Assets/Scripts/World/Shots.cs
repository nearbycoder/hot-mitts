using System.Collections.Generic;
using UnityEngine;

namespace HotMitts
{
    /// <summary>Fireballs, pocket suns and popcorn.</summary>
    public class Shots : MonoBehaviour
    {
        Valley v; class Ball { public Vector3 At, V; public Transform Glow; public float Age; public bool Kernel; } readonly List<Ball> balls = new List<Ball>();
        class Star { public Vector3 At; public float Age, Life, R, Tick; public Transform Glow, Skin; public int Chips, Eaten; public bool Kernel; } readonly List<Star> stars = new List<Star>();
        public void Build(Valley valley) => v = valley;

        public void Throw(Vector3 at, Vector3 speed, bool kernel = false) { var g = v.Fx.Keep(1, at, kernel ? .22f : .38f, kernel ? .22f : .38f, new Color(2.4f, .75f, .15f, 1), new Color(3.2f, 2.2f, .9f, 1)); balls.Add(new Ball { At = at, V = speed, Glow = g, Kernel = kernel }); }
        /// <summary>The chips inside the pocket suns, for the save.</summary>
        public int Chips { get { int n = 0; foreach (var s in stars) n += s.Chips; return n; } }
        public float WarmthAt(Vector3 p) { foreach (var s in stars) if ((s.At - p).magnitude < s.R * 2) return 1; return 0; }

        public void Tick(float dt)
        {
            for (int i = balls.Count - 1; i >= 0; i--)
            {
                var b = balls[i]; b.Age += dt; b.V.y -= 12 * dt; var to = b.At + b.V * dt; bool hit = b.Age > 5 || to.y < Ground.At(to.x, to.z) + .2f; int near = b.Age > .05f ? v.Ice.Aim(b.At, (to - b.At).normalized, (to - b.At).magnitude + .2f, .25f, out _) : -1; if (near >= 0 || Physics.Linecast(b.At, to, On.Things, QueryTriggerInteraction.Ignore)) hit = true;
                b.At = to; b.Glow.position = to; v.Fx.Dots(to, Fx.Ember, 2, .8f, .22f, .4f); if (Random.value < .4f) v.Fx.SteamAt(to, 1, .35f, Vector3.up * .4f); if (!hit) continue; v.Fx.Done(b.Glow); balls.RemoveAt(i);
                if (b.Kernel) Pop(to, 3.4f, .5f); else if (v.G.Has(P.PocketSun)) Rise(to, v.G.SunRadius, false); else Burst(to, v.G.BackdraftRadius, 1);
            }
            for (int i = stars.Count - 1; i >= 0; i--) if (Shine(stars[i], dt)) { v.Fx.Done(stars[i].Glow); v.Fx.Done(stars[i].Skin); stars.RemoveAt(i); }
            v.Sound.Loop("sun_loop", stars.Count > 0 ? .55f : 0);
        }

        void Burst(Vector3 p, float r, float k)
        {
            int n = v.Ice.Blast(p, r, v.G.BlastDamage * k, Cause.Fireball); v.Sound.At("backdraft", p, 1, 1, 90); float near = Mathf.Clamp01(1 - (p - v.Hero.Feet).magnitude / 40); v.Eye.Jolt(.55f * near); v.Stop(.05f * near); v.Fx.Shell(p, r * 1.15f, new Color(2.4f, .8f, .2f, 1), .4f); v.Fx.Ring(p, r * 1.5f, new Color(2, .9f, .3f, .9f), .5f); v.Fx.Embers(p, 34, 8); v.Fx.Puff(p, new Color(.75f, .55f, .5f, .8f), 10, 3, 1.4f, .9f, Vector3.up * 2); v.Fx.Bang(p, 5.5f, .22f, false, 1.5f); v.Look.Flare(p + Vector3.up, r * 2.6f, new Color(1, .5f, .15f), 5, .55f); v.G.S.tally.bestBlast = Mathf.Max(v.G.S.tally.bestBlast, n);
        }

        void Pop(Vector3 p, float r, float k) { v.Ice.Blast(p, r, v.G.BlastDamage * k, Cause.Fireball); v.Sound.At("popcorn", p, .8f, 1, 80); v.Fx.Puff(p, new Color(1.1f, 1.0f, .8f, 1), 8, 3, .8f, .6f); v.Fx.Shell(p, r, new Color(2, 1.4f, .6f, .9f), .3f); v.Fx.Embers(p, 12, 6); }

        void Rise(Vector3 p, float r, bool kernel)
        {
            p.y = Mathf.Max(p.y, Ground.At(p.x, p.z) + 1.2f); var s = new Star { At = p, R = r, Life = 2.5f, Kernel = kernel }; s.Glow = v.Fx.Keep(1, p, .3f, .3f, new Color(2.2f, .62f, .08f, 1), new Color(2.4f, 1.15f, .62f, 1)); s.Skin = v.Fx.Keep(0, p, .3f, .3f, new Color(1.9f, .74f, .2f, 1), new Color(1.6f, 1.1f, .6f, 1), 1.6f); stars.Add(s); v.Sound.At("backdraft", p, .8f, .8f, 90); v.Eye.Jolt(.4f); v.Fx.Star(p, Fx.Gold, 7, .25f);
        }

        /// <summary>A block that broke inside a pocket sun: boiled on the spot.</summary>
        public void Swallow(Vector3 p, int worth, int kind) { Star best = null; float d = 1e9f; foreach (var s in stars) { float q = (s.At - p).sqrMagnitude; if (q < d) { d = q; best = s; } } if (best == null) { v.Loose.Shatter(p, 1, worth, kind, Vector3.up, 2); return; } best.Chips += worth; best.Eaten++; v.Fx.SteamAt(p, 1, .7f, (best.At - p) * 1.2f); }

        bool Shine(Star s, float dt)
        {
            s.Age += dt; float k = s.Age / s.Life, grow = Ease.OutBack(Mathf.Clamp01(k * 2.6f)), end = Mathf.Clamp01((k - .88f) / .12f); float core = s.R * .24f * grow * (1 - end * .7f) * (1 + .06f * Mathf.Sin(s.Age * 23)); s.Glow.localScale = Vector3.one * core; s.Skin.localScale = Vector3.one * (s.R * Mathf.Lerp(.5f, 1, grow) * (1 - end)); s.Tick -= dt; v.Look.Flare(s.At + Vector3.up, s.R * 2.4f, new Color(1, .55f, .18f), 3.2f, .12f);
            if (s.Tick <= 0) { s.Tick = .16f; float reach = s.R * Mathf.Lerp(.35f, 1, Mathf.Clamp01(k * 1.35f)); foreach (int i in v.Ice.Near(s.At, reach)) v.Ice.HitLater(i, v.G.BlastDamage * .62f, i % 2 == 0 ? s.At : s.At + Vector3.up, Cause.Sun, (i & 7) * .018f); s.Chips += v.Loose.Eat(Bit.Chip, s.At, s.R * 1.35f, 100000, (p, n) => v.Fx.SteamAt(p, 1, .5f, (s.At - p) * 1.5f)); float far = (s.At - v.Hero.Feet).magnitude; v.Eye.Jolt(.10f * Mathf.Clamp01(1 - far / 40)); for (int n = 0; n < 4; n++) { var o = Random.onUnitSphere * s.R; v.Fx.Dots(s.At + o, Fx.Gold, 1, .2f, .28f, .4f, -o * 2.2f); } }
            if (k < 1) return false; int puffs = s.Chips / Game.ChipsPerPuff; v.G.S.tally.bestBlast = Mathf.Max(v.G.S.tally.bestBlast, s.Eaten); v.Sound.At("sun_burst", s.At, 1, 1, 100); v.Fx.Shell(s.At, s.R * 1.6f, new Color(2.6f, 1.2f, .35f, 1), .5f); v.Fx.Ring(s.At, s.R * 2, new Color(2, 1.1f, .4f, 1), .6f); v.Fx.SteamAt(s.At, 20, 1.5f, Vector3.up * 2); v.Fx.Embers(s.At, 30, 9); v.Eye.Jolt(.5f); bool home = v.G.Has(P.EndlessSummer);
            int rest = s.Chips % Game.ChipsPerPuff; if (rest > 0) v.Loose.Shatter(s.At, 1, rest, 0, Vector3.up * 2, Mathf.Min(3, rest)); int shown = Mathf.Min(14, puffs); for (int n = 0; n < shown; n++) { var o = Random.insideUnitSphere; v.Loose.Throw(Bit.Puff, s.At + o, new Vector3(o.x * 6, Random.Range(6f, 11f), o.z * 6), puffs / shown + (n < puffs % shown ? 1 : 0), 0, home ? .5f + n * .04f : .6f, home ? v.PlanterGoal : -1); }
            if (v.G.Has(P.Popcorn) && !s.Kernel) for (int n = 0; n < 3; n++) { float a = n * 2.094f + Random.value; Throw(s.At + Vector3.up * .5f, new Vector3(Mathf.Cos(a) * 9, 8, Mathf.Sin(a) * 9), true); } return true;
        }
    }
}
