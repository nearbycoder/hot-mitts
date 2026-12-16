using System;
using System.Collections.Generic;
using System.Globalization;

namespace HotMitts
{
    /// <summary>What a patch changes, in numbers: how it is now, and how it would be with one more level.</summary>
    public static class QuiltSums
    {
        public struct Line { public string What, Now, Next; }
        static readonly Dictionary<P, (string what, Func<Game, string> say)[]> rows = new Dictionary<P, (string, Func<Game, string>)[]>();
        static string N(float x, string unit = "") => (x >= 100 ? Math.Round(x) : Math.Round(x, x >= 20 ? 0 : 1)).ToString("#,0.#", CultureInfo.InvariantCulture) + unit;
        static void Add(P p, params (string, Func<Game, string>)[] r) => rows[p] = r;

        static QuiltSums()
        {
            Add(P.Stuffing, ("Punch", g => N(g.PunchDamage))); Add(P.Breath, ("Breath", g => N(g.BreathMax)), ("Back each second", g => N(g.BreathBack))); Add(P.Coal, ("Stays warm", g => N(g.WarmthMax, " s"))); Add(P.Basket, ("Chips", g => N(g.BasketRoom))); Add(P.Net, ("Puffs", g => N(g.NetRoom)));
            Add(P.Updraft, ("Reach", g => N(g.PickRadius, " m"))); Add(P.Crackle, ("Cracks jump to", g => N(g.CrackleJumps) + (g.CrackleJumps == 1 ? " block" : " blocks"))); Add(P.Quick, ("Punches each second", g => N(g.PunchesPerSecond))); Add(P.Boots, ("Run", g => N(g.RunSpeed, " m/s")));
            Add(P.FlashBoil, ("Ready every", g => g.Has(P.FlashBoil) ? N(g.FlashWait, " s") : "never")); Add(P.FlashCool, ("Ready every", g => N(g.FlashWait, " s"))); Add(P.SteamHop, ("Hops in the air", g => N(g.Hops)), ("Lift", g => g.Has(P.SteamHop) ? N(g.HopPower) : "0")); Add(P.HopCool, ("Hops in the air", g => N(g.Hops))); Add(P.BigToot, ("Carries", g => N(g.TootRange, " m")), ("Marks stay", g => N(g.TootSeconds, " s")));
            Add(P.Backdraft, ("Ready every", g => g.Has(P.Backdraft) ? N(g.BackdraftWait, " s") : "never"), ("Blast", g => g.Has(P.Backdraft) ? N(g.BlastDamage) : "0")); Add(P.BackCool, ("Ready every", g => N(g.BackdraftWait, " s"))); Add(P.PocketSun, ("Blast", g => g.Has(P.PocketSun) ? N(g.SunRadius, " m") : N(g.BackdraftRadius, " m"))); Add(P.SecondHelping, ("Blast", g => N(g.SunRadius, " m"))); Add(P.Popcorn, ("Kernels", g => g.Has(P.Popcorn) ? "3" : "0")); Add(P.BellyFlop, ("Crater", g => g.Has(P.BellyFlop) ? "big" : "none")); Add(P.HeatWave, ("Punch goes", g => g.Has(P.HeatWave) ? "right through" : "one block"));
            Add(P.Toastie, ("Toasties", g => N(g.Toasties))); Add(P.Browning, ("Toast hits", g => N(g.ToastDamage))); Add(P.Crumbs, ("Crumbs crack", g => N(g.ToastJumps) + (g.ToastJumps == 1 ? " block" : " blocks"))); Add(P.Cuppa, ("Cuppas", g => N(g.Cuppas))); Add(P.Saucers, ("Each carries", g => N(g.CuppaRoom, " chips"))); Add(P.Moka, ("Mokas", g => N(g.Mokas))); Add(P.Espresso, ("One brew", g => N(g.MokaSeconds, " s"))); Add(P.Picnic, ("Picnics", g => N(g.Picnics))); Add(P.SecondLid, ("Each carries", g => N(g.PicnicRoom, " puffs")));
            Add(P.Marching, ("Walk", g => N(g.HelperSpeed, " m/s"))); Add(P.Thermos, ("Awake for", g => g.HelpersNap ? N(g.HelperSeconds, " s") : "ever")); Add(P.Homeward, ("With a full load", g => g.Has(P.Homeward) ? "pop home" : "walk home"));
            Add(P.BigKettle, ("One batch", g => N(g.BatchChips, " chips")), ("Boils in", g => N(g.BoilSeconds, " s"))); Add(P.Whistling, ("Boils in", g => N(g.BoilSeconds, " s"))); Add(P.Bellows, ("Reach", g => g.Has(P.Bellows) ? N(g.BellowsReach, " m") : "0 m"), ("Ready every", g => g.Has(P.Bellows) ? N(g.BellowsWait, " s") : "never")); Add(P.BellowsPull, ("Reach", g => N(g.BellowsReach, " m"))); Add(P.BellowsCool, ("Ready every", g => N(g.BellowsWait, " s"))); Add(P.BellowsAuto, ("Who rings", g => g.Has(P.BellowsAuto) ? "nobody" : "you")); Add(P.Clockwork, ("Who knocks", g => g.Has(P.Clockwork) ? "nobody" : "you"));
            Add(P.EndlessSummer, ("Boiled puffs", g => g.Has(P.EndlessSummer) ? "fly home" : "fall down")); Add(P.NeverNap, ("Awake for", g => g.HelpersNap ? N(g.HelperSeconds, " s") : "ever")); Add(P.Hurricane, ("Ready every", g => N(g.BellowsWait, " s")), ("Reach", g => N(g.BellowsReach, " m"))); Add(P.GoldenMitts, ("Punch", g => N(g.PunchDamage)));
        }

        /// <summary>Fills the list. Next is null when the patch is finished. The unit is only said once. The level is only raised while the sums are done; nobody else hears of it.</summary>
        public static void Fill(Game g, P p, List<Line> to)
        {
            to.Clear(); var have = g.S.patches; int i = (int)p, had = have[i]; bool more = had < Patches.Get(p).Levels; var r = rows[p]; foreach (var (what, say) in r) to.Add(new Line { What = what, Now = say(g) });
            if (!more) return; have[i] = had + 1; for (int k = 0; k < r.Length; k++) { var l = to[k]; l.Next = r[k].say(g); int gap = l.Next.IndexOf(' '); if (gap > 0 && char.IsDigit(l.Next[0]) && l.Now != l.Next && l.Now.EndsWith(l.Next.Substring(gap), StringComparison.Ordinal)) l.Now = l.Now.Substring(0, l.Now.Length - l.Next.Length + gap); to[k] = l; } have[i] = had; for (int k = to.Count - 1; k >= 0 && to.Count > 1; k--) if (to[k].Now == to[k].Next) to.RemoveAt(k);
        }
    }
}
