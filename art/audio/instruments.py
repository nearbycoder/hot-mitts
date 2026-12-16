"""The village band of HOT MITTS: every instrument in the score, made from arithmetic.

No recordings are used. Each instrument is a small model of the real thing:

  things you hit     a short push sets a group of resonances ringing (`ring`)
  things you pluck   a feedback loop as long as one wave of the string (`string_loop`)
                     followed by the resonances of a wooden box (`body`)
  things you blow    sums of overtones whose strengths follow the player's breath,
                     rendered a whole phrase at a time so that notes flow together
  things you bow     a sawtooth, as a real bow makes, through a wooden box

Two kinds of function are exported:

  NOTES[name](midi, seconds, vel, rng, **options)   one note, mono (n,) or stereo (n, 2);
                                                    sample 0 is the start of the note
  LINES[name](phrase, rng, **options)               a whole phrase for a single player;
                                                    LEAD seconds come before the first note

`midi` is the pitch (60 = middle C), `vel` how hard it is played (0 to 1) and `rng`
a numpy random generator, so that no two notes are exactly the same but every
render is.

The second half of the file is the studio: loudness meter, filters, rooms, compressor
and limiter. All of them can run "round the loop", so a looping piece has no seam.
"""

from functools import lru_cache

import numpy as np
from scipy import ndimage, signal

SR = 44100
LEAD = 0.08  # seconds of silence a phrase starts with, room for scoops and breath
TAU = 2 * np.pi


# ---------------------------------------------------------------- small helpers

def hz(midi):
    """Pitch number to frequency."""
    return 440.0 * 2 ** ((np.asarray(midi, dtype=float) - 69) / 12)


def db(decibels):
    """Decibels to a factor."""
    return 10 ** (decibels / 20)


def strength(vel):
    """How loud a velocity is. Doubling the effort is more than twice the sound."""
    return vel ** 1.6


def samples(seconds):
    return max(1, int(round(seconds * SR)))


def bump(seconds):
    """A smooth push (a raised cosine) with area 1. A soft mallet pushes longer, and a push
    of t seconds has little to say above 1/t Hz."""
    n = max(3, samples(seconds))
    push = np.hanning(n + 2)[1:-1]
    return push / push.sum()


def fade(n, t60):
    """A level that falls by 60 dB in t60 seconds."""
    return 10 ** (-3 * np.arange(n) / (t60 * SR))


def let_go(x, seconds, t60):
    """Damp a ringing note `seconds` after it started."""
    at = samples(seconds)
    if at >= len(x):
        return x
    x = x.copy()
    tail = fade(len(x) - at, t60)
    x[at:] *= tail if x.ndim == 1 else tail[:, None]
    return x


def soften_end(x, seconds=0.02):
    """Make sure an array ends in silence, so cutting it off never clicks."""
    n = min(len(x), samples(seconds))
    ramp = 0.5 + 0.5 * np.cos(np.linspace(0, np.pi, n))
    x[-n:] *= ramp if x.ndim == 1 else ramp[:, None]
    return x


def curve(t, px, py, soft=0.005):
    """A line through the points (px, py) with its corners rounded over `soft` seconds."""
    step = 44  # about a millisecond is fine enough to draw it, and much faster
    coarse = np.append(t[::step], t[-1] + step / SR)
    line = np.interp(coarse, px, py)
    line = ndimage.gaussian_filter1d(line, soft * SR / step, mode="nearest")
    return np.interp(t, coarse, line)


def band(x, low=None, high=None, order=2):
    """Keep the frequencies between low and high."""
    if low and high:
        sos = signal.butter(order, [low, high], "bandpass", fs=SR, output="sos")
    elif low:
        sos = signal.butter(order, low, "highpass", fs=SR, output="sos")
    else:
        sos = signal.butter(order, high, "lowpass", fs=SR, output="sos")
    return signal.sosfilt(sos, x, axis=0)


def wander(n, per_second, rng):
    """A slow random curve around 0, size about 1: the unsteadiness of living things."""
    knots = max(4, int(n / SR * per_second) + 4)
    curve = ndimage.zoom(rng.standard_normal(knots + 3), 8, order=3)
    at = np.linspace(8, len(curve) - 9, n)
    return np.interp(at, np.arange(len(curve)), curve)


def placed(x, pan):
    """Mono to stereo. pan -1 is left, +1 is right, equal power in between."""
    angle = (pan + 1) * np.pi / 4
    return np.stack([x * np.cos(angle), x * np.sin(angle)], axis=1) * np.sqrt(2)


def even_level(x, seconds=0.25, first=0.0):
    """Scale a note so that its first moments always have the same power."""
    part = x[samples(first):samples(first + seconds)]
    return x * 0.1 / (np.sqrt(np.mean(part ** 2)) + 1e-9)


# ------------------------------------------------------- resonances and strings

def ring(push, freqs, gains, t60s, n):
    """Resonances set ringing by a push. Each is a filter with two feedback taps."""
    x = np.zeros(n)
    x[:min(n, len(push))] = push[:n]
    out = np.zeros(n)
    for f, g, t in zip(freqs, gains, t60s):
        if g == 0 or f > 0.45 * SR:
            continue
        r = 10 ** (-3 / (t * SR))
        w = TAU * f / SR
        out += signal.lfilter([g * np.sin(w)], [1, -2 * r * np.cos(w), r * r], x)
    return out


def string_loop(freq, push, n, t60, t60_high, high=3000.0):
    """A plucked string: a wave runs round a loop and loses a little each time.

    t60 is the ring time of the lowest tones, t60_high that at `high` Hz. The loop is
    a few samples of smoothing plus a fractional delay, so the pitch is exact."""
    period = SR / freq
    low_gain = 10 ** (-3 * period / (SR * t60))
    high_gain = 10 ** (-3 * period / (SR * t60_high))
    b = min(0.5, (1 - high_gain / low_gain) / (1 - np.cos(TAU * high / SR)))
    smooth = low_gain * np.array([b / 2, 1 - b, b / 2])
    whole = int(period - 2)
    d = period - 1 - whole
    taps = np.array([np.prod([(d - m) / (k - m) for m in range(4) if m != k]) for k in range(4)])
    loop = np.convolve(smooth, taps)
    feedback = np.zeros(whole + len(loop))
    feedback[0] = 1
    feedback[whole:] -= loop
    x = np.zeros(n)
    x[:min(n, len(push))] = push[:n]
    return signal.lfilter([1.0], feedback, x)


def pluck_push(freq, where, contact, tone, rng, noise=0.0):
    """What a finger does to a string: a push, and the same push reflected from the
    near end a moment later, which is why plucking near the bridge sounds thinner."""
    push = bump(contact)
    late = max(1, int(round(where * SR / freq)))
    x = np.zeros(len(push) + late + samples(0.012))
    x[:len(push)] += push
    x[late:late + len(push)] -= push
    if noise:
        hiss = rng.standard_normal(samples(0.008)) * np.hanning(samples(0.008))
        x[:len(hiss)] += noise * band(hiss, 400, 5000) * 0.05
    a = np.exp(-TAU * tone / SR)
    return signal.lfilter([1 - a], [1, -a], x)


# name: (main resonances as (Hz, gain, ring time), dense upper range as
#        (low, high, count, centre, width in octaves, gain), direct sound)
BODIES = {
    "guitar": ([(101, 1.0, .11), (196, 1.0, .09), (238, .45, .07), (288, .35, .06), (382, .5, .05),
                (468, .35, .045), (560, .35, .04), (690, .3, .03)], (750, 7000, 80, 1600, 1.5, .38), .80),
    "violin": ([(275, .9, .08), (398, .35, .05), (462, 1.0, .06), (548, .95, .05), (705, .4, .04),
                (880, .45, .035), (1080, .5, .03), (1260, .4, .028)], (1400, 8000, 90, 2600, .95, .85), .45),
    "cello": ([(98, .9, .12), (136, .4, .09), (176, 1.0, .09), (215, .8, .08), (300, .5, .06),
               (405, .5, .05), (520, .4, .04), (680, .3, .03)], (800, 5000, 70, 1300, 1.1, .30), .35),
    "bass": ([(60, .8, .16), (98, 1.0, .13), (142, .7, .10), (205, .7, .08), (290, .5, .06),
              (410, .4, .05), (560, .3, .04)], (650, 3500, 50, 900, 1.2, .25), .50),
    "piano": ([(64, .5, .22), (92, .7, .20), (128, .8, .18), (170, .8, .16), (228, .7, .14),
               (310, .6, .12), (420, .5, .11)], (480, 4500, 90, 800, 1.8, .22), 1.0),
}


@lru_cache(maxsize=None)
def body(kind):
    """The wooden box behind the strings, as the sound it makes when you knock on it."""
    main, (low, high, count, centre, width, gain), direct = BODIES[kind]
    rng = np.random.default_rng(sum(map(ord, kind)))
    n = samples(0.25)
    freqs = np.exp(np.linspace(np.log(low), np.log(high), count) + rng.normal(0, 0.03, count))
    hill = np.exp(-0.5 * (np.log2(freqs / centre) / width) ** 2)
    rows = list(main) + [(f, gain * h * rng.uniform(.5, 1.3) * rng.choice([-1, 1]), 22.0 / f + 0.006)
                         for f, h in zip(freqs, hill)]
    knock = ring(np.array([1.0]), *zip(*rows), n)
    spectrum = np.abs(np.fft.rfft(knock))
    at = np.fft.rfftfreq(n, 1 / SR)
    knock /= np.sqrt(np.mean(spectrum[(at > 90) & (at < 4000)] ** 2))
    knock[0] += direct
    return soften_end(knock, 0.05)


def through_body(x, kind):
    return signal.fftconvolve(x, body(kind))[:len(x)]


# ---------------------------------------------------- waves with many overtones

@lru_cache(maxsize=256)
def wave_table(overtones, slope, cutoff_overtone, seed=0):
    """One cycle of a wave. The overtones fall off as 1/k**slope, faster above the cutoff."""
    k = np.arange(1, overtones + 1)
    level = k ** -float(slope) * np.exp(-(k / cutoff_overtone) ** 1.6)
    if seed:
        level *= 1 + 0.35 * np.random.default_rng(seed).uniform(-1, 1, overtones)
    at = np.arange(4097) / 4096
    wave = (level[:, None] * np.sin(TAU * k[:, None] * at)).sum(0)
    return wave / np.sqrt(np.mean(wave ** 2))


def play_table(table, turns):
    """Read a wave table; `turns` counts the cycles so far."""
    at = (turns % 1.0) * 4096
    i = at.astype(np.int64)
    part = at - i
    return table[i] * (1 - part) + table[i + 1] * part


def table_for(freq, slope, cutoff_hz, seed=0):
    """A wave table that stays clear of the highest frequency a file can hold."""
    return wave_table(max(1, int(15000 / freq)), slope, round(cutoff_hz / freq, 1), seed)


# --------------------------------------------------------------- struck things

def _bar(midi, seconds, vel, rng, *, ratios, gains, t60, falls, contact, detune=0.0, damp=0.18):
    """A tuned bar: a few resonances in fixed ratios, hit by a mallet."""
    f = hz(midi) * 2 ** (rng.normal(0, 1.2) / 1200)
    n = samples(min(seconds + 0.5, t60 * 1.1))
    contact = contact * (1.25 - 0.5 * vel)
    freqs = [f * r for r in ratios]
    t60s = [t60 * x for x in falls]
    gains = list(gains)
    if detune:  # a second, slightly different way for the lowest tone to swing: slow shimmer
        freqs.append(f + detune)
        gains.append(gains[0] * 0.22)
        t60s.append(t60 * 1.15)
    return let_go(ring(bump(contact), freqs, gains, t60s, n), seconds, damp) * strength(vel)


def _knock(n, vel, rng, freqs, gains, t60s, hiss=0.0, hiss_band=(300, 2500)):
    """The small wooden or felt noise that comes with a key or a mallet."""
    out = ring(bump(0.0022), freqs, gains, t60s, n)
    if hiss:
        m = samples(0.03)
        puff = band(rng.standard_normal(m), *hiss_band) * fade(m, 0.02)
        out[:m] += hiss * puff[:n]
    return out * strength(vel)


def celesta(midi, seconds, vel, rng, pedal=1.2):
    """Steel plates over wooden boxes, hit by little felt hammers."""
    t60 = 3.6 * 2 ** (-(midi - 72) / 18)
    x = _bar(midi, seconds + pedal, vel, rng, ratios=[1, 2.0, 2.756, 4.02, 5.42],
             gains=[1, .05, .20, .22 + .16 * vel, .05 + .16 * vel], t60=t60, falls=[1, .5, .20, .42, .16],
             contact=0.00024, detune=0.35 + 0.4 * rng.random(), damp=0.5)
    x[:] += 0.6 * _knock(len(x), vel, rng, [212, 430, 905], [.05, .035, .02], [.05, .035, .02], .03, (900, 7000))
    return soften_end(x) * 0.32


def music_box(midi, seconds, vel, rng):
    """Steel teeth plucked by pins, on a small wooden box."""
    t60 = 2.8 * 2 ** (-(midi - 76) / 16)
    x = _bar(midi + rng.normal(0, .015), 9, vel, rng, ratios=[1, 2.0, 3.0, 6.27, 17.5],
             gains=[1, .10, .05, .20, .03], t60=t60, falls=[1, .6, .4, .12, .03],
             contact=0.0002, detune=0.5 + 0.5 * rng.random())
    x += 0.8 * _knock(len(x), vel, rng, [385, 640, 1130], [.05, .05, .03], [.05, .04, .03], .02, (1500, 6000))
    return soften_end(x) * 0.30


def vibraphone(midi, seconds, vel, rng, tremolo=0.28):
    """Aluminium bars tuned so the overtones are 4 and 10, with turning discs below."""
    t60 = 5.0 * 2 ** (-(midi - 60) / 20)
    x = _bar(midi, seconds, vel, rng, ratios=[1, 3.98, 10.2], gains=[1, .22 + .26 * vel, .05 + .10 * vel],
             t60=t60, falls=[1, .34, .12], contact=0.00045, damp=0.35)
    turn = TAU * (4.6 * np.arange(len(x)) / SR + rng.random())
    left = x * (1 - tremolo * (0.5 - 0.5 * np.cos(turn)))
    right = x * (1 - tremolo * (0.5 - 0.5 * np.cos(turn + 0.9)))
    thud = 0.5 * _knock(len(x), vel, rng, [170, 320], [.05, .03], [.05, .04])
    return soften_end(np.stack([left + thud, right + thud], axis=1)) * 0.30


def glockenspiel(midi, seconds, vel, rng):
    """Small steel bars, hit with soft plastic so they sparkle without stinging."""
    t60 = 2.6 * 2 ** (-(midi - 84) / 20)
    x = _bar(midi, 9, vel, rng, ratios=[1, 2.756, 5.404], gains=[1, .20, .05],
             t60=t60, falls=[1, .35, .12], contact=0.00018, detune=0.8)
    return soften_end(x) * 0.28


def glass(midi, seconds, vel, rng):
    """A wet finger on the rim of a wine glass: no attack, nearly pure, a little rubbing."""
    n = samples(seconds + 1.1)
    t = np.arange(n) / SR
    rise = min(0.45, seconds * 0.4)
    env = curve(t, [0, rise, seconds * 0.7, seconds, seconds + 1.05], [0, 1, .9, .7, 0], 0.05)
    env *= 1 + 0.10 * np.sin(TAU * 3.7 * t + rng.random() * 6) + 0.05 * wander(n, 5, rng)
    turns = np.cumsum(hz(midi + 0.025 * wander(n, 2, rng))) / SR
    x = np.sin(TAU * turns) + env * (.07 * np.sin(TAU * 2 * turns + 1) + .035 * np.sin(TAU * 3 * turns))
    rub = band(rng.standard_normal(n), hz(midi) * 0.9, min(12000, hz(midi) * 3.2), 1)
    return soften_end((x + 0.02 * rub) * env * strength(vel)) * 0.11


def felt_piano(midi, seconds, vel, rng, felt=1.0):
    """An upright piano with the practice felt down (felt=1) or up (felt=0).

    Stiff strings make the overtones a little sharp; each key has up to three strings
    that are never quite equal, so a note first drops quickly and then sings on."""
    f = hz(midi)
    stiff = 2.2e-4 * 2 ** ((midi - 60) / 9)
    k = np.arange(1, 40)
    freqs = k * f * np.sqrt(1 + stiff * k ** 2)
    keep = freqs < (6500 if felt > .5 else 9000)
    k, freqs = k[keep], freqs[keep]
    bright = (650 + 2300 * vel ** 1.2) if felt > .5 else (900 + 4200 * vel ** 1.3)
    gains = (np.abs(np.sin(np.pi * k / 8.4)) / np.sin(np.pi / 8.4)) * k ** -0.5 * np.exp(-(freqs / bright) ** 0.9)
    gains *= rng.uniform(.8, 1.2, len(k)) / (np.exp(-(f / bright) ** 0.9))
    t60 = 8.5 * 2 ** (-(midi - 48) / 15) / (1 + (freqs / 1700) ** 1.3 + 0.25 * (k - 1) ** 0.5)
    n = samples(min(seconds + 0.45, 9))
    push = bump(0.00025)
    drift = rng.normal(0, 0.10 + f * 2.2e-4, len(k))
    x = ring(push, freqs, gains * .74, t60 * .38, n) + ring(push, freqs + drift, gains * .34, t60, n)
    x = through_body(x, "piano") * 0.55 + x * 0.45
    x += 0.35 * _knock(n, 0.4 + 0.6 * vel, rng, [71, 118, 174, 262], [.16, .13, .09, .05],
                       [.14, .11, .09, .06], .014 * (1 + felt), (150, 1600))
    return soften_end(let_go(x, seconds, 0.28) * strength(vel)) * 0.24


# -------------------------------------------------------------- plucked things

def nylon_guitar(midi, seconds, vel, rng, thumb=False):
    """Fingerpicked nylon strings. The string swings up-down and sideways; the two
    die away at different speeds, which gives the warm bloom after the pluck."""
    f = hz(midi) * 2 ** (rng.normal(0, 1.5) / 1200)
    n = samples(min(seconds + 0.35, 5))
    where = (0.16 if thumb else 0.21) + rng.normal(0, 0.012)
    contact = (0.0007 if thumb else 0.00035) * (1.3 - 0.6 * vel)
    push = pluck_push(f, where, contact, (1300 if thumb else 2400) + 3800 * vel, rng, noise=1.1 * vel)
    t60 = 5.0 * 2 ** (-(midi - 45) / 16)
    x = string_loop(f, push, n, t60, 0.75) + 0.5 * string_loop(f * 1.0006, push, n, t60 * .45, 0.42)
    x = even_level(through_body(x, "guitar"))
    return soften_end(let_go(x, seconds, 0.13)) * strength(vel)


def harp(midi, seconds, vel, rng):
    f = hz(midi)
    push = pluck_push(f, 0.31, 0.0005, 900 + 2200 * vel, rng, noise=.3)
    x = string_loop(f, push, samples(min(seconds + 1.0, 6)), 5.5 * 2 ** (-(midi - 48) / 18), 0.6)
    x = even_level(0.6 * x + 0.12 * through_body(x, "cello"))
    return soften_end(let_go(x, seconds, 0.4)) * strength(vel)


def pizzicato(midi, seconds, vel, rng, players=3):
    """Bowed instruments plucked with the finger: short, round, a few players together."""
    kind = "violin" if midi >= 62 else "cello"
    n = samples(1.3 if kind == "cello" else 0.9)
    out = np.zeros((n, 2))
    for p in range(players):
        f = hz(midi + rng.normal(0, 0.035))
        push = pluck_push(f, rng.uniform(.17, .25), 0.0005, 1000 + 2600 * vel, rng, noise=.8)
        t60 = (1.5 if kind == "cello" else 0.95) * 2 ** (-(midi - 55) / 26)
        x = even_level(through_body(string_loop(f, push, n, t60, 0.16), kind), 0.15)
        late = samples(abs(rng.normal(0, 0.006)))
        out[late:] += placed(x[:n - late], rng.uniform(-.5, .5)) / players ** 0.7
    return soften_end(let_go(out, seconds + 0.35, 0.2)) * strength(vel)


def upright_bass(midi, seconds, vel, rng):
    """A double bass played with two soft fingers. A hard pluck starts a touch sharp."""
    f = hz(midi)
    n = samples(min(seconds + 0.30, 4))
    push = pluck_push(f, 0.17, 0.0016 - 0.0008 * vel, 700 + 1500 * vel, rng, noise=1.6)
    x = string_loop(f, push, n, 3.4 * 2 ** (-(midi - 33) / 24), 0.16, 1200)
    x += 0.35 * string_loop(f * 1.0009, push, n, 1.4, 0.10, 1200)
    t = np.arange(n) / SR
    x = np.interp(t + 0.00030 * vel * (1 - np.exp(-t / 0.05)), t, x)
    x = even_level(through_body(x, "bass"), 0.3)
    x = np.tanh(x * (2.2 + vel)) / (2.2 + vel)  # fingerboard and air add overtones of their own
    return soften_end(let_go(x, seconds, 0.16)) * strength(vel)


# --------------------------------------------------------- pads, sections, reeds

def ice_pad(midi, seconds, vel, rng):
    """A still, wide, cold sound: every overtone is a narrow cloud instead of a line.

    The clouds are painted straight into a spectrum with random phases, which makes a
    texture without any beating pattern (after Paul Nasca's PADsynth)."""
    n = samples(seconds + 2.4)
    size = int(2 ** np.ceil(np.log2(n)))
    at = np.fft.rfftfreq(size, 1 / SR)
    f = float(hz(midi))
    out = np.zeros((n, 2))
    recipe = [(1, 1.0, 5), (2, .30, 8), (3, .16, 10), (4, .05, 12),
              (5, .045, 14), (8, .040, 16), (12, .026, 18), (16, .015, 18)]
    for side in range(2):
        shape = np.zeros(len(at))
        for k, gain, cents in recipe:
            if k * f < 14000:
                wide = k * f * (2 ** (cents / 1200) - 1)
                shape += gain / np.sqrt(wide) * np.exp(-0.5 * ((at - k * f) / wide) ** 2)
        cloud = np.fft.irfft(shape * np.exp(1j * rng.uniform(0, TAU, len(at))), size)[:n]
        out[:, side] = cloud / (np.sqrt(np.mean(cloud ** 2)) + 1e-12)
    t = np.arange(n) / SR
    rise = min(1.3, 0.45 * seconds)
    env = curve(t, [0, rise, seconds, seconds + 2.3], [0, 1, .9, 0], 0.12)
    return soften_end(out * env[:, None] * strength(vel)) * 0.05


def strings(midi, seconds, vel, rng, players=5, rise=0.35, tremble=0.0, kind=None):
    """A small string section. Every player has their own vibrato, pitch and seat."""
    kind = kind or ("cello" if midi < 60 else "violin")
    n = samples(seconds + 0.9)
    t = np.arange(n) / SR
    f = hz(midi)
    table = table_for(f * 1.03, 1.05, 1100 + 2300 * vel)
    dry = np.zeros((n, 2))
    rise = min(rise, 0.5 * seconds)
    for p in range(players):
        late = abs(rng.normal(0, 0.03))
        sway = np.cumsum(5.3 + rng.normal(0, .3) + .25 * wander(n, 1, rng)) / SR + rng.random()
        wobble = (0.05 if midi < 55 else 0.11) * np.sin(TAU * sway)
        wobble *= np.clip((t - 0.3) / 0.5, 0, 1)
        pitch = midi + rng.normal(0, 0.05) + wobble + 0.03 * wander(n, 3, rng)
        env = curve(t, [0, late, late + rise, seconds, seconds + .75], [0, 0, 1, .85, 0], 0.03)
        env *= 1 + .10 * wander(n, 6, rng)
        if tremble:
            strokes = np.abs(np.sin(np.pi * np.cumsum(11.5 + rng.normal(0, .8) + 1.0 * wander(n, 2, rng)) / SR))
            env = env * (1 - tremble * (1 - strokes ** 0.7))
        x = play_table(table, np.cumsum(hz(pitch)) / SR + rng.random())
        x += 0.10 * band(rng.standard_normal(n), 700, 5000, 1)
        dry += placed(x * env, np.linspace(-.8, .8, players)[p] if players > 1 else 0)
    box = body(kind)
    wet = np.stack([signal.fftconvolve(dry[:, c], box)[:n] for c in range(2)], axis=1)
    return soften_end(wet * strength(vel)) * 0.055 / np.sqrt(players)


def accordion(midi, seconds, vel, rng, rise=0.03):
    """Three reeds per key, one in tune, one a little above and one below. Their slow
    beating is the sound of a village dance."""
    n = samples(seconds + 0.14)
    t = np.arange(n) / SR
    f = float(hz(midi))
    spread = 7.5 * 2 ** (-(midi - 69) / 30)
    table = table_for(f * 1.01, 0.75, 3000 + 1600 * vel, seed=7)
    out = np.zeros((n, 2))
    for cents, gain, pan in [(0, 1.0, 0), (spread, .62, .55), (-spread * .9, .62, -.55)]:
        pitch = midi + (cents + rng.normal(0, .6)) / 100 - 0.10 * np.exp(-t / 0.02)
        out += placed(gain * play_table(table, np.cumsum(hz(pitch)) / SR + rng.random()), pan)
    env = curve(t, [0, rise, rise + .12, seconds, seconds + .09], [0, 1, .86, .80, 0])
    env *= 1 + .03 * wander(n, 7, rng)
    air = band(rng.standard_normal(n), 1200, 4500, 1) * 0.03
    click = np.zeros(n)
    tick = _knock(min(n, samples(.05)), vel, rng, [310, 720, 1500], [.3, .2, .1], [.02, .015, .01])
    click[:len(tick)] = tick
    return soften_end((out + air[:, None]) * env[:, None] * strength(vel) + click[:, None] * .5) * 0.05


def tuba(midi, seconds, vel, rng):
    """A friendly tuba. The sound opens up with the breath and closes again."""
    n = samples(seconds + 0.18)
    t = np.arange(n) / SR
    env = curve(t, [0, .045, .13, max(.14, seconds), seconds + .15], [0, 1, .82, .62, 0], 0.010)
    pitch = midi - 0.25 * np.exp(-t / 0.025) + 0.02 * wander(n, 4, rng)
    turns = np.cumsum(hz(pitch)) / SR
    f = float(hz(midi))
    x = np.zeros(n)
    for k in range(1, 19):
        throat = np.exp(-0.5 * (np.log2(k * f / 250) / 1.15) ** 2) + 0.28
        x += throat * k ** -0.3 * env ** (1 + 0.36 * (k - 1)) * (0.5 + .5 * vel) ** (0.3 * (k - 1)) \
            * np.sin(TAU * k * turns + 0.4 * k)
    puff = band(rng.standard_normal(n), 120, 900, 1) * np.exp(-t / 0.03) * .12
    return soften_end((x + puff) * strength(vel)) * 0.10


# ------------------------------------------------- single players, whole phrases

class Phrase:
    """The curves behind a melody: where the pitch is and how hard the player blows.

    notes: list of (start, seconds, midi, vel, joined), times relative to the first
    note; `joined` notes are played in the same breath or bow as the one before."""

    def __init__(self, notes, rng, *, glide, attack, release, dip, scoop=0.0, scoop_time=.05,
                 vibrato=0.0, rate=5.4, delay=0.25, drift=0.02, tail=0.35):
        end = max(s + d for s, d, *_ in notes)
        self.n = n = samples(LEAD + end + tail)
        self.t = t = np.arange(n) / SR - LEAD
        pitch = np.full(n, float(notes[0][2]))
        self.age = np.full(n, 0.0)
        trill = np.zeros(n)
        px, py = [-LEAD, notes[0][0] - 0.012], [0.0, 0.0]
        for i, (start, length, midi, vel, joined) in enumerate(notes):
            here = t >= start
            self.age[here] = t[here] - start
            if i:
                wide = glide if joined else 0.01
                wide = min(wide, 0.6 * notes[i - 1][1])
                move = np.clip((t - start) / wide + 0.55, 0, 1)
                pitch += (midi - notes[i - 1][2]) * move * move * (3 - 2 * move)
            if scoop and not joined:
                size = scoop * rng.uniform(.5, 1.2) * min(1, length / .3)
                pitch[here] -= size * np.exp(-(t[here] - start) / scoop_time)
            if vibrato and length > delay + 0.12:
                trill += np.interp(t, [start + delay, start + delay + .35, start + length - .05, start + length + .05],
                                   [0, 1, .9, 0]) * rng.uniform(.8, 1.15)
            # loudness: speak, settle, swell a little on long notes, relax
            ahead = notes[i + 1] if i + 1 < len(notes) else None
            stays = ahead is not None and ahead[4] and ahead[0] - (start + length) < 0.03
            if joined and i:
                px += [start + 0.006, start + min(0.05, length * .5)]
                py += [vel * dip, vel]
            else:
                px += [start, start + min(attack, length * .5)]
                py += [0.0 if not i else vel * .08, vel]
            if length > 0.45:
                px += [start + .2, start + length * .62]
                py += [vel * .86, vel * (1.0 if length > .9 else .92)]
            if stays:
                px += [start + length - 0.012]
                py += [vel * (.9 if length < .45 else .82)]
            else:
                px += [start + max(length - release, length * .6), start + length + release * .25]
                py += [vel * (.85 if length < .45 else .72), 0.0]
        order = np.argsort(px, kind="stable")
        self.loud = np.clip(curve(t, np.array(px)[order], np.array(py)[order], 0.006), 0, 1)
        self.loud *= 1 + 0.04 * wander(n, 5, rng)
        swing = np.sin(TAU * np.cumsum(rate + .35 * wander(n, 1.5, rng)) / SR)
        self.trill = trill * swing
        self.midi = pitch + vibrato * self.trill + drift * wander(n, 4, rng)
        self.turns = np.cumsum(hz(self.midi)) / SR


def clarinet(phrase, rng):
    """A tube closed at one end: the odd overtones lead. Up high the player opens the
    register key and the even ones come back; blowing softly leaves almost a pure tone."""
    p = Phrase(phrase, rng, glide=.028, attack=.045, release=.07, dip=.72, scoop=.22, scoop_time=.03,
               vibrato=.07, rate=4.9, delay=.4, drift=.018)
    up = 1 / (1 + np.exp(-(p.midi - 68.5) / 0.8))  # 0 in the low register, 1 above the break
    low = {1: 0, 2: -36, 3: -7, 4: -33, 5: -13, 6: -27, 7: -17, 8: -25, 9: -23, 10: -28, 11: -27, 12: -31, 13: -31}
    high = {1: 0, 2: -17, 3: -13, 4: -22, 5: -25, 6: -29, 7: -33, 8: -36, 9: -40}
    push = np.clip(p.loud, 0.02, 1)
    x = np.zeros(p.n)
    for k in range(1, 14):
        level = db(low[k]) * (1 - up) + (db(high[k]) if k in high else 0) * up
        level = level * push ** (0.42 * (k - 1)) * 1.25 ** min(k - 1, 4)
        x += np.where(hz(p.midi) * k < 14000, level, 0) * np.sin(TAU * k * p.turns + 0.7 * k * k)
    breath = band(rng.standard_normal(p.n), 900, 5200, 1) * (0.010 + .012 * np.exp(-p.age / .04))
    return soften_end((x * p.loud ** 1.25 + breath * p.loud ** .6)) * 0.17


def whistle(phrase, rng):
    """Somebody whistling on the way to work: nearly a pure tone, with air around it,
    little slides into the notes and a vibrato that wakes up on the long ones."""
    p = Phrase(phrase, rng, glide=.062, attack=.05, release=.08, dip=.80, scoop=.9, scoop_time=.034,
               vibrato=.24, rate=5.5, delay=.22, drift=.035)
    tone = np.sin(TAU * p.turns) + p.loud * (.045 * np.sin(TAU * 2 * p.turns + .5) + .018 * np.sin(TAU * 3 * p.turns))
    # air that resonates in the mouth at the pitch of the note
    slow = band(rng.standard_normal((p.n, 2)), None, 140, 2)
    slow /= slow.std()
    halo = slow[:, 0] * np.cos(TAU * p.turns) + slow[:, 1] * np.sin(TAU * p.turns)
    air = band(rng.standard_normal(p.n), 2200, 8000, 1)
    loud = p.loud ** 1.3 * (1 + 0.10 * p.trill)
    blow = p.loud ** .7 * (1 + 1.5 * np.exp(-p.age / .035))
    return soften_end(tone * loud + (0.034 * halo + 0.016 * air) * blow) * 0.20


def fiddle(phrase, rng, players=2):
    """A village fiddle, doubled by a friend. The bow pulls the string into a sawtooth;
    the box turns the vibrato into a shimmer of its overtones."""
    out = None
    for who in range(players):
        own = np.random.default_rng(rng.integers(1 << 31))
        late = 0.0 if who == 0 else own.uniform(.006, .014)
        p = Phrase([(s + late + own.normal(0, .003), d, m + (0 if who == 0 else own.normal(0, .03)), v, j)
                    for s, d, m, v, j in phrase], own, glide=.035, attack=.055, release=.07, dip=.5,
                   scoop=.18, scoop_time=.035, vibrato=.17, rate=5.7, delay=.16, drift=.025)
        top = float(hz(max(m for _, _, m, _, _ in phrase) + .5))
        bright, dark = table_for(top, 1.0, 8000), table_for(top, 1.2, 2200)
        bite = np.clip(p.loud * 1.1 * (1 - .55 * np.exp(-p.age / .035)), 0, 1)
        x = play_table(bright, p.turns) * bite + play_table(dark, p.turns) * (1 - bite)
        # rosin: noise that comes in puffs, one for each slip of the string
        slip = (1 - (p.turns % 1.0)) ** 4
        rosin = band(own.standard_normal(p.n), 1500, 6500, 1)
        x += rosin * (0.10 * slip + 0.03) * (1 + 2.0 * np.exp(-p.age / .03))
        x = placed(through_body(x * p.loud ** 1.2, "violin"), (-.25, .3, 0)[who % 3])
        if out is None:
            out = np.zeros((p.n + samples(.05), 2))
        m = min(len(out), len(x))
        out[:m] += x[:m]
    return soften_end(out) * 0.075 / players ** .5


# ------------------------------------------------------------------ percussion

def _grains(n, centre, spread, count, rng):
    """Many tiny collisions, scattered around a moment."""
    x = np.zeros(n)
    at = np.clip(rng.normal(centre, spread, count), 0, (n - 1) / SR)
    np.add.at(x, (at * SR).astype(int), rng.normal(0, 1, count) * rng.uniform(.3, 1, count))
    return x


def heartbeat(midi, seconds, vel, rng):
    """A heart under a thick woollen coat: a soft thump that falls in pitch."""
    n = samples(0.55)
    t = np.arange(n) / SR
    turns = np.cumsum(44 + 34 * np.exp(-t / .045)) / SR
    env = (1 - np.exp(-t / .006)) * np.exp(-t / .11)
    x = (np.sin(TAU * turns) + .30 * np.sin(TAU * 2 * turns) * np.exp(-t / .05)
         + .10 * np.sin(TAU * 3 * turns) * np.exp(-t / .03)) * env
    cloth = band(rng.standard_normal(n), 120, 700, 1) * np.exp(-t / .02) * .10
    return soften_end((x + cloth) * strength(vel)) * 0.5


def soft_kick(midi, seconds, vel, rng):
    n = samples(0.4)
    t = np.arange(n) / SR
    turns = np.cumsum(56 + 60 * np.exp(-t / .022)) / SR
    x = np.sin(TAU * turns) * (1 - np.exp(-t / .002)) * np.exp(-t / .085)
    x += .4 * np.sin(TAU * 2 * turns) * np.exp(-t / .035)
    felt = band(rng.standard_normal(n), 300, 2200, 1) * np.exp(-t / .007) * .25
    return soften_end((x + felt) * strength(vel)) * 0.45


def brush_tap(midi, seconds, vel, rng):
    """Wire brush dropped on a snare drum: a hundred wires, never at the same time."""
    n = samples(0.45)
    hits = _grains(n, .010, .0045, 110, rng)
    drum = ring(hits[:samples(.04)], [188, 279, 402, 530, 690], [.5, .35, .25, .18, .12], [.17, .13, .10, .08, .06], n)
    t = np.arange(n) / SR
    wires = band(rng.standard_normal(n), 1600, 7000, 1) * (1 - np.exp(-t / .004)) * np.exp(-t / .042)
    sting = band(hits, 2000, 9000, 1)
    return soften_end((.14 * drum + .32 * wires + .20 * sting) * strength(vel)) * 0.6


def brush_sweep(midi, seconds, vel, rng, way=1):
    """A brush drawn across the drum head, from one side to the other."""
    n = samples(seconds + .12)
    u = np.clip(np.arange(n) / SR / seconds, 0, 1)
    env = np.sin(np.pi * u ** .75) ** 1.5 * (1 + .25 * wander(n, 28, rng))
    hiss = rng.standard_normal(n)
    x = band(hiss, 700, 3200, 1) * (1 - .5 * u) + band(hiss, 2600, 8000, 1) * (.45 + .35 * u)
    side = way * .45 * np.cos(np.pi * u)
    angle = (side + 1) * np.pi / 4
    x = x * env * strength(vel)
    return soften_end(np.stack([x * np.cos(angle), x * np.sin(angle)], axis=1)) * 0.22


@lru_cache(maxsize=None)
def _metal(low, high, count, t60, seed):
    """The many unrelated tones of thin metal."""
    rng = np.random.default_rng(seed)
    freqs = np.exp(rng.uniform(np.log(low), np.log(high), count))
    return freqs, rng.uniform(.3, 1, count) * (low / freqs) ** .35, t60 * (low / freqs) ** .5 * rng.uniform(.5, 1.2, count)


def brush_ride(midi, seconds, vel, rng):
    """A brush on a ride cymbal: a quiet tick and a long soft shimmer."""
    n = samples(1.1)
    x = ring(_grains(samples(.02), .005, .002, 14, rng), *_metal(420, 9000, 46, 1.3, 5), n)
    return soften_end(band(x, 600, 9500, 1) * strength(vel)) * 0.028


def hat_foot(midi, seconds, vel, rng):
    """Two cymbals closed with the foot."""
    n = samples(.14)
    x = ring(_grains(samples(.01), .003, .0015, 8, rng), *_metal(1400, 10000, 34, .11, 9), n)
    return soften_end(band(x, 1200, 9000, 1) * strength(vel)) * 0.07


def shaker(midi, seconds, vel, rng):
    """Seeds in a gourd. `seconds` is the length of the throw."""
    n = samples(seconds + .10)
    t = np.arange(n) / SR
    push = np.exp(-.5 * ((t - seconds * .55) / (seconds * .22)) ** 2) + .35 * np.exp(-np.abs(t - seconds * .75) / .012)
    seeds = rng.standard_normal(n) * (rng.random(n) < .16 * push) * (.5 + push)
    x = signal.lfilter(*signal.iirpeak(3700, 2.2, fs=SR), seeds)
    x += .8 * signal.lfilter(*signal.iirpeak(6100, 2.6, fs=SR), seeds)
    return soften_end(band(x, 1500, 9500, 1) * strength(vel)) * 0.30


def tambourine(midi, seconds, vel, rng):
    """Eight pairs of little jingles that clatter a moment after the hit."""
    n = samples(.42)
    hits = _grains(n, .006, .003, 16, rng) + .55 * _grains(n, .035, .016, 26, rng) + .25 * _grains(n, .09, .03, 22, rng)
    x = ring(hits, *_metal(3600, 10500, 30, .16, 21), n)
    skin = ring(bump(.003), [245, 410], [.3, .2], [.09, .06], n)
    return soften_end((band(x, 2800, 9500, 1) * .05 + skin * .5) * strength(vel)) * 0.55


def claps(midi, seconds, vel, rng, people=6):
    """Neighbours clapping: each pair of hands has its own hollow and its own idea of time."""
    n = samples(.30)
    out = np.zeros((n, 2))
    for who in range(people):
        hollow = np.random.default_rng(100 + who).uniform(850, 1750) * rng.uniform(.96, 1.04)
        at = .016 + float(np.clip(rng.normal(0, .0075), -.015, .02))
        m = samples(.12)
        t = np.arange(m) / SR
        burst = rng.standard_normal(m) * np.exp(-t / .0022) * (1 - np.exp(-t / .0003))
        x = signal.lfilter(*signal.iirpeak(hollow, 2.0, fs=SR), burst) * 2.2 + .35 * band(burst, 1800, 6500, 1)
        x += .05 * band(rng.standard_normal(m), 900, 4000, 1) * np.exp(-t / .02)
        i = samples(at)
        out[i:i + m] += placed(x * rng.uniform(.6, 1), np.linspace(-.8, .8, people)[who])
    return soften_end(out * strength(vel)) * 0.20


def wood_tick(midi, seconds, vel, rng):
    """The wooden heart of a clock, or a small wood block; midi sets the pitch."""
    n = samples(.16)
    f = float(hz(midi))
    x = ring(bump(.0003), [f, f * 2.41, f * 3.9, f * .37], [1, .45, .2, .4], [.055, .03, .02, .05], n)
    return soften_end(x * strength(vel)) * 0.35


def cymbal_swell(midi, seconds, vel, rng):
    """A cymbal rolled with soft mallets from nothing to a bright wash at `seconds`."""
    n = samples(seconds + 2.6)
    t = np.arange(n) / SR
    env = np.where(t < seconds, (t / seconds) ** 2.6, np.exp(-(t - seconds) / .75))
    out = np.zeros((n, 2))
    u = np.clip(t / seconds, 0, 1) * np.where(t < seconds, 1, np.exp(-(t - seconds) / .5))
    for side in range(2):
        hiss = rng.standard_normal(n)
        wash = band(hiss, 500, 2600, 1) * .8 + band(hiss, 2500, 8500, 1) * .75 * u
        out[:, side] = wash * env * (1 + .12 * wander(n, 16, rng))
    metal = ring(rng.standard_normal(n) * env * .05, *_metal(380, 7000, 40, 1.6, 33), n)
    return soften_end((out + .45 * metal[:, None]) * strength(vel)) * 0.16


def low_drum(midi, seconds, vel, rng):
    """A big drum in the next valley."""
    n = samples(1.6)
    t = np.arange(n) / SR
    f = float(hz(midi))
    x = ring(bump(.007), [f, f * 1.59, f * 2.14, f * 2.65, f * 3.2], [1, .5, .35, .2, .12], [1.1, .6, .45, .3, .2], n)
    felt = band(rng.standard_normal(n), 80, 600, 1) * np.exp(-t / .03) * .06
    return soften_end((x + felt) * strength(vel)) * 0.55


NOTES = {f.__name__: f for f in (
    celesta, music_box, vibraphone, glockenspiel, glass, felt_piano, nylon_guitar, harp, pizzicato, upright_bass,
    ice_pad, strings, accordion, tuba, heartbeat, soft_kick, brush_tap, brush_sweep, brush_ride, hat_foot,
    shaker, tambourine, claps, wood_tick, cymbal_swell, low_drum)}
LINES = {f.__name__: f for f in (clarinet, whistle, fiddle)}


# ==================================================================== the studio

def k_weight(x):
    """The ear-shaped filter of the loudness standard (ITU-R BS.1770)."""
    sos = []
    for f0, q, gain, kind in [(1681.97, .7072, 3.99984, "shelf"), (38.135, .5003, 0, "high")]:
        k = np.tan(np.pi * f0 / SR)
        a0 = 1 + k / q + k * k
        if kind == "shelf":
            vh = db(gain)
            vb = vh ** .4996667
            b = [(vh + vb * k / q + k * k) / a0, 2 * (k * k - vh) / a0, (vh - vb * k / q + k * k) / a0]
        else:
            b = [1.0, -2.0, 1.0]
        sos.append(b + [1.0, 2 * (k * k - 1) / a0, (1 - k / q + k * k) / a0])
    return signal.sosfilt(np.array(sos), x, axis=0)


def loudness(x):
    """Integrated loudness in LUFS, with the gates of the standard."""
    x = x if x.ndim == 2 else np.stack([x, x], axis=1) / np.sqrt(2)
    power = np.cumsum(np.vstack([np.zeros((1, 2)), k_weight(x) ** 2]), axis=0).sum(1)
    block, hop = int(.4 * SR), int(.1 * SR)
    if len(x) <= block:
        return -.691 + 10 * np.log10(power[-1] / len(x) + 1e-12)
    at = np.arange(0, len(x) - block, hop)
    z = (power[at + block] - power[at]) / block
    level = -.691 + 10 * np.log10(z + 1e-12)
    z = z[level > -70]
    if not len(z):
        return -99.0
    z = z[-.691 + 10 * np.log10(z) > -.691 + 10 * np.log10(z.mean()) - 10]
    return -.691 + 10 * np.log10(z.mean())


def true_peak(x):
    """Highest level in dBFS, also between the samples."""
    return 20 * np.log10(np.abs(signal.resample_poly(x, 4, 1, axis=0)).max() + 1e-12)


def around(process, x, loop, run_up=1.5):
    """Run a process over x. For a loop, start a little before the beginning, with the
    end of the piece, so the process is already warm when the first sample arrives."""
    if not loop:
        return process(x)
    n = min(len(x), samples(run_up))
    return process(np.concatenate([x[-n:], x]))[n:]


def shelf(x, freq, gain_db, high=True):
    """Lift or lower everything above (or below) a frequency."""
    a, w = 10 ** (gain_db / 40), TAU * freq / SR
    c, s = np.cos(w), np.sin(w) / np.sqrt(2) * 2 * np.sqrt(a)
    m = -1 if high else 1
    b = [a * ((a + 1) - m * (a - 1) * c + s), m * 2 * a * ((a - 1) - m * (a + 1) * c), a * ((a + 1) - m * (a - 1) * c - s)]
    d = [(a + 1) + m * (a - 1) * c + s, -m * 2 * ((a - 1) + m * (a + 1) * c), (a + 1) + m * (a - 1) * c - s]
    return signal.lfilter(np.array(b) / d[0], np.array(d) / d[0], x, axis=0)


def peak(x, freq, gain_db, q=1.0):
    """Lift or lower the neighbourhood of a frequency."""
    a, w = 10 ** (gain_db / 40), TAU * freq / SR
    s = np.sin(w) / (2 * q)
    b = np.array([1 + s * a, -2 * np.cos(w), 1 - s * a])
    d = np.array([1 + s / a, -2 * np.cos(w), 1 - s / a])
    return signal.lfilter(b / d[0], d / d[0], x, axis=0)


# name: (seconds until silence for low, middle, high tones, gap before the first echo,
#        length of the room in metres, share of early echoes)
ROOMS = {
    "parlour": (.65, .60, .35, .004, 5, .55),   # drums, guitar: wood and carpets
    "hall": (2.0, 1.75, .85, .018, 14, .30),    # the bandstand and the square around it
    "ice": (3.6, 4.4, 2.2, .030, 30, .12),      # a frozen valley, hard and wide
}


@lru_cache(maxsize=None)
def room(kind):
    """The echoes of one hand clap in a room that does not exist, left and right ear.

    First a few dozen single echoes, spaced as in a box of that size, then a smooth
    cloud in which high tones die sooner than low ones."""
    low, mid, high, gap, size, early_share = ROOMS[kind]
    rng = np.random.default_rng(len(kind) * 977)
    n = samples(max(low, mid) * 1.05 + gap)
    t = np.arange(n) / SR
    cloud = np.zeros((n, 2))
    hiss = rng.standard_normal((n, 2))
    edges = [20, 125, 250, 500, 1000, 2000, 4000, 8000, 16000]
    for lo, hi in zip(edges[:-1], edges[1:]):
        place = np.interp(np.log2(np.sqrt(lo * hi)), np.log2([90, 700, 8000]), [0, 1, 2])
        t60 = np.interp(place, [0, 1, 2], [low, mid, high])
        part = signal.sosfiltfilt(signal.butter(2, [lo, hi], "bandpass", fs=SR, output="sos"), hiss, axis=0)
        cloud += part * 10 ** (-3 * t / t60)[:, None] * np.interp(place, [0, 1, 2], [.8, 1, .75])
    grow = .012 + size / 340
    cloud *= (1 - np.exp(-t / grow))[:, None]
    early = np.zeros((n, 2))
    for i in range(48):
        away = size * (.35 + 3.2 * rng.random() ** .6)
        at = samples(away / 340)
        if at + 40 < n:
            pan = rng.uniform(-.9, .9)
            echo = np.hanning(2 + int(1 + away / size * 4)) * rng.choice([-1, 1]) * size / away ** 1.25
            early[at:at + len(echo)] += placed(echo, pan)
    cloud /= np.sqrt((cloud ** 2).sum() / 2)
    early /= np.sqrt((early ** 2).sum() / 2)
    mix = np.sqrt(1 - early_share) * cloud + np.sqrt(early_share) * early
    wet = np.zeros((n + samples(gap), 2))
    wet[samples(gap):] = mix
    return soften_end(band(wet, 90, None, 1), .1)


def reverb(x, kind, loop):
    """x as heard in the room (echoes only). In a loop, the tail wraps to the start."""
    ir = room(kind)
    wet = np.stack([signal.fftconvolve(x[:, c], ir[:, c]) for c in range(2)], axis=1)
    if not loop:
        return wet[:len(x)]
    out = wet[:len(x)].copy()
    rest = wet[len(x):]
    while len(rest):
        out[:min(len(rest), len(out))] += rest[:len(out)]
        rest = rest[len(out):]
    return out


def compress(x, threshold, ratio, loop, attack=.03, release=.25, knee=6.0):
    """Gently hold back the loud moments, both ears together."""
    hop = 64

    def process(y):
        power = signal.lfilter([1 - np.exp(-1 / (.010 * SR))], [1, -np.exp(-1 / (.010 * SR))], (y ** 2).mean(1))
        level = 10 * np.log10(power[::hop] + 1e-10)
        over = level - threshold
        over = np.where(over < -knee / 2, 0, np.where(over > knee / 2, over, (over + knee / 2) ** 2 / (2 * knee)))
        want = -over * (1 - 1 / ratio)
        down, up = np.exp(-hop / (attack * SR)), np.exp(-hop / (release * SR))
        gain, g = np.empty(len(want)), 0.0
        for i, w in enumerate(want):
            g = w + (g - w) * (down if w < g else up)
            gain[i] = g
        smooth = np.interp(np.arange(len(y)), np.arange(len(want)) * hop, gain)
        return y * db(smooth)[:, None]

    return around(process, x, loop, 3.0)


def limit(x, ceiling_db, loop, look=.004):
    """Round off the few peaks above the ceiling; it looks ahead, so it never clips."""
    edge = "wrap" if loop else "nearest"
    wide = samples(look) | 1
    over = np.abs(signal.resample_poly(x, 4, 1, axis=0)).max(1).reshape(-1, 4).max(1)
    need = np.minimum(1, db(ceiling_db) / (over + 1e-12))
    need = ndimage.minimum_filter1d(need, 2 * wide + 1, mode=edge)
    return x * ndimage.uniform_filter1d(ndimage.uniform_filter1d(need, wide, mode=edge), wide, mode=edge)[:, None]
