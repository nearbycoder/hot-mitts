"""Look at the sounds, since a program cannot listen: numbers for every file, pitch and loop tests, and pictures.

art/.venv/bin/python art/audio/check.py                        the whole report
art/.venv/bin/python art/audio/check.py ice_hit toot           only these
art/.venv/bin/python art/audio/check.py --draw out.png ice_hit_0 toot_1    spectrograms as one picture
"""

import os
import sys
from PIL import Image, ImageDraw
from scipy.io import wavfile
from kit import *
import sfx

# Which note should ring at which moment: (from, to) in seconds. The loudest tone in that window is compared with it.
EXPECT = {
    **{f"chip_pick_{i}": [(0, 0.13, n)] for i, n in enumerate(("D6", "E6", "F#6", "A6", "B6", "D7", "E7", "F#7"))},
    **{f"bird_{i}": [(0.12, 0.38, n)] for i, n in enumerate(("D6", "E6", "F#6", "A6", "B6"))},
    **{f"ice_hit_{i}": [(0.03, 0.3, n)] for i, n in enumerate(("D5", "E5", "F#5", "A5", "B5", "D6"))},
    "seed_pick_0": [(0.1, 0.5, "D6")],
    "seed_pick_1": [(0.1, 0.5, "E6")],
    "seed_pick_2": [(0.1, 0.5, "F#6")],
    "win": [(0, 0.1, "D5"), (0.11, 0.21, "F#5"), (0.22, 0.32, "A5"), (0.33, 0.43, "B5")],
    "ui_ok": [(0.07, 0.25, "A5")],
    "ui_back": [(0.07, 0.2, "D5")],
    "ui_no": [(0.02, 0.1, "F#4"), (0.12, 0.24, "D4")],
    "good": [(0.1, 0.4, "D6")],
    "toot_0": [(0.03, 0.12, "A4"), (0.26, 0.45, "D5")],
    "toot_1": [(0.03, 0.12, "F#5"), (0.26, 0.45, "B4")],
    "helper_nap": [(0.05, 0.3, "A4"), (0.5, 0.8, "D4")],
    "helper_wake": [(0.02, 0.1, "D5"), (0.13, 0.22, "F#5")],
    "kettle_whistle": [(0.18, 0.35, "D6"), (0.5, 0.8, "F#6")],
    "bell_night": [(0.3, 2, "D3")],
    "objective": [(0.02, 0.12, "D5"), (0.15, 0.25, "A5"), (0.3, 0.6, "E6")],
    "sun_loop": [(0, 2, "D3")],
    "patch_sew": [(0.75, 1.1, "D6")],
    "coin_count": [(0, 0.04, "D6")],
}


def load(name):
    rate, x = wavfile.read(os.path.join(sfx.OUT, name + ".wav"))
    assert rate == SR
    return x / 32768


def spectrum(x, size=None):
    n = size or len(x)
    return np.fft.rfftfreq(n, 1 / SR), np.abs(np.fft.rfft(x, n))


def decibel(v):
    return 20 * math.log10(max(v, 1e-6))


def measure(name):
    x = load(name)
    mono = x if x.ndim == 1 else x.mean(1)
    f, s = spectrum(mono)
    p = s**2
    whole, loudest = loudness(x)
    return dict(
        dur=len(x) / SR,
        ch=x.ndim,
        peak=decibel(np.abs(x).max()),
        rms=decibel(np.sqrt(np.mean(x**2))),
        lufs=whole,
        loud=loudest,
        centre=(f * s).sum() / s.sum(),
        mid=100 * p[(f > 3000) & (f < 8000)].sum() / p.sum(),
        air=100 * p[f > 6000].sum() / p.sum(),
        low=100 * p[f < 200].sum() / p.sum(),
        first=x[0].max() if x.ndim > 1 else x[0],
        last=x[-1].max() if x.ndim > 1 else x[-1],
        dc=np.abs(x.mean(0)).max(),
    )


def loudest_tone(x, lo=120, hi=6000):
    f, s = spectrum(x * np.hanning(len(x)), 1 << 18)
    s = s * ((f > lo) & (f < hi))
    return f[np.argmax(s)]


def seam(x):
    """How much the jump over the loop point sticks out: about 1 or less means it looks like any other moment."""
    x = stereo(x)
    bend = np.abs(np.diff(np.concatenate([x[-500:], x[:500]]), 2, axis=0))
    usual = np.percentile(np.abs(np.diff(x, 2, axis=0)), 99.5)
    level = lambda p: np.sqrt(np.mean(p**2)) + 1e-6
    k = span(0.05)
    return bend[494:504].max() / usual, decibel(level(x[:k]) / level(x[-k:]))


AIM = {  # how loud each sound should be in the game, in LUFS over its loudest 0.4 s. From this the report suggests a volume.
    -12: "sun_wake flop_boom",
    -14: "avalanche backdraft geyser_blow rank_up toot_big",
    -16: "ice_break_big sun_burst keepsake_get win neighbour_free",
    -18: "ice_break toot ice_fall bell_night freeze heatwave flash_boil sun_yawn bellows_in bellows_out flop_fall",
    -20: "ice_hit hamper_hit hamper_open spool_get badge rescue patch_sew bird log_drop fire_out kettle_whistle",
    -22: "crack seed_pick button_get recharge steam_hop stalk_grow quilt_open quilt_close objective find_pop talk hug helper_wake helper_nap good bad slide pipe_turn tile shiver",
    -24: "punch_whoosh seed_drop kettle_load kettle_pop stalk_drink toast_pop throw popcorn cup_clink moka_bubble land sun_snore",
    -26: "chip_pick puff_pick jump ui_ok ui_back ui_no sun_loop geyser_rumble float_loop basket_creak",
    -28: "helper_hop hearth_loop wind_loop birds_loop step_ice step_stone kettle_boil",
    -30: "step_snow step_grass rain_loop breeze_loop",
    -33: "ui_move tick coin_count",
}
WANTED = {name: lufs for lufs, names in AIM.items() for name in names.split()}


def report(jobs):
    print(
        f"{'file':18}{'sec':>6} ch{'peak':>7}{'rms':>7}{'LUFS':>7}{'loud':>7}{'centre':>8}{'3-8k%':>7}{'>6k%':>6}{'<200%':>6}{'first':>7}{'last':>7}{'DC':>9}{'vol':>6}"
    )
    bad, total = [], 0
    for file, name, v in jobs:
        m = measure(file)
        _, _, peak, loop = sfx.SOUNDS[name]
        print(
            f"{file:18}{m['dur']:6.2f}{m['ch']:3}{m['peak']:7.1f}{m['rms']:7.1f}{m['lufs']:7.1f}{m['loud']:7.1f}{m['centre']:8.0f}{m['mid']:7.1f}{m['air']:6.1f}{m['low']:6.0f}{m['first']:7.3f}{m['last']:7.3f}{m['dc']:9.5f}{min(1, gain(WANTED[name] - m['loud'])):6.2f}"
        )
        total += os.path.getsize(os.path.join(sfx.OUT, file + ".wav"))
        wrong = [
            abs(m["peak"] - peak) > 0.1 and "peak",
            m["dc"] > 0.0005 and "offset",
            m["air"] > 8 and "too much air",
            m["mid"] > 35 and "harsh",
        ]
        if loop:
            jump, step = seam(load(file))
            print(f"{'':18}loop: jump at the seam {jump:.2f} of usual, level step {step:+.1f} dB")
            wrong += [jump > 1.5 and "click at the seam"]
        else:
            wrong += [max(abs(m["first"]), abs(m["last"])) > 0.001 and "click at an end"]
        for a, b, note in EXPECT.get(file, []):
            f = loudest_tone((lambda x: x if x.ndim == 1 else x.mean(1))(load(file))[span(a) : span(b)], lo=hz(note) * 0.45)
            cents = 1200 * math.log2(f / hz(note))
            print(f"{'':18}{a:.2f}-{b:.2f} s should be {note} {hz(note):.0f} Hz, is {f:.0f} Hz ({cents:+.0f} cents)")
            wrong += [abs(cents) > 35 and f"pitch {note}"]
        bad += [f"{file}: {w}" for w in wrong if w]
    print(f"\n{len(jobs)} files, {total / 1e6:.2f} MB")
    print("\n".join(["Look at these:"] + bad) if bad else "Nothing stands out.")


def draw(path, names, width=620, height=300):
    """Each sound as a picture: time goes right, pitch goes up (40 Hz to 18 kHz), bright is loud; the outline is below."""
    shades = np.array([(8, 6, 24), (70, 20, 100), (180, 50, 90), (250, 140, 50), (255, 245, 190)], float)
    columns = 2 if len(names) > 1 else 1
    sheet = Image.new("RGB", (columns * (width + 60), -(-len(names) // columns) * (height + 90)), (24, 24, 28))
    pen = ImageDraw.Draw(sheet)
    for i, name in enumerate(names):
        x = load(name)
        x = x if x.ndim == 1 else x.mean(1)
        size, pad_ = 2048, np.zeros(1024)
        y = np.concatenate([pad_, x, pad_])
        starts = np.linspace(0, len(y) - size, width).astype(int)
        frames = np.abs(np.fft.rfft(np.stack([y[s : s + size] for s in starts]) * np.hanning(size), 8192))
        rows = np.geomspace(18000, 40, height) * 8192 / SR
        level = 20 * np.log10(frames[:, rows.astype(int)].T + 1e-6)
        u = np.clip((level - level.max() + 75) / 75, 0, 1) * (len(shades) - 1)
        j = np.minimum(u.astype(int), len(shades) - 2)
        picture = shades[j] + (shades[j + 1] - shades[j]) * (u - j)[..., None]
        ox, oy = (i % columns) * (width + 60) + 45, (i // columns) * (height + 90) + 18
        sheet.paste(Image.fromarray(picture.astype(np.uint8)), (ox, oy))
        pen.text((ox, oy - 14), f"{name}  {len(x) / SR:.2f} s", fill=(255, 255, 255))
        for f in (100, 300, 1000, 3000, 10000):
            py = oy + height * math.log(18000 / f) / math.log(18000 / 40)
            pen.text((ox - 40, py - 5), str(f), fill=(170, 170, 180))
            pen.line((ox - 5, py, ox, py), fill=(170, 170, 180))
        for c, chunk in enumerate(np.array_split(x, width)):
            h = 28 * np.abs(chunk).max() / np.abs(x).max()
            pen.line((ox + c, oy + height + 34 - h, ox + c, oy + height + 34 + h), fill=(120, 200, 220))
    sheet.save(path)


if __name__ == "__main__":
    args = sys.argv[1:]
    if args and args[0] == "--draw":
        draw(args[1], args[2:])
    else:
        report([j for j in sfx.files() if not args or j[0] in args or j[1] in args])
