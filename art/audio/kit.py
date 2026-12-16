"""A small synthesiser in plain numpy and scipy: every sound effect of HOT MITTS is built from these parts.

A sound is an array of floats around -1..1 at 44,100 samples a second.
One column means mono, shape (n, 2) means stereo.

Loops are built "on a ring": noise, wobbles, filters and echoes all run around the end of the buffer
and come back in at the start. So there is no seam to hide. Functions that can do this take ring=True.
"""

import math
import numpy as np
from scipy import signal

SR = 44100


# ---------------------------------------------------------------- pitch and level

SEMITONE = {"C": 0, "C#": 1, "D": 2, "D#": 3, "E": 4, "F": 5, "F#": 6, "G": 7, "G#": 8, "A": 9, "A#": 10, "B": 11}
SCALE = ("D", "E", "F#", "A", "B")  # D major pentatonic: any two of these notes sound fine together


def hz(name):
    """ "A4" -> 440.0"""
    return 440.0 * 2 ** ((SEMITONE[name[:-1]] - 9) / 12 + int(name[-1]) - 4)


def penta(step, octave=4):
    """Walk up the pentatonic scale: step 0 is D of the given octave, step 5 the D above it."""
    up, i = divmod(int(step), 5)
    return hz(SCALE[i] + "4") * 2.0 ** (octave - 4 + up)


ALL_NOTES = np.array([penta(i, 0) for i in range(50)])


def snap(freq):
    """The nearest note of the scale."""
    return float(ALL_NOTES[np.argmin(np.abs(np.log(ALL_NOTES / freq)))])


def gain(db):
    """Decibels -> factor."""
    return 10 ** (db / 20)


def span(seconds):
    """Seconds -> number of samples."""
    return max(1, int(round(seconds * SR)))


def clock(dur):
    """The time of every sample, in seconds."""
    return np.arange(span(dur)) / SR


# ---------------------------------------------------------------- shapes over time


def curve(dur, *points):
    """A smooth line through (time, value) points."""
    t = clock(dur)
    at, value = np.array([p[0] for p in points], float), np.array([p[1] for p in points], float)
    i = np.clip(np.searchsorted(at, t, side="right") - 1, 0, len(at) - 2)
    u = np.clip((t - at[i]) / np.maximum(at[i + 1] - at[i], 1e-9), 0, 1)
    return value[i] + (value[i + 1] - value[i]) * (0.5 - 0.5 * np.cos(np.pi * u))


def glide(dur, *points):
    """Like curve, but for frequencies: equal steps are equal musical intervals."""
    return np.exp(curve(dur, *[(t, math.log(f)) for t, f in points]))


def fade(dur, t60, attack=0.002, hold=0.0):
    """Quick rounded start, then a natural ring-down that falls by 60 dB in t60 seconds."""
    t = clock(dur)
    rise = np.where(t < attack, 0.5 - 0.5 * np.cos(np.pi * np.minimum(t / max(attack, 1e-6), 1)), 1.0)
    return rise * np.exp(-6.908 * np.maximum(t - attack - hold, 0) / t60)


def drift(n, rng, waves=6, low=0.0, high=1.0):
    """A slow random wobble between low and high that ends where it began. `waves`: the fastest ripple, in cycles per buffer."""
    t = np.arange(n) / n
    k = np.arange(1, waves + 1)
    amps = rng.uniform(0.4, 1, waves) / np.sqrt(k)
    x = np.sin(2 * np.pi * (np.outer(t, k) + rng.random(waves))) @ amps
    x = (x - x.min()) / (x.max() - x.min())
    return low + (high - low) * x


# ---------------------------------------------------------------- oscillators


def tone(freq, dur=None, shape=(1,), phase=0.0):
    """A sine (or a stack of harmonics, `shape` = their levels). freq is a number or an array that moves."""
    f = np.full(span(dur), float(freq)) if np.isscalar(freq) else np.asarray(freq, float)
    turn = np.cumsum(f) / SR
    turn = turn - turn[0] + phase
    out = np.zeros(len(f))
    for k, level in enumerate(shape, 1):
        if level:
            # harmonics bow out before they reach the top of what 44.1 kHz can hold
            out += level * np.clip((19000 - k * f) / 3000, 0, 1) * np.sin(2 * np.pi * k * turn)
    return out


def noise(n, rng, tilt=0.0, low=20.0, high=20000.0):
    """Random hiss. tilt in dB per octave: 0 white, -3 pink, -6 brown. Its end joins its start."""
    f = np.fft.rfftfreq(n, 1 / SR)
    size = (np.maximum(f, low) / 1000) ** (tilt / 6.02)
    size *= 1 / (1 + (low / np.maximum(f, 1e-3)) ** 4) / (1 + (f / high) ** 8)
    size[0] = 0
    x = np.fft.irfft(size * (rng.normal(size=len(f)) + 1j * rng.normal(size=len(f))), n)
    return x / np.sqrt(np.mean(x**2)) * 0.25


VOWELS = {  # the first three formants of a small voice, in Hz
    "a": (820, 1250, 2700),
    "e": (520, 1950, 2700),
    "i": (310, 2350, 3100),
    "o": (470, 880, 2600),
    "u": (330, 720, 2400),
    "m": (250, 900, 2100),
    "w": (290, 610, 2300),
    "y": (280, 2200, 3000),
    "r": (420, 1200, 1600),
}


def voice(pitch, mouth, size=1.0, tilt=1.0, breath=0.0, rng=None, sharp=9.0):
    """A cartoon voice. pitch: array in Hz. mouth: (time, vowel) steps it moves through. size > 1 = smaller creature.
    Each harmonic of the vocal cords is made on its own and weighted by how well the mouth lets it through."""
    n, dur = len(pitch), len(pitch) / SR
    steps = list(mouth) if len(mouth) > 1 else [mouth[0], (dur, mouth[0][1])]
    formants = [glide(dur, *[(t, VOWELS[v][i] * size) for t, v in steps])[:n] for i in range(3)]
    turn = np.cumsum(pitch) / SR

    def mouth_gain(f):
        g = np.ones_like(f)
        for i, centre in enumerate(formants):
            r = f / centre
            g = g / np.sqrt((1 - r**2) ** 2 + (r * (1 + 0.25 * i) / sharp) ** 2)
        return np.minimum(g, 40)

    out, power = np.zeros(n), np.zeros(n)
    for k in range(1, int(min(160, 7500 / pitch.min())) + 1):
        f = k * pitch
        level = k**-tilt * mouth_gain(f) * np.clip((8000 - f) / 2000, 0, 1)
        out += level * np.sin(2 * np.pi * k * turn)
        power += level**2
    out = unit(out / np.sqrt(power))  # every vowel and every pitch equally loud
    if breath:
        hiss = noise(n, rng, -3)
        airy = sum(sweep(hiss, c, 5, "band") for c in formants)
        out += breath * airy / (np.max(np.abs(airy)) + 1e-9)
    return out


# ---------------------------------------------------------------- filters


def _run(sos, x, ring):
    if ring:  # go round twice and keep the second lap, when the filter has settled
        return signal.sosfilt(sos, np.concatenate([x, x]), axis=0)[len(x) :]
    return signal.sosfilt(sos, x, axis=0)


def low(x, f, order=2, ring=False):
    """Keep what is below f."""
    return _run(signal.butter(order, min(f, SR * 0.49), "low", fs=SR, output="sos"), x, ring)


def high(x, f, order=2, ring=False):
    """Keep what is above f."""
    return _run(signal.butter(order, f, "high", fs=SR, output="sos"), x, ring)


def band(x, lo, hi, order=2, ring=False):
    """Keep what is between lo and hi."""
    return _run(signal.butter(order, (lo, min(hi, SR * 0.49)), "band", fs=SR, output="sos"), x, ring)


def bell_eq(x, f, db, q=1.0, ring=False):
    """Turn a region around f up or down by some dB."""
    a, w = 10 ** (db / 40), 2 * math.pi * f / SR
    s, c = math.sin(w) / (2 * q), math.cos(w)
    sos = np.array([[1 + s * a, -2 * c, 1 - s * a, 1 + s / a, -2 * c, 1 - s / a]]) / (1 + s / a)
    return _run(sos, x, ring)


def tame(x, db=-5.0, ring=False):
    """Take the sting out: a wide dip over 3 to 8 kHz, where ears get tired first."""
    return bell_eq(x, 4900, db, 0.8, ring)


def sweep(x, centre, q=1.0, kind="low", ring=False):
    """A filter whose frequency moves while it runs. centre: number or array in Hz. kind: low, band or high."""
    f = np.broadcast_to(np.asarray(centre, float), x.shape)
    if ring:
        return sweep(np.concatenate([x, x]), np.concatenate([f, f]), q, kind)[len(x) :]
    g = np.tan(np.pi * np.clip(f, 15, SR * 0.45) / SR).tolist()
    k, s1, s2, out = 1 / q, 0.0, 0.0, [0.0] * len(x)
    for i, v in enumerate(x.tolist()):
        gi = g[i]
        a = 1 / (1 + gi * (gi + k))
        mid = a * (s1 + gi * (v - s2))
        lo = s2 + gi * mid
        s1, s2 = 2 * mid - s1, 2 * lo - s2
        out[i] = lo if kind == "low" else mid * k if kind == "band" else v - k * mid - lo
    return np.array(out)


def soft_clip(x, drive=1.5):
    """Round off the peaks like warm tape, so the quieter parts come forward. The loudest sample is set to 1 first.
    Works at four times the rate so no false tones appear."""
    up = signal.resample_poly(unit(x), 4, 1, axis=0)
    return signal.resample_poly(np.tanh(up * drive) / math.tanh(drive), 1, 4, axis=0)[: len(x)]


# ---------------------------------------------------------------- things that ring


def soft_end(x, seconds=0.008):
    """Ease the last few milliseconds to zero, so a layer that stops early does not click."""
    m = min(span(seconds), len(x) // 4)
    if m:
        x[-m:] *= np.linspace(1, 0, m)
    return x


def modes(freqs, t60s, levels, dur, contact=0.0004):
    """A struck object: every way it can vibrate is one dying sine.
    contact: how long the hammer touches, in seconds. Longer = softer hammer = duller sound."""
    t = clock(dur)
    out = np.zeros(len(t))
    for f, t60, level in zip(freqs, t60s, levels):
        if f < 18000:
            m = min(len(t), span(t60 * 1.3))
            out[:m] += level * np.sin(2 * np.pi * f * t[:m]) * np.exp(-6.908 * t[:m] / t60)
    soft_end(out)
    push = np.sin(np.pi * (np.arange(max(2, span(contact))) + 0.5) / max(2, span(contact)))
    return signal.lfilter(push / push.sum(), 1, out)


def pluck(f, dur, t60=1.0, bright=0.5, rng=None):
    """A plucked string (Karplus-Strong): a burst of noise goes round and round a delay and gets softer each time."""
    period = SR / f
    damp = np.array([0.25, 0.5, 0.25]) * (1 - bright) + np.array([0, 1, 0]) * bright
    whole = int(period - 1)
    part = period - 1 - whole
    loop = np.convolve(damp, [1 - part, part]) * 10 ** (-3 / (f * t60))
    burst = rng.uniform(-1, 1, int(period))
    burst = low(burst - burst.mean(), 2000 + 7000 * bright, 2)
    x = np.zeros(span(dur))
    x[: len(burst)] = burst[: len(x)]
    feedback = np.zeros(whole + len(loop))
    feedback[0] = 1
    feedback[whole : whole + len(loop)] -= loop
    y = signal.lfilter([1], feedback, x)
    return soft_end(high(y * fade(dur, 1e6, 0.001), f * 0.5, 1), 0.03)


def marimba(f, dur=0.4, t60=0.28, contact=0.0012):
    """Warm wooden bar."""
    return modes((f, 3.93 * f, 9.4 * f), (t60, t60 * 0.3, t60 * 0.1), (1, 0.28, 0.08), dur, contact)


def glock(f, dur=1.0, t60=0.9, contact=0.0004):
    """Small bright metal bar, like a toy glockenspiel."""
    return modes((f, 2.756 * f, 5.404 * f), (t60, t60 * 0.4, t60 * 0.13), (1, 0.3, 0.12), dur, contact)


def warm_bell(f, dur=1.0, t60=0.8, contact=0.0008):
    """Round little bell: an octave and a fifth above the note, and a slow beat from two almost equal tones."""
    return modes(
        (f, f * 1.0035, 2 * f, 3.004 * f, 4.21 * f, 0.5 * f),
        (t60, t60 * 0.9, t60 * 0.6, t60 * 0.35, t60 * 0.2, t60 * 0.5),
        (0.7, 0.35, 0.38, 0.16, 0.08, 0.18),
        dur,
        contact,
    )


# ---------------------------------------------------------------- many small events


def scatter(dur, times, make, spread=0.0, rng=None, ring=False):
    """Granular synthesis: drop a tiny sound at each time. make(t) builds the grain for time t.
    spread > 0 throws the grains left and right and gives a stereo result."""
    grains = [(at, make(at)) for at in times if at < dur]
    if spread:
        grains = [(at, pan(grain, rng.uniform(-spread, spread))) for at, grain in grains]
    # the last grains may ring past dur; on a ring they come back in at the start instead
    n = span(dur) if ring else max([span(dur)] + [int(round(at * SR)) + len(grain) for at, grain in grains])
    out = np.zeros((n, 2)) if spread else np.zeros(n)
    for at, grain in grains:
        place(out, at, grain, ring)
    return out


def place(buffer, at, sound, ring=False):
    """Add a sound into a buffer at a time. On a ring, what hangs over the end comes back in at the start."""
    i, n = int(round(at * SR)), len(buffer)
    if ring:
        np.add.at(buffer, (i + np.arange(len(sound))) % n, sound)
    elif i < n:
        piece = sound[: n - i]
        buffer[i : i + len(piece)] += piece
    return buffer


def creak(dur, rate, freqs, t60s, levels, rng, rough=0.25):
    """Stick and slip: something rubs, sticks, lets go, many times a second. Each slip knocks on the material.
    rate: array, slips per second."""
    n = span(dur)
    hits, i = np.zeros(n), 0.0
    while i < n:
        hits[int(i)] += rng.uniform(0.5, 1)
        i += SR / rate[int(i)] * (1 + rng.uniform(-rough, rough))
    body = modes(freqs, t60s, levels, 0.12, 0.0003)
    return signal.fftconvolve(hits, body)[:n]


# ---------------------------------------------------------------- space and mixing


def pan(x, where):
    """Mono -> stereo. where: -1 left, 0 middle, 1 right."""
    a = (np.clip(where, -1, 1) + 1) * np.pi / 4
    return np.stack([x * np.cos(a), x * np.sin(a)], 1) * math.sqrt(2)


def stereo(x):
    return x if x.ndim == 2 else np.stack([x, x], 1)


def unit(x):
    """Scale so the loudest sample is 1."""
    return x / (np.max(np.abs(x)) + 1e-12)


def stack(*layers, dur=None, ring=False):
    """The mixing desk. Each layer is (start in seconds, level in dB, sound); every sound is brought to the same peak first."""
    wide = any(s.ndim == 2 for _, _, s in layers)
    n = span(dur) if dur else max(int(round(at * SR)) + len(s) for at, _, s in layers)
    out = np.zeros((n, 2)) if wide else np.zeros(n)
    for at, level, s in layers:
        place(out, at, (stereo(s) if wide else s) * gain(level) / (np.max(np.abs(s)) + 1e-12), ring)
    return out


_rooms = {}


def _echo(t60, dark, channel):
    """The answer of a small room to one clap: noise that dies away, the high part faster than the low part."""
    key = (t60, dark, channel)
    if key not in _rooms:
        rng = np.random.default_rng(100 + channel)
        n = span(t60 * 1.1)
        t = np.arange(n) / SR
        out = np.zeros(n)
        edges = [90, 250, 600, 1400, 3200, 7000, 15000]
        for lo, hi in zip(edges, edges[1:]):
            middle = math.sqrt(lo * hi)
            live = t60 / (1 + (middle / dark) ** 1.5)
            level = 1 / math.sqrt(1 + (middle / dark) ** 2) * math.sqrt(math.log2(hi / lo))
            out += level * band(rng.normal(size=n), lo, hi, 1) * np.exp(-6.908 * t / live) / math.sqrt(hi - lo)
        out *= 1 - np.exp(-t / 0.004)
        for at in (0.0071, 0.0113, 0.0169, 0.0237):  # a few early walls
            out[span(at * (1 + 0.13 * channel))] += 2.5 * np.std(out[: span(0.03)]) * rng.choice((-1, 1))
        _rooms[key] = out / np.sqrt(np.sum(out**2))
    return _rooms[key]


def room(x, t60=0.35, wet=0.15, dark=4000, wide=False, ring=False):
    """A small good-natured reverb. wet: level of the echo next to the dry sound. wide: stereo out."""
    dry = stereo(x) if wide else x
    n = len(x) if ring else len(x) + span(t60 * 0.9)

    def answer(channel_in, c):
        echo = _echo(t60, dark, c)
        if ring:
            echo = np.pad(echo, (0, -len(echo) % n)).reshape(-1, n).sum(0)
            return np.fft.irfft(np.fft.rfft(channel_in) * np.fft.rfft(echo), n)
        return signal.fftconvolve(channel_in, echo)[:n]

    if dry.ndim == 1:
        out = wet * answer(dry, 0)
    else:
        out = np.stack([wet * answer(dry[:, c], c) for c in (0, 1)], 1)
    out[: len(dry)] += dry
    return out


# ---------------------------------------------------------------- measuring and finishing


def k_weight(x):
    """The ear-like filter of the loudness standard ITU-R BS.1770."""

    def shelf(f, db, q):
        a, w = 10 ** (db / 40), 2 * math.pi * f / SR
        s, c, r = math.sin(w) / (2 * q), math.cos(w), 2 * math.sqrt(a)
        b = [a * (a + 1 + (a - 1) * c + r * s), -2 * a * (a - 1 + (a + 1) * c), a * (a + 1 + (a - 1) * c - r * s)]
        d = [a + 1 - (a - 1) * c + r * s, 2 * (a - 1 - (a + 1) * c), a + 1 - (a - 1) * c - r * s]
        return signal.lfilter(np.array(b) / d[0], np.array(d) / d[0], x, axis=0)

    x = shelf(1681.97, 4.0, 0.7072)
    w = 2 * math.pi * 38.135 / SR
    s, c = math.sin(w) / (2 * 0.5003), math.cos(w)
    return signal.lfilter(
        np.array([(1 + c) / 2, -(1 + c), (1 + c) / 2]) / (1 + s), np.array([1, -2 * c / (1 + s), (1 - s) / (1 + s)]), x, axis=0
    )


def loudness(x):
    """(whole sound, loudest 0.4 s) in LUFS, as heard when a mono file plays from both speakers.
    Sounds shorter than 0.4 s are measured with silence after them."""
    x = stereo(x)
    x = k_weight(np.concatenate([x, np.zeros((max(0, span(0.4) - len(x)), 2))]))
    power = np.array([np.mean(x[i : i + span(0.4)] ** 2, 0).sum() for i in range(0, len(x) - span(0.4) + 1, span(0.1))])
    if power.max() < 1e-7:
        return -70.0, -70.0
    loud = power[power > 1e-7]
    loud = loud[loud > loud.mean() * 0.1]  # quiet stretches do not count
    return tuple(-0.691 + 10 * math.log10(p) for p in (loud.mean(), power.max()))


def finish(x, peak, loop=False, tail=0.035):
    """Last step for every sound: no rumble below hearing, no offset, no clicks at the ends, right peak.
    Tails are cut about 40 dB under the peak, where the music covers them, which saves a lot of space; the cut is faded."""
    x = high(x, 24, 2, ring=loop)
    if loop:
        x = x - x.mean(0)
        # turn the ring so that the file starts where the wave crosses zero: then starting it does not click either
        near = np.convolve(np.abs(stereo(x)[: span(0.2)]).max(1), np.ones(9), "same")
        x = np.roll(x, -int(np.argmin(near[9:-9]) + 9), axis=0)
    else:
        size = np.abs(x) if x.ndim == 1 else np.abs(x).max(1)
        x = x[: min(len(x), np.nonzero(size > size.max() * gain(-47 - min(peak, -5)))[0][-1] + span(tail))]
        n, a = len(x), span(0.0006)
        b = min(max(span(tail * 2), n // 12), n // 3)  # long sounds get a longer goodbye
        window = np.ones(n)
        window[:a] = 0.5 - 0.5 * np.cos(np.pi * np.arange(a) / a)
        window[-b:] = 0.5 + 0.5 * np.cos(np.pi * (np.arange(b) + 1) / b)
        window = window if x.ndim == 1 else window[:, None]
        x = x * window
        x = x - window * x.sum(0) / window.sum()
    return unit(x) * gain(peak)
