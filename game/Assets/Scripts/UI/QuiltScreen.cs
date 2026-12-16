using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace HotMitts
{
    /// <summary>The upgrades: the quilt hangs on the left, on the right are the purse, a card about the chosen patch and the next border. On a screen that is hardly wider than it is high, all of that moves above and below the quilt. Two more pages show the keepsakes and the numbers of this game.</summary>
    public class QuiltScreen : VisualElement
    {
        static readonly Color Dusk = new Color(.085f, .06f, .24f, 1), Cocoa = More.Hex("6a4a44"), Leaf = More.Hex("1b7f5c"), Berry = More.Hex("a3303c"), Grape = More.Hex("5a4a8c"); const float Dim = .66f; static readonly string[] CoinIcons = { "seed", "button", "spool" };
        readonly Ui ui; Valley v; Game g; public bool Open { get; private set; } int page, openedAt; float closing = -1, closedAt = -9, width, height, titleRoom, sumRoom; Vector2 edge; bool border, stale, low, flat, hung;
        readonly QuiltCloth cloth; readonly QuiltShelf shelf = new QuiltShelf(); readonly QuiltDiary diary = new QuiltDiary(); readonly VisualElement column; readonly Cloth card; readonly VisualElement bar = Kit.Row(), strip = Kit.Row(), flags, purse, shut; readonly VisualElement[] lit = new VisualElement[3]; readonly Label[] keys = new Label[4];
        readonly Label[] money = new Label[3]; readonly VisualElement[] coins = new VisualElement[3]; readonly float[] counted = new float[3];
        // the card about a patch, and the one about everything else
        readonly VisualElement patchCard, otherCard, face, head, rank, push, partA = Kit.Column(), partB = Kit.Column(); readonly Swatch swatch = new Swatch(106); readonly Label title, level, about, note, hint; Label lack; readonly QuiltLevels dots = new QuiltLevels(); readonly Cloth sums; readonly VisualElement[] rows = new VisualElement[3]; readonly Label[] what = new Label[3], now = new Label[3], next = new Label[3]; readonly Arrow[] arrow = new Arrow[3]; readonly List<QuiltSums.Line> lines = new List<QuiltSums.Line>(); readonly Press sewYes, sewNo; readonly Label[] price = new Label[2]; readonly VisualElement[] priceIcon = new VisualElement[2]; readonly Label otherKind, otherName, otherText;
        readonly Cloth borderCard; readonly Label borderTitle, borderText, borderPrice, borderLack; readonly Press growYes, growNo;

        public QuiltScreen(Ui ui)
        {
            this.ui = ui; this.At(0, 0).Solid(); style.transformOrigin = new TransformOrigin(0, 0); ui.StartCoroutine(QuiltArt.Weave());
            cloth = new QuiltCloth(ui) { Pick = _ => { border = false; Card(true); ui.App.Sound.Play("ui_ok", .45f); }, Again = _ => Sew(), Done = _ => Card(false), Grew = () => { Card(false); Border(); } }; Add(cloth); Add(shelf); Add(diary); shelf.Picked = _ => Other();
            column = Kit.Column(); column.style.position = Position.Absolute; column.style.top = 14; column.style.bottom = 18; column.style.right = 16; Add(column); bar.style.justifyContent = Justify.SpaceBetween; bar.style.height = 94; strip.style.alignItems = Align.Stretch; strip.style.height = Strip; Add(bar.At(null, 14)); Add(strip.At(null, null, null, 18));

            flags = Kit.Row(); flags.style.justifyContent = Justify.SpaceBetween; flags.style.flexShrink = 0; string[] names = { "Quilt", "Shelf", "Diary" }, icons = { "quilt", "keepsake", "u_credits" }; Color[] colours = { Kit.Red, Kit.Teal, Kit.Orange };
            for (int i = 0; i < 3; i++) { int k = i; var b = new Press(More.Hex("4a3d7c"), () => Turn(k), 18, 6) { focusable = false }; b.Size(92, 88); b.style.flexDirection = FlexDirection.Column; b.Add(lit[i] = new Cloth(colours[i], 18, 0).Fill()); b.Add(Kit.Icon(icons[i], 48)); b.Add(Kit.Text(names[i], 21, Color.white, true, 1.2f)); flags.Add(b); if (i != 1) keys[i / 2] = Key(b, true); }
            shut = new Press(Kit.Plum, Away, 18, 6) { Noise = "", focusable = false }; shut.Size(88, 88); shut.Add(Kit.Icon("u_close", 50)); keys[2] = Key(shut, true);

            purse = Kit.Row(); purse.style.justifyContent = Justify.SpaceBetween; purse.style.flexShrink = 0; string[] cloths = { "7a4a14", "1d6350", "8c2f58" };
            for (int i = 0; i < 3; i++) { var t = new Cloth(More.Hex(cloths[i]), 22, 4, new Color(1, 1, 1, .3f), 5); t.style.flexDirection = FlexDirection.Row; t.style.alignItems = Align.Center; t.style.height = 60; t.style.width = Length.Percent(32); t.Pad(9, 0); t.Add(coins[i] = Kit.Icon(CoinIcons[i], 46)); t.Add(money[i] = Kit.Text("0", 30, Kit.Cream, true, 1.5f).Gap(8)); purse.Add(t); }

            card = new Cloth(More.Hex("fff0d2"), 26, 8, Kit.Red, 9); card.style.flexGrow = 1; card.style.flexShrink = 1; card.style.flexBasis = 0; patchCard = Kit.Column(); patchCard.style.flexGrow = 1; card.Add(patchCard); foreach (var p in new[] { partA, partB }) { p.style.flexShrink = 1; p.style.flexBasis = 0; }
            title = Wrapped("", 34, Kit.Ink, true); level = Kit.Text("", 22, Cocoa); rank = Kit.Column(level, dots); var by = Kit.Column(title, rank.Gap(0, 3)).Gap(18); by.style.flexGrow = 1; by.style.flexShrink = 1; by.style.flexBasis = 0; head = Kit.Row(swatch, by); about = Wrapped("", 22, More.Hex("4a3650")); sums = new Cloth(More.Hex("ecd6a8"), 16, 0, new Color(.55f, .36f, .2f, .35f), 5); sums.Pad(16, 8);
            for (int i = 0; i < 3; i++) { what[i] = Kit.Text("", 21, Cocoa); now[i] = Kit.Text("", 25, Cocoa, true); arrow[i] = new Arrow(26, Kit.Orange).Gap(9, 0, 9); next[i] = Kit.Text("", 27, Leaf, true); var sum = Kit.Row(now[i], arrow[i], next[i]); sum.style.marginLeft = StyleKeyword.Auto; rows[i] = Kit.Row(what[i].Gap(0, 0, 8), sum); rows[i].style.minHeight = 33; sums.Add(rows[i]); }
            hint = Wrapped("", 21, Grape); foreach (var e in new VisualElement[] { head, about, sums, hint }) e.style.flexShrink = 0; push = Kit.Box(); push.style.flexGrow = 1; note = Wrapped("", 23, Berry).Middle();
            Press Sewer(Color c, int i) { var b = new Press(c, Sew, 24, 9) { Noise = "", focusable = false }; bool yes = i == 0; b.style.flexShrink = 0; var line = Kit.Row(Kit.Text("Sew on", yes ? 34 : 28, Color.white, true, 2, Kit.Dark(c, .55f)), (priceIcon[i] = Kit.Icon("seed", yes ? 50 : 38)).Gap(yes ? 18 : 12), (price[i] = Kit.Text("", yes ? 37 : 31, yes ? More.Hex("fff6d0") : Kit.Cream, true, 2, Kit.Dark(c, .55f))).Gap(7)); b.Add(line); if (!yes) { b.style.flexDirection = FlexDirection.Column; b.Add(lack = Kit.Text("", 20, Kit.Cream)); } return b; }
            sewYes = Sewer(More.Hex("ef7d2d"), 0); sewNo = Sewer(More.Hex("9a8fa6"), 1); keys[3] = Key(sewYes);
            otherCard = Kit.Column(); otherCard.style.flexGrow = 1; otherCard.Pad(0, 0); otherCard.style.alignItems = Align.Center; otherCard.style.justifyContent = Justify.Center; card.Add(otherCard); otherCard.With(face = Kit.Icon(null, 230), (otherKind = Kit.Text("", 23, Berry)).Gap(0, 18), (otherName = Wrapped("", 38, Kit.Ink, true).Middle()).Gap(0, 4), (otherText = Wrapped("", 25, More.Hex("4a3650")).Middle()).Gap(0, 12));

            borderCard = new Cloth(More.Hex("3a4fae"), 24, 8, Kit.Honey, 8); borderCard.Pad(24, 15); borderCard.style.paddingBottom = 19; borderCard.style.flexShrink = 0; borderCard.Add(borderTitle = Kit.Text("", 28, Kit.Cream, true, 1.8f)); borderCard.Add((borderText = Wrapped("", 21, More.Hex("dfe6ff"))).Gap(0, 4));
            Press Grower(string say, Color c, out Label p) { var b = new Press(c, Widen, 22, 8) { Noise = "", focusable = false }; b.style.flexShrink = 0; b.Add(Kit.Text(say, 28, Color.white, true, 1.8f, Kit.Dark(c, .5f))); b.Add(Kit.Icon("spool", 46).Gap(14)); b.Add(p = Kit.Text("", 32, Color.white, true, 1.8f, Kit.Dark(c, .5f)).Gap(6)); borderCard.Add(b); return b; } growYes = Grower("Sew it round", More.Hex("d6457c"), out borderPrice); growNo = Grower("Not yet", More.Hex("5d6aa8"), out borderLack);
            // the panel's own way of moving the focus would only get in the way here
            RegisterCallback<NavigationMoveEvent>(e => { e.StopPropagation(); focusController?.IgnoreEvent(e); }, TrickleDown.TrickleDown); RegisterCallback<NavigationSubmitEvent>(e => e.StopPropagation(), TrickleDown.TrickleDown);
        }

        static Label Wrapped(string text, float size, Color c, bool fat = false) { var l = Kit.Text(text, size, c, fat); l.style.whiteSpace = WhiteSpace.Normal; return l; }
        static Label Key(VisualElement on, bool top = false) { var l = Kit.Text("", 20, Kit.Cream).Middle(); l.style.backgroundColor = Kit.Night; l.style.borderTopLeftRadius = l.style.borderTopRightRadius = l.style.borderBottomLeftRadius = l.style.borderBottomRightRadius = 8; l.Pad(8, 1); on.Add(top ? l.At(null, -9, -9) : l.At(null, null, -8, -8)); return l; }

        public void Enter(Valley v) { this.v = v; g = v.G; Open = false; closing = -1; ui.Hud.style.opacity = 1; this.Show(false); cloth.Enter(g); g.Changed += () => stale = true; }

        // ---- opening and closing -----------------------------------------------------------------------

        public void Unroll()
        {
            if (g == null || Open && closing < 0 || Time.unscaledTime - closedAt < .15f) return; if (!QuiltArt.Ready) QuiltArt.Finish(); Open = true; closing = -1; openedAt = Time.frameCount; this.Show(true); ui.Hud.style.opacity = 0; width = 0; border = stale = false; for (int i = 0; i < 3; i++) { counted[i] = g.Purse((Coin)i); Money(i); }
            page = 0; First(); Fit(); cloth.Open(); ui.App.Sound.Play("quilt_open", .85f); Turn(0, true); column.Tween(.34f, k => Slide(Ease.OutBack(k, 1.1f))); this.Tween(.2f, k => { if (closing < 0) style.backgroundColor = new Color(Dusk.r, Dusk.g, Dusk.b, Dim * k); });
        }

        /// <summary>What to look at first: the last choice if it can have another level, or else something that can.</summary>
        void First() { var to = cloth.Sel; if (g.Ask(to) != Game.Can.Yes) { if (!g.Visible(to)) to = P.Stuffing; foreach (var p in Patches.All) if (g.Ask(p.Id) == Game.Can.Yes) { to = p.Id; break; } } cloth.Choose(to); }

        /// <summary>The player puts it away: it rolls up first. Until then the game stays quiet, so the key that closed it does nothing else.</summary>
        public void Away() { if (!Open || closing >= 0) return; closing = 0; closedAt = Time.unscaledTime; cloth.Roll(); ui.App.Sound.Play("quilt_close", .7f); }
        /// <summary>Gone at once.</summary>
        public void Close() { if (Open) Controls.Quiet(); Open = false; closing = -1; ui.Hud.style.opacity = 1; this.Show(false); }

        /// <summary>Turns to a page: 0 the quilt, 1 the shelf, 2 the diary.</summary>
        public void Turn(int to, bool quiet = false)
        {
            if (to < 0 || to > 2 || page == to && !quiet) return; page = to; border = false; for (int i = 0; i < 3; i++) lit[i].Show(i == to); cloth.Show(to == 0); shelf.Show(to == 1); diary.Show(to == 2); patchCard.Show(to == 0); otherCard.Show(to != 0); borderCard.Show(to == 0); if (low) { Hang(); cloth.Free = Room; } if (!quiet) { ui.App.Sound.Play("slide", .35f, 1.2f); card.Bounce(.05f); }
            if (to == 0) { Card(false); Border(); } else if (to == 1) { shelf.Lay(g, Room); shelf.Choose(shelf.Sel); shelf.PopIn(); } else { diary.Thaw = v.Thaw; diary.Lay(g, Room); diary.PopIn(); Face("coalby", "mitt"); otherKind.Say("Coalby says"); otherName.Show(false); otherText.Say(diary.Remark()); }
        }

        /// <summary>Places everything for this shape of screen. With a bigger interface the panel has fewer points than the quilt needs, so it is drawn a little smaller then.</summary>
        void Fit() { float w = ui.Root.resolvedStyle.width, h = ui.Root.resolvedStyle.height; var e = ui.Menus.Edge(); if (!(w > 100) || Mathf.Abs(w - width) < 1 && Mathf.Abs(h - height) < 1 && e == edge) return; width = w; height = h; edge = e; float k = Mathf.Min(1, h / 900); w /= k; h /= k; e /= k; style.width = w; style.height = h; style.scale = new Scale(new Vector3(k, k, 1)); room = new Vector2(w, h); notch = e; col = w < 1300 ? 372 : w < 1500 ? 388 : w < 1750 ? 404 : 452; column.style.width = col; column.style.right = strip.style.right = bar.style.right = 16 + e.y; bar.style.left = strip.style.left = 16 + e.x; low = w < h * 1.5f; hung = false; Hang(); cloth.Free = Room; if (page == 1) shelf.Lay(g, Room); else if (page == 2) diary.Lay(g, Room); }
        Vector2 room, notch; float col; const float Strip = 200;
        /// <summary>What is left for the quilt, or for the page that is open.</summary>
        Rect Room => flat ? new Rect(12 + notch.x, 106, room.x - 24 - notch.x - notch.y, room.y - 106 - Strip - 28) : new Rect(12 + notch.x, low ? 122 : 14, room.x - col - 40 - notch.x - notch.y, room.y - (low ? 136 : 28));

        /// <summary>Hangs up everything around the quilt. There are two ways: one column on the right, or tabs and purse in a bar at the top and the cards in a strip at the bottom, so that the quilt gets the whole width. The shelf and the diary need height more than width: they keep their card at the side.</summary>
        void Hang()
        {
            bool f = low && page == 0; if (hung && f == flat) return; hung = true; flat = f; void To(VisualElement on, params VisualElement[] all) { foreach (var e in all) on.Add(e); }
            if (low) { To(bar, flags, purse, shut); flags.style.width = 300; purse.style.width = Mathf.Clamp(room.x - notch.x - notch.y - 32 - 300 - 88 - 40, 380, 500); purse.Gap(); } else { flags.style.width = StyleKeyword.Auto; purse.style.width = StyleKeyword.Auto; To(flags, shut); To(column, flags, purse.Gap(0, 15)); }
            if (flat) To(strip, card.Gap(), borderCard.Gap(14)); else To(column, card.Gap(0, low ? 0 : 15), borderCard.Gap(0, 17)); bar.Show(low); strip.Show(flat); column.style.top = low ? 122 : 14; card.Pad(flat ? 24 : 26, flat ? 15 : 21); sums.Pad(16, flat ? 6 : 8); float all = room.x - notch.x - notch.y - 32; bool slim = flat && all < 1060; borderCard.style.width = !flat ? StyleKeyword.Auto : slim ? 290 : 336; borderText.style.fontSize = flat ? 19 : 21; borderCard.style.justifyContent = flat ? Justify.Center : Justify.FlexStart;
            patchCard.style.flexDirection = flat ? FlexDirection.Row : FlexDirection.Column; partA.RemoveFromHierarchy(); partB.RemoveFromHierarchy(); swatch.Show(!slim); rank.style.flexDirection = flat ? FlexDirection.Row : FlexDirection.Column; dots.style.flexGrow = flat ? 1 : 0; dots.Gap(flat ? 14 : 0, flat ? 0 : 5); about.style.fontSize = flat ? 20 : 22; hint.style.fontSize = flat ? 20 : 21; var by = head[1]; by.Gap(slim ? 0 : 18); partA.style.flexGrow = !flat ? 0 : slim ? 1 : 1.16f; partB.style.flexGrow = flat ? 1 : 0; head.style.alignItems = flat ? Align.FlexStart : Align.Center; partA.style.justifyContent = flat ? Justify.Center : Justify.FlexStart;
            if (flat) { To(by, title, rank, about.Gap(0, 6), hint.Gap(0, 4)); To(partA, head); To(partB, sums.Gap(), push, note.Gap(0, 4, 0, 8), sewYes.Gap(0, 8), sewNo.Gap(0, 8)); To(patchCard, partA, partB.Gap(22)); } else To(patchCard, head, about.Gap(0, 11), sums.Gap(0, 11), hint.Gap(2, 7), push, note.Gap(0, 6, 0, 12), sewYes.Gap(0, 8), sewNo.Gap(0, 8));
            sewYes.style.height = sewNo.style.height = flat ? 72 : 92; growYes.style.height = growNo.style.height = flat ? 64 : 88; foreach (var b in new[] { growYes, growNo }) { b[0].style.fontSize = slim ? 24 : flat ? 26 : 28; b[1].Gap(slim ? 6 : flat ? 8 : 14); } priceIcon[0].Gap(slim ? 6 : 18); borderTitle.style.fontSize = slim ? 25 : 28; growYes.Gap(0, flat ? 6 : 10); growNo.Gap(0, flat ? 6 : 10); float inside = all - (slim ? 290 : 336) - 14 - 48 - 22; titleRoom = flat ? inside * (slim ? .5f : .537f) - (slim ? 0 : 124) : col - 176; sumRoom = flat ? inside * (slim ? .5f : .463f) - 32 : col - 84; if (g != null) Border();
        }
        /// <summary>0: everything around the quilt is out of sight, 1: in its place.</summary>
        void Slide(float k) { column.style.translate = new Translate((1 - k) * 460, 0); bar.style.translate = new Translate(0, (k - 1) * 130); strip.style.translate = new Translate(0, (1 - k) * 270); }

        // ---- the card ----------------------------------------------------------------------------------

        static string Coins(Coin c, int n) => (c == Coin.Seed ? "sunseed" : c == Coin.Button ? "button" : "spool") + (n == 1 ? "" : "s");

        void Card(bool fresh)
        {
            var id = cloth.Sel; var p = Patches.Get(id); int n = g.Level(id); var can = g.Ask(id); bool guess = !g.Visible(id) && n == 0, gold = p.Square == Square.Masterworks; cloth.Seen(id); if (fresh) swatch.Bounce(.14f);
            swatch.Set(guess ? gold ? QuiltArt.GoldGuess : QuiltArt.Guess : n > 0 ? QuiltArt.Of(id) : gold ? QuiltArt.GoldLinen : QuiltArt.Linen, guess ? null : p.Icon, n > 0 ? Color.white : new Color(.80f, .84f, 1, .62f)); title.Say(guess ? "Who knows" : p.Name); float fits = titleRoom / (title.text.Length * .6f); title.style.fontSize = fits < 25 ? 28 : Mathf.Min(34, fits); level.Say(guess ? $"Waits for size {p.Size[0]}" : n >= p.Levels ? p.Levels == 1 ? "Sewn on" : p.Levels == 2 ? "Both sewn on" : $"All {p.Levels} sewn on" : n == 0 ? "Not sewn on yet" : $"Level {n} of {p.Levels}"); dots.Set(n, guess ? 0 : p.Levels);
            about.Say(guess ? "Only a chalk mark so far. It gets its cloth when the Quilt has grown." : p.About); sums.Show(!guess); if (!guess) { QuiltSums.Fill(g, id, lines); for (int i = 0; i < 3; i++) { bool on = i < lines.Count; rows[i].Show(on); if (!on) continue; var l = lines[i]; bool more = l.Next != null; what[i].Say(l.What); now[i].Say(l.Now); arrow[i].Show(more); next[i].Show(more); if (more) next[i].Say(l.Next); bool wordy = l.Now.Length > 7; now[i].style.fontSize = wordy ? 21 : 25; next[i].style.fontSize = wordy ? 22 : 27; bool two = more && (l.What.Length + l.Now.Length + l.Next.Length) * (wordy ? 10.8f : 11.4f) + 48 > sumRoom; rows[i].style.flexDirection = two ? FlexDirection.Column : FlexDirection.Row; rows[i].style.alignItems = two ? Align.FlexStart : Align.Center; rows[i][1].style.alignSelf = two ? Align.FlexEnd : Align.Center; now[i].style.color = more ? Cocoa : Leaf; } }
            string how = guess ? null : How(id); hint.Show(how != null); if (how != null) hint.Say(how); if (flat && how != null) { if (about.text.Length > 72) { partB.Insert(1, hint.Gap(4, 4)); hint.Show(lines.Count < 2); } else head[1].Add(hint.Gap(0, 4)); } sewYes.Show(can == Game.Can.Yes); sewNo.Show(can == Game.Can.Poor); string say = null;
            if (can is Game.Can.Yes or Game.Can.Poor) { int cost = p.Price[n], more = cost - g.Purse(p.Coin); for (int i = 0; i < 2; i++) { price[i].Say(cost.ToString()); Kit.Show(priceIcon[i], CoinIcons[(int)p.Coin]); } if (more > 0) lack.Say($"{more} more {Coins(p.Coin, more)}, and it is yours"); }
            else if (!guess) say = can == Game.Can.Locked ? $"Sew on {Patches.Get(p.After.Value).Name} first" : can == Game.Can.Small ? $"The next level waits for size {p.Size[n]}" : g.S.mode == Mode.HighSummer ? "Sewn on before breakfast" : "Nothing left to sew here";
            note.Show(say != null); if (say != null) note.Say(say); note.style.color = can == Game.Can.Full ? Leaf : Grape;
        }

        /// <summary>How to use a trick, with the key for what is in the player's hands.</summary>
        static string How(P p)
        {
            if (p == P.BellyFlop) return "Punch while falling"; if (p == P.Bellows) return "Ring the bell in the square"; if (Controls.Now == Controls.Kind.Touch) return p == P.SteamHop ? "Tap jump again in the air" : null;
            return p switch { P.FlashBoil => $"Press {Controls.Key(Act.Flash)} with chips in the basket", P.SteamHop => $"Press {Controls.Key(Act.Jump)} again in the air", P.BigToot => $"Press {Controls.Key(Act.Toot)} to toot", P.Backdraft or P.PocketSun => $"Press {Controls.Key(Act.Fire)} to spit", _ => null };
        }

        void Sew()
        {
            if (page != 0 || cloth.Busy || closing >= 0) return; var id = cloth.Sel; var p = Patches.Get(id); int n = g.Level(id), c = (int)p.Coin; var can = g.Ask(id);
            if (can == Game.Can.Yes) { int cost = p.Price[n]; g.Sew(id); cloth.Stitch(id, cloth.WorldToLocal(coins[c].worldBound.center), CoinIcons[c], cost); sewYes.Bounce(.10f); coins[c].Bounce(.3f); Card(false); Border(); return; }
            ui.App.Sound.Play("ui_no", .5f); if (can == Game.Can.Poor) { price[1].Wiggle(14); priceIcon[1].Wiggle(14); sewNo.Wiggle(3); money[c].Bounce(.3f); } else note.Wiggle(4);
        }

        // ---- the next border ---------------------------------------------------------------------------

        void Border()
        {
            int size = g.S.size, cost = g.NextSizePrice; bool full = size >= Game.MaxSize, sun = g.NeedsSignal, yes = g.CanGrow; int few = full || sun ? 0 : g.PatchesShort; growYes.Show(yes); growNo.Show(!full && !sun && !yes && few == 0); bool airy = !flat && (full || sun || few > 0); borderCard.Pad(24, airy ? 27 : flat ? 15 : 20); borderCard.style.paddingBottom = airy ? 27 : 19;
            if (full) { int all = 0; foreach (var p in Patches.All) all += p.Levels; int left = all - g.Owned; borderTitle.Say(left <= 0 ? "Not a hole left" : "Big enough for two"); borderText.Say(g.S.mode == Mode.HighSummer ? "High Summer: every patch is sewn on. Go and show the ice." : left <= 0 ? "Every piece is sewn on. Coalby is a little proud." : $"The Quilt has its full size. {left} {(left == 1 ? "piece is" : "pieces are")} still missing."); return; }
            int fresh = 0, more = 0; foreach (var p in Patches.All) foreach (int s in p.Size) if (s == size + 1) { if (s == p.Size[0]) { fresh++; break; } more++; } borderTitle.Say("Next border"); borderPrice.Say(cost.ToString()); borderLack.Say($"{g.S.spools} of {cost}");
            borderText.Say(sun ? "The Sun has to see this first. Climb to the top of the Sunstalk and toot." : few > 0 ? $"Sew on {few} more {(few == 1 ? "piece" : "pieces")} first. A border needs something to hold on to." : size + 1 == Game.MaxSize ? "The last one. It brings the Masterworks." : $"{fresh} new {(fresh == 1 ? "patch" : "patches")}, {more} more {(more == 1 ? "level" : "levels")}, {(flat ? "a bigger warm place." : "and a bigger warm place at home.")}");
        }

        void Widen() { if (page != 0 || cloth.Busy || closing >= 0 || cloth.Rolling) return; if (!g.Grow()) { ui.App.Sound.Play("ui_no", .5f); growNo.Wiggle(3); borderLack.Wiggle(10); money[2].Bounce(.3f); return; } border = false; cloth.Grow(); coins[2].Bounce(.3f); Border(); Card(false); }

        // ---- keepsakes and neighbours ------------------------------------------------------------------

        void Other()
        {
            int i = shelf.Sel; string pic, or, kind, who, say; if (i < 18) { or = "keepsake"; var k = Keepsakes.All[i]; bool mine = g.Has(k.Id); pic = mine ? "k_" + k.Model : "u_question"; kind = mine ? "Keepsake" : "Under a cloth"; who = mine ? k.Name : "Something"; say = mine ? k.Told : $"Still out there. It was last seen near {Plan.The(Plan.Keeps[i].Heap)}."; }
            else { or = "u_hug"; i -= 18; var (model, name, line) = Neighbour.All[i]; bool free = g.S.neighbours[i]; pic = free ? "n_" + model : "u_question"; kind = free ? "Neighbour" : "An empty hoop"; who = free ? name : "Somebody"; say = free ? "“" + line + "”" : $"Still frozen, somewhere near {Plan.The(Plan.Neighbours[i].Heap)}. Help is worth a spool."; }
            Face(pic, or); otherKind.Say(kind); otherName.Show(true); otherName.Say(who); otherText.Say(say); face.Bounce(.1f);
        }
        void Face(string icon, string or) => Kit.Show(face, QuiltPage.Or(icon, or));

        // ---- every frame -------------------------------------------------------------------------------

        float again; Vector2Int hold;
        public void Tick(float dt)
        {
            Fit(); if (stale && closing < 0) { stale = false; cloth.Look(); if (page == 0) { Card(false); Border(); } } if (page == 0) cloth.Tick(dt); for (int i = 0; i < 3; i++) { float to = g.Purse((Coin)i); if (counted[i] == to) continue; int before = (int)counted[i]; counted[i] = Mathf.Abs(to - counted[i]) < .6f ? to : Mathf.Lerp(counted[i], to, Ease.Towards(9, dt)); if ((int)counted[i] == before && counted[i] != to) continue; Money(i); ui.App.Sound.Play("coin_count", .22f, 1.1f); }
            if (closing >= 0) { closing += dt; float k = Mathf.Clamp01(closing / .3f); Slide(1 - Ease.InCubic(k)); style.backgroundColor = new Color(Dusk.r, Dusk.g, Dusk.b, Dim * (1 - k)); shelf.style.opacity = diary.style.opacity = 1 - k; if (k >= 1) { shelf.style.opacity = diary.style.opacity = 1; Close(); } return; }
            bool pad = Controls.Now == Controls.Kind.Pad, touch = Controls.Now == Controls.Kind.Touch; Hint(0, touch ? null : pad ? "LB" : Controls.Key(Act.Flash)); Hint(1, touch ? null : pad ? "RB" : Controls.Key(Act.Use)); Hint(2, touch ? null : pad ? "B" : "Tab"); Hint(3, touch || border ? null : pad ? "A" : "Enter"); growYes.Thread = growNo.Thread = !border ? new Color(1, 1, 1, .75f) : Mathf.Repeat(Time.unscaledTime, .6f) < .3f ? Kit.Honey : Color.white; cloth.Marked = !border; if (Time.frameCount > openedAt + 1) Keys(dt);
        }
        /// <summary>Says how much is in a purse. A long number takes some room from the other two.</summary>
        void Money(int i) { money[i].Say(More.Short(Mathf.RoundToInt(counted[i]))); money[i].style.fontSize = money[i].text.Length > 3 ? 27 : 30; float all = 0; foreach (var m in money) all += Share(m); for (int k = 0; k < 3; k++) money[k].parent.style.width = Length.Percent(96 * Share(money[k]) / all); static float Share(Label m) => m.text.Length > 3 ? 1.45f : 1; }
        void Hint(int i, string key) { keys[i].Show(key != null); if (key != null) keys[i].Say(key); }

        void Keys(float dt)
        {
            var k = Keyboard.current; var p = Gamepad.current; Vector2Int go = default, held = default; bool act = false, shut = false; int turn = 0;
            if (k != null)
            {
                if (k.upArrowKey.isPressed || k.wKey.isPressed) held.y = -1; else if (k.downArrowKey.isPressed || k.sKey.isPressed) held.y = 1; else if (k.leftArrowKey.isPressed || k.aKey.isPressed) held.x = -1; else if (k.rightArrowKey.isPressed || k.dKey.isPressed) held.x = 1;
                act |= k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame; shut |= k.escapeKey.wasPressedThisFrame || k.tabKey.wasPressedThisFrame || k.bKey.wasPressedThisFrame; if (k.qKey.wasPressedThisFrame || k.pageUpKey.wasPressedThisFrame) turn--; if (k.eKey.wasPressedThisFrame || k.pageDownKey.wasPressedThisFrame) turn++;
            }
            if (p != null)
            {
                var s = p.leftStick.ReadValue(); if (s.magnitude > .55f) held = Mathf.Abs(s.x) > Mathf.Abs(s.y) ? new Vector2Int(s.x > 0 ? 1 : -1, 0) : new Vector2Int(0, s.y > 0 ? -1 : 1); if (p.dpad.up.isPressed) held = new Vector2Int(0, -1); if (p.dpad.down.isPressed) held = new Vector2Int(0, 1); if (p.dpad.left.isPressed) held = new Vector2Int(-1, 0); if (p.dpad.right.isPressed) held = new Vector2Int(1, 0);
                act |= p.buttonSouth.wasPressedThisFrame; shut |= p.buttonEast.wasPressedThisFrame || p.selectButton.wasPressedThisFrame; if (p.leftShoulder.wasPressedThisFrame) turn--; if (p.rightShoulder.wasPressedThisFrame) turn++;
            }
            if (held != hold) { hold = held; again = .34f; go = held; } else if (held != default && (again -= dt) < 0) { again = .11f; go = held; }   // a held direction repeats
            if (shut) { Away(); return; } if (turn != 0) Turn((page + turn + 3) % 3); if (go != default) Go(go.x, go.y); if (act) Enter();
        }

        /// <summary>One step: from patch to patch, and from the edge of the quilt that is next to it to the button for the next border. y goes down.</summary>
        public void Go(int x, int y)
        {
            if (cloth.Busy) return; bool moved = false; if (page == 1) moved = shelf.Step(x, y); else if (page == 0 && border) { if (x < 0 || y < 0) { border = false; moved = true; } } else if (page == 0 && cloth.Step(x, y)) { moved = true; Card(true); } else if (page == 0 && (low ? y > 0 : x > 0) && (growYes.Shown() || growNo.Shown())) { border = moved = true; (growYes.Shown() ? growYes : growNo).Bounce(.08f); } if (moved) ui.App.Sound.Play("ui_move", .35f);
        }
        /// <summary>Enter, space or A.</summary>
        public void Enter() { if (page != 0) return; if (border) Widen(); else Sew(); }
        public QuiltCloth Cloth => cloth; public QuiltShelf Shelf => shelf;
    }

    /// <summary>The levels of a patch as a row of buttons.</summary>
    public class QuiltLevels : VisualElement
    {
        readonly Loom loom = new Loom(); int have, all;
        public QuiltLevels() { pickingMode = PickingMode.Ignore; style.height = 28; generateVisualContent += c => { if (!QuiltArt.Sheet) return; loom.Start(c); loom.With(QuiltArt.Sheet); float s = Mathf.Min(28, resolvedStyle.width / Mathf.Max(1, all)); for (int i = 0; i < all; i++) loom.Spin(new Vector2(s * (i + .5f), 14), s * 1.02f, s * 1.02f, i * 40, i < have ? QuiltArt.Button : QuiltArt.Hole, i < have ? (Color32)Kit.Honey : (Color32)More.Hex("a08a9c")); loom.Cut(); }; }
        public void Set(int have, int all) { if (this.have == have && this.all == all) return; this.have = have; this.all = all; MarkDirtyRepaint(); }
    }
}
