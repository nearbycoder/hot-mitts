<p align="center"><a href="https://nearbycoder.github.io/hot-mitts/"><img src="web/pictures/logo-small.webp" width="360" alt="Hot Mitts"></a></p>

<p align="center"><b>The sun has overslept. Punch winter until it wakes up.</b></p>

<p align="center">
  <a href="https://nearbycoder.github.io/hot-mitts/play/">Play in the browser</a> ·
  <a href="https://nearbycoder.github.io/hot-mitts/">Website</a> ·
  <a href="https://github.com/nearbycoder/hot-mitts/releases/latest">Download for Windows, macOS, Linux, Android and iOS</a>
</p>

![Coalby in front of a heap of ice](web/pictures/shot-1.webp)

Coalby is a small potbelly stove with two very large oven mitts, and his valley has frozen solid. He punches ice into chips, the Kettle boils the chips into puffs, the puffs feed a giant plant, and its seeds buy patches for a quilt of 44 different patches. He starts by tapping one block at a time and ends by popping whole glaciers, while the valley turns into spring under his feet.

One valley of 11,756 blocks of ice, sixteen frozen neighbours with a small puzzle each, four kinds of kitchen helpers who need a hug now and then, eighteen keepsakes and one very sleepy Sun. The story takes two hours or so. After that there is High Summer, against the clock, and the Long Night, with one spare dandelion and a hungry hearth.

## How to play

| | Keyboard and mouse | Gamepad | Touch |
|---|---|---|---|
| Walk, look | `W A S D`, mouse | sticks | left thumb, right thumb |
| Punch | left mouse button, keep it down | `RT` | the big mitt |
| Jump, float | `Space`, keep it down to float | `A` | arrow |
| Use, hug | `E` | `X` | the hand, when it is there |
| Toot: shows what the ice hides | `F` | `Y` | whistle |
| Open the quilt | `Tab` | `View` | quilt |
| Tricks, once sewn on | `Q`, `R` or right mouse button | `LB`, `RB` | pot, flame |

Chips, puffs and seeds hop to Coalby when he is near, and he pours and feeds by himself when he stands at the machines. The game saves by itself, on the device.

The Mac app is for Apple silicon (M1 or newer); on an Intel Mac, play in the browser. On a phone, hold the browser version sideways.

## Build it

Made with **Unity 7** (7000.0.0b1). Open `game/` in the editor and press Play, or use the scripts, which run Unity without a window. They are written for Linux; on Windows or a Mac, use the editor.

```sh
tools/check.sh             # compile the scripts in a few seconds
tools/editor.sh start      # a windowless editor; tools/look.sh and friends talk to it
tools/build.sh web linux   # or windows, mac, android, ios, ios-simulator; no names: everything
tools/package.sh           # archives and checksums for a release
tools/site.sh              # the website with the game inside, in build/site
```

iOS builds end as an Xcode project; `tools/ios.sh`, the one script for a Mac, turns it into an app.

## How it is made

Everything in this repository is original, and nearly all of it is code:

- **`game/Assets/Scripts`** builds the whole game at run time. The scene holds one object. `World/IceField.cs` is a good place to start: it keeps all the ice in chunks of baked meshes and lets only the blocks that come loose tumble with real physics.
- **`art/`** has the Python scripts that model every figure, house and tree in Blender, paint the icons and the logo, and compose the music and the sounds sample by sample.
- **`game/Assets/Resources/Shaders`**: ice, toys, snow that melts into meadow, sky, dawn.
- **`tools/sim.sh`** lets a robot play the whole story in a few minutes without drawing anything. That is how the pace was tuned: a new patch every minute or so, a new border of the quilt every ten.
- **`docs/Design.md`** has the rules, the numbers and the reasons.

The letters are [Grandstander](https://github.com/Etcetera-Type-Co/Grandstander) and [Fredoka](https://github.com/hafontia/Fredoka-One), both under the SIL Open Font License.
