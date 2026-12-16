using System;

namespace HotMitts
{
    /// <summary>Badges to collect, for all games together. Guide looks once a second whether one has been earned.</summary>
    public static class Badges
    {
        /// <summary>Got: null for badges that the end of a game hands out.</summary>
        public record Info(string Id, string Name, string How, Func<Valley, bool> Got);

        static int Count(bool[] a) { int n = 0; foreach (var b in a) if (b) n++; return n; }

        public static readonly Info[] All =
        {
            new("crack", "Hello, Winter", "Break your first block of ice.", v => v.G.S.tally.blocks > 0),
            new("puff", "Boiling Over", "Boil your first puff.", v => v.G.S.tally.puffs > 0),
            new("seed", "Green Mitts", "Pick up your first sunseed.", v => v.G.S.tally.seeds > 0),
            new("top", "Head in the Clouds", "Stand at the top of the Sunstalk.", v => v.OnStalk && v.Hero.Feet.y > 12),
            new("glide", "Long Way Down", "Float for twelve seconds on one dandelion.", v => v.G.S.tally.longestGlide >= 12),
            new("hugs", "Hugger", "Give 40 hugs.", v => v.G.S.tally.hugs >= 40),
            new("toots", "Loud", "Toot 60 times.", v => v.G.S.tally.toots >= 60),
            new("frozen", "Brr", "Freeze. It happens.", v => v.G.S.tally.frozen > 0),
            new("blast", "Avalanche", "Break 120 blocks with one blast.", v => v.G.S.tally.bestBlast >= 120),
            new("flop", "Cannonball", "Land a Belly Flop.", v => v.G.S.tally.flops > 0),
            new("geysers", "Old Faithfuls", "Open all six geysers.", v => v.G.GeysersOpen >= Plan.Geysers.Count),
            new("hampers", "Button Box", "Open every hamper.", v => Count(v.G.S.hampers) >= Plan.Hampers.Count),
            new("neighbours", "Full House", "Thaw out all sixteen neighbours.", v => Count(v.G.S.neighbours) >= 16),
            new("keepsakes", "Full Mantelpiece", "Find all eighteen keepsakes.", v => v.G.S.mode != Mode.HighSummer && Count(v.G.S.keepsakes) >= (int)K.Count),
            new("quilt", "Big Enough for Two", "Sew the quilt to its full size.", v => v.G.S.mode != Mode.HighSummer && v.G.S.size >= Game.MaxSize),
            new("patches", "Not a Hole Left", "Sew on every patch there is.", v => v.G.S.mode != Mode.HighSummer && Array.TrueForAll(Patches.All, p => v.G.Level(p.Id) >= p.Levels)),
            new("finds", "Lost and Found", "Knock 12 odd things out of the ice.", v => v.G.S.tally.finds >= 12),
            new("cleared", "Good Morning", "Wake the Sun.", null),
            new("early", "Early Riser", "Wake the Sun in under 80 minutes.", null),
            new("warm", "Never Cold", "Wake the Sun without freezing once.", null),
            new("summer", "Heat Stroke", "Clear the valley in High Summer.", null),
            new("summerfast", "Flash Flood", "Clear High Summer in under 12 minutes.", null),
            new("night", "Night Watch", "Survive the Long Night.", null),
        };
    }
}
