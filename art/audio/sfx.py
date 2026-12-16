"""Every sound effect of HOT MITTS, made from nothing but arithmetic.

    art/.venv/bin/python art/audio/sfx.py              make everything
    art/.venv/bin/python art/audio/sfx.py ice_hit toot only these

The idea behind the palette: wooden toys, glass marbles, iron pots, wool, steam and a warm fire.
Everything with a pitch sits in D major pentatonic (D E F# A B), because the music is in D.
Each sound is a small stack of layers: (start time, level in dB, layer). Variants change the pitch and
the random grain, not only the volume. The random numbers are seeded by name, so a rebuild gives the same files.
"""

import os
import sys
import zlib
from multiprocessing import Pool
from scipy.io import wavfile
from kit import *

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../game/Assets/Resources/Audio/Sfx")
SMALL, HIT, BIG = -9, -4, -1.5  # how high the peaks go, in dB below full scale

SOUNDS = {}


def sound(name, count=1, peak=SMALL, loop=False):
    """Register a sound. The function gets the variant number and its own random generator."""

    def add(make):
        SOUNDS[name] = (make, count, peak, loop)
        return make

    return add


def files():
    """(file name, sound name, variant) for everything."""
    return [(f"{name}_{v}" if count > 1 else name, name, v) for name, (_, count, _, _) in SOUNDS.items() for v in range(count)]


def build(job):
    file, name, v = job
    make, _, peak, loop = SOUNDS[name]
    x = finish(make(v, np.random.default_rng(zlib.crc32(file.encode()))), peak, loop)
    wavfile.write(os.path.join(OUT, file + ".wav"), SR, np.round(x * 32767).astype(np.int16))
    return file, len(x) / SR


# ================================================================ building blocks


def thump(top, bottom, t60, body=0.16):
    """A soft round blow: a low tone that starts high and drops, like a drum skin. body: a little octave so small speakers hear it."""
    t = clock(t60)
    return tone(bottom + (top - bottom) * np.exp(-t / 0.02), shape=(1, body, body * 0.4)) * fade(t60, t60, 0.003)


def wool(t60, top, rng, attack=0.002):
    """Padding: a puff of dull noise."""
    return low(noise(span(t60), rng, -3, 60), top, 2) * fade(t60, t60, attack)


def glass(f, rng, t60=0.03):
    """One tiny splinter. Its overtones are never in tune, like real glass."""
    a, b = rng.uniform(2.1, 2.5), rng.uniform(3.6, 4.4)
    return modes((f, a * f, b * f), (t60, t60 * 0.5, t60 * 0.3), (1, 0.35, 0.15), t60 * 1.1, 0.00016)


ICE = np.array((1, 1.47, 2.09, 2.56, 3.39, 4.08, 5.21, 6.34))
IRON = np.array((1, 1.53, 2.31, 2.92, 3.61, 4.70, 5.90))
WOOD = np.array((1, 1.83, 2.71, 4.05, 5.6))


def ice(f, rng, t60=0.4, contact=0.0006):
    """A thick piece of ice. The lowest tone carries the note, the others are off the scale and die sooner."""
    ratio = ICE * np.r_[1, rng.uniform(0.97, 1.03, len(ICE) - 1)]
    return modes(f * ratio, t60 * ratio**-1.1, (1, 0.5, 0.55, 0.34, 0.28, 0.2, 0.13, 0.09), t60, contact)


def iron(f, rng, t60=0.5, contact=0.0008):
    """A cast iron pot."""
    ratio = IRON * np.r_[1, rng.uniform(0.985, 1.015, len(IRON) - 1)]
    return modes(f * ratio, t60 * ratio**-0.8, (1, 0.8, 0.5, 0.42, 0.25, 0.15, 0.1), t60, contact)


def wood(f, rng, t60=0.12, contact=0.001):
    """A dry block of wood."""
    ratio = WOOD * np.r_[1, rng.uniform(0.96, 1.04, len(WOOD) - 1)]
    return modes(f * ratio, t60 * ratio**-0.7, (1, 0.55, 0.3, 0.2, 0.1), t60, contact)


def crunch(dur, count, rng, lo=700, hi=4200, speed=0.07, t60=0.014, spread=0):
    """Hundreds of splinters breaking at random moments, dense at first. Low ones are louder, as bigger pieces are."""

    def grain(at):
        f = math.exp(rng.uniform(math.log(lo), math.log(hi)))
        return glass(f, rng, t60 * rng.uniform(0.5, 1.6)) * rng.random() ** 2 * (lo / f) ** 0.45

    return scatter(dur, rng.exponential(speed, count) % (dur - 0.02), grain, spread, rng)


def glitter(dur, count, rng, top=4600, bottom=1300, t60=0.11, start=0.02, spread=0):
    """Bright pieces raining down: the later they land, the lower they ring. Mostly notes of the scale."""

    def grain(at):
        f = top * (bottom / top) ** min(1, at / dur) * math.exp(rng.normal(0, 0.16))
        f = snap(f) * rng.uniform(0.995, 1.005) if rng.random() < 0.7 else f
        return glass(f, rng, t60 * rng.uniform(0.4, 1.3)) * rng.random() ** 1.6 * (1 - 0.8 * at / dur) * (bottom / f) ** 0.25

    return scatter(dur, start + (dur - start) * rng.beta(1, 2.2, count), grain, spread, rng)


def steam(dur, centre, level, rng, q=0.8, tilt=0):
    """Hissing or blowing air: noise through a mouth that moves. centre and level: (time, value) steps."""
    return sweep(noise(span(dur), rng, tilt), glide(dur, *centre), q, "band") * curve(dur, *level)


def bubble(f, rng, t60=0.05, rise=1.35):
    """A bubble: a clean tone that climbs while it dies."""
    return tone(glide(t60, (0, f), (t60, f * rise))) * fade(t60, t60, 0.0015)


def pipe(pitch, level, rng, air=0.2, shape=(1, 0.1, 0.3, 0.03, 0.1, 0, 0.03)):
    """A steam whistle: the tone of a short pipe, with air rustling round it. pitch and level are arrays."""
    n = len(pitch)
    rustle = low(noise(n, rng), 180, 1) * tone(pitch, shape=(1, 0.5, 0.4)) * 14
    wind = sweep(noise(n, rng), pitch * 2.2, 1.2, "band") * 2
    return (tone(pitch, shape=shape) + air * rustle + air * wind) * level


def brass(f, dur, rng, loud=1.0, wide=0.004):
    """A toy trumpet. The harder it is blown, the more overtones open up. Two players, not quite together."""
    t = clock(dur)
    held = [(0.12, 0.78), (dur - 0.09, 0.7 * loud)] if dur > 0.22 else [(dur * 0.7, 0.75)]
    blow = curve(dur, (0, 0), (0.03, 1), *held, (dur, 0))
    out = np.zeros(len(t))
    for detune in (-wide, wide):
        scoop = 1 - 0.03 * np.exp(-t / 0.025) + 0.006 * np.sin(2 * np.pi * 5.6 * t + rng.random()) * np.clip((t - 0.18) / 0.2, 0, 1)
        turn = np.cumsum(f * (1 + detune) * scoop) / SR
        for k in range(1, 15):
            nose = 1 + 1.3 * math.exp(-((math.log2(k * f / 1250) / 0.5) ** 2))  # the pinched sound of a small horn
            out += k**-1.0 * nose * np.clip((9000 - k * f) / 3000, 0, 1) * blow ** (1 + 0.32 * k) * np.sin(2 * np.pi * k * turn)
    return out


def pad(notes, dur, level, rng, bright=(400, 1600)):
    """Warm held chord, three slightly different strings for every note."""
    out = np.zeros(span(dur))
    for f in notes:
        for d in (-0.003, 0, 0.0035):
            out += tone(f * (1 + d), dur, [1 / k for k in range(1, 9)], rng.random())
    return sweep(out, glide(dur, (0, bright[0]), (dur * 0.6, bright[1]), (dur, bright[0])), 0.8) * curve(dur, *level)


def harp(notes, gap, rng, t60=1.2, bright=0.35, swell=0.0):
    """Plucked strings one after the other. notes: steps of the scale above D4."""
    return stack(*[(i * gap, swell * (i - len(notes)), pluck(penta(s), t60 * 0.8, t60, bright, rng)) for i, s in enumerate(notes)])


def chime(notes, gap, make=warm_bell, **how):
    """A run of bells. notes: names like "A5"."""
    return stack(*[(i * gap, 0, make(hz(n), **how)) for i, n in enumerate(notes)])


def chirp(f, dur, rng, flip=0.16, trill=0.0):
    """One bird note: a quick flip up into a clear steady tone."""
    t = clock(dur)
    line = f * (1 - flip * np.exp(-t / 0.016) + trill * np.sin(2 * np.pi * 27 * t) * np.exp(-t / 0.05))
    return tone(line, shape=(1, 0.07, 0.03)) * curve(dur, (0, 0), (0.02, 1), (dur * 0.55, 0.8), (dur, 0))


# ================================================================ ice: the heart of the game


@sound("punch_whoosh", 3)
def punch_whoosh(v, rng):
    top = (900, 1100, 1350)[v]
    air = steam(0.27, [(0, 260), (0.1, top), (0.27, 330)], [(0, 0), (0.095, 1), (0.27, 0)], rng, 1.3, -2)
    cloth = wool(0.2, 320, rng, 0.07)
    flap = steam(0.16, [(0, 1800), (0.16, 900)], [(0, 0), (0.04, 1), (0.16, 0)], rng, 1.5, -2)
    return stack((0, 0, air), (0.02, -5, cloth), (0.04, -16, flap))


@sound("ice_hit", 6, HIT)
def ice_hit(v, rng):
    note = hz(("D5", "E5", "F#5", "A5", "B5", "D6")[v])
    mitt = thump(rng.uniform(150, 168), rng.uniform(74, 88), 0.19, 0.22)  # the padded fist
    slap = wool(0.055, rng.uniform(600, 900), rng)  # wool on ice
    block = ice(note / 2, rng, 0.13, 0.0012)  # the whole block answers
    snap_ = crunch(0.05, 26, rng, 1700, 4600, 0.004, 0.012)  # the crisp first moment
    ring = ice(note, rng, rng.uniform(0.52, 0.62), 0.0005)  # the tuned chime
    dust = glitter(0.34, 16, rng, 4200, 1900, 0.05, 0.04)  # a few crumbs
    x = stack((0, 0, mitt), (0, -5, slap), (0.001, -7, block), (0.001, -4.5, snap_), (0.002, -3, ring), (0, -20, dust))
    return room(tame(soft_clip(x, 1.5), -3), 0.28, 0.1)


@sound("ice_break", 5, HIT)
def ice_break(v, rng):
    note = hz(("A4", "B4", "D5", "E5", "F#5")[v])
    mitt = thump(150, rng.uniform(62, 74), 0.32, 0.3)
    split = ice(note / 2, rng, 0.2, 0.0012)
    grains = crunch(0.42, 420, rng, 560, 3900, 0.062, 0.013)
    chunks = scatter(0.34, rng.exponential(0.08, 9), lambda at: ice(rng.uniform(330, 760), rng, 0.09, 0.0012) * rng.uniform(0.3, 1))
    rain = glitter(0.75, 75, rng, rng.uniform(4200, 5000), rng.uniform(1150, 1500), 0.13)
    ring = stack((0, 0, ice(note, rng, 0.5)), (0.05, -4, ice(snap(note * 1.5), rng, 0.4)))
    x = stack((0, 0, mitt), (0, -4, split), (0.002, -5, grains), (0.01, -8, chunks), (0.02, -11, rain), (0.004, -9, ring))
    return room(tame(soft_clip(x, 2.3), -5), 0.35, 0.12)


@sound("ice_break_big", 3, HIT)
def ice_break_big(v, rng):
    note = hz(("D4", "E4", "F#4")[v])
    boom = thump(125, rng.uniform(44, 52), 0.5, 0.3)
    split = ice(note, rng, 0.3, 0.0015)
    grains = crunch(0.8, 850, rng, 380, 3600, 0.13, 0.016)
    chunks = scatter(
        0.85,
        0.02 + rng.exponential(0.2, 20),
        lambda at: ice(rng.uniform(190, 560), rng, 0.15, 0.0015) * rng.uniform(0.3, 1) * math.exp(-at),
    )
    rain = glitter(1.15, 130, rng, 4600, 1000, 0.17)
    ring = stack(*[(i * 0.03, -2 * i, ice(snap(note * r), rng, 0.9)) for i, r in enumerate((2, 3, 4))])
    x = stack((0, 0, boom), (0, -4, split), (0.002, -5, grains), (0.03, -6, chunks), (0.04, -10, rain), (0.004, -9, ring))
    return room(tame(soft_clip(x, 2.5), -5), 0.5, 0.15)


def lake_ping(high_, low_, dur, rng):
    """The "pew" of a frozen lake: high tones run through ice faster than low ones, so a crack arrives as a falling chirp."""
    t = clock(dur)
    return tone(low_ + (high_ - low_) / (1 + t / 0.012) ** 2, shape=(1, 0.2)) * fade(dur, dur, 0.001)


@sound("crack", 4)
def crack(v, rng):
    note = penta(v + 6)
    times, at = [], 0.0
    while at < 0.34:  # snaps that run away from you: first quick, then slower
        times.append(at)
        at += rng.uniform(0.007, 0.02) * (1 + at * 5)

    def snap_(t):
        piece = stack(
            (0, 0, ice(note * rng.uniform(0.8, 1.9) * (1 + t), rng, 0.05, 0.0003)), (0, -5, crunch(0.03, 14, rng, 1300, 4200, 0.004, 0.009))
        )
        return piece * math.exp(-3 * t) * rng.uniform(0.5, 1)

    snaps = scatter(0.45, times, snap_)
    pew = lake_ping(3800, note * 0.75, 0.22, rng)
    sizzle = steam(0.55, [(0, 2000), (0.15, 2900), (0.55, 1600)], [(0, 0), (0.06, 1), (0.2, 0.5), (0.55, 0)], rng, 0.8, -2)
    sizzle *= 0.35 + (low(np.abs(noise(len(sizzle), rng)), 90) * 5) ** 2  # fat in a hot pan
    warm = thump(190, 110, 0.14)
    x = stack((0, 0, snaps), (0, -5, pew), (0.02, -12, low(sizzle, 6500)), (0, -7, warm))
    return room(tame(soft_clip(x, 2), -6), 0.25, 0.1)


@sound("ice_fall", 4, HIT)
def ice_fall(v, rng):
    note = hz(("D4", "B3", "E4", "A3")[v])
    at, gap, layers = 0.0, (0.24, 0.27, 0.20, 0.30)[v], []
    for k in range((4, 4, 5, 3)[v]):  # each bounce is lower in energy and comes sooner
        hit = stack(
            (0, 0, thump(130, rng.uniform(58, 70), 0.2, 0.25)),
            (0, -3, ice(note * rng.uniform(0.94, 1.08), rng, 0.2, 0.0016)),
            (0, -9, crunch(0.12, 50, rng, 700, 3200, 0.02, 0.012)),
            (0.012, -9, ice(note * rng.uniform(1.4, 1.6), rng, 0.12, 0.0012)),
        )
        layers.append((at, -4.5 * k, hit))
        at, gap = at + gap * rng.uniform(0.9, 1.1), gap * 0.7
    layers.append((0.03, -20, glitter(at + 0.2, 26, rng, 3600, 1500, 0.08)))
    return room(tame(soft_clip(stack(*layers), 1.6), -4), 0.35, 0.13)


@sound("avalanche", 1, BIG)
def avalanche(v, rng):
    dur = 2.5
    swell = curve(dur, (0, 0), (0.12, 0.8), (0.7, 1), (1.5, 0.55), (dur, 0))
    rumble = sweep(noise(span(dur), rng, -6, 30), glide(dur, (0, 500), (0.6, 380), (dur, 110))) * swell

    def block(at):
        knock = stack(
            (0, 0, thump(120, rng.uniform(50, 66), 0.22)),
            (0, -1, ice(penta(rng.integers(0, 9), 3) * rng.uniform(0.97, 1.03), rng, 0.2, 0.0016)),
        )
        return knock * rng.uniform(0.3, 1) ** 1.5 * (1.1 - at / dur)

    blocks = scatter(dur, 0.05 + 1.9 * rng.beta(1.4, 2, 34), block)
    grind = scatter(
        dur,
        2.1 * rng.beta(1.3, 2.2, 1500),
        lambda at: glass(math.exp(rng.uniform(6.2, 8.1)), rng, 0.012) * rng.random() ** 2 * (1 - at / dur),
    )
    rain = glitter(2.2, 110, rng, 4200, 900, 0.16)
    snow = steam(dur, [(0, 900), (0.5, 1500), (dur, 500)], [(0, 0), (0.4, 1), (1.4, 0.5), (dur, 0)], rng, 0.6, -3)
    x = stack((0, -5, rumble), (0, 0, blocks), (0, -5, grind), (0.25, -11, rain), (0, -10, snow))
    return room(tame(soft_clip(x, 2.2), -4), 0.5, 0.13)


# ================================================================ picking things up


@sound("chip_pick", 8)
def chip_pick(v, rng):
    f = penta(v, 6)
    tick = modes((f, 2.71 * f, 5.1 * f), (0.13, 0.05, 0.02), (1, 0.22, 0.07), 0.17, 0.0003)
    tap = glass(f * 1.5, rng, 0.012)
    return stack((0, 0, tick), (0, -12, tap), (0.022, -15, glass(f * 2, rng, 0.04)))


@sound("puff_pick", 3)
def puff_pick(v, rng):
    f = hz(("A5", "B5", "D6")[v])
    poof = steam(0.17, [(0, 500), (0.05, 1100), (0.17, 420)], [(0, 0), (0.018, 1), (0.06, 0.5), (0.17, 0)], rng, 0.9, -3)
    squeak = tone(glide(0.12, (0, f * 0.62), (0.07, f), (0.12, f * 1.03)), shape=(1, 0.25, 0.1)) * curve(
        0.12, (0, 0), (0.02, 0.8), (0.07, 1), (0.12, 0)
    )
    belly = thump(260, 170, 0.1)
    return stack((0, 0, poof), (0.02, -7, squeak), (0, -5, belly))


@sound("seed_drop")
def seed_drop(v, rng):
    fall = tone(glide(0.14, (0, hz("A6")), (0.14, hz("D6"))), shape=(1, 0.1)) * curve(0.14, (0, 0), (0.02, 1), (0.14, 0.1))
    plop = stack((0, 0, marimba(hz("D5"), 0.4)), (0, -5, warm_bell(hz("D6"), 0.5, 0.4)), (0, -5, thump(200, 130, 0.1)))
    again = stack((0, 0, marimba(hz("A5"), 0.3, 0.2)), (0, -5, warm_bell(hz("A6"), 0.3, 0.25)))
    return room(stack((0, -14, fall), (0.13, 0, plop), (0.28, -8, again), (0.37, -15, again)), 0.3, 0.12)


@sound("seed_pick", 3)
def seed_pick(v, rng):
    a, b = (("A5", "D6"), ("B5", "E6"), ("D6", "F#6"))[v]
    x = stack(
        (0, -5, warm_bell(hz(a), 0.4, 0.35)),
        (0.065, 0, warm_bell(hz(b), 0.75, 0.65)),
        (0.065, -9, marimba(hz(b) / 2, 0.3)),
        (0.1, -20, glitter(0.3, 9, rng, 5200, 3800, 0.1)),
    )
    return room(x, 0.35, 0.14)


@sound("spool_get")
def spool_get(v, rng):
    whirr = creak(0.3, curve(0.3, (0, 30), (0.3, 62)), (430, 860, 1500), (0.02, 0.015, 0.01), (1, 0.6, 0.3), rng, 0.05) * curve(
        0.3, (0, 0.3), (0.2, 1), (0.3, 0)
    )
    tune = stack(*[(i * 0.1, 0, pluck(hz(n), 0.8, 1.0, 0.45, rng)) for i, n in enumerate(("D5", "F#5", "A5", "D6"))])
    top = stack((0.3, 0, warm_bell(hz("D6"), 0.8, 0.8)), (0.38, -5, warm_bell(hz("A6"), 0.7, 0.6)))
    return room(stack((0, -9, whirr), (0, -5, wood(370, rng)), (0.04, 0, tune), (0.04, -3, top)), 0.45, 0.18)


@sound("button_get", 3)
def button_get(v, rng):
    f = hz(("F#5", "A5", "B5")[v])
    click = lambda g: wood(g, rng, 0.05, 0.0006)
    return room(
        stack(
            (0, -3, click(820)),
            (0.055, -5, click(1010)),
            (0.1, -9, click(930)),
            (0.05, 0, marimba(f, 0.35, 0.3)),
            (0.12, -4, glock(f * 4 / 3, 0.35, 0.3)),
        ),
        0.25,
        0.1,
    )


@sound("keepsake_get", 1, HIT)
def keepsake_get(v, rng):
    tune = [(0, "D5"), (0.12, "A5"), (0.24, "F#5"), (0.36, "B5"), (0.48, "A5"), (0.60, "D6"), (0.78, "F#6")]
    box = stack(*[(at, -1.0 * (len(tune) - i) * 0.5, glock(hz(n), 1.1, 1.0, 0.0006)) for i, (at, n) in enumerate(tune)])
    low_ = stack(
        (0, 0, pluck(hz("D4"), 1.6, 1.8, 0.3, rng)),
        (0.36, -2, pluck(hz("A4"), 1.3, 1.5, 0.3, rng)),
        (0.78, 0, pluck(hz("D4"), 1.2, 1.5, 0.3, rng)),
        (0.8, -2, pluck(hz("F#4"), 1.2, 1.5, 0.3, rng)),
    )
    stars = scatter(
        1.2,
        np.sort(rng.random(26)) * 0.9,
        lambda at: glock(penta(rng.integers(0, 5) + int(at * 5), 6), 0.3, 0.25) * rng.uniform(0.2, 1) * (1 - at),
    )
    glow = pad([hz(n) for n in ("D4", "A4", "E5")], 1.7, [(0, 0), (0.7, 1), (1.7, 0)], rng, (500, 1800))
    return room(stack((0.02, 0, box), (0, -3, low_), (0.75, -13, stars), (0, -14, glow)), 0.7, 0.22)[: span(2.1)]


@sound("find_pop", 2)
def find_pop(v, rng):
    a, b = (("D5", "A5"), ("E5", "B5"))[v]
    pop = tone(glide(0.07, (0, 240), (0.05, 620), (0.07, 700))) * fade(0.07, 0.08, 0.002)
    return room(
        stack((0, -2, pop), (0, -14, wool(0.03, 2400, rng)), (0.05, 0, marimba(hz(a), 0.3)), (0.12, 0, warm_bell(hz(b), 0.4, 0.35))),
        0.25,
        0.12,
    )


@sound("coin_count")
def coin_count(v, rng):
    f = hz("D6")
    return modes((f, 2.7 * f), (0.04, 0.015), (1, 0.15), 0.04, 0.0009)


# ================================================================ the kettle and the sunstalk


@sound("kettle_load")
def kettle_load(v, rng):
    pot = iron(hz("D4"), rng, 0.4)
    chips = scatter(
        0.4, 0.01 + 0.3 * rng.beta(1.2, 2, 22), lambda at: glass(snap(rng.uniform(1500, 3800)), rng, 0.05) * rng.uniform(0.3, 1)
    )
    taps = scatter(
        0.4, np.sort(rng.random(7)) * 0.28, lambda at: iron(hz("D4") * rng.choice((1.5, 2, 2.5)), rng, 0.13) * rng.uniform(0.3, 0.9)
    )
    hiss = steam(0.45, [(0, 1200), (0.45, 2600)], [(0, 0), (0.2, 1), (0.45, 0)], rng, 0.7, -2)
    return room(stack((0, 0, pot), (0, -5, chips), (0, -5, taps), (0.12, -15, hiss), (0, -5, thump(180, 100, 0.15))), 0.3, 0.12)


@sound("kettle_boil", loop=True)
def kettle_boil(v, rng):
    dur = 3.0
    n = span(dur)
    bubbles = scatter(
        dur,
        rng.random(120) * dur,
        lambda at: bubble(math.exp(rng.uniform(5.5, 6.9)), rng, rng.uniform(0.03, 0.08), rng.uniform(1.2, 1.7)) * rng.random() ** 1.5,
        ring=True,
    )
    roll = band(noise(n, rng, -4), 90, 420, 1, True) * drift(n, rng, 22, 0.3, 1)
    hiss = band(noise(n, rng, -3), 900, 5000, 1, True) * drift(n, rng, 9, 0.5, 1)
    lid = scatter(
        dur,
        [0.31, 0.39, 0.46, 1.42, 1.5, 2.33, 2.40, 2.49, 2.55],
        lambda at: iron(hz("A4") * rng.uniform(0.99, 1.01), rng, 0.1, 0.0006) * rng.uniform(0.3, 1),
        ring=True,
    )
    return tame(stack((0, 0, bubbles), (0, -5, roll), (0, -21, hiss), (0, -15, lid), ring=True), -4, True)


@sound("kettle_whistle", 1, SMALL)
def kettle_whistle(v, rng):
    dur = 0.95
    t = clock(dur)
    line = glide(dur, (0, hz("D5")), (0.16, hz("D6")), (0.36, hz("D6")), (0.43, hz("F#6")), (0.82, hz("F#6")), (dur, hz("B5")))
    line *= 1 + 0.011 * np.sin(2 * np.pi * 7.5 * t) * np.clip((t - 0.4) / 0.15, 0, 1)
    blow = curve(dur, (0, 0), (0.14, 0.8), (0.36, 0.75), (0.39, 0.45), (0.45, 1), (0.78, 0.85), (dur, 0))
    main = pipe(line, blow, rng, 0.12, (1, 0.12, 0.06))
    second = pipe(
        line * curve(dur, (0, 3 / 4), (0.36, 3 / 4), (0.43, 4 / 5), (dur, 4 / 5)), blow, rng, 0.05, (1, 0.1)
    )  # A under D, then D under F#
    puff = steam(0.2, [(0, 900), (0.2, 2400)], [(0, 0), (0.03, 1), (0.2, 0)], rng, 0.8)
    return room(stack((0, 0, main), (0, -12, second), (0, -17, puff)), 0.3, 0.14)


@sound("kettle_pop", 3)
def kettle_pop(v, rng):
    f = hz(("A4", "B4", "D5")[v])
    cork = tone(glide(0.09, (0, f * 0.5), (0.05, f * 1.25), (0.09, f * 1.5)), shape=(1, 0.15)) * fade(0.09, 0.11, 0.0025)
    puff = steam(0.2, [(0, 1500), (0.2, 500)], [(0, 0), (0.012, 1), (0.06, 0.45), (0.2, 0)], rng, 0.8, -3)
    toot_ = tone(glide(0.12, (0, f * 2), (0.12, f * 2.25)), shape=(1, 0.1)) * curve(0.12, (0, 0), (0.03, 1), (0.12, 0))
    return room(stack((0, 0, cork), (0.008, -9, puff), (0.05, -17, toot_), (0, -8, iron(f * 2, rng, 0.07))), 0.2, 0.1)


@sound("stalk_drink", 2)
def stalk_drink(v, rng):
    def gulp(f):
        line = glide(0.17, (0, f * 1.5), (0.06, f * 0.8), (0.12, f * 1.35), (0.17, f * 2.1))
        throat = voice(line, [(0, "o"), (0.07, "u"), (0.17, "o")], 0.95, 1.4) * curve(
            0.17, (0, 0), (0.025, 1), (0.07, 0.45), (0.12, 1), (0.17, 0)
        )
        return stack((0, 0, throat), (0.1, -5, bubble(f * 2.4, rng, 0.07, 1.8)), (0, -10, wool(0.07, 500, rng, 0.01)))

    f = (185, 220)[v]
    happy = voice(glide(0.2, (0, f * 1.6), (0.2, f * 2)), [(0, "m"), (0.2, "m")], 1.1) * curve(0.2, (0, 0), (0.05, 1), (0.2, 0))
    return room(stack((0, 0, gulp(f)), (0.2, -1, gulp(f * 1.19)), (0.41, -13, happy)), 0.18, 0.08)


@sound("stalk_grow", 2)
def stalk_grow(v, rng):
    dur, up = 0.95, (1, 9 / 8)[v]
    stretch = creak(
        dur,
        glide(dur, (0, 32), (0.5, 70), (dur, 135)) * up,
        np.array((310, 590, 980, 1650)) * up,
        (0.05, 0.035, 0.025, 0.015),
        (1, 0.8, 0.5, 0.3),
        rng,
        0.12,
    )
    stretch = stretch * curve(dur, (0, 0), (0.15, 0.7), (0.6, 1), (dur, 0))
    leaf = wool(0.6, 900, rng, 0.35)
    sparkle = stack(*[(0.1 + 0.068 * i, -0.7 * (10 - i), glock(penta(i + v, 5), 0.5, 0.42, 0.0005)) for i in range(10)])
    unfold = tone(glide(0.5, (0, hz("D4") * up), (0.5, hz("D5") * up)), shape=(1, 0.3, 0.1)) * curve(0.5, (0, 0), (0.3, 1), (0.5, 0))
    return room(stack((0, -3, stretch), (0.2, -14, leaf), (0, -1, sparkle), (0.3, -12, unfold)), 0.4, 0.16)


# ================================================================ the quilt, menus and messages


@sound("patch_sew")
def patch_sew(v, rng):
    def stitch(i):
        down = stack((0, 0, modes((1480, 2270, 3350), (0.016, 0.012, 0.008), (1, 0.6, 0.25), 0.03, 0.0005)), (0, -1, thump(230, 150, 0.05)))
        up = modes((1010, 1720, 2600), (0.014, 0.01, 0.008), (1, 0.5, 0.2), 0.025, 0.0006)
        return stack((0, rng.uniform(-2, 0), down), (0.026, -7, up))

    at, beats = 0.0, []
    for i in range(11):  # the treadle gets up to speed
        beats.append((at, 0, stitch(i)))
        at += max(0.047, 0.085 - 0.008 * i)
    hum = tone(glide(at, (0, 90), (at * 0.5, hz("D3")), (at, hz("D3"))), shape=[1 / k for k in range(1, 7)]) * curve(
        at, (0, 0), (0.1, 1), (at - 0.05, 1), (at, 0)
    )
    ding = stack((0, 0, warm_bell(hz("D6"), 0.6, 0.6)), (0, -5, glock(hz("A6"), 0.5, 0.4)))
    return room(stack(*beats, (0, -15, low(hum, 500)), (at + 0.05, 1, ding)), 0.3, 0.12)


def cloth(rng, flaps, dur, f0, f1):
    """A quilt in the air: dull noise that flutters."""
    wave = sum(np.exp(-(((clock(dur) - at) / w) ** 2)) * g for at, w, g in flaps)
    return sweep(noise(span(dur), rng, -4, 60), glide(dur, (0, f0), (dur, f1)), 0.9) * wave


@sound("quilt_open")
def quilt_open(v, rng):
    air = cloth(rng, [(0.06, 0.035, 0.6), (0.16, 0.035, 0.8), (0.29, 0.06, 1), (0.42, 0.07, 0.35)], 0.6, 500, 1500)
    return room(stack((0, 0, air), (0.24, -8, thump(140, 85, 0.16)), (0.1, -7, harp((0, 3, 5, 8), 0.06, rng, 0.6))), 0.3, 0.13)


@sound("quilt_close")
def quilt_close(v, rng):
    air = cloth(rng, [(0.06, 0.05, 1), (0.17, 0.04, 0.6), (0.27, 0.03, 0.5)], 0.4, 1400, 450)
    return room(stack((0, 0, air), (0.26, -3, thump(150, 90, 0.16)), (0.02, -8, harp((5, 3, 0), 0.06, rng, 0.45))), 0.25, 0.1)


@sound("ui_move")
def ui_move(v, rng):
    return stack((0, 0, wood(hz("A5"), rng, 0.035, 0.0012)), (0, -6, marimba(hz("D5"), 0.07, 0.06)))


@sound("ui_ok")
def ui_ok(v, rng):
    return room(
        stack(
            (0, -3, marimba(hz("D5"), 0.16, 0.14)),
            (0.06, 0, marimba(hz("A5"), 0.25, 0.22)),
            (0.06, -9, warm_bell(hz("A5"), 0.3, 0.25)),
            (0, -9, wood(590, rng, 0.03)),
        ),
        0.2,
        0.08,
    )


@sound("ui_back")
def ui_back(v, rng):
    return room(
        stack((0, -2, marimba(hz("A5"), 0.12, 0.1)), (0.06, 0, marimba(hz("D5"), 0.2, 0.18)), (0, -9, wood(700, rng, 0.03))), 0.2, 0.08
    )


@sound("ui_no")
def ui_no(v, rng):
    knock = lambda f: stack((0, 0, marimba(f, 0.16, 0.13, 0.003)), (0, -4, wood(f, rng, 0.06, 0.002)), (0, -6, thump(170, 120, 0.08)))
    return stack((0, 0, knock(hz("F#4"))), (0.11, 0, knock(hz("D4"))))


@sound("tick")
def tick(v, rng):
    return stack((0, 0, wood(hz("D6"), rng, 0.025, 0.0005)), (0, -6, wood(hz("D5"), rng, 0.03, 0.001)))


@sound("good")
def good(v, rng):
    return room(
        stack(
            (0, -3, warm_bell(hz("A5"), 0.3, 0.3)),
            (0.085, 0, warm_bell(hz("D6"), 0.5, 0.5)),
            (0, -7, marimba(hz("A4"), 0.2)),
            (0.085, -6, marimba(hz("D5"), 0.25)),
        ),
        0.3,
        0.12,
    )


@sound("bad")
def bad(v, rng):
    def moan(f, dur):  # a kind little tuba, not an alarm
        t = clock(dur)
        return low(brass(f, dur, rng, 0.7) * (1 + 0.12 * np.sin(2 * np.pi * 11 * t)), 900)

    return room(
        stack(
            (0, 0, moan(hz("F#4") * 0.5, 0.15)),
            (0.16, 0, moan(hz("D4") * 0.5, 0.28) * 0.9),
            (0.0, -8, wood(180, rng, 0.06, 0.002)),
            (0.16, -8, wood(150, rng, 0.07, 0.002)),
        ),
        0.2,
        0.08,
    )


@sound("win", 1, HIT)
def win(v, rng):
    tune = [(0, "D5", 0.1), (0.11, "F#5", 0.1), (0.22, "A5", 0.1), (0.33, "B5", 0.1), (0.44, "A5", 0.1), (0.55, "D6", 0.7)]
    wood_ = stack(*[(at, 0, marimba(hz(n), 0.5, 0.4)) for at, n, _ in tune])
    bells = stack(*[(at, 0, glock(hz(n) * (2 if n == "D6" else 1), 0.9, 0.8)) for at, n, _ in tune])
    horn = stack(*[(at, 0, brass(hz(n) / 2, d, rng, 0.8)) for at, n, d in tune if n != "B5"])
    end = harp((0, 3, 5, 7, 10), 0.025, rng, 1.2)
    boom = thump(140, hz("D2"), 0.3, 0.3)
    return room(
        stack(
            (0, 0, wood_),
            (0, -8, bells),
            (0, -12, horn),
            (0.55, -4, end),
            (0.55, -5, boom),
            (0.6, -18, glitter(0.7, 26, rng, 2400, 5200, 0.12)),
        ),
        0.45,
        0.16,
    )[: span(1.65)]


@sound("objective")
def objective(v, rng):
    return room(
        stack(
            (0, -4, warm_bell(hz("D5"), 0.5, 0.5)),
            (0.13, -3, warm_bell(hz("A5"), 0.5, 0.5)),
            (0.26, 0, warm_bell(hz("E6"), 0.6, 0.6)),
            (0, -7, harp((0, 3), 0.13, rng, 0.8)),
        ),
        0.4,
        0.18,
    )


@sound("badge")
def badge(v, rng):
    stamp = stack((0, 0, thump(170, 90, 0.16)), (0, -4, wood(260, rng, 0.08, 0.002)), (0, -8, wool(0.05, 900, rng)))
    chord = stack(*[(i * 0.035, -i, glock(hz(n), 0.8, 0.75)) for i, n in enumerate(("D5", "F#5", "A5", "D6", "F#6"))])
    return room(
        stack(
            (0, -1, stamp),
            (0.12, 0, chord),
            (0.12, -5, harp((0, 2, 3, 5), 0.035, rng, 1.0)),
            (0.18, -17, glitter(0.6, 30, rng, 3000, 5500, 0.12)),
        ),
        0.45,
        0.17,
    )[: span(1.3)]


@sound("rank_up", 1, BIG)
def rank_up(v, rng):
    tune = [
        (0, "A4", 0.11),
        (0.13, "A4", 0.11),
        (0.26, "A4", 0.11),
        (0.39, "D5", 0.27),
        (0.68, "B4", 0.11),
        (0.81, "D5", 0.11),
        (0.94, "E5", 0.24),
        (1.2, "F#5", 1.25),
    ]
    under = [(0.39, "F#4", 0.27), (0.94, "A4", 0.24), (1.2, "A4", 1.25), (1.2, "D5", 1.25), (1.2, "D4", 1.25)]
    bass = [(0.39, "D3", 0.26), (0.94, "A3", 0.24), (1.2, "D3", 1.2)]
    play = lambda notes: stack(*[(at, 0, brass(hz(n), d, rng)) for at, n, d in notes])
    bells = stack(
        *[(at, 0, glock(hz(n) * 2, 0.8, 0.7)) for at, n, _ in tune],
        (1.2, 0, glock(hz("A6"), 1.2, 1.1)),
        (1.28, 0, glock(hz("D7"), 1.2, 1.0)),
    )
    drum = stack(
        *[
            (at, g, stack((0, 0, thump(230, 130, 0.12)), (0, -5, band(noise(span(0.09), rng), 900, 3800) * fade(0.09, 0.09, 0.001))))
            for at, g in [(0, -6), (0.13, -6), (0.26, -5), (0.39, 0), (0.68, -6), (0.81, -6), (0.94, -2), (1.07, -8), (1.135, -6), (1.2, 0)]
        ]
    )
    boom = thump(120, hz("D2"), 0.7, 0.3)
    shine = glitter(1.5, 70, rng, 2200, 4700, 0.2)
    warm = pad([hz(n) for n in ("D3", "A3", "D4", "F#4")], 1.7, [(0, 0), (0.15, 1), (0.9, 0.7), (1.7, 0)], rng)
    x = stack(
        (0, 0, play(tune)),
        (0, -4, play(under)),
        (0, -3, play(bass)),
        (0, -11, bells),
        (0, -7, drum),
        (1.2, -2, boom),
        (1.22, -16, shine),
        (1.2, -9, warm),
    )
    return room(tame(soft_clip(x, 1.3), -3), 0.7, 0.18)[: span(3.0)]


@sound("bell_night", 1, HIT)
def bell_night(v, rng):
    f = hz("D4")  # a big slow bell with a major third, so it stays friendly
    ratio = (0.5, 1, 1.25, 1.5, 2, 2.51, 3.01, 4.02, 5.1)
    t60 = (6, 4.4, 3, 2.5, 2.6, 1.4, 0.9, 0.6, 0.3)
    level = (0.75, 1, 0.45, 0.35, 0.7, 0.25, 0.25, 0.14, 0.06)
    bell = modes(f * np.array(ratio), t60, level, 3.4, 0.0022) + modes(
        f * 1.0022 * np.array(ratio), t60, np.array(level) * 0.6, 3.4, 0.0022
    )
    return room(stack((0, 0, bell), (0, -10, wood(190, rng, 0.08, 0.003)), (0, -10, thump(110, 70, 0.3))), 1.0, 0.2, 2500)[: span(3.1)]


# ================================================================ Coalby himself


def toot_pipe(steps, level, dur, rng, partner, wobble=0.012, air=0.22):
    """Coalby's whistle: two pipes that slide into the note together and sag at the end. partner: the second pipe, as a ratio."""
    t = clock(dur)
    line = glide(dur, *steps) * (1 + wobble * np.sin(2 * np.pi * 8.5 * t) * np.clip(t / 0.25, 0, 1))
    loud = curve(dur, *level)
    return stack((0, 0, pipe(line, loud, rng, air)), (0, -7, pipe(line * partner, loud, rng, air * 0.7)))


@sound("toot", 2, HIT)
def toot(v, rng):
    a, b = ((hz("A4"), hz("D5")), (hz("F#5"), hz("B4")))[v]
    above = ((4 / 3, 5 / 4), (6 / 5, 6 / 5))[v]  # the next note of the scale
    one = toot_pipe([(0, a * 0.6), (0.035, a), (0.1, a), (0.15, a * 0.86)], [(0, 0), (0.02, 1), (0.1, 0.9), (0.15, 0)], 0.15, rng, above[0])
    two = toot_pipe(
        [(0, b * 0.55), (0.05, b * 1.03), (0.09, b), (0.3, b), (0.42, b * 0.8)],
        [(0, 0), (0.03, 1), (0.12, 0.85), (0.3, 0.9), (0.42, 0)],
        0.42,
        rng,
        above[1],
        0.016,
    )
    chiff = steam(0.09, [(0, 2500), (0.09, 1300)], [(0, 0), (0.006, 1), (0.09, 0)], rng, 0.7)
    lid = iron(hz("A4"), rng, 0.09)
    x = stack((0, -1, one), (0.17, 0, two), (0, -13, chiff), (0.17, -13, chiff), (0.6, -17, lid), (0.0, -14, lid))
    return room(tame(x, -3), 0.3, 0.14)


@sound("toot_big", 1, BIG)
def toot_big(v, rng):
    d = 1.25
    chord = []
    for n, g in (("D4", 0), ("A4", -2), ("D5", -3), ("F#5", -6)):
        f = hz(n)
        line = glide(d, (0, f * 0.5), (0.07, f * 1.02), (0.14, f), (0.95, f), (d, f * 0.72)) * (
            1 + 0.008 * np.sin(2 * np.pi * 7 * clock(d) + rng.random() * 6)
        )
        chord.append((0.14, g, pipe(line, curve(d, (0, 0), (0.06, 1), (0.2, 0.85), (0.95, 1), (d, 0)), rng, 0.22)))
    breath = steam(0.16, [(0, 300), (0.16, 1300)], [(0, 0), (0.14, 1), (0.16, 0.2)], rng, 1, -2)  # a quick breath in
    blast = steam(1.4, [(0, 1100), (0.1, 2200), (1.4, 900)], [(0, 0), (0.04, 1), (0.3, 0.4), (1.1, 0.5), (1.4, 0)], rng, 0.6, -2)
    body = thump(160, hz("D2"), 0.4, 0.3)
    return room(tame(soft_clip(stack(*chord, (0, -15, breath), (0.14, -12, blast), (0.14, -6, body)), 1.2), -4), 0.9, 0.28)[: span(1.95)]


@sound("shiver")
def shiver(v, rng):
    times, at = [], 0.0
    while at < 0.72:  # teeth: two quick clacks, a tiny gap, two more
        times += [at, at + rng.uniform(0.028, 0.036)]
        at += rng.uniform(0.072, 0.098) + (0.06 if 0.3 < at < 0.4 else 0)
    teeth = scatter(
        0.85,
        times,
        lambda t: (
            stack((0, 0, wood(rng.uniform(1050, 1180), rng, 0.035, 0.0005)), (0, -7, iron(hz("D6"), rng, 0.05, 0.0005)))
            * rng.uniform(0.6, 1)
        ),
    )
    t = clock(0.8)
    line = 196 * (1 + 0.05 * np.sin(2 * np.pi * 12.5 * t)) * (1 - 0.1 * t)
    brr = (
        voice(line, [(0, "u"), (0.4, "r"), (0.8, "u")], 1.15, 1.2, 0.15, rng)
        * (0.35 + 0.65 * np.sin(np.pi * 12.5 * t) ** 2)
        * curve(0.8, (0, 0), (0.1, 1), (0.6, 0.8), (0.8, 0))
    )
    return room(stack((0, 0, teeth), (0, -9, brr)), 0.2, 0.08)


@sound("freeze", 1, HIT)
def freeze(v, rng):
    frost = scatter(
        0.8,
        0.75 * rng.beta(2.4, 1.1, 300),
        lambda at: glass(math.exp(rng.uniform(7.0, 7.9)) * (1 + 0.6 * at), rng, rng.uniform(0.006, 0.03)) * rng.random() ** 2 * (0.3 + at),
    )
    shrink = stack(*[(0.1 + i * 0.09, i * 1.5 - 9, ice(penta(i + 3, 5), rng, 0.16)) for i in range(7)])
    creep = creak(0.75, glide(0.75, (0, 40), (0.75, 110)), (700, 1300, 2300), (0.02, 0.015, 0.01), (1, 0.7, 0.4), rng, 0.5) * curve(
        0.75, (0, 0), (0.6, 1), (0.75, 0)
    )
    clonk = stack((0, 0, iron(hz("D3"), rng, 0.75, 0.0016)), (0, -3, thump(150, 72, 0.25, 0.3)), (0.0, -8, iron(hz("A3"), rng, 0.4, 0.001)))
    return room(tame(stack((0, -9, frost), (0, -9, shrink), (0, -13, creep), (0.8, 0, clonk), (0.98, -11, clonk)), -4), 0.4, 0.15)


@sound("rescue")
def rescue(v, rng):
    run = harp((0, 1, 2, 3, 4, 5, 6, 7, 8, 10), 0.085, rng, 1.2, 0.3, 0.5)
    glow = pad([hz(n) for n in ("D3", "A3", "F#4")], 1.5, [(0, 0), (0.8, 1), (1.5, 0)], rng, (300, 1100))
    top = chime(("D6", "A6"), 0.11, dur=0.8, t60=0.7)
    seed = steam(1.2, [(0, 500), (1.2, 1500)], [(0, 0), (0.7, 1), (1.2, 0)], rng, 1, -3)
    return room(stack((0, 0, run), (0, -12, glow), (0.8, -8, top), (0, -20, seed)), 0.6, 0.22)[: span(1.7)]


@sound("recharge")
def recharge(v, rng):
    d = 1.0
    chord = pad([hz(n) for n in ("D3", "A3", "D4", "F#4")], d, [(0, 0), (0.38, 1), (0.6, 0.7), (d, 0)], rng, (250, 1500))
    fire = cloth(rng, [(0.3, 0.12, 1), (0.45, 0.12, 0.7)], d, 300, 900)
    spark = chime(("D5", "A5", "D6"), 0.09, dur=0.5, t60=0.5)
    return room(stack((0, 0, chord), (0, -5, fire), (0.2, -9, spark), (0.18, -6, thump(120, 80, 0.3))), 0.4, 0.15)


@sound("step_snow", 5)
def step_snow(v, rng):
    d = 0.19
    press = np.r_[rng.normal(0.028, 0.012, 55), rng.normal(0.09, 0.022, 70)]  # heel, then toe
    pack = scatter(
        d,
        np.clip(press, 0, d - 0.02),
        lambda at: band(rng.normal(size=160), 450, rng.uniform(1000, 2100), 2) * np.hanning(160) * rng.random() ** 1.5,
    )
    squeeze = creak(
        d,
        glide(d, (0, 190), (d, 260 + 15 * v)),
        np.array((760, 1240, 1900)) * (1 + 0.05 * v),
        (0.012, 0.01, 0.006),
        (1, 0.7, 0.3),
        rng,
        0.5,
    ) * curve(d, (0, 0), (0.09, 1), (d, 0))
    return stack((0, 0, pack), (0, -13, squeeze), (0, -6, thump(150, 95 + 6 * v, 0.08)), (0.07, -12, thump(140, 90, 0.07)))


@sound("step_grass", 5)
def step_grass(v, rng):
    d = 0.17
    blades = scatter(
        d,
        np.clip(rng.normal(0.05, 0.03, 34), 0, d - 0.02),
        lambda at: band(rng.normal(size=260), rng.uniform(600, 1200), rng.uniform(1800, 3200), 2) * np.hanning(260) * rng.random() ** 2,
    )
    earth = stack((0, 0, thump(165 + 8 * v, 92 + 7 * v, 0.1)), (0, -6, wool(0.07, 420, rng, 0.006)))
    return stack((0, 0, earth), (0, -3, blades))


@sound("step_stone", 3)
def step_stone(v, rng):
    f = (330, 370, 440)[v]
    return stack(
        (0, 0, wood(f * 1.5, rng, 0.05, 0.0009)),
        (0, -3, thump(190, 120, 0.07)),
        (0, -10, iron(hz("D5") * (1 + 0.12 * v), rng, 0.08)),
        (0.018, -14, wood(f * 3.1, rng, 0.03)),
    )


@sound("step_ice", 3)
def step_ice(v, rng):
    f = hz(("B5", "D6", "E6")[v])
    return stack(
        (0, 0, ice(f, rng, 0.15, 0.0007)),
        (0, -2, thump(190, 125, 0.06)),
        (0, -8, wool(0.03, 1100, rng)),
        (0.03, -15, crunch(0.1, 14, rng, 1800, 3800, 0.03)),
    )


@sound("jump", 2)
def jump(v, rng):
    f = (200, 235)[v]
    spring = tone(glide(0.2, (0, f), (0.2, f * 2.2)), shape=(1, 0.35, 0.12)) * curve(0.2, (0, 0), (0.02, 1), (0.1, 0.6), (0.2, 0))
    air = steam(0.2, [(0, 400), (0.2, 1200)], [(0, 0), (0.06, 1), (0.2, 0)], rng, 1, -3)
    return stack((0, 0, spring), (0, -5, air), (0.01, -14, iron(hz("A5"), rng, 0.06)), (0, -5, thump(170, 100, 0.07)))


@sound("land", 2)
def land(v, rng):
    lids = scatter(0.2, (0.03, 0.075, 0.105), lambda at: iron(hz(("A4", "D5")[v]) * rng.uniform(0.98, 1.02), rng, 0.1) * (1 - 5 * at))
    return stack((0, 0, thump(165, 70 + 10 * v, 0.18, 0.25)), (0, -7, wool(0.07, 700, rng)), (0, -13, lids))


@sound("steam_hop", 2)
def steam_hop(v, rng):
    jet = steam(0.46, [(0, 700), (0.08, 2300 + 300 * v), (0.46, 900)], [(0, 0), (0.015, 1), (0.12, 0.6), (0.46, 0)], rng, 0.6, -2)
    push = thump(210, 90, 0.17, 0.25)
    up = tone(glide(0.26, (0, hz("D4")), (0.26, hz(("D5", "E5")[v]))), shape=(1, 0.2, 0.1)) * curve(0.26, (0, 0), (0.04, 1), (0.26, 0))
    return room(tame(stack((0, -1, push), (0, -3, low(jet, 6500)), (0.02, -9, up)), -4), 0.22, 0.1)


@sound("throw")
def throw(v, rng):
    air = steam(0.34, [(0, 350), (0.12, 1300), (0.34, 600)], [(0, 0), (0.09, 1), (0.34, 0)], rng, 1.2, -2)
    flame = cloth(rng, [(0.08, 0.03, 1), (0.15, 0.03, 0.8), (0.22, 0.03, 0.6), (0.29, 0.03, 0.3)], 0.36, 700, 400)
    return stack(
        (0, 0, air),
        (0, -2, flame),
        (0, -8, tone(glide(0.2, (0, 180), (0.2, 330)), shape=(1, 0.3)) * curve(0.2, (0, 0), (0.04, 1), (0.2, 0))),
    )


# ================================================================ the big tricks


def embers(dur, count, rng, speed):
    """Sparks crackling away after a fire has burst."""
    return scatter(
        dur,
        0.04 + rng.exponential(speed, count) % (dur - 0.1),
        lambda at: spark_pop(rng.uniform(700, 2600), rng, rng.uniform(0.006, 0.022)) * rng.random() ** 2.2,
    )


def spark_pop(f, rng, t60):
    """One crackle of burning wood: a splinter of noise that rings a little."""
    n = span(t60 * 1.2)
    return (band(rng.normal(size=n + 80), f * 0.65, min(f * 1.6, 9000), 1)[80:] * 0.5 + modes((f,), (t60,), (1,), t60 * 1.2)[:n]) * fade(
        t60 * 1.2, t60, 0.0004
    )[:n]


@sound("backdraft", 1, BIG)
def backdraft(v, rng):
    d = 1.5
    boom = thump(130, 41, 0.85, 0.35)
    ball = sweep(noise(span(d), rng, -4, 35), glide(d, (0, 2600), (0.12, 1100), (d, 160)), 0.8) * fade(d, 1.15, 0.006)
    roar = cloth(rng, [(0.1, 0.07, 1), (0.24, 0.07, 0.8), (0.38, 0.08, 0.6), (0.55, 0.1, 0.35)], d, 900, 250)
    glow = pad([hz(n) for n in ("D2", "A2", "D3", "F#3")], 0.9, [(0, 0), (0.05, 1), (0.9, 0)], rng, (900, 500))
    x = stack((0, 0, boom), (0, -2, ball), (0, -4, roar), (0, -10, glow), (0.1, -6, embers(1.2, 110, rng, 0.36)))
    return room(tame(soft_clip(x, 1.8), -5), 0.5, 0.14)


def whole_turns(f, dur):
    """The nearest pitch that fits a whole number of waves into a loop."""
    return round(f * dur) / dur


@sound("sun_loop", loop=True)
def sun_loop(v, rng):
    dur = 2.0
    n, t = span(dur), clock(dur)
    hum = np.zeros(n)
    for i, (name, level) in enumerate((("D3", 0.9), ("A3", 0.8), ("D4", 0.7), ("F#4", 0.5), ("A4", 0.3), ("D5", 0.16))):
        f = whole_turns(hz(name), dur)
        pulse = 1 + 0.35 * np.sin(2 * np.pi * ((i % 3 + 2) * t / dur + i * 0.21))
        for d, g in ((0, 1), (0.5, 0.4)):  # two tones half a wave a second apart: a slow, happy throb
            hum += g * level * pulse * tone(f + d, dur, (1, 0.25, 0.12), rng.random())
    flame = band(noise(n, rng, -4), 160, 900, 1, True) * drift(n, rng, 26, 0.25, 1)
    fizz = band(noise(n, rng, -3), 1500, 5200, 1, True) * drift(n, rng, 34, 0, 1) ** 2
    return stack((0, 0, hum), (0, -8, flame), (0, -23, fizz), ring=True)


@sound("sun_burst", 1, BIG)
def sun_burst(v, rng):
    boom = thump(150, 52, 0.6, 0.3)
    air = sweep(noise(span(1.0), rng, -4, 40), glide(1.0, (0, 500), (0.08, 2600), (1.0, 250)), 0.8) * fade(1.0, 0.8, 0.02)
    chord = pad([hz(n) for n in ("D4", "A4", "D5", "F#5")], 0.9, [(0, 0), (0.04, 1), (0.9, 0)], rng, (2200, 900))
    up = stack(*[(0.03 + i * 0.035, -0.6 * i, glock(penta(i, 5), 0.6, 0.55)) for i in range(11)])
    x = stack((0, 0, boom), (0, -3, air), (0, -7, chord), (0, -6, up), (0.1, -11, embers(0.8, 40, rng, 0.2)))
    return room(tame(soft_clip(x, 1.4), -4), 0.55, 0.18)[: span(1.45)]


@sound("popcorn", 4)
def popcorn(v, rng):
    f = hz(("A4", "D5", "E5", "F#5")[v])
    pok = tone(glide(0.07, (0, f * 0.7), (0.03, f * 1.15), (0.07, f * 1.3)), shape=(1, 0.3, 0.12)) * fade(0.07, 0.075, 0.0015)
    skin = band(noise(span(0.03), rng), 900, 3400, 1) * fade(0.03, 0.022, 0.0006)
    flutter = cloth(rng, [(0.03, 0.012, 0.6), (0.06, 0.012, 0.4), (0.085, 0.01, 0.25)], 0.12, 1800, 900)
    return stack((0, 0, pok), (0, -6, skin), (0.02, -10, flutter), (0, -6, thump(230, 140, 0.07)))


@sound("flop_fall")
def flop_fall(v, rng):
    d = 1.0
    t = clock(d)
    line = glide(d, (0, hz("B6")), (0.15, hz("A6")), (d, hz("D5"))) * (1 + 0.012 * np.sin(2 * np.pi * 9 * t))
    slide_ = pipe(line, curve(d, (0, 0), (0.06, 0.7), (0.8, 1), (d, 0)), rng, 0.1, (1, 0.08, 0.05))
    wind = steam(d, [(0, 400), (d, 1300)], [(0, 0), (0.9, 1), (d, 0)], rng, 0.9, -3)
    return stack((0, 0, slide_), (0, -9, wind))


@sound("flop_boom", 1, BIG)
def flop_boom(v, rng):
    d = 2.5
    boom = thump(125, 37, 1.6, 0.45)
    punch = thump(210, 62, 0.3, 0.3)
    earth = sweep(noise(span(d), rng, -6, 28), glide(d, (0, 1600), (0.15, 420), (d, 80)), 0.8) * fade(d, 1.7, 0.004)
    grains = crunch(1.1, 750, rng, 320, 3300, 0.17, 0.017, 0.8)
    chunks = scatter(
        1.5,
        0.08 + rng.exponential(0.3, 22),
        lambda at: ice(rng.uniform(160, 420), rng, 0.2, 0.002) * rng.uniform(0.3, 1) * math.exp(-1.5 * at),
        0.8,
        rng,
    )
    # the whole glacier rings on: low off-key tones under a D, spread left and right
    glacier = stack(
        *[
            (at, -20 * at, pan(ice(hz(n), rng, 4 - 5 * at, 0.0015), side))
            for at, n, side in ((0.004, "D4", 0), (0.03, "A4", -0.6), (0.07, "D5", 0.6), (0.12, "F#5", -0.3), (0.2, "A5", 0.3))
        ]
    )
    pews = scatter(1.6, (0.09, 0.3, 0.62), lambda at: lake_ping(3200, 260 + 200 * at, 0.5, rng) * (1 - at), 0.9, rng)
    rain = glitter(1.7, 120, rng, 4000, 900, 0.2, 0.1, 0.9)
    x = stack(
        (0, 0, boom),
        (0, -3, punch),
        (0, -2, earth),
        (0.003, -5, grains),
        (0, -8, chunks),
        (0, -1, glacier),
        (0, -8, pews),
        (0.06, -12, rain),
    )
    return room(tame(soft_clip(x, 2.2), -4), 1.1, 0.2, 3500, True)[: span(d)]


@sound("heatwave", 2, HIT)
def heatwave(v, rng):
    d = 0.85
    wave = steam(d, [(0, 220), (0.3, 1300 + 250 * v), (d, 260)], [(0, 0), (0.04, 0.6), (0.28, 1), (d, 0)], rng, 0.9, -4)
    shimmer = 1 + 0.35 * np.sin(2 * np.pi * np.cumsum(glide(d, (0, 26), (d, 9))) / SR)  # hot air flickers
    chord = pad([hz(n) for n in (("D3", "A3", "F#4"), ("E3", "B3", "A4"))[v]], d, [(0, 0), (0.25, 1), (d, 0)], rng, (400, 1500))
    return room(
        stack((0, 0, wave * shimmer), (0, -3, thump(130, 58, 0.4, 0.25)), (0, -7, chord * shimmer), (0.1, -19, embers(0.6, 30, rng, 0.2))),
        0.35,
        0.12,
    )


@sound("flash_boil", 1, HIT)
def flash_boil(v, rng):
    # a whoomp at once, so the key press feels answered; the chips race to the boil; three puffs pop out
    d = 0.34
    bubbles = scatter(
        d + 0.06,
        d * np.sqrt(rng.random(60)),
        lambda at: bubble(320 * 2 ** (2.3 * at / d) * rng.uniform(0.85, 1.2), rng, 0.05, 1.5) * rng.uniform(0.3, 1) * (0.4 + 2 * at),
    )
    hiss = steam(
        0.95, [(0, 900), (d, 2600), (0.95, 1000)], [(0, 0), (0.02, 0.7), (0.12, 0.4), (d, 1), (0.5, 0.45), (0.95, 0)], rng, 0.7, -2
    )
    pops = stack(*[(d + i * 0.07, -i, kettle_pop(i, rng)) for i in range(3)])
    bells = chime(("D5", "A5", "D6"), 0.07, dur=0.5, t60=0.4)
    x = stack(
        (0, -2, thump(170, 72, 0.3, 0.3)),
        (0, -3, bubbles),
        (0, -8, low(hiss, 7000)),
        (0, 0, pops),
        (d, -3, thump(160, 85, 0.22, 0.3)),
        (d, -8, bells),
    )
    return room(tame(x, -4), 0.3, 0.13)


# ================================================================ contraptions


@sound("geyser_rumble", loop=True)
def geyser_rumble(v, rng):
    dur = 2.0
    n = span(dur)
    deep = band(noise(n, rng, -6, 25), 32, 170, 1, True) * drift(n, rng, 18, 0.4, 1)
    water = scatter(
        dur,
        rng.random(42) * dur,
        lambda at: bubble(rng.uniform(110, 330), rng, rng.uniform(0.08, 0.16), 1.7) * rng.uniform(0.2, 1),
        ring=True,
    )
    lid = scatter(
        dur,
        (0.18, 0.27, 0.33, 0.88, 1.36, 1.43, 1.52),
        lambda at: iron(hz("D4") * rng.uniform(0.985, 1.015), rng, 0.2, 0.0012) * rng.uniform(0.3, 1),
        ring=True,
    )
    leak = band(noise(n, rng, -3), 1200, 4200, 1, True) * drift(n, rng, 14, 0, 1) ** 2
    return soft_ring(stack((0, 0, deep), (0, -6, water), (0, -11, lid), (0, -21, leak), ring=True))


def soft_ring(x, drive=1.3):
    """soft_clip for loops: clip a longer piece and cut the middle out, so the seam stays perfect."""
    m = 2000
    return soft_clip(np.concatenate([x[-m:], x, x[:m]]), drive)[m:-m]


@sound("geyser_blow", 1, BIG)
def geyser_blow(v, rng):
    d = 2.9
    lid = stack((0, 0, iron(hz("A3"), rng, 0.7, 0.001)), (0, -4, iron(hz("D4"), rng, 0.5)))
    push = thump(150, 46, 0.7, 0.35)
    jet = sweep(noise(span(d), rng, -4, 40), glide(d, (0, 500), (0.25, 2300), (1.3, 1700), (d, 400)), 0.7) * curve(
        d, (0, 0), (0.03, 0.8), (0.3, 1), (1.3, 0.7), (2.2, 0.2), (d, 0)
    )
    jet *= drift(len(jet), rng, 60, 0.6, 1)
    body = sweep(noise(span(d), rng, -5, 40), glide(d, (0, 120), (0.3, 420), (d, 140)), 1.5, "band") * curve(
        d, (0, 0), (0.1, 1), (1.4, 0.8), (d, 0)
    )
    whoop = tone(glide(0.9, (0, 110), (0.6, hz("D4")), (0.9, hz("A4"))), shape=(1, 0.4, 0.2)) * curve(0.9, (0, 0), (0.4, 1), (0.9, 0))
    drops = scatter(
        d, 1.0 + 1.75 * rng.beta(1.2, 1.6, 90), lambda at: bubble(snap(rng.uniform(600, 2600)), rng, 0.05, 1.2) * rng.random() ** 1.5
    )
    chips = scatter(d, 0.9 + 1.7 * rng.beta(1.3, 1.6, 60), lambda at: glass(snap(rng.uniform(1300, 3600)), rng, 0.08) * rng.random() ** 1.6)
    x = stack((0, -1, lid), (0, 0, push), (0, 0, jet), (0, -6, body), (0.05, -9, whoop), (0, -11, drops), (0, -13, chips))
    return room(tame(soft_clip(x, 1.6), -6), 0.5, 0.14)[: span(3.0)]


@sound("bellows_in", 1, HIT)
def bellows_in(v, rng):
    d = 2.45
    loud = [(0, 0), (0.25, 0.25), (1.6, 0.75), (2.25, 1), (2.36, 0.7), (d, 0)]
    air = noise(span(d), rng, -2, 60)
    mouth = sum(
        sweep(air, glide(d, (0, a), (2.3, b), (d, b * 0.8)), 3.5, "band") * g
        for a, b, g in ((230, 620, 1), (560, 1250, 0.7), (1500, 2500, 0.25))
    )
    flutter = 1 + 0.3 * np.sin(2 * np.pi * np.cumsum(glide(d, (0, 9), (d, 24))) / SR)  # leather sides that tremble
    leather = creak(1.1, glide(1.1, (0, 45), (1.1, 80)), (260, 520, 890), (0.04, 0.03, 0.02), (1, 0.7, 0.4), rng, 0.35) * curve(
        1.1, (0, 0), (0.2, 1), (1.1, 0)
    )
    deep = low(noise(span(d), rng, -6, 35), 130) * curve(d, *loud)
    rise = tone(glide(d, (0, hz("D3")), (2.3, hz("A3")), (d, hz("A3"))), shape=(1, 0.5, 0.25, 0.1)) * curve(d, *loud)
    hup = stack((0, 0, wood(210, rng, 0.12, 0.002)), (0, -2, thump(130, 80, 0.15)))
    return room(
        tame(stack((0, 0, mouth * curve(d, *loud) * flutter), (0.05, -12, leather), (0, -11, deep), (0, -17, rise), (2.33, -9, hup)), -4),
        0.25,
        0.1,
    )[: span(2.55)]


@sound("bellows_out", 1, HIT)
def bellows_out(v, rng):
    d = 1.05
    air = noise(span(d), rng, -3, 50)
    mouth = sum(sweep(air, glide(d, (0, a), (d, b)), 2.5, "band") * g for a, b, g in ((900, 240, 1), (1700, 600, 0.6), (2900, 1500, 0.2)))
    push = thump(170, 60, 0.45, 0.35)
    return room(
        tame(
            stack(
                (0, 0, mouth * curve(d, (0, 0), (0.05, 1), (0.3, 0.6), (d, 0))),
                (0, 0, push),
                (0, -10, wood(230, rng, 0.1, 0.002)),
                (0.02, -14, pad([hz("D3"), hz("A3")], 0.7, [(0, 0), (0.06, 1), (0.7, 0)], rng)),
            ),
            -4,
        ),
        0.35,
        0.13,
    )


# ================================================================ helpers


@sound("toast_pop", 2)
def toast_pop(v, rng):
    t = clock(0.34)
    f = (185, 220)[v]
    boing = tone(f * (1 + 0.22 * np.exp(-t / 0.12) * np.sin(2 * np.pi * 23 * t)), shape=(1, 0.6, 0.5, 0.3, 0.2, 0.12)) * fade(
        0.34, 0.34, 0.003
    )
    chunk = stack((0, 0, wood(310, rng, 0.07)), (0, -4, iron(hz("A4"), rng, 0.12)), (0.018, -5, wood(520, rng, 0.04)))
    ding = stack((0, 0, warm_bell(hz(("D6", "E6")[v]), 0.5, 0.5)), (0, -8, glock(hz(("A6", "B6")[v]), 0.4, 0.3)))
    return room(stack((0, 0, chunk), (0.02, -2, boing), (0.13, -2, ding)), 0.28, 0.1)


@sound("helper_hop", 3)
def helper_hop(v, rng):
    f = hz(("D4", "E4", "F#4")[v])
    boip = tone(glide(0.12, (0, f), (0.12, f * 1.8)), shape=(1, 0.2, 0.08)) * curve(0.12, (0, 0), (0.015, 1), (0.12, 0))
    return stack((0, 0, boip), (0, -10, iron(hz("D6"), rng, 0.05)), (0.1, -13, wood(700 + 60 * v, rng, 0.03)))


@sound("cup_clink", 3)
def cup_clink(v, rng):
    f = hz(("D6", "E6", "B5")[v])
    cup = lambda g, t: modes((g, 1.71 * g, 2.43 * g, 3.4 * g), (t, t * 0.6, t * 0.4, t * 0.25), (1, 0.5, 0.3, 0.12), t, 0.0004)
    return room(
        stack((0, 0, cup(f, 0.32)), (0.045, -6, cup(snap(f * 1.45), 0.22)), (0, -10, wood(900, rng, 0.02)), (0.11, -14, cup(f, 0.12))),
        0.2,
        0.08,
    )


@sound("moka_bubble", 2)
def moka_bubble(v, rng):
    times = np.cumsum(rng.uniform(0.03, 0.06, 10))
    gurgle = scatter(
        0.6, times, lambda at: bubble((300, 350)[v] * (1 + 1.1 * at) * rng.uniform(0.9, 1.15), rng, 0.07, 1.6) * rng.uniform(0.5, 1)
    )
    spout = steam(0.55, [(0, 700), (0.55, 1800)], [(0, 0), (0.35, 1), (0.55, 0)], rng, 1.2, -3)
    lid = scatter(0.6, (0.2, 0.27, 0.47), lambda at: iron(hz("D5"), rng, 0.09) * rng.uniform(0.5, 1))
    return room(stack((0, 0, gurgle), (0, -15, spout), (0, -13, lid)), 0.2, 0.08)


def wicker(dur, rng, rate, up=1.0):
    """Dry canes rubbing against each other."""
    return creak(dur, rate, np.array((540, 930, 1480, 2250)) * up, (0.02, 0.015, 0.012, 0.008), (1, 0.9, 0.6, 0.3), rng, 0.45)


@sound("basket_creak", 2)
def basket_creak(v, rng):
    d = 0.36
    a = wicker(d, rng, glide(d, (0, (70, 120)[v]), (d, (150, 65)[v])), (1, 1.12)[v]) * curve(
        d, (0, 0), (0.06, 1), (0.16, 0.35), (0.24, 0.9), (d, 0)
    )
    snaps = scatter(d, rng.random(6) * 0.3, lambda at: wood(rng.uniform(800, 1500), rng, 0.02) * rng.uniform(0.3, 1))
    return stack((0, 0, a), (0, -8, snaps), (0, -10, wool(0.2, 600, rng, 0.08)))


def hum_voice(steps, level, dur, rng, mouth="o", vibrato=0.01, size=1.3):
    """A helper humming: a small round voice."""
    t = clock(dur)
    line = glide(dur, *steps) * (1 + vibrato * np.sin(2 * np.pi * 5.5 * t))
    return voice(line, [(0, mouth)], size, 1.0, 0.06, rng, 6) * curve(dur, *level)


@sound("helper_nap")
def helper_nap(v, rng):
    a, b = hz("A4"), hz("D4")
    two = hum_voice(
        [(0, a), (0.3, a), (0.42, b), (0.8, b), (0.95, b * 0.88)],
        [(0, 0), (0.06, 1), (0.3, 0.6), (0.36, 0.4), (0.45, 0.9), (0.95, 0)],
        0.95,
        rng,
        "u",
        0.014,
    )
    bells = stack((0, 0, marimba(a, 0.4, 0.35, 0.003)), (0.4, 0, marimba(b, 0.5, 0.45, 0.003)))
    sigh = steam(0.5, [(0, 900), (0.5, 350)], [(0, 0), (0.1, 1), (0.5, 0)], rng, 1.2, -3)
    return room(stack((0, 0, two), (0, -5, bells), (0.45, -17, sigh)), 0.35, 0.14)


@sound("helper_wake")
def helper_wake(v, rng):
    notes = ("D5", "F#5", "A5")
    sing = stack(
        *[
            (
                i * 0.115,
                0,
                hum_voice([(0, hz(n) * 0.85), (0.025, hz(n)), (d, hz(n))], [(0, 0), (0.02, 1), (d * 0.6, 0.8), (d, 0)], d, rng, m),
            )
            for i, (n, d, m) in enumerate(zip(notes, (0.1, 0.1, 0.26), "uoi"))
        ]
    )
    bells = stack(*[(i * 0.115, 0, marimba(hz(n), 0.3, 0.25)) for i, n in enumerate(notes)], (0.23, -4, warm_bell(hz("D6"), 0.5, 0.45)))
    return room(stack((0, -2, sing), (0, 0, bells)), 0.3, 0.12)


@sound("hug")
def hug(v, rng):
    squeeze = cloth(rng, [(0.16, 0.1, 1), (0.42, 0.12, 0.5)], 0.7, 420, 900)
    aww = hum_voice(
        [(0, hz("D4")), (0.2, hz("A4")), (0.5, hz("F#4")), (0.75, hz("F#4"))],
        [(0, 0), (0.12, 0.8), (0.3, 1), (0.75, 0)],
        0.75,
        rng,
        "m",
        0.008,
        1.15,
    )
    heart = stack((0, 0, warm_bell(hz("F#5"), 0.5, 0.5)), (0.09, 0, warm_bell(hz("A5"), 0.55, 0.5)))
    warm = pad([hz(n) for n in ("D3", "A3", "D4")], 0.9, [(0, 0), (0.3, 1), (0.9, 0)], rng, (300, 800))
    return room(stack((0, -2, squeeze), (0.05, -2, aww), (0.3, -5, heart), (0, -7, warm)), 0.35, 0.14)[: span(1.05)]


# ================================================================ hampers, neighbours, puzzles


@sound("hamper_hit", 3, HIT)
def hamper_hit(v, rng):
    f = hz(("D4", "E4", "F#4")[v])
    box = stack((0, 0, wood(f, rng, 0.15, 0.0014)), (0, -2, thump(160, 88, 0.16, 0.2)))
    cane = wicker(0.16, rng, curve(0.16, (0, 240), (0.16, 90))) * fade(0.16, 0.16, 0.001)
    frost = stack((0, 0, ice(snap(f * 3), rng, 0.32)), (0, -2, crunch(0.15, 45, rng, 1200, 3900, 0.025)))
    return room(tame(stack((0, 0, box), (0, -6, cane), (0.002, -6, frost)), -3), 0.22, 0.09)


@sound("hamper_open")
def hamper_open(v, rng):
    lid = wicker(0.36, rng, glide(0.36, (0, 55), (0.36, 170)), 0.9) * curve(0.36, (0, 0), (0.1, 0.6), (0.3, 1), (0.36, 0))
    clack = stack((0, 0, wood(290, rng, 0.1)), (0, -3, thump(170, 100, 0.12)), (0.07, -7, wood(330, rng, 0.07)))
    shine = stack(*[(i * 0.055, 0, glock(hz(n), 0.7, 0.65)) for i, n in enumerate(("A5", "D6", "F#6", "A6"))])
    return room(
        stack(
            (0, -6, lid),
            (0.33, -1, clack),
            (0.4, -3, shine),
            (0.4, -2, harp((5, 7, 8, 10), 0.055, rng, 0.8)),
            (0.5, -20, glitter(0.5, 18, rng, 3000, 5200, 0.1)),
        ),
        0.4,
        0.15,
    )[: span(1.25)]


@sound("neighbour_free", 1, HIT)
def neighbour_free(v, rng):
    shell = stack((0, 0, ice_break(2, rng)), (0.1, -8, ice_fall(0, rng)))
    tune = [(0, "D5", 0.11), (0.12, "A5", 0.11), (0.24, "F#5", 0.11), (0.36, "A5", 0.11), (0.48, "D6", 0.55)]
    bells = stack(*[(at, 0, marimba(hz(n), 0.5, 0.45)) for at, n, _ in tune], *[(at, -7, glock(hz(n), 0.7, 0.65)) for at, n, _ in tune])
    hooray = stack(
        (
            0,
            0,
            hum_voice(
                [(0, hz("A4")), (0.1, hz("A4")), (0.16, hz("D5")), (0.5, hz("D5")), (0.62, hz("A4"))],
                [(0, 0), (0.04, 0.7), (0.12, 0.4), (0.2, 1), (0.62, 0)],
                0.62,
                rng,
                "a",
                0.012,
                1.2,
            ),
        ),
        (
            0.02,
            -4,
            hum_voice(
                [(0, hz("F#4")), (0.1, hz("F#4")), (0.16, hz("A4")), (0.6, hz("A4"))],
                [(0, 0), (0.04, 0.7), (0.12, 0.4), (0.2, 1), (0.6, 0)],
                0.6,
                rng,
                "e",
                0.012,
                1.35,
            ),
        ),
    )
    return room(stack((0, -2, shell), (0.42, 0, bells), (0.9, -5, hooray), (0.9, -5, harp((0, 3, 5, 7, 10), 0.03, rng, 1.0))), 0.45, 0.15)[
        : span(1.95)
    ]


@sound("talk", 6)
def talk(v, rng):
    d, steps, mouth, start = (
        (0.20, [(0, 300), (0.06, 375), (0.20, 295)], [(0, "u"), (0.05, "a"), (0.20, "a")], "b"),  # ba
        (0.24, [(0, 290), (0.12, 330), (0.24, 370)], [(0, "m"), (0.07, "m"), (0.11, "o"), (0.24, "o")], ""),  # mo?
        (0.24, [(0, 330), (0.24, 480)], [(0, "w"), (0.10, "i"), (0.24, "i")], ""),  # wee
        (0.22, [(0, 440), (0.22, 290)], [(0, "y"), (0.05, "u"), (0.22, "u")], "d"),  # doo
        (0.27, [(0, 330), (0.12, 440), (0.27, 330)], [(0, "m"), (0.06, "y"), (0.14, "a"), (0.27, "e")], ""),  # nya
        (0.17, [(0, 370), (0.17, 440)], [(0, "o"), (0.07, "a"), (0.17, "u")], "p"),
    )[v]  # pa
    sing = voice(glide(d, *steps), mouth, 1.28, 0.1, 0.07, rng, 7) * curve(d, (0, 0), (0.022, 0.9), (d * 0.5, 1), (d, 0))
    lips = {"b": thump(230, 150, 0.04), "d": wool(0.018, 3000, rng, 0.001), "p": wool(0.03, 1800, rng, 0.001)}.get(start)
    return stack((0.012, 0, sing), *([(0, -12, lips)] if start else []))


@sound("bird", 5)
def bird(v, rng):
    f = penta(v, 6)
    d = 0.4
    t = clock(d)
    line = f * (
        1 - 0.22 * np.exp(-t / 0.014) + 0.05 * np.sin(2 * np.pi * 30 * t) * np.clip(1 - t / 0.1, 0, 1)
    )  # a flip and a short trill, then a clear note
    sing = tone(line, shape=(1, 0.1, 0.05)) * curve(d, (0, 0), (0.025, 0.9), (0.1, 0.75), (0.2, 1), (d, 0))
    peep = chirp(f * 1.5, 0.05, rng, 0.2)
    return room(stack((0, 0, sing), (0, -20, peep)), 0.3, 0.14)


@sound("pipe_turn", 2)
def pipe_turn(v, rng):
    f = hz(("A3", "B3")[v])
    tube = lambda g, t: modes(
        g * np.array((1, 2, 3.01, 4.03, 5.3)), np.array((1, 0.8, 0.6, 0.4, 0.2)) * t, (1, 0.7, 0.5, 0.3, 0.15), t, 0.0008
    )
    ratchet = stack(*[(i * 0.042, i - 5, wood(1150 + 60 * i, rng, 0.02, 0.0004)) for i in range(5)])
    squeal = creak(0.2, glide(0.2, (0, 260), (0.2, 350)), (900, 1500), (0.012, 0.01), (1, 0.6), rng, 0.04) * curve(
        0.2, (0, 0), (0.1, 1), (0.2, 0)
    )
    return room(
        stack(
            (0, -2, ratchet), (0, -17, squeal), (0.22, 0, tube(f, 0.24)), (0.22, -3, thump(170, 100, 0.1)), (0.22, -8, wood(420, rng, 0.05))
        ),
        0.22,
        0.1,
    )


@sound("log_drop", 2)
def log_drop(v, rng):
    f = hz(("D3", "E3")[v])
    log = lambda g: stack(
        (0, 0, modes(g * np.array((1, 2.2, 3.4, 5.1, 7.3)), (0.18, 0.13, 0.09, 0.06, 0.035), (1, 0.9, 0.55, 0.3, 0.12), 0.2, 0.0015)),
        (0, -4, thump(150, 78, 0.16)),
    )
    return room(stack((0, 0, log(f)), (0.13, -9, log(f * 1.1)), (0.2, -16, log(f * 1.06))), 0.25, 0.1)


@sound("tile", 2)
def tile(v, rng):
    f = hz(("A5", "D6")[v])
    return room(
        stack((0, 0, ice(f, rng, 0.24, 0.0005)), (0, -5, thump(200, 130, 0.07)), (0.01, -12, crunch(0.1, 14, rng, 1800, 3800, 0.02))),
        0.2,
        0.08,
    )


@sound("slide")
def slide(v, rng):
    d = 0.8
    loud = [(0, 0), (0.06, 1), (0.45, 0.7), (d, 0)]
    skid = steam(d, [(0, 600), (0.12, 1250), (d, 520)], loud, rng, 1.6, -2) * (0.5 + 3 * low(np.abs(noise(span(d), rng)), 60))
    sing = sum(sweep(noise(span(d), rng), hz(n) * (1 + 0.02 * k), 45, "band") for k, n in enumerate(("D5", "A5"))) * curve(
        d, *loud
    )  # the slab hums as it goes
    low_ = low(noise(span(d), rng, -6, 50), 190) * curve(d, *loud)
    return room(stack((0, 0, high(skid, 180)), (0, -6, sing), (0, -12, low_), (0, -8, thump(160, 95, 0.12))), 0.25, 0.1)


@sound("fire_out")
def fire_out(v, rng):
    d = 1.2
    hiss = steam(d, [(0, 2600), (0.3, 1500), (d, 420)], [(0, 0), (0.05, 1), (0.35, 0.5), (d, 0)], rng, 0.7, -2)
    sink = pad([hz("D4"), hz("A3")], 0.9, [(0, 0), (0.06, 1), (0.9, 0)], rng, (900, 250))
    bend = tone(glide(0.8, (0, hz("A4")), (0.25, hz("A4")), (0.8, hz("D4"))), shape=(1, 0.3, 0.1)) * curve(0.8, (0, 0), (0.05, 1), (0.8, 0))
    return room(
        tame(
            stack(
                (0, 0, hiss),
                (0, -4, thump(120, 60, 0.4, 0.25)),
                (0, -8, sink),
                (0.05, -10, bend),
                (0.2, -12, embers(0.9, 30, rng, 0.3)),
                (0.95, -12, iron(hz("D4"), rng, 0.3)),
            ),
            -4,
        ),
        0.4,
        0.15,
    )


# ================================================================ the Sun


@sound("sun_snore", loop=True)
def sun_snore(v, rng):
    dur = 5.0
    n = span(dur)
    # in: a slow rattle deep in the throat
    d = 1.9
    t = clock(d)
    flutter = glide(d, (0, 27), (1.0, 38), (d, 31)) * (1 + 0.05 * np.sin(2 * np.pi * 3.1 * t))
    rattle = voice(flutter, [(0, "u"), (1.0, "o"), (d, "u")], 0.72, 0.75, sharp=5) * curve(d, (0, 0), (0.5, 0.7), (1.2, 1), (d, 0))
    in_air = steam(d, [(0, 320), (1.2, 760), (d, 500)], [(0, 0), (1.2, 1), (d, 0)], rng, 1.6, -3)
    # out: a sleepy whistle through the lips, sagging from A to D
    e = 1.9
    u = clock(e)
    line = glide(e, (0, hz("A4")), (0.4, hz("B4")), (1.5, hz("D4")), (e, hz("D4") * 0.94)) * (1 + 0.012 * np.sin(2 * np.pi * 5 * u))
    puff = pipe(line, curve(e, (0, 0), (0.35, 1), (1.3, 0.6), (e, 0)), rng, 0.3, (1, 0.08, 0.05))
    out_air = steam(e, [(0, 900), (e, 380)], [(0, 0), (0.3, 1), (e, 0)], rng, 1.2, -3)
    lips = voice(glide(0.5, (0, 24), (0.5, 15)), [(0, "u")], 0.9, 0.8, sharp=4) * curve(0.5, (0, 0), (0.1, 1), (0.5, 0))
    bed = band(noise(n, rng, -5, 40), 60, 500, 1, True) * drift(n, rng, 4, 0.4, 1)
    return stack(
        (0.2, 0, rattle), (0.2, -9, in_air), (2.55, -8, puff), (2.5, -10, out_air), (4.15, -10, lips), (0, -34, bed), dur=dur, ring=True
    )


@sound("sun_yawn", 1, HIT)
def sun_yawn(v, rng):
    d = 2.5
    t = clock(d)
    line = glide(d, (0, hz("D3")), (0.7, hz("A3")), (1.1, hz("B3")), (2.1, hz("D3")), (d, hz("D3") * 0.8)) * (
        1 + 0.012 * np.sin(2 * np.pi * 4.6 * t) * np.clip(t - 0.5, 0, 1)
    )
    mouth = [(0, "m"), (0.35, "u"), (0.9, "a"), (1.5, "a"), (2.1, "o"), (d, "m")]
    loud = curve(d, (0, 0), (0.3, 0.4), (1.0, 1), (1.7, 0.75), (d, 0))
    sing = voice(line, mouth, 0.85, 1.05, 0.12, rng, 6) * loud
    belly = voice(line * 0.5, mouth, 0.7, 0.9, sharp=5) * loud
    air = steam(d, [(0, 400), (1, 1300), (d, 450)], [(0, 0), (0.9, 1), (d, 0)], rng, 1, -3)
    smack = stack((0, 0, bubble(300, rng, 0.05, 1.5)), (0.13, -2, bubble(260, rng, 0.05, 1.5)))
    return room(stack((0, 0, sing), (0, -5, belly), (0, -14, air), (2.28, -12, smack)), 0.6, 0.16)[: span(2.6)]


def choir(notes, dur, level, rng):
    """Everybody in the valley sings "ooh" that opens to "aah". Spread over the stage."""
    out = np.zeros((span(dur), 2))
    t = clock(dur)
    for i, name in enumerate(notes):
        for side in (-1, 1):
            line = hz(name) * (1 + side * 0.003 + 0.007 * np.sin(2 * np.pi * rng.uniform(4.6, 5.6) * t + rng.random() * 6))
            out += pan(
                voice(line, [(0, "u"), (0.35, "a"), (dur * 0.8, "a"), (dur, "o")], rng.uniform(0.95, 1.1), 1.3, 0.04, rng, 6),
                side * (0.25 + 0.12 * i),
            )
    return out * curve(dur, *level)[:, None]


@sound("sun_wake", 1, BIG)
def sun_wake(v, rng):
    # 0 to 1.3 s: the light comes up behind the hills. 1.3 s: it spills over. Then everything blooms.
    top = 1.3
    rise = (
        sweep(noise(span(top), rng, -3, 50), glide(top, (0, 180), (top, 3200)), 0.9) * curve(top, (0, 0), (top - 0.03, 1), (top, 0)) ** 1.6
    )
    dawn = pad([hz(n) for n in ("D3", "A3", "D4")], 1.5, [(0, 0), (1.3, 1), (1.5, 0)], rng, (250, 1500))
    run = scatter(
        top + 1,
        0.22 + np.arange(13) * 0.083,
        lambda at: pluck(penta(int(round((at - 0.22) / 0.083))), 0.9, 1.1, 0.35, rng) * (0.35 + 0.5 * at),
        0.6,
        rng,
    )
    boom = thump(120, hz("D2") / 2, 1.3, 0.5)
    flash = sweep(noise(span(2.6), rng, -3, 50), glide(2.6, (0, 4200), (0.4, 2400), (2.6, 300)), 0.7) * fade(2.6, 2.4, 0.01)
    tune = [(0, "A4", 0.40), (0.42, "D5", 0.40), (0.84, "F#5", 0.40), (1.26, "A5", 1.9)]
    horns = stack(
        *[(at, 0, pan(brass(hz(n), d, rng, 1.0), -0.25)) for at, n, d in tune],
        *[
            (at, -3, pan(brass(hz(n), d, rng, 0.9), 0.3))
            for at, n, d in ((0, "F#4", 0.4), (0.42, "A4", 0.4), (0.84, "D5", 0.4), (1.26, "D5", 1.9), (1.26, "F#5", 1.9))
        ],
        *[(at, -1, brass(hz(n), d, rng, 0.9)) for at, n, d in ((0, "D3", 1.2), (1.26, "D3", 1.9), (1.26, "A3", 1.9))],
    )
    sing = choir(("D4", "A4", "D5", "F#5"), 3.4, [(0, 0), (0.15, 0.7), (1.4, 1), (2.3, 0.7), (3.4, 0)], rng)
    warm = pad([hz(n) for n in ("D3", "A3", "D4", "F#4", "A4", "E5")], 4.3, [(0, 0), (0.06, 1), (2.6, 0.75), (4.3, 0)], rng, (900, 2000))
    # flowers: hundreds of little bells, climbing
    bloom = scatter(
        4.4,
        3.4 * rng.beta(1.1, 1.9, 190),
        lambda at: (
            (glock if rng.random() < 0.6 else warm_bell)(penta(min(14, rng.integers(0, 6) + int(at * 3)), 5), 0.55, 0.5)
            * rng.random() ** 1.5
            * (1 - at / 4.6)
        ),
        0.95,
        rng,
    )
    birds = scatter(
        4.6,
        (2.3, 2.42, 2.54, 2.9, 3.0, 3.3, 3.42, 3.54, 3.66),
        lambda at: chirp(penta(rng.integers(3, 9), 6), 0.1, rng, 0.25, 0.04) * rng.uniform(0.5, 1),
        0.9,
        rng,
    )
    last = stack(
        *[(i * 0.05, 0, pan(pluck(penta(s, 3), 1.7, 2.0, 0.35, rng), -0.5 + 0.14 * i)) for i, s in enumerate((0, 3, 5, 7, 8, 10, 12, 15))]
    )
    bell = warm_bell(hz("D5"), 1.8, 1.8)
    x = stack(
        (0, -9, rise),
        (0, -8, dawn),
        (0, -8, run),
        (top, 0, boom),
        (top, -9, flash),
        (top, -2, horns),
        (top, -6, sing),
        (top, -8, warm),
        (top + 0.05, 1, bloom),
        (top, -13, birds),
        (4.35, -7, last),
        (4.35, -12, bell),
    )
    return room(tame(soft_clip(x, 1.6), -2), 1.1, 0.2, 5000, True)[: span(6.0)]


# ================================================================ weather and places, all loops
# These are mono to save space. Played twice at once, one copy to the left and one to the right and half a loop later,
# they fill the whole stage.


@sound("hearth_loop", loop=True)
def hearth_loop(v, rng):
    dur = 6.0
    n = span(dur)
    roar = band(noise(n, rng, -6, 35), 45, 260, 1, True) * drift(n, rng, 48, 0.35, 1)
    lick = band(noise(n, rng, -4), 250, 1100, 1, True) * drift(n, rng, 70, 0, 1) ** 2
    hiss = band(noise(n, rng, -4), 900, 4500, 1, True) * drift(n, rng, 12, 0.5, 1)
    ticks = list(rng.random(46) * dur)
    for start in rng.random(9) * dur:  # crackles come in families
        ticks += list(start + np.cumsum(rng.exponential(0.028, rng.integers(4, 13))))
    crackle = scatter(
        dur, ticks, lambda at: spark_pop(math.exp(rng.uniform(6.6, 8.1)), rng, rng.uniform(0.004, 0.016)) * rng.random() ** 2, ring=True
    )
    pops = scatter(
        dur, (0.7, 2.15, 3.6, 4.05, 5.3), lambda at: spark_pop(rng.uniform(500, 1000), rng, 0.035) * rng.uniform(0.6, 1), ring=True
    )
    return tame(soft_ring(stack((0, -10, roar), (0, -12, lick), (0, -25, hiss), (0, -1, crackle), (0, 0, pops), ring=True), 1.5), -4, True)


@sound("wind_loop", loop=True)
def wind_loop(v, rng):
    dur = 8.0
    n = span(dur)
    gust = curve(dur, (0, 0.5), (1.2, 1), (2.5, 0.42), (3.9, 0.78), (4.8, 0.38), (6.3, 0.95), (7.4, 0.42), (dur, 0.5))
    deep = band(noise(n, rng, -5, 35), 60, 320, 1, True) * gust
    body = sweep(noise(n, rng, -3), 350 + 900 * gust, 1.1, "band", True) * gust
    howl = sweep(noise(n, rng), hz("A4") + (hz("D5") - hz("A4")) * drift(n, rng, 6), 22, "band", True) * gust**2  # sings between A and D
    howl2 = sweep(noise(n, rng), hz("A5") * (0.82 + 0.25 * drift(n, rng, 7)), 26, "band", True) * gust**3
    snow = band(noise(n, rng, -2), 2400, 7500, 1, True) * gust**2 * drift(n, rng, 60, 0.5, 1)
    return tame(stack((0, -2, deep), (0, -2, body), (0, -3, howl), (0, -11, howl2), (0, -18, snow), ring=True), -4, True)


@sound("breeze_loop", loop=True)
def breeze_loop(v, rng):
    dur = 8.0
    n = span(dur)
    puff = curve(dur, (0, 0.5), (1.5, 0.8), (3, 0.42), (4.8, 1), (6.5, 0.5), (7.3, 0.62), (dur, 0.5))
    air = sweep(noise(n, rng, -4, 60), 350 + 700 * puff, 0.7, "low", True) * puff
    leaves = band(noise(n, rng, -2), 1500, 5200, 1, True) * puff**2 * drift(n, rng, 150, 0.1, 1) ** 1.5
    grass = band(noise(n, rng, -3), 700, 2000, 1, True) * drift(n, rng, 70, 0.2, 1) * puff
    return tame(stack((0, 0, air), (0, -15, leaves), (0, -12, grass), ring=True), -4, True)


@sound("rain_loop", loop=True)
def rain_loop(v, rng):
    dur = 6.0
    n = span(dur)
    veil = band(noise(n, rng, -4), 500, 5000, 1, True) * drift(n, rng, 5, 0.7, 1)
    leaves = scatter(
        dur,
        rng.random(420) * dur,
        lambda at: band(rng.normal(size=200), 500, rng.uniform(1200, 2600), 1) * np.hanning(200) * rng.random() ** 2,
        ring=True,
    )
    plinks = scatter(
        dur,
        rng.random(70) * dur,
        lambda at: bubble(snap(rng.uniform(700, 2400)), rng, rng.uniform(0.03, 0.07), 1.12) * rng.random() ** 2,
        ring=True,
    )
    puddle = scatter(dur, rng.random(26) * dur, lambda at: bubble(rng.uniform(280, 600), rng, 0.07, 1.6) * rng.random(), ring=True)
    return tame(room(stack((0, -9, veil), (0, -2, leaves), (0, -3, plinks), (0, -6, puddle), ring=True), 0.3, 0.15, ring=True), -4, True)


@sound("birds_loop", loop=True)
def birds_loop(v, rng):
    dur = 10.0
    n = span(dur)
    near, far = np.zeros(n), np.zeros(n)

    def song(buffer, at, notes, gap, length, level, flip=0.2, trill=0.0):
        for i, s in enumerate(notes):
            place(buffer, at + i * gap, level * rng.uniform(0.8, 1) * chirp(penta(s, 6), length, rng, flip, trill), True)

    for at in (0.3, 5.4):  # a tit: high low, high low, high low
        song(near, at, (6, 3, 6, 3, 6, 3), 0.17, 0.13, 0.8)
    for at in (2.1, 7.6):  # a finch: a run down and a flourish
        song(near, at, (9, 8, 8, 7, 7, 6, 5, 8), 0.085, 0.075, 0.5, 0.3, 0.05)
    for at in (3.5, 8.9):  # a robin: unhurried, a new tune each time
        song(near, at, rng.integers(2, 9, 6), 0.14, 0.16, 0.55, 0.12, 0.08)
    for at in (1.4, 4.6, 6.5, 9.5):  # a sparrow far off
        song(far, at, (5, 5, 4), 0.12, 0.07, 0.35, 0.35)
    for at in (4.15, 5.35):  # the cuckoo: F# to D, far away
        for k, (note, length) in enumerate((("F#5", 0.2), ("D5", 0.3))):
            call = tone(hz(note), length, (1, 0.08)) * curve(length, (0, 0), (0.04, 1), (length * 0.6, 0.8), (length, 0))
            place(far, at + k * 0.34, 0.8 * call, True)
    air = band(noise(n, rng, -4), 200, 1800, 1, True) * drift(n, rng, 5, 0.5, 1)
    return stack(
        (0, 0, room(near, 0.6, 0.25, ring=True)),
        (0, -7, low(room(far, 1.1, 1.0, 2200, ring=True), 2600, 1, True)),
        (0, -30, air),
        ring=True,
    )


@sound("float_loop", loop=True)
def float_loop(v, rng):
    dur = 4.0
    n = span(dur)
    out = np.zeros(n)
    for name, level in (("D4", 0.5), ("A4", 0.6), ("D5", 0.7), ("F#5", 0.45), ("A5", 0.4), ("E6", 0.22), ("A6", 0.1)):
        f = whole_turns(hz(name), dur)
        for d, g in ((0, 1), (0.5, 0.5)):
            out += g * level * tone(f + d, dur, (1, 0.12), rng.random()) * drift(n, rng, 3, 0.25, 1)
    air = sweep(noise(n, rng, -2), 1200 + 1500 * drift(n, rng, 3), 1.2, "band", True) * drift(n, rng, 5, 0.4, 1)
    twinkle = scatter(dur, rng.random(14) * dur, lambda at: glock(penta(rng.integers(0, 8), 6), 0.7, 0.6) * rng.uniform(0.3, 1), ring=True)
    return stack((0, 0, out), (0, -12, air), (0, -15, room(twinkle, 0.6, 0.4, ring=True)), ring=True)


# ================================================================

if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    wanted = sys.argv[1:]
    jobs = [f for f in files() if not wanted or f[0] in wanted or f[1] in wanted]
    with Pool() as pool:
        done = pool.map(build, jobs, chunksize=1)
    size = sum(os.path.getsize(os.path.join(OUT, f)) for f in os.listdir(OUT) if f.endswith(".wav"))
    print(f"{len(done)} sounds, {sum(d for _, d in done):.1f} s; the folder holds {size / 1e6:.2f} MB")
