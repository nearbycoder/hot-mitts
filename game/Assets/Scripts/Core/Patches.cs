using System;
using System.Collections.Generic;

namespace HotMitts
{
    public enum Coin { Seed, Button, Spool }
    public enum Square { Mitts, Tricks, Helpers, Contraptions, Masterworks }

    /// <summary>Every upgrade in the game. The order is part of the save file: add new ones at the end.</summary>
    public enum P
    {
        Stuffing, Breath, Coal, Basket, Net, Updraft, Crackle, Quick, Boots,
        FlashBoil, FlashCool, SteamHop, HopCool, BigToot, Backdraft, BackCool, PocketSun, SecondHelping, Popcorn, BellyFlop, HeatWave,
        Toastie, Browning, Crumbs, Cuppa, Saucers, Moka, Espresso, Picnic, SecondLid, Marching, Thermos, Homeward,
        BigKettle, Bellows, BellowsPull, BellowsCool, BellowsAuto, Clockwork, Whistling,
        EndlessSummer, NeverNap, Hurricane, GoldenMitts,
        Count
    }

    /// <summary>One patch of the quilt: up to a few levels, each with a price and the quilt size it appears at.</summary>
    public class Patch
    {
        public P Id; public string Name, About, Icon; public Square Square; public Coin Coin; public int[] Price, Size; public P? After; public int X, Y;
        public int Levels => Price.Length;
    }

    public static class Patches
    {
        public static readonly Patch[] All = new Patch[(int)P.Count];
        public static Patch Get(P p) => All[(int)p];

        // the usual price ladder
        static readonly int[] Ladder = { 1, 3, 6, 11, 17, 24, 36, 55 };

        static void Add(P id, Square square, int x, int y, string name, string about, int[] size, int[] price = null, P? after = null)
        {
            var coin = square is Square.Helpers or Square.Contraptions ? Coin.Button : Coin.Seed;
            All[(int)id] = new Patch { Id = id, Name = name, About = about, Icon = "p_" + id, Square = square, Coin = coin, Size = size, Price = price ?? Ladder[..size.Length], After = after, X = x, Y = y };
        }

        static Patches()
        {
            // ---- Mitts: what Coalby can do with his own two hands
            Add(P.Stuffing, Square.Mitts, 0, 0, "Stuffing", "Punch twice as hard. Mitts get plumper.", new[] { 1, 1, 2, 4, 6 });
            Add(P.Breath, Square.Mitts, 1, 0, "Deep Breath", "Punch and run for longer before you have to catch your breath.", new[] { 1, 1, 2, 3, 4, 5 });
            Add(P.Coal, Square.Mitts, 2, 0, "Coal Scuttle", "One more coal in the belly. Stay warm for longer.", new[] { 1, 1, 1, 2, 3, 4, 5, 6 });
            Add(P.Basket, Square.Mitts, 3, 0, "Basket", "Carry more chips.", new[] { 1, 1, 2, 3, 4, 5, 6, 7 });
            Add(P.Net, Square.Mitts, 4, 0, "Puff Net", "Carry more puffs.", new[] { 1, 1, 2, 3, 4, 5, 6, 7 });
            Add(P.Updraft, Square.Mitts, 0, 1, "Updraft", "Warm air pulls chips and puffs to you from further away.", new[] { 2, 4, 6 }, new[] { 2, 9, 24 });
            Add(P.Crackle, Square.Mitts, 1, 1, "Crackle", "Cracks jump from the block you hit to the blocks around it.", new[] { 2, 3, 4, 5, 6, 7 }, new[] { 3, 7, 14, 22, 30, 40 });
            Add(P.Quick, Square.Mitts, 2, 1, "Quick Hands", "Left, right, left, right. Faster.", new[] { 3, 5, 7 }, new[] { 3, 18, 55 });
            Add(P.Boots, Square.Mitts, 3, 1, "Warm Boots", "Run faster.", new[] { 3, 4, 5 }, new[] { 2, 12, 24 });

            // ---- Tricks: new things to do
            Add(P.FlashBoil, Square.Tricks, 0, 0, "Flash Boil", "Turns all the chips you carry into puffs, wherever you are.", new[] { 2 }, new[] { 2 });
            Add(P.FlashCool, Square.Tricks, 0, 1, "Quick Boil", "Flash Boil is ready again 10 seconds sooner.", new[] { 4, 6 }, new[] { 6, 17 }, P.FlashBoil);
            Add(P.SteamHop, Square.Tricks, 1, 0, "Steam Hop", "Jump again in the air on a blast of steam. Higher with each level.", new[] { 3, 4, 6 }, new[] { 3, 8, 17 });
            Add(P.HopCool, Square.Tricks, 1, 1, "Spare Steam", "One more Steam Hop before you have to land.", new[] { 5, 6 }, new[] { 6, 14 }, P.SteamHop);
            Add(P.BigToot, Square.Tricks, 2, 0, "Big Toot", "Your whistle carries further and the marks stay longer.", new[] { 3, 6 }, new[] { 6, 24 });
            Add(P.Backdraft, Square.Tricks, 3, 0, "Backdraft", "Spit a fireball that bursts the ice where it lands.", new[] { 5 }, new[] { 11 });
            Add(P.BackCool, Square.Tricks, 3, 1, "Hot Coals", "Backdraft is ready again sooner.", new[] { 5, 6, 7 }, new[] { 13, 26, 34 }, P.Backdraft);
            Add(P.PocketSun, Square.Tricks, 4, 0, "Pocket Sun", "The fireball becomes a tiny sun. It pulls the ice in and boils it straight into puffs.", new[] { 6 }, new[] { 36 }, P.Backdraft);
            Add(P.SecondHelping, Square.Tricks, 4, 1, "Second Helping", "A pocket sun, but twice as big.", new[] { 7 }, new[] { 30 }, P.PocketSun);
            Add(P.Popcorn, Square.Tricks, 5, 1, "Popcorn", "When a pocket sun goes pop, three kernels fly off and pop as well.", new[] { 7 }, new[] { 45 }, P.PocketSun);
            Add(P.BellyFlop, Square.Tricks, 5, 0, "Belly Flop", "Punch while you fall from high up. The higher the fall, the bigger the crater.", new[] { 7 }, new[] { 150 });
            Add(P.HeatWave, Square.Tricks, 2, 1, "Heat Wave", "Every punch sends a wave of hot air right through the ice.", new[] { 7 }, new[] { 180 });

            // ---- Helpers: kitchen things that woke up. Paid with buttons
            Add(P.Toastie, Square.Helpers, 0, 0, "Toastie", "A toaster that pops ice with toast.", new[] { 2, 3, 4, 5, 6 }, new[] { 3, 2, 2, 2, 2 });
            Add(P.Browning, Square.Helpers, 0, 1, "Browning", "Toasties hit twice as hard.", new[] { 3, 4, 5, 6 }, new[] { 2, 2, 2, 2 }, P.Toastie);
            Add(P.Crumbs, Square.Helpers, 1, 1, "Crumbs", "Toast crumbs crack the blocks around as well.", new[] { 4, 5, 6 }, new[] { 2, 2, 2 }, P.Toastie);
            Add(P.Cuppa, Square.Helpers, 1, 0, "Cuppa", "A teacup that carries chips to the Kettle.", new[] { 3, 4, 5, 6, 7 }, new[] { 2, 2, 2, 2, 2 });
            Add(P.Saucers, Square.Helpers, 2, 1, "Saucers", "Cuppas carry more chips.", new[] { 3, 5, 6 }, new[] { 2, 2, 2 }, P.Cuppa);
            Add(P.Moka, Square.Helpers, 2, 0, "Moka", "A coffee pot that boils chips into puffs where they lie.", new[] { 4, 5, 6, 7 }, new[] { 2, 2, 2, 2 });
            Add(P.Espresso, Square.Helpers, 3, 1, "Espresso", "Mokas boil in an instant.", new[] { 6 }, new[] { 2 }, P.Moka);
            Add(P.Picnic, Square.Helpers, 3, 0, "Picnic", "A basket on legs that carries puffs to the Sunstalk.", new[] { 5, 6, 7 }, new[] { 2, 2, 2 });
            Add(P.SecondLid, Square.Helpers, 4, 1, "Second Lid", "Picnics carry more puffs.", new[] { 5, 6, 7 }, new[] { 2, 2, 2 }, P.Picnic);
            Add(P.Marching, Square.Helpers, 4, 0, "Marching Song", "All helpers move faster.", new[] { 4, 5, 7 }, new[] { 2, 2, 2 });
            Add(P.Thermos, Square.Helpers, 5, 0, "Thermos", "Helpers stay warm for a minute longer before they nap.", new[] { 5, 6 }, new[] { 2, 2 });
            Add(P.Homeward, Square.Helpers, 5, 1, "Homeward Hop", "Helpers with a full load pop straight home.", new[] { 7 }, new[] { 3 });

            // ---- Contraptions
            Add(P.BigKettle, Square.Contraptions, 0, 0, "Big Kettle", "The Kettle boils a bigger batch at once.", new[] { 3, 4, 5, 6 }, new[] { 2, 2, 2, 2 });
            Add(P.Whistling, Square.Contraptions, 0, 1, "Whistling Kettle", "The Kettle boils in an instant.", new[] { 7 }, new[] { 3 }, P.BigKettle);
            Add(P.Bellows, Square.Contraptions, 1, 0, "Great Bellows", "Breathes in all the loose chips and puffs around the square. Ring the bell next to it.", new[] { 4 }, new[] { 3 });
            Add(P.BellowsPull, Square.Contraptions, 1, 1, "Deep Leather", "The Bellows reach much further.", new[] { 5, 6 }, new[] { 2, 2 }, P.Bellows);
            Add(P.BellowsCool, Square.Contraptions, 2, 1, "Oiled Hinges", "The Bellows are ready again sooner.", new[] { 5, 6 }, new[] { 2, 2 }, P.Bellows);
            Add(P.BellowsAuto, Square.Contraptions, 2, 0, "Own Breath", "The Bellows work by themselves.", new[] { 6 }, new[] { 3 }, P.Bellows);
            Add(P.Clockwork, Square.Contraptions, 3, 0, "Clockwork Geysers", "Open geysers blow by themselves.", new[] { 5 }, new[] { 4 });

            // ---- Masterworks
            Add(P.EndlessSummer, Square.Masterworks, 0, 0, "Endless Summer", "Pocket suns send everything straight home into the machines.", new[] { 7 }, new[] { 320 });
            Add(P.NeverNap, Square.Masterworks, 1, 0, "Never Nap", "Helpers never get tired again.", new[] { 7 }, new[] { 320 });
            Add(P.Hurricane, Square.Masterworks, 2, 0, "Hurricane", "The Bellows are ready four times as fast, and reach the whole valley.", new[] { 7 }, new[] { 420 });
            Add(P.GoldenMitts, Square.Masterworks, 3, 0, "Golden Mitts", "Double damage. Also, they are gold.", new[] { 7 }, new[] { 500 });
        }
    }
}
