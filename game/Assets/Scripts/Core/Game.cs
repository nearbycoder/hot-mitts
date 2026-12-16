using System;

namespace HotMitts
{
    /// <summary>The rules: what is owned, what it costs, and the numbers that follow from it. Knows nothing about Unity, so tools/sim can play it too.</summary>
    public class Game
    {
        public readonly Save S;
        public event Action Changed; public event Action<P> Sewn; public event Action<int> Grown; public event Action<K> Found;

        public Game(Save save) { S = save; if (S.patches.Length < (int)P.Count) Array.Resize(ref S.patches, (int)P.Count); Count(); }

        public void Touch() => Changed?.Invoke();

        // ---- patches ---------------------------------------------------------------------------

        public int Level(P p) => S.patches[(int)p];
        public bool Has(P p) => S.patches[(int)p] > 0;
        public bool Has(K k) => S.keepsakes[(int)k];
        /// <summary>How many patch levels are sewn on.</summary>
        public int Owned { get; private set; }
        void Count() { Owned = 0; foreach (int n in S.patches) Owned += n; }

        public int Purse(Coin c) => c == Coin.Seed ? S.seeds : c == Coin.Button ? S.buttons : S.spools;

        public enum Can { Yes, Poor, Full, Small, Locked }

        /// <summary>Can the next level of this patch be sewn on?</summary>
        public Can Ask(P id)
        {
            var p = Patches.Get(id); int n = Level(id);
            if (n >= p.Levels) return Can.Full;
            if (p.After is P a && !Has(a)) return Can.Locked;
            if (S.size < p.Size[n]) return Can.Small;
            return Purse(p.Coin) >= p.Price[n] ? Can.Yes : Can.Poor;
        }

        public bool Visible(P id) => S.size >= Patches.Get(id).Size[0];

        public bool Sew(P id)
        {
            if (Ask(id) != Can.Yes) return false;
            var p = Patches.Get(id); int price = p.Price[Level(id)];
            if (p.Coin == Coin.Seed) S.seeds -= price; else S.buttons -= price;
            S.patches[(int)id]++; Count(); Sewn?.Invoke(id); Touch(); return true;
        }

        // ---- the size of the quilt -------------------------------------------------------------

        public const int MaxSize = 7;
        static readonly int[] SizePrice = { 0, 1, 2, 2, 3, 3, 3 };
        public int NextSizePrice => S.size >= MaxSize ? 0 : SizePrice[S.size];
        static readonly int[] SizePatches = { 0, 8, 16, 26, 36, 48, 62 };
        /// <summary>How many patch levels have to be sewn on before the next border holds.</summary>
        public int NextSizePatches => S.size >= MaxSize ? 0 : SizePatches[S.size];
        /// <summary>So many are still missing for it.</summary>
        public int PatchesShort => S.size >= MaxSize ? 0 : Math.Max(0, SizePatches[S.size] - Owned);
        public bool CanGrow => S.size < MaxSize && !NeedsSignal && S.spools >= NextSizePrice && PatchesShort == 0;
        /// <summary>At sizes 3 and 6 the new border only unrolls after the Sun has been tooted at.</summary>
        public bool NeedsSignal => (S.size == 3 && S.signals < 1) || (S.size == 6 && S.signals < 2);

        public bool Grow()
        {
            if (!CanGrow) return false;
            S.spools -= NextSizePrice; S.size++; Grown?.Invoke(S.size); Touch(); return true;
        }

        public bool Keep(K k) { if (Has(k)) return false; S.keepsakes[(int)k] = true; Found?.Invoke(k); Touch(); return true; }

        // ---- numbers ---------------------------------------------------------------------------

        public const int ChipsPerPuff = 10, PuffsPerSeed = 3;
        static readonly float[] Damage = { 1, 2, 4, 8, 16, 32 };
        static readonly int[] BasketSize = { 10, 20, 35, 60, 100, 170, 300, 500, 900 }, NetSize = { 1, 2, 4, 7, 12, 25, 60, 150, 400 }, Jumps = { 0, 1, 2, 3, 5, 8, 12 }, Batches = { 10, 20, 30, 40, 60 };

        public float PunchDamage => Damage[Level(P.Stuffing)] * (Has(K.Whisk) ? 1 + .03f * Owned : 1) * (Has(P.GoldenMitts) ? 2 : 1);
        public float PunchesPerSecond => 2.7f + .75f * Level(P.Quick);
        public int CrackleJumps => Jumps[Level(P.Crackle)] + (Has(K.Marble) ? 2 : 0);
        public float CrackleDamage => PunchDamage * .75f;
        public int BasketRoom => BasketSize[Level(P.Basket)] * (Has(K.Jam) ? 2 : 1);
        public int NetRoom => NetSize[Level(P.Net)];
        public float BreathMax => 5 + 2.6f * Level(P.Breath) + (Has(K.Lantern) ? 2 : 0);
        public float BreathBack => (2.2f + .55f * Level(P.Breath)) * (Has(K.Lantern) ? 1.35f : 1);
        public int Coals => 3 + Level(P.Coal) + (Has(K.Sock) ? 1 : 0);
        public const float CoalSeconds = 7.5f;
        public float WarmthMax => Coals * CoalSeconds;
        public float RunSpeed => 6.6f + .95f * Level(P.Boots) + (Has(K.Skate) ? .8f : 0);
        public float PickRadius => 2.1f + 1.5f * Level(P.Updraft);
        public int Hops => Has(P.SteamHop) ? 1 + Level(P.HopCool) : 0;
        public float HopPower => 9.5f + 2.6f * Level(P.SteamHop);
        public float TootRange => 45 + 35 * Level(P.BigToot);
        public float TootSeconds => 12 + 10 * Level(P.BigToot);
        float Sooner => Has(K.Watch) ? 4 : 0;
        public float FlashWait => Math.Max(4, 30 - 10 * Level(P.FlashCool) - Sooner);
        public float BackdraftWait => Math.Max(6, 45 - 9 * Level(P.BackCool) - Sooner);
        public float BackdraftRadius => 4.6f;
        public float SunRadius => Has(P.SecondHelping) ? 9.5f : 6.2f;
        public float BlastDamage => 60 + PunchDamage * 4;
        public const float HomeWait = 90;
        public int BatchChips => Batches[Level(P.BigKettle)];
        public float BoilSeconds => Has(P.Whistling) ? .12f : 2.6f - .25f * Level(P.BigKettle);
        public int BatchPuffs => BatchChips / ChipsPerPuff + (Has(K.Spoon) ? 1 : 0);
        public float DrinkSeconds => Math.Max(.05f, 1.1f - .14f * S.size);

        public int Toasties => Level(P.Toastie) + (Has(K.Bell) ? 1 : 0);
        public int Cuppas => Level(P.Cuppa) + (Has(K.Duck) ? 1 : 0);
        public int Mokas => Level(P.Moka);
        public int Picnics => Level(P.Picnic) + (Has(K.Gnome) ? 1 : 0);
        public float ToastDamage => 2 * (1 << Level(P.Browning)) * (Has(K.Soldier) ? 1 + .04f * Owned : 1);
        public int ToastJumps => new[] { 0, 1, 2, 4 }[Level(P.Crumbs)];
        public int CuppaRoom => new[] { 10, 20, 40, 80 }[Level(P.Saucers)] * (Has(K.Teapot) ? 2 : 1);
        public int PicnicRoom => new[] { 3, 6, 12, 30 }[Level(P.SecondLid)];
        public float MokaSeconds => Has(P.Espresso) ? .15f : 2.4f;
        public float HelperSpeed => 3.1f + .9f * Level(P.Marching) + (Has(K.MusicBox) ? 1.1f : 0);
        public float HelperSeconds => 100 + 60 * Level(P.Thermos);
        public bool HelpersNap => !Has(P.NeverNap);

        public float BellowsReach => Has(P.Hurricane) ? 400 : new[] { 34f, 60f, 95f }[Level(P.BellowsPull)];
        public float BellowsWait => new[] { 75f, 50f, 32f }[Level(P.BellowsCool)] * (Has(P.Hurricane) ? .25f : 1);
        public static readonly int[] GeyserPrice = { 7, 9, 12, 16, 20, 25, 30, 30 };
        public float GeyserWait => 70 - 5 * S.size;
        public int GeysersOpen { get { int n = 0; foreach (var g in S.geysers) if (g) n++; return n; } }

        // ---- purse -----------------------------------------------------------------------------

        /// <summary>Returns how many fit.</summary>
        public int TakeChips(int n) { int k = Math.Max(0, Math.Min(n, BasketRoom - S.chips)); S.chips += k; S.tally.chips += k; return k; }
        public int TakePuffs(int n) { int k = Math.Max(0, Math.Min(n, NetRoom - S.puffs)); S.puffs += k; S.tally.puffs += k; return k; }
        public void Earn(Coin c, int n) { if (c == Coin.Seed) { S.seeds += n; S.tally.seeds += n; } else if (c == Coin.Button) S.buttons += n; else S.spools += n; Touch(); }
    }
}
