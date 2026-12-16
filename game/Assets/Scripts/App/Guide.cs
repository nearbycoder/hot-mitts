using System;
using System.Collections.Generic;
using UnityEngine;

namespace HotMitts
{
    /// <summary>What to do next, the tips along the way, the meetings with the Sun, the end of the game, and the badges.</summary>
    public class Guide : MonoBehaviour
    {
        /// <summary>The line on the display, its icon, the icon of the place to go to, that place (if any) and how far along it is (below 0: no bar).</summary>
        public string Goal, GoalIcon, GoalMark; public Vector3? GoalAt; public float GoalPart = -1;
        /// <summary>Counts up with every new goal. The text of one goal can change a little while it lasts.</summary>
        public int GoalTurn;
        /// <summary>The GoalTurn of the last goal that has truly been reached. A goal can also give way to a better one, or be over without having been done: nobody gets a tick for that.</summary>
        public int GoalMet; readonly HashSet<int> ticked = new HashSet<int>(); public bool WasMet(int turn) => ticked.Contains(turn);
        public Finale Finale;
        /// <summary>A scene is running: the music and the clocks wait.</summary>
        public bool Acting => Finale && Finale.On;
        /// <summary>The weather gets no better than this until the Sun is up.</summary>
        public const float Held = .88f;

        Valley v; Game G => v.G; Save S => v.G.S; Hero Hero => v.Hero; float look, badgeWait, held, idle, gap; Aim now; bool gone, acted; float hush;

        /// <summary>One thing to do. Text is only built again when its key changes.</summary>
        class Aim
        {
            public string Icon; public Func<string> Text; public Func<int> Key; public Func<bool> Done, /* it is over without having been done */ Over; public Func<Vector3?> At; public Func<float> Part;
            /// <summary>For the bigger goals: how much it would help now (0: not at all), and what to note down when it starts.</summary>
            public Func<float> Want; public Action Start;
            /// <summary>Nobody seems to care for it: it stands back until this second of the game.</summary>
            public double Rest;
        }
        readonly List<Aim> first = new List<Aim>(), big = new List<Aim>(); int key = int.MinValue; Controls.Kind kind;

        public void Build(Valley valley)
        {
            v = valley; Finale = gameObject.AddComponent<Finale>(); Finale.Build(v); v.Spring = S.finished ? 1 : Held; v.Wild.Awake = S.finished ? 1 : Finale.Asleep(S.signals); if (S.mode != Mode.Cosy) S.step = 99; First(); Big(); Tips();
            at = Hero.Feet; Hero.Boiled += () => Used(1); Hero.Fired += () => Used(2); Hero.Flopped += () => Used(4); Hero.Jumped += () => { if (!Hero.Ground_ && Hero.Speed.y > 9.2f) Used(8); };
            gone = !S.finished && v.Ice.Alive <= 0; if (gone) { hush = .85f; Hush(); v.Music.Warm("ending"); }
        }

        // ---- words for keys ----------------------------------------------------------------------------

        static string Press(Act a) => Controls.Name(a);
        static string Fist => Controls.Now switch { Controls.Kind.Touch => "the big mitt", Controls.Kind.Pad => "RT", _ => "the left mouse button" };

        // ---- the first steps ---------------------------------------------------------------------------

        Vector3 at; float walked, turned, lastYaw, stepped; bool cold, gasped;
        static Vector3? Spot(Vector3 p, float up = 1.6f) => p + Vector3.up * up; Vector3? To(string icon, Vector3 p, float up) { mark = icon; return p + Vector3.up * up; } string mark;
        Vector3? AtKettle => To("kettle", v.Village.Kettle.At, 2.6f); Vector3? AtStalk => To("stalk", v.Village.Stalk.At, 2.6f); Vector3? AtQuilt => To("quilt", v.Village.Quilt.At, 2.4f); Vector3? AtFire => To("hearth", Ground.On(Vector2.zero), 2.2f); Vector3? AtIce { get { mark = "ice"; return ice; } }
        /// <summary>Where the next puff comes from: chips to the Kettle, or more ice.</summary>
        Vector3? AtWork => S.puffs > 0 ? AtStalk : S.kettleQueue >= Game.ChipsPerPuff || v.Village.Kettle.Progress > 0 || lying ? AtKettle : S.chips >= Game.ChipsPerPuff || S.chips >= G.BasketRoom ? AtKettle : AtIce; bool lying;

        void First()
        {
            void Step(string icon, Func<string> text, Func<bool> done, Func<Vector3?> where = null, Func<float> part = null) => first.Add(new Aim { Icon = icon, Text = text, Done = done, At = where, Part = part });
            var t = S.tally;
            Step("u_keyboard", () => Controls.Now switch { Controls.Kind.Touch => App.Me.Profile.leftHanded ? "Right thumb walks, left thumb looks around" : "Left thumb walks, right thumb looks around", Controls.Kind.Pad => "Left stick walks, right stick looks around", _ => $"Walk with {Controls.Walk}, look around with the mouse" }, () => walked > 7 && (turned > 50 || stepped > 12) || t.blocks > 0, null, () => Mathf.Min(1, walked / 7) * .5f + Mathf.Min(1, turned / 50) * .5f); first[^1].Key = () => walked > 7 ? 1 : 0;
            Step("mitt", () => $"Punch the ice. Keep {Fist} down for more", () => t.blocks >= 2, () => AtIce, () => t.blocks / 2f);
            Step("chip", () => "Fill the basket with 10 chips. They hop in by themselves", () => t.chips >= 10 || t.puffs > 0, () => AtIce, () => S.chips / 10f);
            Step("kettle", () => "Bring your chips to the Kettle", () => t.puffs > 0 || puffed || S.kettleQueue + S.chips < 10 && t.chips >= 10 && v.Village.Kettle.Progress > 0, () => AtKettle);
            Step("puff", () => "Ten chips make a puff. Go and catch it", () => t.puffs > 0, () => AtKettle);
            Step("stalk", () => "Three puffs make a sunseed. Feed the Sunstalk", () => S.stalkFed > 0 || t.seeds > 0, () => AtWork, () => Mathf.Min(3, S.puffs + S.stalkQueue) / 3f);
            Step("seed", () => "It dropped a sunseed. Pick it up", () => t.seeds > 0, () => AtStalk);
            Step("quilt", () => "Sunseeds buy patches. Open the Quilt and sew one on", () => G.Owned > 0, () => S.seeds > 0 ? AtQuilt : AtWork);
            Step("coal", () => cold ? "Back to the fire before the coals are out" : "Out there your coals burn down. Keep an eye on them", () => cold && Hero.Home && Hero.Warmth > G.WarmthMax * .9f, () => cold ? AtFire : AtIce, () => Hero.Warmth / G.WarmthMax); first[^1].Key = () => cold ? 1 : 0; first[^1].Over = () => t.frozen > 0 || stepped > 75;
            Step("breath", () => "Punching takes breath. Let go for a second and it comes back", () => gasped && Hero.Breath > G.BreathMax * .7f, () => AtIce, () => Hero.Breath / G.BreathMax); first[^1].Over = () => stepped > 45 || t.blocks > 60;
            Step("u_toot", () => $"Toot with {Press(Act.Toot)}. The sound finds what the ice hides", () => t.toots > 0);
        }
        static string Icon(string keys, string pad, string touch) => Controls.Now == Controls.Kind.Touch ? touch : Controls.Now == Controls.Kind.Pad ? pad : keys;

        // ---- the bigger goals --------------------------------------------------------------------------

        P save; Neighbour friend; Hamper hamper; Keepsake keepsake; Geyser geyser; int box, heap = -1, sizeWas, ownedWas, levelWas, geysersWas, used, toy; bool puffed, stood; float toyLeft; Aim toyAim; Vector3? ice; float since; string lastIcon = "";
        bool Summer => S.mode == Mode.HighSummer; public bool Top => v.OnStalk && Hero.Feet.y > v.Village.Stalk.TopAt.y - 2.5f;

        void Big()
        {
            void Add(string icon, Func<float> want, Func<string> text, Func<bool> done, Func<Vector3?> where = null, Func<float> part = null, Action start = null, Func<int> key = null) => big.Add(new Aim { Icon = icon, Want = want, Text = text, Done = done, At = where, Part = part, Start = start, Key = key });

            // ---- what cannot wait
            Add("sun", () => gone ? 200 : 0, () => Top ? $"Wake him up. Toot with {Press(Act.Toot)}" : "All the ice is gone. Climb the Sunstalk and wake the Sun", () => S.finished, () => Top ? Spot(v.Wild.Sun.At, 0) : AtStalk, null, null, () => Top ? 1 : 0);
            Add("hearth", Hungry, () => $"The hearth wants {Night.Words(v.Night.Wants, v.Night.Need)} before the candle is out", () => v.Night.Fed, () => v.Night.Enough ? AtFire : v.Night.Wants == Coin.Seed ? AtWork : v.Night.Wants == Coin.Button ? hamper != null ? To("hamper", hamper.At, 1.6f) : AtIce : friend != null ? To("neighbour", friend.At, 2.2f) : AtIce, () => Mathf.Min(1, G.Purse(v.Night.Wants) / (float)v.Night.Need), null, () => v.Night.Fed ? key : v.Night.Need * 4 + (int)v.Night.Wants);
            Add("sun", () => G.NeedsSignal && !S.finished ? 120 : 0, () => Top ? $"There he sleeps. Toot with {Press(Act.Toot)}" : S.signals == 0 ? "The Sun ought to hear about this. Toot from the top of the Sunstalk" : "One more toot for the Sun, from the top of the Sunstalk", () => !G.NeedsSignal, () => Top ? Spot(v.Wild.Sun.At, 0) : AtStalk, null, null, () => Top ? 1 : 0);
            Add("bundle", () => S.bundle && !Hero.Frozen && S.bundleChips + S.bundlePuffs * 10 >= Mathf.Min(40, G.BasketRoom * .3f) ? 105 : 0, () => "Your bundle is still lying where you froze", () => !S.bundle, () => S.bundle ? Spot(new Vector3(S.bx, S.by, S.bz)) : null);

            // ---- the quilt
            Add("quilt", () => G.CanGrow && v.Night.Spares(Coin.Spool, G.NextSizePrice) ? 110 : 0, () => "Enough thread. Sew the next border onto the Quilt", () => S.size > sizeWas, () => AtQuilt, null, () => sizeWas = S.size);
            Add("quilt", () => Pick(true, out var p) ? G.Level(p) == 0 ? 92 : 76 : 0, () => $"You can pay for {Patches.Get(save).Name}. Sew it on", () => G.Owned > ownedWas, () => AtQuilt, null, () => { ownedWas = G.Owned; Pick(true, out save); });
            Add("seed", () => !(v.Night.On && !v.Night.Fed && v.Night.Wants == Coin.Seed) && Pick(false, out var p) ? 58 + 16 * Mathf.Clamp01(S.seeds / (float)Cost(p)) : 0, () => $"Save {Night.Words(Coin.Seed, Cost(save))} for {Patches.Get(save).Name}", () => S.seeds >= Cost(save) || G.Level(save) > levelWas, () => AtWork, () => Mathf.Min(1, S.seeds / (float)Mathf.Max(1, Cost(save))), () => { Pick(false, out save); levelWas = G.Level(save); });

            // ---- new toys want to be played with
            Add("u_boil", () => Untried(P.FlashBoil, 1), () => $"Try Flash Boil: {Press(Act.Flash)} with chips in the basket", () => (used & 1) != 0, null, null, () => Toy(1, 70));
            Add("u_fire", () => Untried(P.Backdraft, 2), () => $"Try Backdraft: {Press(Act.Fire)} spits a fireball at the ice", () => (used & 2) != 0, () => AtIce, null, () => Toy(2, 70));
            Add("u_jump", () => Untried(P.SteamHop, 8), () => $"Try Steam Hop: {Press(Act.Jump)} again while you are in the air", () => (used & 8) != 0, null, null, () => Toy(8, 60));
            Add("mitt", () => Untried(P.BellyFlop, 4), () => $"Try Belly Flop: fall from high up and punch", () => (used & 4) != 0, null, null, () => Toy(4, 90));

            // ---- what hides in the ice
            Add("spool", () => friend == null || S.finished ? 0 : S.size < Game.MaxSize && S.spools < G.NextSizePrice && !G.NeedsSignal && G.PatchesShort < 5 ? 66 + 22 * Sated : 20, () => $"Somebody is frozen near {Place(friend.Index, 0)}. Free neighbours bring thread", () => friend.Free, () => Spot(friend.At, 2.2f), () => S.size < Game.MaxSize ? Mathf.Min(1, S.spools / (float)Mathf.Max(1, G.NextSizePrice)) : -1);
            Add("button", () => hamper == null || S.finished ? 0 : S.size >= 2 && Buttons() is var need && need > S.buttons ? 64 + (G.Toasties == 0 ? 16 : 0) + Mathf.Min(8, need - S.buttons) : 18, () => $"A hamper is stuck in the ice {In(box, 1)}. Buttons buy helpers", () => hamper.Done, () => Spot(hamper.At));
            Add("keepsake", () => keepsake == null || S.finished ? 0 : S.tally.seeds < 6 ? 0 : 48 + (G.Has(K.SnowGlobe) ? 0 : 14), () => $"Something old glitters {In((int)keepsake.Id, 2)}", () => keepsake.Done, () => Spot(keepsake.At));
            Add("geyser", () => geyser == null || S.finished || S.size < 2 || S.seeds < Lid || !v.Night.Spares(Coin.Seed, Lid) ? 0 : G.GeysersOpen == 0 ? 78 : S.seeds > Lid * 2 ? 56 : 0, () => $"Something rumbles under an iron lid. {Lid} sunseeds open it", () => G.GeysersOpen > geysersWas, () => Spot(geyser.At), null, () => geysersWas = G.GeysersOpen);

            // ---- the Sunstalk
            Add("stalk", () => !stood && S.tally.highest < 11 && v.Village.Stalk.Height > 8 && S.size > 1 ? 74 : 0, () => "The Sunstalk is tall enough to ride. The view is free", () => stood || Top, () => AtStalk);
            Aim leap = null; Add("stalk", () => stood && S.tally.longestGlide <= 1 && (v.OnStalk || now == leap && !Hero.Ground_) ? 130 : 0, () => $"Jump off, then keep {Press(Act.Jump)} down. The dandelion does the rest", () => S.tally.longestGlide > 1); leap = big[^1];

            // ---- the valley itself
            Add("ice", () => !Summer && heap >= 0 && (Left <= 6 || v.Thaw > .88f) ? 80 : 0, () => Left == 1 ? $"The last heap: {Plan.The(heap)}" : $"{Left} heaps to go. {Plan.The(heap, true)} {Plan.Is(heap)} the closest", () => heap < 0 || v.Ice.HeapLeft[heap] == 0, () => AtIce, () => v.Thaw, () => Nearest());
            Add("ice", () => S.finished || gone || Summer ? 0 : 34, Progress, () => false, () => AtIce, () => v.Thaw, null, () => Mathf.FloorToInt(v.Thaw * 4));
            Add("u_clock", () => Summer && !S.finished && !gone ? 190 : 0, Clock, () => false, () => AtIce, () => v.Thaw, null, () => (int)S.seconds);

            // ---- summer
            Add("spool", () => S.finished && friend != null ? 60 : 0, () => $"Somebody near {Place(friend.Index, 0)} slept through everything", () => friend.Free, () => Spot(friend.At, 2.2f));
            Add("keepsake", () => S.finished && keepsake != null ? 58 : 0, () => $"Something old still glitters {In((int)keepsake.Id, 2)}", () => keepsake.Done, () => Spot(keepsake.At));
            Add("button", () => S.finished && hamper != null ? 56 : 0, () => $"There is a hamper left {In(box, 1)}. It would be a shame", () => hamper.Done, () => Spot(hamper.At));
            Add("sun", () => S.finished ? 10 : 0, () => "It is summer. Nothing has to be done. Toot at somebody", () => false);
        }

        string Progress()
        {
            return Mathf.FloorToInt(v.Thaw * 4) switch { 0 => "Punch the valley free, heap by heap", 1 => "A quarter of the valley is free. You can smell the earth", 2 => "Half of the valley is free. Winter looks worried", _ => "Three quarters of the valley is free. Finish it" };
        }

        /// <summary>High Summer: the whole valley, and the time so far next to the best one.</summary>
        string Clock()
        {
            int n = Left; double best = App.Me.Profile.bestSummer; string what = n == 1 ? "The last heap" : n <= 6 ? $"{n} heaps to go" : Mathf.FloorToInt(v.Thaw * 4) switch { 0 => "Clear the whole valley", 1 => "A quarter is gone", 2 => "Half of it is gone", _ => "Three quarters gone" };
            return $"{what}. {More.Clock(S.seconds)}" + (best > 0 ? $", best {More.Clock(best)}" : "");
        }

        /// <summary>1 when nearly everything this size of the quilt offers is sewn on.</summary>
        float Sated { get { int can = 0, has = 0; foreach (var p in Patches.All) for (int i = 0; i < p.Levels; i++) if (p.Size[i] <= S.size && p.Coin == Coin.Seed) { can++; if (G.Level(p.Id) > i) has++; } return can == 0 ? 1 : Ease.Smooth(.35f, .85f, has / (float)can); } }
        /// <summary>What the next geyser costs.</summary>
        int Lid => Game.GeyserPrice[Mathf.Min(G.GeysersOpen, Game.GeyserPrice.Length - 1)];
        int Cost(P p) { var q = Patches.Get(p); int n = G.Level(p); return n < q.Levels ? q.Price[n] : q.Price[^1]; }
        /// <summary>A new trick stays on the display until it has been used, or until its time is up. The save remembers which ones are no longer new, next to the tips.</summary>
        float Untried(P p, int bit) => G.Has(p) && (S.tips & bit << 16) == 0 && !Summer && !S.finished && G.Level(p) == 1 ? 96 : 0;
        void Used(int bit) { used |= bit; S.tips |= bit << 16; }
        void Toy(int bit, float seconds) { toyAim = now; if (toy == bit) return; toy = bit; toyLeft = seconds; }
        /// <summary>The fire of the Long Night. The first one comes before everything else, so that nobody sews its three sunseeds onto the quilt. Later it is the first thing to pay for, and the last thing to forget.</summary>
        float Hungry() { var n = v.Night; return !n.On || n.Fed ? 0 : n.Enough ? n.Left < n.Length * .6f ? 150 : 130 : n.Left < 150 ? 140 : S.night == 0 ? 125 : 62 + 20 * Mathf.Min(1, G.Purse(n.Wants) / (float)n.Need); }

        /// <summary>The patch that would help most: cheap ones first, new toys before another level. pay: only what the purse allows; otherwise the best one to save up for.</summary>
        bool Pick(bool pay, out P best)
        {
            best = P.Stuffing; float most = 0; if (S.finished) return false;
            foreach (var p in Patches.All)
            {
                var can = G.Ask(p.Id); if (can is not (Game.Can.Yes or Game.Can.Poor) || pay != (can == Game.Can.Yes) || !pay && p.Coin != Coin.Seed) continue; int n = G.Level(p.Id), price = p.Price[n]; if (pay && !v.Night.Spares(p.Coin, price)) continue; float worth = (n == 0 ? 2.2f : 1) * (p.Id switch { P.Stuffing => 2.4f, P.Crackle => 2.0f, P.Basket or P.Net or P.Coal => 1.7f, P.FlashBoil or P.Toastie => 2.2f, P.Backdraft or P.PocketSun => 1.9f, _ => 1 }) / Mathf.Pow(price, .75f); if (worth > most) { most = worth; best = p.Id; }
            }
            return most > 0;
        }
        /// <summary>The cheapest helper or contraption that could be sewn on now, or 0.</summary>
        int Buttons() { int best = 0; foreach (var p in Patches.All) if (p.Coin == Coin.Button && G.Ask(p.Id) is Game.Can.Yes or Game.Can.Poor && (best == 0 || p.Price[G.Level(p.Id)] < best)) best = p.Price[G.Level(p.Id)]; return best; }

        static string Place(int i, int sort) => Plan.The(sort == 0 ? Plan.Neighbours[i].Heap : sort == 1 ? Plan.Hampers[i].Heap : Plan.Keeps[i].Heap);
        static string In(int i, int sort) => (sort == 1 || Plan.Keeps[i].Up > 0 ? "at " : "behind ") + Place(i, sort);

        int Left { get { int n = 0; for (int h = 0; h < Plan.Heaps.Count; h++) if (v.Ice.HeapLeft[h] > 0) n++; return n; } }
        void Nearest() { heap = -1; float d = 1e9f; for (int h = 0; h < Plan.Heaps.Count; h++) if (v.Ice.HeapLeft[h] > 0) { float q = (Ground.On(Plan.Heaps[h].At) - Hero.Feet).magnitude - Plan.Heaps[h].R; if (q < d) { d = q; heap = h; } } }

        /// <summary>Looks around: the closest ice, and who or what would be next to find. Easy places come first.</summary>
        void Scout()
        {
            int b = v.Ice.Closest(Hero.Feet, 34); if (b < 0) { if (heap < 0 || v.Ice.HeapLeft[heap] == 0) Nearest(); if (heap >= 0) b = v.Ice.Closest(Ground.On(Plan.Heaps[heap].At, 2), 26); } ice = b >= 0 ? v.Ice.At[b] + Vector3.up * (v.Ice.Half[b].y + .7f) : null; lying = v.Loose.Lying(Bit.Puff) > 0;
            float Far(Vector3 p, int h) => p.Flat().magnitude + Plan.Heaps[h].Kind * 14 + (p - Hero.Feet).magnitude * .35f; float d;
            if (friend == null || friend.Free) { friend = null; d = 1e9f; foreach (var n in v.Finds.Neighbours) if (!n.Free && Far(n.At, Plan.Neighbours[n.Index].Heap) is var q && q < d) { d = q; friend = n; } }
            if (hamper == null || hamper.Done) { hamper = null; d = 1e9f; for (int i = 0; i < v.Finds.Hampers.Count; i++) if (v.Finds.Hampers[i] is var n && !n.Done && Far(n.At, Plan.Hampers[i].Heap) is var q && q < d) { d = q; hamper = n; box = i; } }
            if (keepsake == null || keepsake.Done) { keepsake = null; d = 1e9f; foreach (var n in v.Finds.Keeps) if (!n.Done && Far(n.At, Plan.Keeps[(int)n.Id].Heap) is var q && q < d) { d = q; keepsake = n; } }
            if (geyser == null || geyser.Opened) { geyser = null; d = 1e9f; foreach (var n in v.Finds.Geysers) if (!n.Opened && (n.At - Hero.Feet).magnitude + n.At.Flat().magnitude is var q && q < d) { d = q; geyser = n; } }
        }

        // ---- choosing ----------------------------------------------------------------------------------

        bool Learning => S.step < first.Count && !gone && !S.finished;
        void Choose()
        {
            if (Learning) { while (S.step < first.Count) { var f = first[S.step]; bool done = f.Done(); if (!done && !(f.Over != null && f.Over())) break; S.step++; stepped = 0; cold = gasped = false; if (now != f) continue; now = null; if (done) { Reached(); break; } } if (Learning) { if (gap <= 0) Take(first[S.step]); return; } }
            if (gap > 0) return; float best = 0, mine = 0; Aim next = null; foreach (var a in big) { float w = a.Want(); if (w < 100 || a.Icon == "bundle") { if (a == now && idle > 150) a.Rest = S.seconds + 200; if (a.Rest > S.seconds) w *= .45f; } if (w > 0 && w < 90 && a.Icon == lastIcon && since < 40 && a != now) w -= 22; if (a == now) mine = w; if (w > best) { best = w; next = a; } }
            if (next == null || next == now) return; if (now == null || now.Want == null || mine <= 0 || best >= 100 && mine < 100 || held > 8 && best > mine * 1.15f) Take(next);
        }
        /// <summary>The goal has been reached. Comes before Scout, which looks for the next hamper or neighbour and forgets the one that the goal is about.</summary>
        bool Met() { if (now == null || now.Want == null || !now.Done()) return false; Reached(); since = 0; lastIcon = now.Icon; now = null; return true; }
        void Reached() { ticked.Add(GoalMet = GoalTurn); GoalPart = GoalPart >= 0 ? 1 : -1; v.Sound.Play("objective", .5f, 1.05f); gap = .9f; }
        /// <summary>After a scene, before its curtain opens: what the scene was about is no longer on the display.</summary>
        void After() { if (now == null || !now.Done()) return; now = null; Goal = null; GoalAt = null; gap = 0; Scout(); Choose(); }
        void Take(Aim a) { if (a == now) return; now = a; held = idle = 0; a.Start?.Invoke(); key = int.MinValue; GoalTurn++; GoalIcon = a.Icon; Refresh(); }
        void Refresh() { if (now == null || gap > 0) return; int k = now.Key?.Invoke() ?? 0; if (k != key || kind != Controls.Now) { key = k; kind = Controls.Now; Goal = now.Text(); if (now == first[0]) GoalIcon = Icon(k > 0 ? "u_mouse" : "u_keyboard", "u_gamepad", "u_hand"); } mark = null; GoalAt = now.At?.Invoke(); GoalMark = mark ?? GoalIcon; float part = now.Part?.Invoke() ?? -1; if (Mathf.Abs(part - GoalPart) > .001f) idle = 0; GoalPart = part; }

        // ---- tips --------------------------------------------------------------------------------------

        class Tip { public int Bit; public Func<bool> When; public Func<string> Text; } readonly List<Tip> tips = new List<Tip>(); float tipWait = 4, laterT; string later;
        /// <summary>Says something a little later.</summary>
        public void Later(float seconds, string text) { laterT = seconds; later = text; }

        void Tips()
        {
            void Add(int bit, Func<bool> when, Func<string> text) { if ((S.tips & 1 << bit) == 0) tips.Add(new Tip { Bit = bit, When = when, Text = text }); } bool Close(Thing t, float r) => t != null && (t.At - Hero.Feet).sqrMagnitude < r * r && !v.Ice.Covered(t.At.x, t.At.z); var t = S.tally; if (Summer) return;
            Add(14, () => v.Night.On && t.frozen == 1 && !Hero.Frozen && !Hero.Home && Hero.Warmth < G.WarmthMax * .42f, () => "Mind your coals. Nobody will carry you home this time.");
            Add(0, () => !Hero.Home && Hero.Warmth < G.WarmthMax * .42f && t.frozen == 0, () => "Your coals are burning down. The fire in the square brings them back.");
            Add(1, () => S.chips >= G.BasketRoom && S.step > 3, () => "The basket is full. The Kettle takes all of it at once.");
            Add(2, () => t.frozen == 1 && !Hero.Frozen && Hero.Home && !v.Night.On, () => "Freezing is not the end. It is only a bit embarrassing.");
            Add(3, () => Close(hamper, 9), () => "A hamper, frozen shut. Three good whacks open it.");
            Add(4, () => Top && t.longestGlide <= 0, () => "Big falls do not hurt. You are made of iron.");
            Add(5, () => Close(friend, 10), () => $"There is somebody in that ice. Use {Press(Act.Use)} to help them out.");
            Add(6, () => Close(keepsake, 9), () => "That glitter is a keepsake. One punch, and it is yours for good.");
            Add(7, () => Close(geyser, 10) && S.step > 10, () => "A hot spring under a lid. Sunseeds open the lock.");
            Add(8, () => S.puffs >= G.NetRoom && lying && G.NetRoom < 5 && S.step > 6, () => "The net is full. Sew on a bigger one, or walk twice.");
            Add(10, () => G.Has(P.Bellows) && v.Village.Bellows.Wait <= 0 && Hero.Home && v.Loose.Lying(Bit.Chip) > 60, () => "Ring the bell by the Bellows. They fetch everything that lies around.");
            Add(11, () => G.Has(K.SnowGlobe) && !Hero.Home && Hero.Warmth < G.WarmthMax * .5f, () => $"The Snow Globe takes you home at once. That is {Press(Act.Home)}.");
            Add(12, () => G.GeysersOpen > 0 && Close(v.Finds.Geysers.Find(g => g.Opened && g.Wait < 0), 6), () => "It has built up steam again. Knock on the lid.");
            Add(13, () => v.Thaw > .03f && Hero.Feet.Flat().magnitude > 60 && Hero.Warmth > G.WarmthMax * .5f, () => "Further out the ice is tougher. It is also worth more.");
        }

        void TipTick(float dt)
        {
            if (later != null && (laterT -= dt) <= 0) { v.UI.Say(later, 4); later = null; tipWait = 6; } if (v.UI.Busy || Hero.Frozen || (tipWait -= dt) > 0) return; tipWait = .35f; if (v.UI.Talks) return;
            for (int i = 0; i < tips.Count; i++) { var t = tips[i]; if (!t.When()) continue; tips.RemoveAt(i); S.tips |= 1 << t.Bit; v.UI.Say(t.Text(), 4.5f); tipWait = 10; return; }
        }

        // ---- the Sun -----------------------------------------------------------------------------------

        static readonly string[] Snores = { "A long, contented snore comes back from the north.", "He turns over. A few icicles fall off the mountains.", "Somewhere behind the hills somebody mumbles about pancakes.", "The snoring stops. Then it goes on, louder." };
        int snore; float snoreWait = -1;
        /// <summary>Coalby tooted at the top of the Sunstalk.</summary>
        public void Signal()
        {
            if (Acting) return; if (S.finished) { v.Wild.Sun.Wink(); snoreWait = -1; v.UI.Say("The Sun winks back.", 2.4f, true); return; } if (gone) { Finale.Wake(true); return; } if (G.NeedsSignal) { Finale.Signal(); return; } if (snoreWait < 0) snoreWait = 1.3f;
        }

        /// <summary>Once the ice is gone the valley holds its breath: the hour before sunrise, flowers folded, until somebody toots.</summary>
        void Hush() { v.Look.Hush = hush; v.Ground.Open = Mathf.Lerp(1, .30f, hush); }
        void Waiting(float dt)
        {
            if (S.finished) gone = false; if (S.finished || Acting) return; if (!gone && v.Ice.Alive > 0 && v.Ice.Whole > .995f && melt != v.Ice.Alive) { melt = v.Ice.Alive; for (int i = 0; i < v.Ice.Count; i++) if (v.Ice.State[i] != 0) v.Ice.HitLater(i, 1e6f, v.Ice.At[i] - Vector3.up, Cause.Own, .4f + v.Ice.At[i].Flat().magnitude * .02f); }
            if (!gone && v.Ice.Alive <= 0) { gone = true; v.Music.Warm("ending"); if (Summer && S.finishSeconds <= 0) S.finishSeconds = S.seconds; v.Sound.Play("win", .8f); v.UI.Banner("The valley is free", Summer ? "in " + More.Clock(S.finishSeconds) + ". Now wake the Sun" : "Only one of us is still asleep"); v.Fx.Glitter(Hero.Chest + Vector3.up, Fx.Gold, 50, 7); v.Keep(); } if (gone && hush < .85f) { hush = Mathf.Min(.85f, hush + dt * .09f); Hush(); }
        }
        int melt = -1;

        // ---- High Summer -------------------------------------------------------------------------------

        void Race() { for (int i = 0; i < 3; i++) if (S.splits[i] <= 0 && v.Ice.Whole >= (i + 1) * .25f) { float now = S.splits[i] = (float)S.seconds, was = App.Me.Profile.bestSplits[i]; v.Sound.Play("rank_up", .6f); v.UI.Banner(i == 0 ? "A quarter is gone" : i == 1 ? "Half of it is gone" : "Three quarters gone", More.Clock(now) + (was <= 0 ? "" : now <= was ? $"  ({More.Clock(was - now)} faster than your best)" : $"  ({More.Clock(now - was)} slower than your best)")); } }

        // ---- every frame -------------------------------------------------------------------------------

        public void Tick(float dt)
        {
            if (S.seconds < 1 && S.mode == Mode.Cosy && S.step == 0 && !S.placed && !begun) { begun = true; Finale.Begin(); } Finale.Tick(dt); if (Acting) { acted = true; tipWait = Mathf.Max(tipWait, 7); return; } if (acted) { acted = false; After(); }
            if (toy != 0 && now == toyAim && !v.UI.Busy && (toyLeft -= dt) < 0) { S.tips |= toy << 16; toy = 0; } held += dt; idle += dt; since += dt; stepped += dt; gap -= dt; if (snoreWait > 0 && (snoreWait -= dt) <= 0) { snoreWait = -1; v.Sound.Play("sun_snore", .7f); v.UI.Say(Snores[snore++ % Snores.Length], 3); }
            if (Learning) { walked += Mathf.Min(1, (Hero.Feet - at).Flat().magnitude); at = Hero.Feet; turned += Mathf.Abs(Mathf.DeltaAngle(v.Eye.Yaw, lastYaw)); lastYaw = v.Eye.Yaw; cold |= Hero.Warmth < G.WarmthMax * .45f; gasped |= Hero.Breath < G.BreathMax * .3f; } stood |= Top;
            Waiting(dt); if (Summer && !gone && !S.finished) Race(); if ((look -= dt) < 0) { look = .4f; bool met = Met(); Scout(); if (!met) Choose(); } Refresh(); TipTick(dt);
            if ((badgeWait -= dt) < 0) { badgeWait = 1; var mine = App.Me.Profile.badges; foreach (var b in Badges.All) if (b.Got != null && !mine.Contains(b.Id) && b.Got(v)) { App.Me.Badge(b.Id); break; } }
        }
        bool begun;

        /// <summary>Something happened for the first time, or again: puff, fed, seed, top, hamper, geyser, neighbour.</summary>
        public void Saw(string what) { if (what == "puff") puffed = true; if (what == "top") stood = true; }
    }
}
