"""The score of HOT MITTS: composed as text, played by instruments.py, mixed to Ogg.

    art/.venv/bin/python art/audio/music.py                 everything
    art/.venv/bin/python art/audio/music.py valley title    only some pieces
    art/.venv/bin/python art/audio/music_check.py           theory, pictures, measurements

One tune runs through the whole game. Its hook, "do mi re do SO", climbs through the
chords, asks twice, and is answered. In the valley it is played by six layers that
fade in one after another as the ice melts; all have exactly the same length.

How music is written here
  The smallest step ("unit") is a third of a beat, so a beat is long-short (2 + 1) or
  a rolling triplet (1 + 1 + 1). A bar has four beats = 12 units.
  A tune is a string such as "D5:2 F#5:1 r:3 | A5:6'": note, length in units, r is a
  rest, | a bar line (checked), ' makes a note a little shorter than written.
  A chart is a string of chords, one or two per bar.
"""

import argparse
import hashlib
import inspect
import itertools
import os
import pickle
import re
import subprocess
import zlib
from concurrent.futures import ProcessPoolExecutor
from dataclasses import dataclass, field, replace
from pathlib import Path

for threads in ("OMP_NUM_THREADS", "OPENBLAS_NUM_THREADS"):
    os.environ.setdefault(threads, "1")

import numpy as np
import soundfile

import instruments as band

SR = band.SR
ROOT = Path(__file__).resolve().parents[2]
BUILD = ROOT / "build" / "audio"
OUT = ROOT / "game" / "Assets" / "Resources" / "Audio" / "Music"
BAR = 12


# ================================================================ reading the score

@dataclass
class Note:
    at: float      # units from the start of the piece
    units: float   # how long it is held
    midi: float
    vel: float = .6
    options: dict = field(default_factory=dict)

    @property
    def end(self):
        return self.at + self.units


STEPS = {"C": 0, "D": 2, "E": 4, "F": 5, "G": 7, "A": 9, "B": 11}


def pitch_class(name):
    return (STEPS[name[0]] + name.count("#") - name[1:].count("b")) % 12


def midi_of(name):
    letters, octave = re.fullmatch(r"([A-G][#b]?)(-?\d)", name).groups()
    return STEPS[letters[0]] + letters.count("#") - letters[1:].count("b") + 12 * (int(octave) + 1)


def tune(text, bar=1, vel=.62, up=0):
    """Read a melody. `bar` is where it starts (the first bar is 1)."""
    at = (bar - 1) * BAR
    notes = []
    for n, part in enumerate(text.split("|")):
        total = 0
        for token in part.split():
            name, length = token.split(":")
            short = length.endswith("'")
            units = float(length.rstrip("'"))
            if name != "r":
                midi = midi_of(name) + up
                notes.append(Note(at + total, units * (.6 if short else 1), midi, vel))
            total += units
        if part.strip():
            assert abs(total - BAR) < 1e-6, f"bar {bar + n} has {total} units: {part}"
            at += BAR
    return notes


# kind: (notes of the chord above its root, notes that also sound well with it)
KINDS = {
    "": ([0, 4, 7], [2, 9]), "add9": ([0, 2, 4, 7], [9]), "6": ([0, 4, 7, 9], [2]),
    "69": ([0, 2, 4, 7, 9], []), "maj7": ([0, 4, 7, 11], [2, 9]), "m": ([0, 3, 7], [2, 5]),
    "m7": ([0, 3, 7, 10], [2, 5]), "m9": ([0, 2, 3, 7, 10], [5]), "m6": ([0, 3, 7, 9], [2]),
    "7": ([0, 4, 7, 10], [2, 9]), "9": ([0, 2, 4, 7, 10], [9]), "13": ([0, 4, 7, 9, 10], [2]),
    "7sus": ([0, 5, 7, 10], [2, 9]), "m7b5": ([0, 3, 6, 10], [5]), "7b9": ([0, 1, 4, 7, 10], []),
}


class Chord:
    def __init__(self, name):
        self.name = name
        top, _, bass = name.partition("/")
        root, kind = re.fullmatch(r"([A-G][#b]?)(.*)", top).groups()
        self.root = pitch_class(root)
        self.bass = pitch_class(bass) if bass else self.root
        tones, colours = KINDS[kind]
        self.tones = [(self.root + t) % 12 for t in tones]
        self.colours = [(self.root + t) % 12 for t in colours]
        third = next(t for t in (4, 3, 5) if t in tones)  # the notes that tell chords apart
        self.sweet = 11 in tones  # major 7th chords: leave the root to the bass
        self.telling = {(self.root + t) % 12 for t in [third] + [t for t in (10, 11) if t in tones]}


def chart(text):
    """Two chords per bar; a bar with a single chord repeats it."""
    chords = []
    for part in text.split("|"):
        names = part.split()
        if names:
            chords += [Chord(names[0]), Chord(names[-1])]
    return chords


def voicings(chords, low, high, count, under=()):
    """Choose notes for every chord so that each voice moves as little as possible.

    `under` is the tune: the chord keeps out of its way, never a semitone beside it or
    a flat ninth below it."""
    centre, before, result = (low + high) / 2, None, []
    for i, chord in enumerate(chords):
        tones = [t for t in chord.tones if not (chord.sweet and t == chord.root)]
        pool = [m for m in range(low, high + 1) if m % 12 in tones]
        sung = [(n.midi, min(n.end, i * 6 + 6) - max(n.at, i * 6)) for n in under if n.at < i * 6 + 6 and n.end > i * 6]
        rub = {m: sum(2.5 * units for t, units in sung if units >= 1.5 and t - m in (-1, 1, 13, 25)) for m in pool}
        best = None
        for notes in itertools.combinations(pool, count):
            have = {m % 12 for m in notes}
            gaps = np.diff(notes)
            cost = 5 * len(chord.telling - have) + .25 * abs(np.mean(notes) - centre) + sum(rub[m] for m in notes)
            cost += 2.0 * (count - len(have)) + (2.5 if low < 55 else .8) * np.sum(gaps == 2)
            cost += 7 * sum(b - a in (1, 13) for a, b in itertools.combinations(notes, 2))
            cost += .7 * np.sum(np.maximum(0, gaps - 7))
            if before is not None:
                moves = np.abs(np.array(notes) - before)
                cost += .5 * moves.sum() + .6 * np.maximum(0, moves - 4).sum()
            if best is None or cost < best[0]:
                best = (cost, notes)
        before = np.array(best[1])
        result.append(list(best[1]))
    return result


def transpose(notes, steps):
    return [replace(n, midi=n.midi + steps) for n in notes]


def shift(notes, bars):
    return [replace(n, at=n.at + bars * BAR) for n in notes]


def bars_of(notes, first, last):
    """The notes that start in bars first..last."""
    return [n for n in notes if (first - 1) * BAR <= n.at < last * BAR]


def louder(notes, factor):
    return [replace(n, vel=min(1, n.vel * factor)) for n in notes]


# =============================================================== the tune and its chords

# A: the question climbs D, G, Em and stops on an open note. The answer starts low,
# leaps to the top and comes home with the hook played at half speed.
A = """
D5:2 F#5:1 E5:2 D5:1 A5:5 F#5:1 | G5:2 B5:1 A5:2 G5:1 F#5:6 |
E5:2 G5:1 F#5:2 E5:1 B5:5 G5:1 | A5:2 B5:1 A5:1 G5:1 F#5:1 E5:6 |
B4:2 D5:1 C#5:2 B4:1 F#5:5 F#5:1 | G5:2 B5:1 A5:2 G5:1 D6:5 B5:1 |
A5:3 D5:2 F#5:1 E5:3 B4:2 C#5:1 | D5:6 r:3 A4:2 B4:1 """
A_CHORDS = """Dadd9 | Gadd9 D/F# | Em7 | A7sus A7 | Bm7 F#m7 | G6 Em7 | D/A A7 | D6 A7sus"""

# A': the same thoughts with small turns, and the borrowed minor chord (Gm6) under the top note.
A2 = """
D5:2 F#5:1 E5:1 F#5:1 D5:1 A5:5 F#5:1 | G5:2 B5:1 A5:2 G5:1 F#5:5 D5:1 |
E5:2 G5:1 F#5:2 E5:1 B5:5 A5:1 | G5:2 F#5:1 E5:2 F#5:1 G5:3 E5:2 C#5:1 |
B4:2 D5:1 C#5:2 B4:1 F#5:5 F#5:1 | G5:2 B5:1 A5:2 G5:1 D6:6 |
F#5:2 A5:1 D6:2 C#6:1 B5:2 A5:1 E5:2 F#5:1 | D5:6 r:3 F#5:1 G5:1 A5:1 """
A2_CHORDS = """D F#m7/C# | Gadd9 D/F# | Em7 B7/D# | Em7 A7 | Bm7 Bm7/A | G6 Gm6 | D/A A7 | D D9"""

# B: long notes that step down, each pair one step lower, then a climb to the highest note.
B = """
B5:9 A5:2 B5:1 | C#6:2 B5:1 A5:9 | A5:9 F#5:2 A5:1 | B5:2 A5:1 F#5:9 |
G5:9 F#5:2 G5:1 | A5:2 G5:1 E5:9 | A5:2 F#5:1 A5:2 B5:1 D6:3 B5:2 D6:1 |
E6:7 C#6:1 B5:1 A5:1 G5:1 E5:1 """
B_CHORDS = """Gmaj7 | A7/G | F#m7 | Bm7 B7 | Em7 | Gm6 | D/F# E9/G# | A7sus A7"""

# A'': the tune once more over a bass that walks down the whole scale. It does not come
# home: two chords borrowed from minor (Bb, C) lift it into the dance.
A3 = """
D5:2 F#5:1 E5:2 D5:1 A5:2 B5:1 A5:2 F#5:1 | G5:2 B5:1 A5:2 G5:1 F#5:5 D5:1 |
E5:2 G5:1 F#5:2 E5:1 B5:5 C#6:1 | D6:2 B5:1 A5:1 G5:1 F#5:1 E5:6 |
B4:2 D5:1 C#5:2 B4:1 F#5:5 F#5:1 | G5:2 B5:1 A5:2 G5:1 D6:5 B5:1 |
A5:3 D5:2 F#5:1 E5:3 B4:2 C#5:1 | D5:5 D5:1 E5:3 G5:3 """
A3_CHORDS = """D D7/C | G/B D/A | Em7/G B7/F# | Em7 A7 | Bm7 Bm7/A | G6 E9/G# | D/A A7 | Bbmaj7 C69"""

# C: the dance. Three knocks on the door, and the band answers in the gap.
C = """
A5:2' A5:1 F#5:3 r:3 D5:2 E5:1 | F#5:2' F#5:1 D#5:3 r:3 D#5:1 E5:1 F#5:1 |
G5:2' G5:1 E5:3 r:3 F#5:2 G5:1 | A5:2' G5:1 E5:3 r:3 A5:2 G5:1 |
A5:2' A5:1 F#5:3 A5:3 C6:3 | B5:2' B5:1 G5:3 Bb5:3 G5:3 |
A5:2 B5:1 A5:2 F#5:1 E5:2 F#5:1 E5:2 C#5:1 | D5:6 r:3 A4:2 B4:1 """
C_CHORDS = """D | B7/D# B7 | Em7 | A7 A7/C# | D D7/F# | G Gm6 | D/A A7 | D6 A7sus"""

THEME = "|".join([A, A2, B, A3, C])
CHORDS = "|".join([A_CHORDS, A2_CHORDS, B_CHORDS, A3_CHORDS, C_CHORDS])
SECTIONS = {"A": 1, "A'": 9, "B": 17, "A''": 25, "C": 33}

# Fragments of the tune, an octave up, with silence around them.
CELESTA = """
D6:2 F#6:1 E6:2 D6:1 A6:6 | r:6 F#6:6 | E6:2 G6:1 F#6:2 E6:1 B6:6 | r:6 E6:6 |
r:12 | r:6 D7:5 B6:1 | A6:3 D6:2 F#6:1 E6:3 B5:2 C#6:1 | D6:9 r:3 |
r:6 A5:1 D6:1 F#6:1 A6:3 | r:6 F#6:3 D6:3 | r:6 B6:5 A6:1 | r:6 G6:3 E6:2 C#6:1 |
r:12 | G6:2 B6:1 A6:2 G6:1 D7:6 | r:6 B6:2 A6:1 E6:2 F#6:1 | D6:3 A5:3 F#6:6 |
r:3 A5:1 B5:1 D6:1 F#6:6 | r:3 A5:1 C#6:1 E6:1 G6:6 | r:3 A5:1 C#6:1 E6:1 A6:6 | r:3 F#5:1 B5:1 D6:1 F#6:6 |
r:3 G5:1 B5:1 D6:1 E6:6 | r:3 G5:1 Bb5:1 D6:1 G6:6 | A6:2 F#6:1 A6:2 B6:1 D7:6 | E7:6 r:6 |
D6:2 F#6:1 E6:2 D6:1 A6:6 | r:6 F#6:6 | E6:2 G6:1 F#6:2 E6:1 B6:6 | D7:2 B6:1 A6:1 G6:1 F#6:1 E6:6 |
r:12 | r:6 D7:5 B6:1 | A6:3 D6:2 F#6:1 E6:3 B5:2 C#6:1 | D6:3 F6:3 G6:3 C7:3 |
r:6 A6:1 F#6:1 D6:1 r:3 | r:6 A6:1 F#6:1 D#6:1 r:3 | r:6 B6:1 G6:1 E6:1 r:3 | r:6 G6:1 E6:1 C#6:1 r:3 |
r:12 | r:6 D7:3 Bb6:3 | r:12 | D6:1 F#6:1 A6:1 D7:9 """

# The bones of the tune, sung by glass.
GLASS = """
r:6 A5:6 | r:6 F#5:6 | r:6 B5:6 | r:6 E5:6 | r:6 F#5:6 | r:6 D6:6 | r:6 E5:6 | D5:9 r:3 |
r:6 A5:6 | r:6 F#5:6 | r:6 B5:6 | r:6 G5:6 | r:6 F#5:6 | r:6 D6:6 | r:6 E5:6 | D5:9 r:3 |
B5:9 r:3 | r:3 A5:9 | A5:9 r:3 | r:3 F#5:9 | G5:9 r:3 | r:3 E5:9 | r:6 D6:6 | E6:6 r:6 |
r:6 A5:6 | r:6 F#5:6 | r:6 B5:6 | r:6 E5:6 | r:6 F#5:6 | r:6 D6:6 | r:6 E5:6 | D5:6 G5:6 |
A5:6 r:6 | F#5:6 r:6 | G5:6 r:6 | E5:6 r:6 | F#5:6 A5:6 | G5:6 Bb5:6 | A5:6 E5:6 | D5:9 r:3 """

# The clarinet answers: it moves while the tune rests and rests while the tune moves.
CLARINET = """
F#4:6 A4:2 G4:1 F#4:2 E4:1 | D4:6 D4:2 F#4:1 A4:3 | G4:6 G4:2 A4:1 B4:2 D5:1 | D5:6 C#5:3 B4:2 A4:1 |
F#4:6 A4:2 B4:1 C#5:2 A4:1 | B4:5 A4:1 G4:2 A4:1 B4:2 G4:1 | F#4:6 G4:3 E4:3 | F#4:2 A4:1 D5:2 B4:1 A4:2 G4:1 E4:3 |
F#4:6 r:3 A4:2 F#4:1 | B4:6 D5:3 A4:3 | G4:6 F#4:2 A4:1 B4:2 D#4:1 | E4:6 G4:3 E4:3 |
F#4:6 D5:2 C#5:1 B4:2 A4:1 | B4:6 Bb4:5 G4:1 | A4:6 G4:3 E4:3 | F#4:2 E4:1 D4:3 F#4:1 A4:1 C5:1 D5:3 |
r:3 D5:2 B4:1 A4:2 F#4:1 A4:3 | E4:3 G4:1 A4:1 C#5:1 E5:3 C#5:2 A4:1 | r:3 C#5:2 A4:1 E4:2 F#4:1 A4:3 | D4:3 F#4:1 A4:1 B4:1 D#5:3 B4:3 |
r:3 B4:1 D5:1 E5:1 D5:2 B4:1 G4:3 | Bb4:3 D5:3 Bb4:3 G4:3 | A4:6 B4:3 G#4:3 | D5:6 C#5:3 r:3 |
F#4:6 F#4:3 A4:3 | B4:6 A4:2 B4:1 D5:2 A4:1 | G4:5 A4:1 B4:2 A4:1 F#4:3 | G4:6 G4:2 A4:1 C#5:2 A4:1 |
F#4:6 D5:3 B4:3 | B4:6 G#4:2 B4:1 D5:3 | F#4:3 A4:3 G4:3 E4:3 | F4:3 A4:3 G4:3 C5:3 |
F#4:5 r:1 A4:1 B4:1 D5:1 A4:3 | A4:5 r:1 B4:1 A4:1 F#4:1 D#4:3 | G4:5 r:1 B4:1 D5:1 B4:1 G4:3 | E4:5 r:1 C#5:1 E5:1 C#5:1 A4:3 |
F#4:6 F#4:3 A4:3 | B4:6 Bb4:3 D5:3 | A4:3 F#4:3 G4:3 E4:3 | F#4:2 A4:1 B4:2 A4:1 G4:3 r:3 """

# Short vibraphone answers where nobody else speaks.
VIBES = """
r:12 | r:12 | r:12 | r:7 C#5:1 E5:1 G5:3 | r:12 | r:12 | r:12 | r:3 F#5:1 A5:1 B5:1 A5:2 G5:1 E5:3 |
r:12 | r:12 | r:12 | r:12 | r:12 | r:12 | r:12 | r:3 F#5:1 A5:1 B5:1 C6:3 r:3 |
r:12 | r:12 | r:12 | r:12 | r:12 | r:12 | r:12 | r:12 |
r:12 | r:12 | r:12 | r:7 C#5:1 E5:1 G5:3 | r:12 | r:12 | r:12 | F5:1 A5:1 Bb5:1 D6:3 G5:1 C6:1 D6:1 E6:3 |
r:12 | r:12 | r:12 | r:12 | r:12 | r:12 | r:12 | r:3 A5:1 B5:1 D6:1 E6:2 D6:1 A5:3 """

GLOCK = """
r:6 A6:3 D7:3 | r:6 F#6:1 A6:1 D7:4 | r:6 B6:3 G6:3 | r:6 E6:1 G6:1 C#7:4 |
r:6 F#6:3 A6:3 | r:6 D7:6 | A6:3 D6:2 F#6:1 E6:3 B5:2 C#6:1 | D6:1 F#6:1 A6:1 D7:9 |
D6:2 F#6:1 E6:1 F#6:1 D6:1 A6:6 | r:6 F#6:1 A6:1 D7:4 | r:6 B6:3 F#6:3 | G6:2 F#6:1 E6:2 F#6:1 G6:6 |
r:6 F#6:3 B6:3 | r:6 D7:3 Bb6:3 | r:6 B6:2 A6:1 E6:2 F#6:1 | D6:1 F#6:1 A6:1 D7:9 |
B6:9 r:3 | C#7:3 A6:9 | A6:9 r:3 | B6:3 F#6:9 | G6:9 r:3 | r:3 E7:9 | r:6 D7:6 | E7:7 C#7:1 B6:1 A6:1 G6:1 E6:1 |
D6:2 F#6:1 E6:2 D6:1 A6:6 | G6:2 B6:1 A6:2 G6:1 F#6:6 | E6:2 G6:1 F#6:2 E6:1 B6:6 | D7:2 B6:1 A6:1 G6:1 F#6:1 E6:6 |
r:6 F#6:3 B6:3 | G6:2 B6:1 A6:2 G6:1 D7:6 | A6:3 D6:2 F#6:1 E6:3 B5:2 C#6:1 | F6:1 A6:1 D7:4 G6:1 C7:1 E7:4 |
A6:2 A6:1 F#6:3 r:6 | F#6:2 F#6:1 D#6:3 r:6 | G6:2 G6:1 E6:3 r:6 | A6:2 G6:1 E6:3 r:6 |
A6:2 A6:1 F#6:3 r:6 | B6:2 B6:1 G6:3 Bb6:3 G6:3 | r:12 | D6:1 F#6:1 A6:1 D7:9 """

# The second fiddle, mostly a third or a sixth below the tune.
FIDDLE_LOW = """
r:12 | r:6 D5:5 A4:1 | r:12 | r:6 C#5:6 | F#4:2 B4:1 A4:2 F#4:1 C#5:5 C#5:1 | D5:2 G5:1 E5:2 D5:1 B5:5 G5:1 | F#5:3 A4:2 D5:1 C#5:3 G4:2 A4:1 | A4:6 r:6 |
A4:2 D5:1 B4:1 D5:1 A4:1 F#5:5 D5:1 | D5:2 G5:1 E5:2 D5:1 D5:5 A4:1 | B4:2 E5:1 D5:2 B4:1 F#5:5 F#5:1 | E5:2 D5:1 B4:2 D5:1 E5:3 C#5:2 A4:1 |
F#4:2 B4:1 A4:2 F#4:1 D5:5 D5:1 | D5:2 G5:1 E5:2 D5:1 Bb5:6 | D5:2 F#5:1 F#5:2 A5:1 G5:2 E5:1 C#5:3 | A4:6 r:6 |
D5:9 F#5:3 | A5:2 G5:1 E5:9 | F#5:9 C#5:2 F#5:1 | F#5:2 F#5:1 D5:3 D#5:6 |
D5:9 D5:2 E5:1 | D5:2 D5:1 Bb4:9 | F#5:2 D5:1 F#5:2 F#5:1 B5:3 G#5:2 B5:1 | A5:7 A5:1 G5:1 E5:1 E5:1 C#5:1 |
A4:2 D5:1 B4:2 A4:1 F#5:2 F#5:1 F#5:2 D5:1 | D5:2 G5:1 E5:2 D5:1 D5:5 A4:1 | B4:2 E5:1 D5:2 B4:1 F#5:5 A5:1 | B5:2 G5:1 E5:1 E5:1 D5:1 C#5:6 |
F#4:2 B4:1 A4:2 F#4:1 D5:5 D5:1 | D5:2 G5:1 E5:2 D5:1 B5:5 G#5:1 | F#5:3 A4:2 D5:1 C#5:3 G4:2 A4:1 | F4:5 F4:1 C5:3 E5:3 |
F#5:2' F#5:1 D5:3 r:3 A4:2 A4:1 | D#5:2' D#5:1 B4:3 r:3 B4:2 D#5:1 | E5:2' E5:1 B4:3 r:3 D5:2 E5:1 | E5:2' E5:1 C#5:3 r:3 E5:2 E5:1 |
F#5:2' F#5:1 D5:3 F#5:3 A5:3 | G5:2' G5:1 D5:3 G5:3 D5:3 | F#5:2 G5:1 F#5:2 D5:1 C#5:2 D5:1 C#5:2 G4:1 | A4:6 r:6 """

# Accordion runs in the holes of the tune.
ACCORDION_FILLS = """
r:12 | r:6 D5:1 F#5:1 A5:1 F#5:3' | r:12 | r:12 | r:12 | r:12 | r:12 | r:6 E5:1 G5:1 A5:1 G5:3' |
r:12 | r:6 D5:1 F#5:1 A5:1 F#5:3' | r:12 | r:12 | r:12 | r:12 | r:12 | r:12 |
r:12 | r:12 | r:12 | r:12 | r:12 | r:12 | r:12 | r:12 |
r:12 | r:6 D5:1 F#5:1 A5:1 F#5:3' | r:12 | r:6 C#5:1 E5:1 G5:1 E5:3' | r:12 | r:12 | r:12 | r:12 |
r:6 D5:1 F#5:1 A5:1 r:3 | r:6 D#5:1 F#5:1 A5:1 r:3 | r:6 E5:1 G5:1 B5:1 r:3 | r:6 E5:1 G5:1 C#6:1 r:3 |
r:12 | r:12 | r:12 | r:3 D5:1 F#5:1 A5:1 G5:1 E5:1 D5:1 r:3 """

# Guitar shapes, low string to high, with the lowest string tuned down to D.
SHAPES = {
    "Dadd9": [38, 45, 50, 57, 64, 66], "D": [38, 45, 50, 57, 62, 66], "Gmaj7": [43, 50, 50, 57, 59, 66],
    "D/F#": [42, 45, 50, 57, 62, 66], "Em7": [40, 47, 52, 55, 62, 64], "A7sus": [None, 45, 52, 55, 62, 64],
    "A7": [None, 45, 52, 55, 61, 64], "Bm7": [None, 47, 54, 57, 62, 66], "F#m7": [42, 49, 52, 57, 61, 66],
    "D/A": [None, 45, 50, 57, 62, 66], "D6": [38, 45, 50, 57, 59, 66], "Dmaj7/C#": [None, 49, 54, 57, 61, 66],
    "B7/D#": [None, None, 51, 57, 59, 66], "Bm7/A": [None, 45, 54, 59, 62, 66], "Gm6": [43, 50, 52, 58, 62, 67],
    "D9": [38, 45, 54, 60, 64, 66], "A7/G": [43, None, 52, 57, 61, 64],
    "B7": [None, 47, 51, 57, 59, 66], "E9/G#": [44, None, 52, 59, 62, 66],
    "D7/C": [None, 48, 50, 57, 60, 66], "G/B": [None, 47, 50, 55, 62, 67], "Em7/G": [43, 47, 50, 55, 59, 64],
    "B7/F#": [42, 47, 51, 57, 59, 66], "Bbmaj7": [None, 46, 53, 57, 62, 65], "Gadd9": [43, 47, 50, 57, 59, 67],
    "G6": [43, 47, 50, 55, 59, 64], "F#m7/C#": [None, 49, 52, 57, 61, 66],
    "C69": [None, 48, 52, 57, 62, 67],
    "A7/C#": [None, 49, 52, 57, 61, 67], "D7/F#": [42, None, 50, 57, 60, 66], "G": [43, 47, 50, 55, 59, 67],
}


# ============================================================================ the players

def section_at(bar):
    """Which part of the form a bar belongs to (bars count from 1)."""
    return [name for name, first in SECTIONS.items() if bar >= first][-1]


def slots(chords):
    """Go through the chart: (index, start unit, chord, next chord)."""
    for i, chord in enumerate(chords):
        yield i, i * BAR // 2, chord, chords[(i + 1) % len(chords)]


def low_note(pc, lowest=28):
    return lowest + (pc - lowest) % 12


def held(chords, low, high, count, vel, limit=4, under=()):
    """Sustained chords. A note that stays in the next chord is simply held on."""
    notes, open_notes = [], {}
    voiced = voicings(chords, low, high, count, under)
    for i, at, chord, _ in slots(chords):
        for midi in list(open_notes):
            if midi not in voiced[i] or at - open_notes[midi].at >= limit * 6:
                del open_notes[midi]
        for midi in voiced[i]:
            if midi in open_notes:
                open_notes[midi].units += 6
            else:
                open_notes[midi] = Note(at, 6, midi, vel)
                notes.append(open_notes[midi])
    return notes


def low_line(chords, vel, lowest=36):
    """The lowest strings: one long note per bass note."""
    notes = []
    for i, at, chord, _ in slots(chords):
        midi = low_note(chord.bass, lowest)
        if notes and notes[-1].midi == midi and i % 4:
            notes[-1].units += 6
        else:
            notes.append(Note(at, 6, midi, vel))
    return notes


SCALE = {pitch_class(n) for n in "D E F# G A B C#".split()}


def step_towards(now, then, chord, scale=SCALE):
    """A short note that leads the bass to its next note."""
    if abs(then - now) < 3:
        options = [m for m in (now + 7, now - 5) if m % 12 in chord.tones]
        return options[0] if options else now
    way = 1 if then > now else -1
    near = [then - way * d for d in (1, 2) if (then - way * d) % 12 in scale]
    return near[0] if near else now


def bass_line(chords, style, vel=.62, scale=SCALE):
    """style(bar) is 'two' (two notes a bar), 'long' or 'walk'."""
    notes = []
    for i, at, chord, after in slots(chords):
        bar, half = i // 2 + 1, i % 2
        now, then = low_note(chord.bass), low_note(after.bass)
        how = style(bar)
        same = half and chords[i - 1].name == chord.name
        if how == "long" and same:
            lead = step_towards(now, then, chord, scale)
            notes.append(Note(at + 3, 2.7, lead, vel * .8) if lead % 12 in chord.tones else Note(at + 5, .9, lead, vel * .7))
        elif how == "walk":
            fifth = next((m for m in (now + 7, now - 5) if m % 12 in chord.tones and m <= 47), now)
            first = (fifth if same else now)
            notes.append(Note(at, 2.7, first, vel))
            notes.append(Note(at + 3, 2, now if same or first == fifth else fifth, vel * .85))
            if half:
                notes.append(Note(at + 5, .9, step_towards(now, then, chord, scale), vel * .75))
        elif how == "long":
            notes.append(Note(at, 8.5 if not half and after.name == chord.name else 5.6, now, vel))
        else:
            first = now
            if same:
                first = next((m for m in (now - 5, now + 7) if m % 12 in chord.tones and m >= 28), now)
            lead = after.name != chord.name and (half or i % 4 == 0)  # a pickup into the next chord
            notes.append(Note(at, 4.6 if lead else 5.4, first, vel * (.92 if half else 1)))
            if lead:
                notes.append(Note(at + 5, .9, step_towards(first, then, chord, scale), vel * .7))
    return notes


def piano_comp(chords, style, vel=.5, low=52, high=69, under=()):
    """style(bar) is 'rock' (soft rocking), 'roll' (broken chords) or 'stride' (after the beat)."""
    notes = []
    voiced = voicings(chords, low, high, 4, under)
    for i, at, chord, _ in slots(chords):
        v, bar, half = voiced[i], i // 2 + 1, i % 2
        how = style(bar)
        if how == "rock":
            notes += [Note(at, 5.4, m, vel) for m in v[:2]]
            notes += [Note(at + 2, 3.6, m, vel * .8) for m in v[2:]]
            if half and bar % 2 == 0:
                notes.append(Note(at + 5, 1, v[2], vel * .6))
        elif how == "roll":
            for k, m in enumerate(v):
                notes.append(Note(at + k, 5.8 - k, m, vel * (.9 + .05 * k)))
        else:
            notes += [Note(at + 3, 1.7, m, vel * .95) for m in v[1:]]
            if half:
                notes.append(Note(at + 5, .9, v[2], vel * .6))
    return notes


def guitar_picking(chords, style, vel=.6):
    """style(bar) is 'travis' (thumb on the beat, fingers between), 'flow' (triplets) or 'boom'."""
    notes = []
    for i, at, chord, after in slots(chords):
        shape, bar, half = SHAPES[chord.name], i // 2 + 1, i % 2
        bass = [m for m in shape[:3] if m]
        g, b, e = shape[3:]
        low, alt = bass[0], bass[-1]
        if half and i and chords[i - 1].name == chord.name and len(bass) > 1:
            low = bass[1]
        thumb, how = {"thumb": True}, style(bar)
        if how == "travis":
            plan = [(0, low, 1, 5, thumb), (2, b, .75, 4, {}), (3, alt, .8, 3, thumb), (5, g, .65, 2, {})]
            if not half:
                plan.append((0, e, .8, 5, {}))
            elif bar % 2:
                plan.append((4, e, .55, 2, {}))
        elif how == "flow":
            plan = [(0, low, 1, 5.8, thumb), (1, g, .62, 4, {}), (2, b, .68, 4, {}), (3, e, .8, 3, {}),
                    (4, b, .6, 2, {}), (5, g, .55, 1.5, {})]
        else:
            plan = [(0, low, 1, 2.6, thumb)] + [(3 + .06 * k, m, .62, 1.6, {}) for k, m in enumerate((g, b, e))]
            if half:
                plan.append((5, b, .5, 1, {}))
        for u, m, loud, length, o in plan:
            if m % 12 not in after.tones:  # fingers move on
                length = min(length, 6 - u)
            notes.append(Note(at + u, length, m, vel * loud, dict(o)))
    return notes


def every_bar(bars, plan):
    """Percussion: plan(bar) gives (unit, strength) or (unit, strength, length) for each hit."""
    notes = []
    for bar in bars:
        for hit in plan(bar):
            notes.append(Note((bar - 1) * BAR + hit[0], hit[2] if len(hit) > 2 else 1, 60, hit[1]))
    return notes


# One-bar patterns: (unit, strength) or (unit, strength, length)
SWUNG = (0, 2, 3, 5, 6, 8, 9, 11)
RIDE = [(0, .5), (3, .55), (5, .34), (6, .48), (9, .55), (11, .36)]
SWEEPS = [(0, .42, 2.6), (3, .62, 2.4), (6, .42, 2.6), (9, .62, 2.4)]
JINGLE = [(0, .28), (3, .62), (5, .32), (6, .28), (9, .62), (11, .34)]
SHAKE = [(u, .60 if u % 6 == 3 else .42 if u % 3 == 0 else .34, .6 if u % 3 == 0 else .5) for u in SWUNG]


def grace(notes, scale=SCALE):
    """Give the fiddle its village accent: a quick neighbour before some long notes."""
    out = []
    for k, n in enumerate(notes):
        if n.units >= 5 and out and abs(out[-1].end - n.at) < .01 and k % 3 != 1:
            above = next(m for m in range(int(n.midi) + 1, int(n.midi) + 4) if m % 12 in scale)
            out[-1] = replace(out[-1], units=out[-1].units - .3)
            out.append(Note(n.at - .3, .3, above, n.vel * .8))
        out.append(n)
    return out


# ============================================================================= the pieces

@dataclass
class Track:
    """One player. level: loudness of the dry sound in LUFS. The room sends are in dB.
    late/loose: how far behind the beat and how unsteady, in milliseconds."""
    player: str
    notes: list
    level: float = -24
    pan: float = 0.0
    hall: float = -99
    ice: float = -99
    parlour: float = -99
    late: float = 0
    loose: float = 6
    accent: float = .10
    tone: tuple = ()        # ("low"/"high"/"cut"/"peak", hertz, decibels)
    options: dict = field(default_factory=dict)


@dataclass
class Piece:
    name: str
    bars: int
    unit: int = 0                       # samples per unit, for steady pieces
    clock: object = None                # or a function unit -> seconds
    loop: bool = True
    seconds: float = 0                  # length of pieces that do not loop
    chords: list = field(default_factory=list)
    layers: dict = field(default_factory=dict)      # file name -> {track name: Track}
    loudness: dict = field(default_factory=dict)    # file name -> LUFS
    ceiling: float = -3.0
    arc: dict = field(default_factory=dict)         # section -> how strongly it is played

    @property
    def length(self):
        return self.bars * BAR * self.unit if self.loop else band.samples(self.seconds)

    def time(self, unit):
        return unit * self.unit / SR if self.unit else self.clock(unit)


def by_section(**styles):
    """Pick a playing style by the section of the form: A=..., B=..., C=..., Bb for B etc."""
    def choose(bar):
        return styles[section_at(bar)[0]]
    return choose


def valley():
    """Six layers that thaw. 40 bars: A A' B A'' C."""
    chords = chart(CHORDS)
    theme = tune(THEME)
    bars = range(1, 41)
    last_of_eight = lambda bar: bar % 8 == 0

    rng = np.random.default_rng(7)  # ice crystals: now and then a tiny high note of the chord
    glints = []
    for i, at, chord, _ in slots(chords):
        high_notes = [m for m in range(91, 104) if m % 12 in chord.tones and not (chord.sweet and m % 12 == chord.root)]
        for u in rng.choice(6, rng.integers(0, 4), replace=False):
            glints.append(Note(at + int(u), 1, int(rng.choice(high_notes)), float(rng.uniform(.15, .45))))

    frost = {
        "glints": Track("celesta", glints, -41, -.5, ice=0, loose=25, accent=0),
        "celesta": Track("celesta", tune(CELESTA, vel=.55), -28, .18, ice=-5, loose=9, late=4),
        "glass": Track("glass", tune(GLASS, vel=.55), -31, -.25, ice=-4, loose=15),
        "ice pad": Track("ice_pad", held(chords, 59, 76, 3, .5, under=theme), -32, ice=-6, loose=20, accent=0,
                         tone=(("cut", 160, 0),)),
        "low strings": Track("strings", low_line(chords, .55), -31.5, ice=-9, loose=12, accent=0,
                             options={"players": 4, "rise": .5}),
        "inner strings": Track("strings", held(chords, 50, 62, 2, .45, under=theme), -36, ice=-8, loose=12, accent=0,
                               options={"players": 4, "rise": .6}),
    }

    ember = {
        "bass": Track("upright_bass", bass_line(chords, by_section(A="two", B="long", C="walk"), .66),
                      -25.5, 0, hall=-22, late=-2, loose=5),
        "piano": Track("felt_piano", piano_comp(chords, by_section(A="rock", B="roll", C="stride"), .46, under=theme),
                       -27.5, -.15, hall=-11, loose=7, tone=(("peak", 280, -2.5),)),
        "heart": Track("heartbeat", every_bar(bars, lambda b: [(0, .62), (1.9, .42), (6, .56), (7.9, .38)]),
                       -34, 0, hall=-20, loose=4, accent=0),
    }

    def taps(bar):
        s = section_at(bar)
        if last_of_eight(bar):
            return [(3, .5), (6, .3), (7, .36), (8, .42), (9, .55), (10, .45), (11, .5)]
        if s == "B":
            return [(9, .42)] if bar % 2 else [(3, .3), (9, .42), (11, .26)]
        return [(3, .52), (5, .22), (9, .56), (11, .27)] + ([(8, .22)] if bar % 2 == 0 else [])

    def ride(bar):
        if section_at(bar) == "B":
            return [(0, .5), (3, .42), (6, .48), (9, .42)]
        return RIDE

    sweeps = [replace(n, options={"way": 1 if k % 2 else -1}) for k, n in enumerate(
        every_bar(bars, lambda b: SWEEPS))]
    drizzle = {
        "brush sweeps": Track("brush_sweep", sweeps, -33, -.1, parlour=-12, hall=-20, loose=7, accent=0),
        "brush taps": Track("brush_tap", every_bar(bars, taps), -30.5, -.12, parlour=-9, hall=-16, late=3, accent=0),
        "ride": Track("brush_ride", every_bar(bars, ride), -36, .35, parlour=-12, hall=-18, accent=0),
        "hat": Track("hat_foot", every_bar(bars, lambda b: [(3, .5), (9, .5)]), -40, .28, parlour=-10, accent=0),
        "kick": Track("soft_kick", every_bar(bars, lambda b: [(0, .5), (6, .42)] + ([(11, .3)] if b % 2 == 0 else [])),
                      -34, 0, parlour=-14, accent=0),
        "clarinet": Track("clarinet", tune(CLARINET, vel=.60), -25.5, -.26, hall=-9, late=6, loose=8,
                          tone=(("low", 250, -1.5),)),
    }

    vibe_chords = [n for n in held(chords, 62, 79, 3, .42, limit=2, under=theme)
                   if section_at(int(n.at // BAR) + 1) in ("A'", "B", "A''")]
    bloom = {
        "guitar": Track("nylon_guitar", guitar_picking(chords, by_section(A="travis", B="flow", C="boom"), .62),
                        -25, .26, hall=-13, parlour=-12, loose=6, tone=(("low", 180, -3),)),
        "shaker": Track("shaker", every_bar(bars, lambda b: SHAKE), -35.5, -.45, parlour=-9, hall=-22, late=2, loose=4,
                        accent=0),
        "vibraphone": Track("vibraphone", vibe_chords + tune(VIBES, vel=.62), -30, -.38, hall=-9, loose=8),
    }

    def clapping(bar):
        s = section_at(bar)
        if bar in (24, 32):
            return [(6, .45), (8, .5), (9, .6), (11, .7)]
        if s == "B":
            return []
        if bar in (33, 34, 35, 36):
            return [(6, .72), (8, .66)]
        if s == "A":
            return [(9, .5)]
        return [(3, .5), (9, .62)]

    sun = {
        "whistle": Track("whistle", theme, -24, .04, hall=-8, late=5, loose=7),
        "claps": Track("claps", every_bar(bars, clapping), -32.5, 0, parlour=-5, hall=-12, loose=4, accent=0),
        "glockenspiel": Track("glockenspiel", tune(GLOCK, vel=.48), -34, .42, hall=-9, loose=6),
    }

    def oompah(bar):
        s = section_at(bar)
        hits = [(3, .62, 1.5), (9, .62, 1.5)]
        return [] if s == "B" else hits + ([(11, .42, .8)] if bar % 2 == 0 else [])

    squeeze = []
    for i, v in enumerate(voicings(chords, 61, 78, 3, theme)):
        bar, half = i // 2 + 1, i % 2
        if section_at(bar) == "B":
            squeeze += [Note(i * 6, 5.6, m, .38) for m in v]
        else:
            squeeze += [Note((bar - 1) * BAR + u, d, m, vel) for u, vel, d in oompah(bar)
                        if (u >= 6) == bool(half) for m in v]

    def jingle(bar):
        if section_at(bar) == "B":
            return [(9, .5)]
        return JINGLE + [(7, .3), (8, .36), (10, .42)] if last_of_eight(bar) else JINGLE

    tuba = [Note(n.at, 2.3 if n.units < 8 else 4.5, n.midi, .62) for n in
            bass_line(chords, by_section(A="two", B="long", C="two")) if n.at % 6 == 0]
    summer = {
        "fiddle": Track("fiddle", grace(louder(theme, 1.05)), -26, -.22, hall=-10, late=-2, loose=7,
                        tone=(("high", 6000, -2),)),
        "second fiddle": Track("fiddle", tune(FIDDLE_LOW, vel=.58), -30.5, -.5, hall=-10, loose=9, options={"players": 1}),
        "accordion": Track("accordion", squeeze, -31, .5, hall=-13, parlour=-12, loose=5,
                           tone=(("high", 5000, -2), ("low", 250, -3))),
        "accordion runs": Track("accordion", tune(ACCORDION_FILLS, vel=.62), -32, .42, hall=-12, loose=5,
                                tone=(("high", 5000, -2),)),
        "tuba": Track("tuba", tuba, -28.5, .12, hall=-15, parlour=-14, late=-6, loose=5),
        "tambourine": Track("tambourine", every_bar(bars, jingle), -33.5, .55, parlour=-9, hall=-16, loose=4, accent=0),
    }

    return Piece(
        "valley", 40, unit=9587, chords=chords, arc={"A": .92, "A'": 1.0, "B": .95, "A''": 1.06, "C": 1.08},
        layers={"valley_0_frost": frost, "valley_1_ember": ember, "valley_2_drizzle": drizzle,
                "valley_3_bloom": bloom, "valley_4_sun": sun, "valley_5_summer": summer},
        loudness={"valley_0_frost": -23.0, "valley_1_ember": -24.4, "valley_2_drizzle": -26.0,
                  "valley_3_bloom": -25.5, "valley_4_sun": -22.2, "valley_5_summer": -22.0})


TITLE_END = """
G5:2 B5:1 A5:2 G5:1 D6:6 | Bb5:2 D6:1 Bb5:2 G5:1 E5:6 | F#5:3 D5:2 F#5:1 E5:3 B4:2 C#5:1 | D5:9 r:3 """


def broken(chords, low, high, vel, pattern=(0, 1, 2, 3, 2, 1)):
    """A left hand: the chord as a wave of triplets over its bass note."""
    notes = []
    voiced = voicings(chords, low, high, 3)
    for i, at, chord, _ in slots(chords):
        wave = [low_note(chord.bass, 38)] + voiced[i]
        for k, p in enumerate(pattern):
            notes.append(Note(at + k, 6 - k if k else 5.8, wave[p], vel * (1 if not k else .72 + .04 * p)))
    return notes


def title():
    """A music box opens, a piano takes over, and they close the lid together. 20 bars, 80 BPM."""
    chords = chart("|".join([A_CHORDS, A2_CHORDS, "Gadd9 | Gm6 | D/A A7 | D6 A7sus"]))
    box = tune(A, 1, .55, up=12) + tune(TITLE_END, 17, .46, up=12)
    box_low = []
    for i, v in enumerate(voicings(chords, 66, 81, 3)):
        if i < 16:
            late = 3 if i % 2 == 0 else 0
            box_low += [Note(i * 6 + late + k, 3 if not late else 3 - k, m, .30) for k, m in enumerate(v)]
    sparkle = tune("r:12 | r:12 | r:6 B6:3 F#6:3 | r:12 | r:12 | r:6 D7:3 Bb6:3 | r:12 | r:6 F#6:1 A6:1 C7:1 D7:3", 9, .38)
    song = tune(A2, 9, .56) + tune(TITLE_END, 17, .52)
    hands = [n for n in broken(chords, 50, 66, .40) if n.at >= 8 * BAR]
    strings = [n for n in held(chords, 55, 74, 4, .42) if n.at >= 7 * BAR]
    layer = {
        "music box": Track("music_box", box, -26.5, .12, hall=-7, loose=8),
        "box chords": Track("music_box", box_low, -34, -.2, hall=-7, loose=8),
        "box sparkle": Track("music_box", sparkle, -36, .3, hall=-5, loose=8),
        "piano": Track("felt_piano", song, -25.5, .05, hall=-11, loose=9, options={"felt": 0}),
        "left hand": Track("felt_piano", hands, -29.5, -.1, hall=-12, loose=9),
        "strings": Track("strings", strings, -32, 0, hall=-7, loose=15, accent=0, options={"players": 5, "rise": .7}),
        "glass": Track("ice_pad", [n for n in held(chords, 60, 76, 3, .45) if n.at < 9 * BAR], -35, ice=-6, accent=0),
        "low strings": Track("strings", [n for n in low_line(chords, .5) if n.at >= 4 * BAR], -32, hall=-10,
                             accent=0, options={"players": 4, "rise": .5}),
    }
    return Piece("title", 20, unit=11025, chords=chords, layers={"title": layer}, loudness={"title": -20.5})


NIGHT = """
D5:2 F5:1 E5:2 D5:1 A5:6 | G5:2 Bb5:1 A5:2 G5:1 F5:6 | E5:2 G5:1 F5:1 E5:1 D5:1 Bb5:5 G5:1 | A5:2 Bb5:1 A5:1 G5:1 F5:1 E5:6 |
Bb4:2 D5:1 C5:2 Bb4:1 F5:6 | G5:2 Bb5:1 A5:2 G5:1 D6:5 Bb5:1 | A5:3 D5:2 F5:1 E5:3 A4:2 C#5:1 | D5:9 r:3 |
Bb5:9 A5:2 Bb5:1 | C6:2 Bb5:1 G5:9 | A5:9 G5:2 A5:1 | Bb5:2 A5:1 F5:9 |
G5:9 E5:2 G5:1 | A5:2 G5:1 E5:9 | A5:2 F5:1 A5:2 B5:1 D6:3 B5:2 D6:1 | E6:7 C#6:1 Bb5:1 A5:1 G5:1 E5:1 |
D5:2 F5:1 E5:2 D5:1 A5:6 | G5:2 Bb5:1 A5:2 G5:1 F5:6 | E5:2 G5:1 F5:1 E5:1 D5:1 Bb5:5 G5:1 | A5:2 Bb5:1 A5:1 G5:1 F5:1 E5:6 |
Bb4:2 D5:1 C5:2 Bb4:1 F5:6 | G5:2 Bb5:1 A5:2 G5:1 D6:5 Bb5:1 | A5:3 D5:2 F5:1 E5:3 A4:2 C#5:1 | D5:9 r:3 """
NIGHT_CHORDS = """
Dm | Gm7 Dm/F | Em7b5 | A7sus A7 | Bb6 | Gm7 Em7b5 | Dm/A A7 | Dm |
Gm7 | C7 | Fmaj7 | Bb6 | Em7b5 | A7b9 | Dm/F E7/G# | A7sus A7 |
Dm Dm/C | Gm7/Bb Dm/A | Em7b5/G | A7sus A7 | Bb6 | Gm7 Em7b5 | Dm/A A7 | Dm"""
NIGHT_CLARINET = """
r:12 | r:6 D4:3 A3:3 | r:12 | r:6 C#4:3 A3:3 | F3:6 G3:2 Bb3:1 D4:3 | D4:6 G3:2 Bb3:1 D4:3 | A3:6 G3:6 | F3:2 E3:1 D3:6 r:3 |
D4:3 F4:3 D4:3 Bb3:3 | E4:3 G4:3 E4:3 C4:3 | C4:3 E4:3 C4:3 A3:3 | D4:3 F4:3 D4:3 Bb3:3 |
Bb3:3 D4:3 Bb3:3 G3:3 | G3:3 Bb3:3 A3:3 C#4:3 | D4:6 E4:3 G#3:3 | A3:6 G3:6 |
F3:6 D4:3 C4:3 | Bb3:6 A3:6 | G3:6 Bb3:2 D4:1 E4:3 | D4:6 C#4:3 A3:3 | F3:6 G3:2 Bb3:1 D4:3 | D4:6 G3:2 Bb3:1 D4:3 | A3:6 G3:6 | F3:2 E3:1 D3:6 r:3 """


def night():
    """The Long Night: the tune in D minor over a clock. The second layer is danger. 24 bars."""
    chords = chart(NIGHT_CHORDS)
    bars = range(1, 25)
    theme = tune(NIGHT, vel=.6)
    ticks = [Note(b * BAR + u, 1, 86 if u % 6 == 0 else 81, v) for b in range(24)
             for u, v in ((0, .6), (3, .45), (6, .55), (9, .45), (5, .2), (11, .24))]
    walk = []
    for i, v in enumerate(voicings(chords, 50, 64, 3)):
        root = low_note(chords[i].bass, 38)
        walk += [Note(i * 6 + u, units, midi, vel) for u, units, midi, vel in
                 ((0, 2, root, .62), (2, 1, v[1], .40), (3, 2, v[0], .48), (5, 1, v[2], .40))]
    calm = {
        "clock": Track("wood_tick", ticks, -33, .2, hall=-12, loose=1.5, accent=0),
        "music box": Track("celesta", tune(NIGHT, vel=.52, up=12), -26, .12, hall=-8, ice=-14, loose=8),
        "pizzicato": Track("pizzicato", walk, -28, -.1, hall=-11, loose=5),
        "clarinet": Track("clarinet", tune(NIGHT_CLARINET, vel=.50), -28.5, -.35, hall=-8, loose=9),
        "strings": Track("strings", held(chords, 53, 70, 3, .42, under=theme), -32, 0, hall=-8, accent=0, loose=15,
                         options={"players": 5, "rise": .6}),
        "low strings": Track("strings", low_line(chords, .5), -31, 0, hall=-11, accent=0,
                             options={"players": 4, "rise": .4}),
    }

    def drums(bar):
        return [(0, .7), (2, .5), (6, .62), (8, .42), (9, .4), (11, .5)] if bar % 4 else \
               [(0, .7), (2, .5), (3, .45), (5, .5), (6, .6), (7, .55), (8, .6), (9, .66), (10, .72), (11, .8)]

    gallop = []
    for i, chord in enumerate(chords):
        root = low_note(chord.bass, 38)
        fifth = next((m for m in (root + 7, root + 6, root + 8) if m % 12 in chord.tones), root)
        gallop += [Note(i * 6 + u, .8, m, v) for u, m, v in
                   ((0, root, .7), (1, root, .4), (2, root, .5), (3, fifth, .6), (4, root, .4), (5, root, .5))]
    danger = {
        "big drum": Track("low_drum", [replace(n, midi=38) for n in every_bar(bars, drums)], -30, 0, hall=-10,
                          loose=3, accent=0),
        "gallop": Track("pizzicato", gallop, -28.5, -.2, hall=-12, loose=4),
        "trembling strings": Track("strings", held(chords, 62, 79, 3, .60, under=theme), -30.5, 0, hall=-9, accent=0, loose=10,
                                   tone=(("high", 5000, -3),),
                                   options={"players": 5, "rise": .5, "tremble": .75, "kind": "violin"}),
        "fiddle": Track("fiddle", theme, -24.5, -.25, hall=-9, loose=7,
                        tone=(("high", 5000, -3),), options={"players": 2}),
        "shaker": Track("shaker", every_bar(bars, lambda b: [(u, .5 if u % 3 == 0 else .3, .45) for u in range(12)]),
                        -37, .4, parlour=-9, loose=3, accent=0),
    }
    return Piece("night", 24, unit=9587, chords=chords, layers={"night_0": calm, "night_1": danger},
                 loudness={"night_0": -21.0, "night_1": -21.0})


PUZZLE = """
D5:2 F#5:1 E5:2 D5:1 A5:3 r:3 | r:3 A5:1 B5:1 A5:1 F#5:3 r:3 | E5:2 G#5:1 F#5:2 E5:1 B5:3 r:3 | r:3 B5:1 A5:1 F#5:1 D5:3 r:3 |
B4:2 D5:1 C#5:2 B4:1 F#5:3 r:3 | r:3 G#5:1 F#5:1 E5:1 D5:3 B4:3 | G4:2 B4:1 D5:2 E5:1 G5:3 r:3 | r:3 G5:1 F#5:1 E5:1 C#5:3 A4:3 |
D5:2 F#5:1 E5:2 D5:1 A5:3 r:3 | r:3 A5:1 B5:1 C#6:1 A5:3 r:3 | E5:2 G#5:1 B5:2 G#5:1 D6:3 r:3 | r:3 D6:1 Bb5:1 G5:1 E5:3 r:3 |
F#5:2 A5:1 F#5:2 D5:1 D#5:2 F#5:1 A5:3 | G5:2 E5:1 B4:3 C#5:2 E5:1 G5:3 | A5:3 D5:2 F#5:1 E5:3 B4:2 C#5:1 | D5:3 r:9 """
PUZZLE_CHORDS = """D6 | D6 | E7/D | D6 | Bm7 | E9/G# | Em7 | A7 |
D6 | Dmaj7/C# | E7/D | Gm6 | D/F# B7/D# | Em7 A7 | D/A A7 | D6 A7"""
PUZZLE_ECHO = """
r:9 D6:1 F#6:1 A6:1 | r:9 F#6:1 E6:1 D6:1 | r:9 E6:1 G#6:1 B6:1 | r:9 F#6:1 A6:1 D7:1 | r:9 B5:1 D6:1 F#6:1 | r:12 | r:9 G6:1 B6:1 D7:1 | r:12 |
r:9 D6:1 F#6:1 A6:1 | r:9 A6:1 C#7:1 A6:1 | r:9 D7:1 B6:1 G#6:1 | r:9 E6:1 G6:1 Bb6:1 | r:12 | r:12 | r:12 | r:3 A6:1 F#6:1 D6:1 r:6 """
PUZZLE_CLARINET = """
F#4:6 r:6 | D4:6 r:6 | G#4:6 r:6 | A4:3 F#4:3 r:6 | D4:6 r:6 | B4:3 G#4:3 r:6 | D4:6 B4:3 r:3 | C#4:3 E4:3 G4:3 r:3 |
F#4:6 r:6 | F#4:6 C#4:3 r:3 | B4:6 G#4:3 r:3 | Bb4:6 G4:3 r:3 | A4:6 B4:6 | G4:6 A4:3 G4:3 | F#4:6 G4:3 E4:3 | F#4:3 r:9 """


def puzzle():
    """A small head-scratcher for plucked strings, 16 bars at 100 BPM."""
    chords = chart(PUZZLE_CHORDS)
    off_beats = []
    for i, v in enumerate(voicings(chords, 57, 73, 3)):
        off_beats += [Note(i * 6 + 3, 1, m, .40) for m in v]
        if i % 4 == 3:
            off_beats += [Note(i * 6 + 5, 1, v[1], .32)]
    bass = []
    for i, at, chord, after in slots(chords):
        now = low_note(chord.bass, 38)
        bass.append(Note(at, 2.5, now, .62))
        if i % 2:
            bass.append(Note(at + 5, .9, low_note(after.bass, 38) + (12 if low_note(after.bass, 38) < now - 6 else 0), .45))
    ticks = [Note(b * BAR + u, 1, m, v) for b in range(16) for u, m, v in
             ([(3, 88, .4), (9, 88, .45), (11, 84, .3)] if b % 2 else [(3, 88, .4), (8, 84, .3), (9, 88, .45)])]
    layer = {
        "pizzicato tune": Track("pizzicato", tune(PUZZLE, vel=.66), -24.5, .10, hall=-11, loose=5),
        "pizzicato chords": Track("pizzicato", off_beats, -31.5, -.35, hall=-12, loose=5),
        "pizzicato bass": Track("pizzicato", bass, -27.5, .05, hall=-14, loose=5),
        "celesta": Track("celesta", tune(PUZZLE_ECHO, vel=.46), -32, .4, hall=-7, loose=6),
        "clarinet": Track("clarinet", tune(PUZZLE_CLARINET, vel=.46), -30.5, -.25, hall=-9, loose=8),
        "wood": Track("wood_tick", ticks, -38, .3, parlour=-8, hall=-14, loose=3, accent=0),
        "shaker": Track("shaker", every_bar(range(1, 17), lambda b: [(u, .42 if u % 3 == 0 else .3, .5) for u in SWUNG]),
                        -41, -.4, parlour=-9, loose=4, accent=0),
    }
    return Piece("puzzle", 16, unit=8820, chords=chords, layers={"puzzle": layer}, loudness={"puzzle": -21.0})


def speed_map(points):
    """Tempo that changes smoothly. points: (bar, beats per minute). Returns unit -> seconds."""
    grid = np.arange(0, points[-1][0] * BAR + 1, .25)
    bpm = np.interp(grid / BAR + 1, *zip(*points))
    seconds = np.concatenate([[0], np.cumsum(.25 * 60 / (3 * (bpm[:-1] + bpm[1:]) / 2))])
    return lambda unit: float(np.interp(unit, grid, seconds))


def ending():
    """The grand version: one note, then a friend, then everybody; a dance; the tune once
    more, a step higher, with the whole valley; and a last note as small as the first.

    Bars 1 to 17 (one note, A, the dance) are in D. The refrain from bar 18 on is written
    as if it started at bar 1 in D, then moved to its place and up to E."""
    dance, refrain, close, up = 10, 18, 26, 2
    dance_tune = C.rsplit("|", 1)[0] + "| D5:6 r:3 B4:2 D#5:1"
    chords = chart("|".join(["Dadd9", A_CHORDS, C_CHORDS.rsplit("|", 1)[0] + "| D6 B7"]))
    late_chords = chart(A3_CHORDS)
    clock = speed_map([(1, 66), (2, 76), (5, 84), (8, 92), (10, 98), (16.5, 98), (18, 88), (19, 91), (24, 90),
                       (25.5, 80), (26, 82), (27, 76), (28, 60), (29, 50), (31, 50)])
    last, farewell = 8 * BAR, 10 * BAR  # the big chord and the small one, counted from the refrain

    def entering(bar, notes):
        """This player joins at a bar, shyly, and grows until the dance."""
        return [replace(n, vel=n.vel * float(np.interp(n.at / BAR + 1, [1, 6, 9, 10], [.62, .8, 1, 1.05])))
                for n in notes if n.at >= (bar - 1) * BAR]

    def from_dance(text, vel):
        """Borrow the part of the valley's dance, without its last bar."""
        return shift(bars_of(tune(text, vel=vel), 33, 39), dance - 33)

    def from_refrain(text, vel):
        return shift(bars_of(tune(text, vel=vel), 25, 32), -24)

    def big_chord(low, high, count, vel, units=13):
        return [Note(last, units, m, vel) for m in voicings(chart("Dadd9"), low, high, count)[0]]

    theme = tune(A, 2) + tune(dance_tune, dance)
    refrain_theme = tune(A3) + [Note(last, 14, 81, .75)]
    in_dance = lambda calm, lively: lambda bar: calm if bar < dance else lively

    early = {
        "celesta": [Note(3, 9, 81, .55)] + tune("|".join(A.split("|")[:4]), 2, .50, up=12) + from_dance(CELESTA, .5),
        "glass": tune("r:12 |" + "|".join(GLASS.split("|")[:8]), 1, .55),
        "pad": bars_of(held(chords, 57, 75, 4, .5), 2, 9),
        "low strings": bars_of(low_line(chords, .6), 2, 17),
        "strings": bars_of(held(chords, 55, 74, 4, .5, under=theme), 4, 17),
        "piano": entering(4, piano_comp(chords, in_dance("rock", "stride"), .5)),
        "bass": entering(5, bass_line(chords, in_dance("two", "walk"), .66)),
        "clarinet": bars_of(tune("|".join(CLARINET.split("|")[:8]), 2, .62), 5, 9) + from_dance(CLARINET, .62),
        "guitar": entering(6, guitar_picking(chords, in_dance("travis", "boom"), .62)),
        "whistle": bars_of(theme, 6, 17),
        "glockenspiel": from_dance(GLOCK, .5),
        "fiddle": grace(tune(dance_tune, dance, .65)),
        "second fiddle": from_dance(FIDDLE_LOW, .62),
        "accordion": [Note(i * 6 + 3, 1.5, m, .62) for i, v in enumerate(voicings(chords, 61, 78, 3, theme))
                      if i // 2 + 1 >= dance for m in v],
        "tuba": [Note(n.at, 2.3, n.midi, .66) for n in bars_of(bass_line(chords, lambda bar: "two"), dance, 17)
                 if n.at % 6 == 0],
    }
    soft_end = [replace(n, at=last + 13, vel=.34) for n in big_chord(57, 74, 3, .4)]
    late = {
        "celesta": from_refrain(CELESTA, .55) + tune("r:12 | D6:2 F#6:1 E6:2 D6:1 A6:6 | r:3 D7:9", 9, .46),
        "low strings": low_line(late_chords, .7) + [Note(last, 14, 38, .7), Note(last, 14, 45, .6)],
        "strings": held(late_chords, 57, 78, 4, .72, under=refrain_theme) + big_chord(57, 78, 4, .7) + soft_end,
        "piano": piano_comp(late_chords, lambda bar: "roll", .6, 50, 69) + big_chord(50, 69, 4, .5)
        + [Note(farewell, 10, m, .3) for m in (50, 57)],
        "bass": bass_line(late_chords, lambda bar: "two", .72) + [Note(last, 10, 38, .75), Note(farewell, 8, 38, .4)],
        "clarinet": from_refrain(CLARINET, .66) + [Note(last, 13, 66, .6)],
        "guitar": guitar_picking(late_chords, lambda bar: "flow" if bar % 2 else "travis", .66)
        + [Note(last + .12 * k, 12, m, .6, {"thumb": k < 2}) for k, m in enumerate(SHAPES["Dadd9"])],
        "whistle": refrain_theme,
        "glockenspiel": from_refrain(GLOCK, .55) + tune("D6:1 F#6:1 A6:1 D7:1 F#7:8", 9, .5) + [Note(farewell, 9, 98, .3)],
        "fiddle": grace(louder(refrain_theme, 1.1)),
        "second fiddle": from_refrain(FIDDLE_LOW, .62) + [Note(last, 13, 78, .6)],
        "accordion": [Note(i * 6, 5.6, m, .56) for i, v in enumerate(voicings(late_chords, 61, 76, 3, refrain_theme))
                      for m in v]
        + big_chord(62, 78, 4, .58, 12),
        "tuba": [Note(n.at, 4.2, n.midi, .68) for n in bass_line(late_chords, lambda bar: "two") if n.at % 6 == 0]
        + [Note(last, 12, 38, .7)],
    }

    def part(name):
        return early.get(name, []) + shift(transpose(late.get(name, []), up), refrain - 1)

    drums = range(8, close)
    fill = [(3, .55), (5, .25), (6, .34), (7, .42), (8, .5), (9, .6), (10, .62), (11, .7)]
    taps = every_bar(drums, lambda bar: fill if bar in (9, 17, 25) else [(3, .56), (5, .25), (9, .6), (11, .3)])
    kicks = every_bar(range(8, close + 1), lambda bar: [(0, .62), (6, .55)] if bar < close else [(0, .7)])
    jingles = every_bar(range(dance, close + 1), lambda bar: JINGLE if bar < close else [(0, .6)])

    def clapping(bar):
        if bar in (17, 25):
            return [(6, .5), (8, .55), (9, .6), (11, .7)]
        return [(6, .7), (8, .66)] if bar < 14 else [(3, .55), (9, .62)]

    swells = [Note((bar - 1) * BAR - units, units, 60, vel)
              for bar, units, vel in ((dance, 6.6, .42), (refrain, 6.6, .55), (close, 9.6, .70))]
    boom = [Note((bar - 1) * BAR, 3, midi, vel) for bar, midi, vel in ((dance, 38, .5), (refrain, 40, .62), (close, 40, .7))]
    boom += [Note((close - 2) * BAR + 6 + k, 1, 40, .3 + .06 * k) for k in range(6)]
    # the harp sweeps up into the refrain, spreads the big chord and says goodbye
    sweep = [Note((refrain - 1) * BAR - 3 + .3 * k, 3 - .3 * k, m, .4 + .03 * k)
             for k, m in enumerate([59, 63, 66, 69, 71, 75, 78, 81, 83, 87])]
    sweep += [Note((close - 1) * BAR + .22 * k, 12, m, .62 - .015 * k)
              for k, m in enumerate([52, 59, 64, 66, 68, 71, 76, 78, 80, 83, 88])]
    sweep += [Note((close + 1) * BAR + .3 * k, 9, m, .34) for k, m in enumerate([52, 59, 64, 68, 73])]

    layer = {
        "celesta": Track("celesta", part("celesta"), -28.5, .15, hall=-6, ice=-10, loose=8),
        "glass": Track("glass", part("glass"), -34, -.25, ice=-5),
        "pad": Track("ice_pad", part("pad"), -33.5, ice=-6, accent=0),
        "low strings": Track("strings", part("low strings"), -27, hall=-9, accent=0, options={"players": 5, "rise": .25}),
        "strings": Track("strings", part("strings"), -27.5, hall=-7, accent=0, loose=12, options={"players": 6, "rise": .3}),
        "piano": Track("felt_piano", part("piano"), -28.5, -.15, hall=-11, options={"felt": .2}),
        "bass": Track("upright_bass", part("bass"), -26, hall=-18, loose=5),
        "clarinet": Track("clarinet", part("clarinet"), -27.5, -.32, hall=-9, loose=8),
        "guitar": Track("nylon_guitar", part("guitar"), -27.5, .34, hall=-12, parlour=-12, tone=(("low", 180, -3),)),
        "whistle": Track("whistle", part("whistle"), -24.5, .04, hall=-8, loose=7),
        "glockenspiel": Track("glockenspiel", part("glockenspiel"), -34.5, .42, hall=-8),
        "fiddle": Track("fiddle", part("fiddle"), -26, -.22, hall=-9, tone=(("high", 6000, -2),)),
        "second fiddle": Track("fiddle", part("second fiddle"), -30, -.5, hall=-9, options={"players": 1}),
        "accordion": Track("accordion", part("accordion"), -31, .5, hall=-12, parlour=-12,
                           tone=(("high", 5000, -2), ("low", 250, -3))),
        "tuba": Track("tuba", part("tuba"), -28.5, .12, hall=-13, late=-6, loose=5),
        "harp": Track("harp", sweep, -32, -.4, hall=-8, loose=2, accent=0),
        "brush sweeps": Track("brush_sweep", every_bar(range(7, close), lambda bar: SWEEPS), -34.5, parlour=-12, accent=0),
        "brush taps": Track("brush_tap", taps, -29.5, -.1, parlour=-9, hall=-14, accent=0),
        "ride": Track("brush_ride", every_bar(drums, lambda bar: RIDE), -37.5, .35, parlour=-12, accent=0),
        "kick": Track("soft_kick", kicks, -29, parlour=-14, accent=0),
        "shaker": Track("shaker", every_bar(drums, lambda bar: SHAKE), -37, -.45, parlour=-9, accent=0),
        "claps": Track("claps", every_bar(range(dance, close), clapping), -33, parlour=-5, hall=-11, accent=0),
        "tambourine": Track("tambourine", jingles, -34, .55, parlour=-9, hall=-15, accent=0),
        "cymbal": Track("cymbal_swell", swells, -34, hall=-10, accent=0, loose=0),
        "big drum": Track("low_drum", boom, -30, hall=-9, accent=0),
    }
    return Piece("ending", close + 2, clock=clock, loop=False, seconds=clock((close + 2) * BAR) + 3.4,
                 chords=chords + late_chords + chart("Dadd9 | Dadd9 | D6"), layers={"ending": layer},
                 loudness={"ending": -16.0}, ceiling=-1.6)


def stinger_rank():
    """Well done! The hook, played by the band as fast as it can."""
    clock = speed_map([(1, 152), (2, 152), (2.4, 120), (6, 120)])
    hook = tune("D5:2 F#5:1 E5:2 D5:1 A5:3 B5:2 C#6:1 | D6:12", 1, .7)
    under = tune("A4:2 D5:1 B4:2 A4:1 F#5:3 G5:2 E5:1 | F#5:12", 1, .62)
    final = [Note(12 + .1 * k, 11, m, .6) for k, m in enumerate([50, 57, 62, 66, 69, 74])]
    chords = ((0, 2, (62, 66, 69)), (3, 2, (62, 66, 69)), (6, 2, (62, 66, 69)), (9, 1.6, (62, 67, 71)),
              (11, .9, (64, 67, 73)), (12, 8, (62, 66, 69, 74)))
    roots = ((0, 2, 38), (3, 2, 33), (6, 2, 30), (9, 1.6, 31), (11, .9, 33), (12, 7, 38))
    hits = lambda *plan: [Note(u, 1, 60, vel) for u, vel in plan]
    layer = {
        "fiddle": Track("fiddle", hook, -26, -.2, hall=-9),
        "second fiddle": Track("fiddle", under, -29.5, -.5, hall=-9, options={"players": 1}),
        "whistle": Track("whistle", hook, -27.5, .1, hall=-8),
        "accordion": Track("accordion", [Note(at, units, m, .6) for at, units, v in chords for m in v], -28.5, .4, hall=-12,
                           tone=(("high", 4000, -3),)),
        "glockenspiel": Track("glockenspiel", transpose(hook[:8], 12) + tune("D7:1 F#7:1 A6:1 D7:1 F#7:8", 2, .5),
                              -31, .4, hall=-8),
        "guitar": Track("nylon_guitar", final, -30, .3, hall=-12),
        "tuba": Track("tuba", [Note(at, units, m, .7) for at, units, m in roots], -27, .1, hall=-13),
        "bass": Track("upright_bass", [Note(at, units + .5, m, .7) for at, units, m in roots if at != 3], -27, hall=-18),
        "claps": Track("claps", hits((3, .6), (9, .65), (14, .7), (15, .75)), -31.5, parlour=-5, hall=-10, accent=0),
        "tambourine": Track("tambourine", hits((0, .4), (3, .6), (5, .4), (6, .4), (9, .6), (11, .5), (12, .7)), -33, .5,
                            parlour=-9, hall=-14, accent=0),
        "kick": Track("soft_kick", hits((0, .6), (6, .6), (12, .7)), -28, parlour=-14, accent=0),
    }
    return Piece("stinger_rank", 2, clock=clock, loop=False, seconds=4.0, chords=chart("D | D"),
                 layers={"stinger_rank": layer}, loudness={"stinger_rank": -16.5}, ceiling=-1.6)


def stinger_freeze():
    """Oh dear. The hook freezes on its way down."""
    clock = speed_map([(1, 150), (1.5, 120), (2, 66), (4, 60)])
    fall = tune("A6:1 F6:1 E6:1 D6:1 A5:1 F5:1 E5:2 D5:2 Bb4:2 | D4:12", 1, .58)
    layer = {
        "celesta": Track("celesta", fall, -25, .1, ice=-6, loose=4),
        "glass": Track("glass", [Note(1, 14, 81, .5), Note(2, 14, 77, .45), Note(3, 14, 88, .4)], -31, -.2, ice=-4),
        "pad": Track("ice_pad", [Note(0, 12, m, .5) for m in (62, 65, 69, 74)], -31, ice=-6, accent=0),
        "clarinet": Track("clarinet", tune("r:6 F4:2 E4:2 C#4:2 | D4:5 r:7", 1, .55), -27.5, -.3, hall=-9),
        "tuba": Track("tuba", [Note(12, 3.5, 38, .55)], -28.5, .1, hall=-12),
        "pizzicato": Track("pizzicato", [Note(12, 2, 38, .6), Note(12, 2, 50, .5), Note(12, 2, 57, .45)], -26, 0, hall=-10),
        "drum": Track("low_drum", [Note(12, 2, 38, .45)], -31, 0, hall=-10, accent=0),
    }
    return Piece("stinger_freeze", 2, clock=clock, loop=False, seconds=3.0, chords=chart("Dm | Dm"),
                 layers={"stinger_freeze": layer}, loudness={"stinger_freeze": -19.0}, ceiling=-1.6)


PIECES = {f.__name__: f for f in (valley, title, night, puzzle, ending, stinger_rank, stinger_freeze)}


# ========================================================================== performance

BEATS = {0: 1.0, 6: .6, 3: .25, 9: .25}  # how heavy a place in the bar is


def perform(name, track, piece):
    """From written notes to played ones: seconds instead of units, with human timing.

    Every player has a slow drift (nobody is a metronome) plus a little scatter, leans
    on the heavy beats and plays high notes of a tune slightly stronger."""
    rng = np.random.default_rng(zlib.crc32(f"{piece.name}/{name}".encode()))
    notes = sorted(track.notes, key=lambda n: (n.at, n.midi))
    places = sorted({round(n.at, 3) for n in notes})
    drift, offsets = 0.0, {}
    for place in places:
        drift = .85 * drift + rng.normal(0, track.loose * .5)
        offsets[place] = (track.late + drift + rng.normal(0, track.loose * .5)) / 1000
    middle = np.median([n.midi for n in notes])
    played = []
    for n in notes:
        start = piece.time(n.at)
        length = piece.time(n.end) - start
        place = round(n.at % BAR, 3)
        weight = BEATS.get(place, 0.0 if place % 3 == 0 else -.6)
        vel = n.vel * (1 + track.accent * weight) * rng.normal(1, .045)
        if piece.arc:
            vel *= piece.arc[section_at(int(n.at // BAR) + 1)]
        if track.accent:
            vel *= 1 + .005 * float(np.clip(n.midi - middle, -12, 12))
        start += offsets[round(n.at, 3)] + rng.normal(0, .002)
        played.append((start, max(.03, length), n.midi, float(np.clip(vel, .05, 1)), n.options, n))
    return played, rng


def phrases(played, bowed=False):
    """Split a melody into breaths, and decide which notes flow into each other.
    A bow changes direction on every beat, so there only the notes between beats flow."""
    groups = []
    for i, (start, length, midi, vel, _, note) in enumerate(played):
        before = played[i - 1] if i else None
        touching = before is not None and note.at - before[5].end < .05
        joined = touching and before[5].units < 5 and before[2] != midi and not (bowed and note.at % 3 == 0)
        if touching:
            end = start if joined else start - (.012 if bowed else .05 if before[5].units >= 5 else .035)
            s, _, m, v, j = groups[-1][-1]
            groups[-1][-1] = (s, max(.04, end - s), m, v, j)
        else:
            groups.append([])
        groups[-1].append((start, length * (1 if note.units >= 1 else .9), midi, vel, joined))
    return groups


def render(name, track, piece):
    """Play one track into a stereo buffer. In a loop, what rings past the end wraps round."""
    played, rng = perform(name, track, piece)
    total = piece.length
    out = np.zeros((total, 2))

    def lay(x, start):
        sides = [np.sqrt(min(1, 1 - track.pan)), np.sqrt(min(1, 1 + track.pan))]
        x = band.placed(x, track.pan) if x.ndim == 1 else x * sides
        at = int(round(start * SR))
        if not piece.loop:
            if at < 0:
                x, at = x[-at:], 0
            x = x[:max(0, total - at)]
            out[at:at + len(x)] += x
            return
        at %= total
        while len(x):
            part = x[:total - at]
            out[at:at + len(part)] += part
            x, at = x[len(part):], 0

    if track.player in band.LINES:
        for group in phrases(played, bowed=track.player == "fiddle"):
            first = group[0][0]
            phrase = [(s - first, d, m, v, j) for s, d, m, v, j in group]
            lay(band.LINES[track.player](phrase, rng, **track.options), first - band.LEAD)
    else:
        for start, length, midi, vel, options, _ in played:
            lay(band.NOTES[track.player](midi, length, vel, rng, **{**track.options, **options}), start)
    return out.astype(np.float32)


def render_cached(job):
    """Rendering is slow, mixing is not: keep every player's recording until it changes."""
    name, track, piece_name = job
    piece = PIECES[piece_name]()
    track = next(layer[name] for layer in piece.layers.values() if name in layer)
    facts = (piece.length, piece.loop, piece.time(1), piece.time(piece.bars * BAR), track.player, track.notes, track.pan,
             track.late, track.loose, track.accent, sorted(track.options.items()), piece.arc,
             inspect.getsource(band).split("=== the studio")[0],
             inspect.getsource(perform), inspect.getsource(phrases), inspect.getsource(render))
    label, mark = f"{piece_name}-{name.replace(' ', '_')}", hashlib.sha1(pickle.dumps(facts)).hexdigest()[:12]
    path = BUILD / "stems" / f"{label}-{mark}.npy"
    if not path.exists():
        for old in path.parent.glob(f"{label}-*.npy"):
            old.unlink()
        x = render(name, track, piece)
        np.save(path.with_suffix(".part.npy"), x)
        path.with_suffix(".part.npy").rename(path)
    return name, path


# =============================================================================== mixing

def shape_tone(x, tone, loop):
    for kind, freq, gain in tone:
        if kind == "low":
            x = band.around(lambda y: band.shelf(y, freq, gain, high=False), x, loop)
        elif kind == "high":
            x = band.around(lambda y: band.shelf(y, freq, gain), x, loop)
        elif kind == "peak":
            x = band.around(lambda y: band.peak(y, freq, gain), x, loop)
        elif kind == "cut":
            x = band.around(lambda y: band.band(y, freq, None), x, loop)
    return x


def mix_layer(piece, file_name, stems):
    """Balance the players of one layer, put them in their rooms, glue and level them."""
    layer = piece.layers[file_name]
    dry = np.zeros((piece.length, 2))
    sends = {kind: np.zeros_like(dry) for kind in band.ROOMS}
    for name, track in layer.items():
        x = shape_tone(np.load(stems[name]).astype(float), track.tone, piece.loop)
        x *= band.db(track.level - band.loudness(x))
        dry += x
        for kind in sends:
            send = getattr(track, kind)
            if send > -90:
                sends[kind] += band.db(send) * x
    mix = dry
    for kind, x in sends.items():
        if x.any():
            mix = mix + band.reverb(x, kind, piece.loop)
    mix = band.around(lambda y: band.band(y, 30, None), mix, piece.loop)
    target = piece.loudness[file_name]
    mix *= band.db(target - band.loudness(mix))
    mix = band.compress(mix, target + 1, 1.8, piece.loop)
    share = {1: 0, 2: 3, 6: 4}[len(piece.layers)]  # layers that play together leave room for each other
    for _ in range(3):  # limiting changes the loudness a little, so approach the target
        mix *= band.db(target - band.loudness(mix))
        mix = band.limit(mix, piece.ceiling - share, piece.loop)
    if not piece.loop:
        mix = band.soften_end(mix, .25 if piece.seconds > 10 else .12)
    return mix


def export(name, x, quality):
    """Write the WAV master and the Ogg that the game loads."""
    wav = BUILD / f"{name}.wav"
    soundfile.write(wav, x, SR, subtype="PCM_24")
    OUT.mkdir(parents=True, exist_ok=True)
    subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", wav, "-map_metadata", "-1", "-c:a", "libvorbis",
                    "-q:a", str(quality), "-ar", str(SR), "-ac", "2", OUT / f"{name}.ogg"], check=True)


FINER = {"valley_0_frost": .9, "title": .9, "night_0": .4}  # thin, still sounds need a little more care


# Loops are cut 30 ms before the first beat. Ogg is least exact in the very first and last
# moments of a file, so the join should not fall on the attack of a note.
LEAD_IN = 1323  # samples, the same in every loop, so layers stay together


def finish(job):
    piece_name, file_name, stems, quality = job
    piece = PIECES[piece_name]()
    x = mix_layer(piece, file_name, stems)
    if piece.loop:
        x = np.roll(x, LEAD_IN, axis=0)
    export(file_name, x, quality + FINER.get(file_name, 0))
    return file_name, len(x), band.loudness(x), band.true_peak(x)


def main():
    ask = argparse.ArgumentParser(description="Play, mix and export the score")
    ask.add_argument("pieces", nargs="*", default=list(PIECES), help="any of: " + ", ".join(PIECES))
    ask.add_argument("--workers", type=int, default=min(10, os.cpu_count() or 1))
    ask.add_argument("--quality", type=float, default=4.6)
    want = ask.parse_args()
    (BUILD / "stems").mkdir(parents=True, exist_ok=True)
    with ProcessPoolExecutor(want.workers) as pool:
        stems = {}
        jobs = [(name, None, p) for p in want.pieces for layer in PIECES[p]().layers.values() for name in layer]
        for (_, _, p), (name, path) in zip(jobs, pool.map(render_cached, jobs)):
            stems.setdefault(p, {})[name] = path
        jobs = [(p, file_name, stems[p], want.quality) for p in want.pieces for file_name in PIECES[p]().layers]
        for file_name, length, loud, top in pool.map(finish, jobs):
            size = (OUT / f"{file_name}.ogg").stat().st_size
            print(f"{file_name:18} {length:8d} samples {length / SR:7.2f} s  {loud:6.1f} LUFS  "
                  f"peak {top:5.1f} dBFS  {size / 1e6:5.2f} MB")


if __name__ == "__main__":
    main()
