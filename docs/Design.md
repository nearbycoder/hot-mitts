# HOT MITTS: design

> The sun has overslept. Again. This time the whole valley froze solid.
> Only one thing in Dapplebrook is still warm: **Coalby**, a small potbelly stove with two very large oven mitts. So he does what any stove would do. He punches winter in the face.

A third-person 3D incremental game. Punch ice into chips, boil chips into puffs, feed the puffs to a giant plant, spend its seeds on a patchwork quilt of upgrades, and go from tapping one ice cube to popping whole glaciers. The valley you clear turns into spring under your feet. About 75 to 100 minutes to the end, plus two extra modes.

## Pillars

1. **Every punch feels good.** Hit-stop, squash, glowing cracks, ice that chimes, chips that bounce. It must be fun with zero upgrades.
2. **Ten times stronger every ten minutes.** One block, then five, then a whole heap at once.
3. **Warmth is the leash.** You cool down away from the hearth. Each upgrade lets you go a little further.
4. **The world is the progress bar.** Where the ice goes, grass and flowers come. Blizzard turns to snowfall, to drizzle, to sun.
5. **Cosy and funny.** Nothing dies. When Coalby freezes he is carried home.

## Words

| Thing | Name | Notes |
|---|---|---|
| Player | **Coalby** | potbelly stove, floating oven mitts, chimney that wags |
| Place | **Dapplebrook** | a small round valley, about 240 m across, village square in the middle |
| What you break | **ice blocks** | Frost, Blue Ice, Deep Ice, Old Ice: tougher and richer further out |
| Raw material | **chips** | fly out of broken ice, carried in the basket |
| First machine | **the Kettle** | boils 10 chips into 1 puff |
| Refined | **puffs** | fat little steam balls with sleepy faces, carried in a net |
| Second machine | **the Sunstalk** | drinks 3 puffs, grows a leaf, drops a seed |
| Main currency | **sunseeds** | buy Mitts and Tricks |
| Rare currency 1 | **spools** (thread) | from freeing Neighbours; they make the quilt bigger |
| Rare currency 2 | **buttons** | from iced-in Hampers; they buy Helpers and Contraptions |
| Upgrades | **the Quilt** | each upgrade is a patch you sew on; 7 sizes |
| Energy | **warmth** | a row of glowing coals; refills in the hearth's ring of light |
| Short energy | **puff** (breath) | punching and sprinting use it, comes back in a second or two |
| Scan | **the Toot** | Coalby's steam whistle; a ring of sound reveals what is under the ice |
| Goal | wake **the Sun** | a huge dozing sun in a nightcap behind the hills |

Freezing: the mitts droop, the screen frosts over, *clonk*. A dandelion seed carries him home. What he carried stays behind in a bundle he can pick up again.

## The loop

`ice → chips → Kettle → puffs → Sunstalk → sunseeds → Quilt → bigger punches`

- Kettle: 10 chips = 1 puff. Batches take a few seconds at first.
- Sunstalk: 3 puffs = 1 sunseed and 0.45 m of growth. Its leaves are stairs. From the top, Coalby can float off on a **dandelion**, so a taller stalk is a longer glide: feeding it also opens the map.
- Progress is the share of the valley's ice that is gone: **Thaw %**.

## The Quilt

Sizes 1 to 7. Sewing on the next border costs **1, 2, 2, 3, 3, 3 spools** (14 of the 16 in the valley, so two neighbours can be skipped). A border also needs enough patches to hold on to: **8, 16, 26, 36, 48, 62** pieces sewn on. That keeps the pace steady whatever the player buys first. At sizes 3 and 6 the new border only unrolls after Coalby climbs the Sunstalk and toots at the Sun, who opens one eye a little further each time.

Number in brackets: quilt size at which that level appears.

**Mitts** (sunseeds)

| Patch | Levels | Effect per level |
|---|---|---|
| Stuffing | 5 (1,1,2,4,6) | punch damage 1 → 2 → 4 → 8 → 16 → 32, mitts visibly bigger |
| Deep Breath | 6 | breath and its recovery |
| Coal Scuttle | 8 | one more coal of warmth (each 7.5 s) |
| Basket | 8 | carries 10 → 20 → 35 → 60 → 100 → 170 → 300 → 500 → 900 chips |
| Puff Net | 8 | carries 1 → 2 → 4 → 7 → 12 → 25 → 60 → 150 → 400 puffs |
| Updraft | 3 | pulls chips in from further away |
| Crackle | 6 | cracks jump to 1, 2, 3, 5, 8, 12 more blocks |
| Quick Hands | 3 | punches faster |
| Warm Boots | 3 | runs faster |

**Tricks** (sunseeds)

| Patch | Levels | Effect |
|---|---|---|
| Flash Boil `Q` | 1 + 2 cooldown | turns every chip carried into puffs on the spot |
| Steam Hop `Space` in the air | 3 + 2 cooldown | a blast of steam: higher, and warms the ice below |
| Big Toot | 2 | further; longer marks |
| Backdraft `R` | 1 + 3 cooldown | throws a fireball that bursts the ice around it |
| Pocket Sun | 1 (after Backdraft) | the fireball becomes a tiny sun that pulls ice in and turns it into puffs |
| Second Helping | 1 | Pocket Sun twice as wide |
| Popcorn | 1 | it bursts into three popping kernels |
| Belly Flop | 1, late | punch while falling from high up: the higher the fall, the bigger the crater |
| Heat Wave | 1, late | every punch sends a wave of hot air through the ice |

**Helpers** (buttons): kitchen things that woke up. They nap when their warmth runs out. **Give them a hug** to wake them.

| Helper | Count | Job | Extra patches |
|---|---|---|---|
| **Toastie**, a toaster | 5 | hops up to ice and pops it with toast | Browning (damage, 4), Crumbs (crackle, 3) |
| **Cuppa**, a teacup | 5 | carries chips to the Kettle | Saucers (load, 3) |
| **Moka**, a coffee pot | 4 | boils loose chips into puffs where they lie | Espresso (instant, 1) |
| **Picnic**, a basket on legs | 3 | carries puffs to the Sunstalk | Second Lid (load, 3) |
| all | | | Marching Song (speed, 3), Thermos (warmth, 2), Homeward (hop home, 1) |

**Contraptions** (buttons): Big Kettle (batch 10 → 20 → 30 → 40 → 60 chips, 4), the Great Bellows (sucks loose chips and puffs home from far away: 1 + pull 2 + cooldown 2 + by itself 1), Clockwork Geysers (1), Whistling Kettle (instant, 1).

**Masterworks** appear when the quilt is size 7: four golden patches for 320 to 500 sunseeds. Endless Summer (Pocket Suns send everything straight to the machines), Never Nap (helpers never tire), Hurricane (Bellows recharge 4x faster), Golden Mitts (double damage, and they are gold).

Cost curve for Mitts levels: 1, 3, 6, 11, 17, 24, 36, 55, with Belly Flop at 150 and Heat Wave at 180.

## The valley

- **Square** (radius 16 m): hearth in the middle, its warm ring, Kettle, Sunstalk, Quilt stand, Great Bellows. Freed neighbours move in.
- **Heaps** of ice all around, tougher and taller with distance. Ring 1 (20 to 45 m) Frost, ring 2 (45 to 75 m) Blue Ice, ring 3 (75 to 100 m) Deep Ice, and the **Glacier** along the north wall, Old Ice.
- Under the ice: cottages, a windmill, a bandstand, a greenhouse, a clock tower, an orchard, a stream and a duck pond. Clearing a place wakes it up: lamps go on, the windmill turns, the stream runs.
- **Six geysers**, plugged with iron lids. Sunseeds (7 for the first, 30 for the last) lift the lid and let one blow: it cracks the blocks around it, harder with a stronger punch, and throws the chips up. Then it needs to build up again.
- **Sixteen neighbours**, frozen mid-pose. Each needs a small puzzle solved to thaw them out, after the ice around them is gone.
- **Twenty hampers** frozen in deep places.
- **Eighteen keepsakes**, each with a permanent effect, shown on the village mantelpiece.

## Puzzles

Short (10 to 30 s), forgiving, each kind appears about twice and gets a harder second version.

1. **Simmer**: hold to heat, let go to cool; keep the needle in the green for a few seconds while the green moves.
2. **Pipe Dream**: turn chimney pipes until smoke can flow from the stove to the frozen neighbour.
3. **Birds on a Wire**: five birds sing a tune, sing it back.
4. **Thin Ice**: skate over every tile exactly once.
5. **Mitten Pairs**: find matching mittens on the washing line.
6. **Slide**: push an ice block that only stops when it hits something; get it onto the grate.
7. **Whistle Stop**: steam rises in the whistle; let go inside the band, three in a row, faster each time.
8. **Log Stack**: logs swing past; drop them so the pile stays up.

## Keepsakes (18)

Snow Globe, Left Skate, Brass Bell, Lucky Horseshoe, Wind-up Duck, Pocket Watch, Good Spoon, Blue Teapot, Tin Soldier, Red Kite, Music Box, Jam Jar, Marble, Garden Gnome, Harmonica, Wool Sock, Lantern, Grandma's Whisk.

## How the world thaws

| Thaw | Sky and weather | Sound |
|---|---|---|
| 0 % | blizzard, 45 m of sight, deep blue dusk | wind, celesta, low strings |
| 15 % | heavy snow, violet light | + soft bass |
| 35 % | light snow, first patches of sky | + brushes, clarinet |
| 55 % | drizzle, wet greens, rainbows | + guitar |
| 75 % | broken sun, birds, butterflies | + whistle tune, hand claps |
| 95 % | full spring | everybody plays |

Locally, snow melts where blocks are gone: first wet earth, then grass, then flowers.

## The end

At 100 % the Sun is nearly awake. Climb the Sunstalk, toot. The nightcap flies off, light rolls over the valley, everything blooms at once, the neighbours dance in the square. Credits over the summer valley, then free play.

## Other modes (after the first clear)

- **High Summer**: every patch and keepsake from the start. Clear the valley as fast as you can. Badge under 12 minutes.
- **The Long Night**: one spare dandelion. The hearth wants fuel every ten minutes (seeds, then buttons, then spools, rising), twelve nights. If it goes out, or Coalby freezes a second time, winter wins.

## What we do better than others in the genre

- Pick things up by walking near them, never by clicking each one.
- Third person: you see your upgrades on Coalby (bigger mitts, fuller basket, glowing belly).
- Nothing is blocked by a single hard puzzle.
- Clearing the last bits is never a chore: under 3 % left in a heap and the rest shatters by itself; the Toot points at the nearest remaining ice.
- Plays with keyboard and mouse, gamepad or touch, in the browser and as an app.
