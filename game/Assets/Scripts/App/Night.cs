using System;
using UnityEngine;

namespace HotMitts
{
    /// <summary>The Long Night: the hearth wants fuel again and again, and only the first freeze is forgiven.</summary>
    public class Night : MonoBehaviour
    {
        /// <summary>0 day, 1 the darkest hour. Read by Look.</summary>
        public float Dark;
        /// <summary>For the display: is this mode on, "Night 3", seconds until this night is over, how long it is in all, and what the hearth wants for it. Fed: this one is paid, and Wants and Need already tell the next.</summary>
        public bool On; public string Title = ""; public float Left, Length = 1; public Coin Wants; public int Need; public bool Fed;

        // What the hearth asks for. A steady player earns about 3, 7, 11, 13, 30, 45, 38, 110, 90, 300, 440 sunseeds in these nights if they keep
        // sewing, so the seeds are some 35 to 45 % of the time. Nights that want buttons or spools let the seeds go into the quilt.
        // The valley holds 16 spools and the quilt needs 14: the two that are asked for here are always there.
        static readonly (Coin coin, int n, float minutes)[] Hunger =
        {
            (Coin.Seed, 3, 10), (Coin.Seed, 5, 8), (Coin.Seed, 8, 8), (Coin.Button, 3, 8), (Coin.Seed, 14, 8), (Coin.Seed, 22, 8),
            (Coin.Button, 5, 8), (Coin.Seed, 45, 8), (Coin.Spool, 1, 8), (Coin.Seed, 100, 8), (Coin.Spool, 1, 8), (Coin.Seed, 160, 8),
        };
        public static int Nights => Hunger.Length; const int Gift = 3;

        Valley v; Save S => v.G.S; bool over, awake; float bell, glow, musicWait; int fire;

        public void Build(Valley valley)
        {
            v = valley; On = S.mode == Mode.LongNight && !S.finished; if (!On) return; fire = v.Loose.Goals.Count; var at = Ground.On(Vector2.zero, 1.5f); v.Loose.Goals.Add(new Loose.Goal { Where = () => at, Take = (w, n, k) => { v.Fx.Embers(at, 7, 5); v.Sound.At("seed_drop", at, .4f, .7f); glow = Mathf.Min(1, glow + .2f); }, Speed = 13 }); v.Things.Add(new Fuel(v, this));
            if (S.seconds <= 0) S.seeds = Gift; float next = Wait(S.night); awake = S.nightLeft > 0; Left = awake ? (float)S.nightLeft : next; Fed = S.night > 0 && Left > next; if (Fed) Left -= next; Name(); Shade(0, true);
        }

        /// <summary>Starts tonight over, with so many seconds left. For testing.</summary>
        public void Jump(float left) { awake = true; Fed = false; Name(); Left = left; Shade(0, true); }

        static float Wait(int night) => Hunger[Mathf.Min(night, Nights - 1)].minutes * 60;
        int Now => Fed ? S.night - 1 : S.night;
        void Name() { Length = Wait(Now); Title = "Night " + Mathf.Min(Now + 1, Nights); var h = Hunger[Mathf.Min(S.night, Nights - 1)]; Wants = h.coin; Need = h.n; }
        /// <summary>"12 sunseeds".</summary>
        public static string Words(Coin c, int n) => n + (c == Coin.Seed ? " sunseed" : c == Coin.Button ? " button" : " spool") + (n == 1 ? "" : "s");
        /// <summary>Is there enough in the purse for tonight?</summary>
        public bool Enough => v.G.Purse(Wants) >= Need;
        /// <summary>Would there still be enough for tonight after paying so much for something else?</summary>
        public bool Spares(Coin c, int price) => !On || Fed || c != Wants || v.G.Purse(c) - price >= Need;

        public void Tick(float dt)
        {
            if (!On) return; if (S.finished) { On = false; Dark = 0; v.Village.HearthPower = 1; return; } if (over) return;
            // all nights are paid, but somebody left before the morning was over: it comes again
            if (S.night >= Nights) { over = true; v.Guide.Finale.Wake(false); return; }
            // the first night only starts when Coalby leaves the fire
            if (!awake) { if (v.Hero.Home || v.Guide.Acting) { Shade(dt, false); return; } awake = true; v.UI.Banner("The Long Night", "Keep the hearth burning for " + Nights + " nights"); if (S.tally.frozen == 0) v.Guide.Later(1, "You have one spare dandelion. Freeze twice, and winter has won."); }
            // time runs on behind the quilt and the puzzles, but the last minute waits until somebody looks
            if (v.Guide.Acting) return; { float before = Left; Left -= dt; if (v.UI.Busy && !Fed) Left = Mathf.Max(Left, Mathf.Min(before, 60.5f)); Hours(before); if (over) return; } S.nightLeft = Left + (Fed ? Wait(S.night) : 0); Shade(dt, false);
        }

        bool Passed(float before, float mark) => before > mark && Left <= mark;
        void Hours(float before)
        {
            float evening = Length * .5f; if (Passed(before, evening) && !Fed) v.UI.Say(Enough ? $"Evening. The hearth would like its {Words(Wants, Need)}." : $"Evening. The hearth still needs {Words(Wants, Need)}.", 4);
            if (!Fed) { if (Passed(before, 60)) { Toll(1); v.UI.Banner("The hearth burns low", $"One minute. It wants {Words(Wants, Need)}"); } if (Passed(before, 30)) Toll(.9f); if (Passed(before, 15)) Toll(.8f); if (Left < 10 && Mathf.FloorToInt(Left) != Mathf.FloorToInt(before)) v.Sound.Play("tick", .7f, Left < 5 ? 1.15f : 1); }
            if (Left > 0) return; if (!Fed) { over = true; v.Guide.Finale.Lost(false); return; }
            Fed = false; Name(); Left = Length; v.UI.Banner(Title, $"The hearth wants {Words(Wants, Need)} before morning"); v.Sound.Play("bird", .5f);
        }
        void Toll(float pitch) { v.Sound.Play("bell_night", .75f, pitch); bell = 1; }

        /// <summary>A pale morning, a short day, a long evening, and the dark just before the next feeding. A well-fed hearth keeps the worst of it away.</summary>
        void Shade(float dt, bool now)
        {
            float k = 1 - Left / Length, morning = Now > 0 ? .62f * (1 - Ease.Smooth(0, .16f, k)) : 0, late = .58f * Ease.Smooth(.40f, .74f, k) + (Fed ? .14f : .42f) * Ease.Smooth(.80f, .985f, k), want = Mathf.Max(morning, late); Dark = now ? want : Mathf.Lerp(Dark, want, Ease.Towards(.7f, dt));
            glow = Mathf.Max(0, glow - dt * .45f); bell = Mathf.Max(0, bell - dt * .5f); float low = Fed ? 1 : Mathf.Lerp(.16f, 1, Ease.Smooth(0, 62, Left)); v.Village.HearthPower = Mathf.Lerp(v.Village.HearthPower, low + glow * .8f, now ? 1 : Ease.Towards(4, dt)); v.Look.Frost = Mathf.Max(v.Look.Frost, bell * .22f);
            if (now || (musicWait -= dt) > 0 || v.UI.Table.Open) return; musicWait = .8f; float danger = Mathf.Max(Fed ? 0 : 1 - Ease.Smooth(20, 110, Left), v.Hero.Home ? 0 : 1 - Ease.Smooth(.12f, .34f, v.Hero.Warmth / v.G.WarmthMax)); v.Music.Set("night", v.ThawShown, danger);
        }

        /// <summary>Feeds the hearth for tonight. At most one night can be paid before it starts.</summary>
        public void Feed()
        {
            if (Fed || over) return; if (!Enough) { v.Nope($"The hearth wants {Words(Wants, Need)}. You have {v.G.Purse(Wants)}."); return; }
            if (Wants == Coin.Seed) S.seeds -= Need; else if (Wants == Coin.Button) S.buttons -= Need; else S.spools -= Need; var what = Wants == Coin.Seed ? Bit.Seed : Wants == Coin.Button ? Bit.Button : Bit.Spool; int shown = Mathf.Clamp(Need, 1, 14); for (int i = 0; i < shown; i++) v.Loose.Throw(what, v.Hero.Chest + Vector3.up * .5f, UnityEngine.Random.insideUnitSphere * 2 + Vector3.up * UnityEngine.Random.Range(4f, 7f), 0, 0, .1f + i * .05f, fire);
            v.Hero.Rig.Puff(); v.Sound.Play("backdraft", .55f, .8f); v.Sound.Play("good", .7f); var at = Ground.On(Vector2.zero, 1); v.Look.Flare(at + Vector3.up * 2, 30, new Color(1, .55f, .2f), 3, 1.6f); v.Fx.Ring(at, v.HomeRadius, new Color(2, 1.1f, .4f, .9f), 1.2f); v.Fx.Embers(at + Vector3.up, 30, 7);
            string title = Title + " is paid for"; S.night++; Fed = true; float left = Left; Name(); Left = left; v.G.Touch();
            if (S.night >= Nights) { over = true; v.Guide.Finale.Wake(false); return; } S.nightLeft = Left + Wait(S.night); v.UI.Banner(title, $"Next it wants {Words(Wants, Need)}"); v.Keep();
        }

        /// <summary>The next freeze ends this game, or has just ended it.</summary>
        public bool Deadly => On && S.tally.frozen > 1;
        /// <summary>Coalby froze. True if this mode takes over from here (the game is lost).</summary>
        public bool OnFreeze() { if (!On || over) return false; if (!Deadly) { v.Guide.Later(5, "That was your one spare dandelion."); return false; } over = true; v.Guide.Finale.Lost(true); return true; }
    }

    /// <summary>The fire itself: takes what it is owed.</summary>
    public class Fuel : Thing
    {
        readonly Night night; string text; int shown = -1; public Fuel(Valley v, Night n) { V = v; night = n; At = Ground.On(Vector2.zero); Reach = 6.2f; }
        public override string Ask() { if (!night.On || night.Fed) return null; int k = night.Need * 4 + (int)night.Wants; if (k != shown) { shown = k; text = "Feed the hearth " + Night.Words(night.Wants, night.Need); } return text; }
        public override void Use() => night.Feed();
    }
}
