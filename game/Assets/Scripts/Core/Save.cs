using System;
using System.Collections.Generic;

namespace HotMitts
{
    public enum Mode { Cosy, HighSummer, LongNight }

    /// <summary>Everything about one valley that has to survive closing the game. Plain fields only: it is written as JSON.</summary>
    [Serializable]
    public class Save
    {
        public int version = 1; public Mode mode; public double seconds; public string when = ""; public bool finished; public double finishSeconds;
        public int seeds, buttons, spools, size = 1, signals;   // signals: how often the Sun has been tooted at
        public int[] patches = new int[(int)P.Count];
        public bool[] keepsakes = new bool[(int)K.Count], neighbours = new bool[16], hampers = new bool[32], geysers = new bool[8], found = new bool[16];
        public int chips, puffs, kettleQueue, stalkQueue, stalkFed; public float warmth = 1e9f;
        public int step;                                        // how far the first hints have got
        public int tips;                                        // one bit for every tip that has been given
        public float[] splits = new float[3];                   // High Summer: seconds at 25, 50 and 75 %
        public float thaw;                                      // for the menu: 0..1
        public float x, y, z; public bool placed;
        public bool bundle; public float bx, by, bz; public int bundleChips, bundlePuffs;
        public string ice = "", loose = "";                     // packed by IceField and Loose
        public Tally tally = new Tally();
        public int night; public double nightLeft;              // The Long Night
    }

    [Serializable]
    public class Tally { public long punches, blocks, chips, puffs, seeds, steps, hugs, frozen, toots, flops, geysers, finds; public float highest, longestGlide; public int bestBlast; }

    /// <summary>Things that count for all saves together.</summary>
    [Serializable]
    public class Profile
    {
        public int version = 1, last; public bool cleared, summerCleared, nightCleared; public double bestCosy, bestSummer, bestNight; public float[] bestSplits = new float[3]; public List<string> badges = new List<string>();
        public float music = .8f, sounds = .9f, look = 1f, shake = 1f, scale = 1f; public bool invertY, lessMotion, holdPunch = true; public int quality = -1; public bool leftHanded;
    }
}
