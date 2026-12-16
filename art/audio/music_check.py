"""Checks the score without ears: theory, pictures and measurements.

    art/.venv/bin/python art/audio/music_check.py score      the valley as a lead sheet in text
    art/.venv/bin/python art/audio/music_check.py theory     does the tune fit its chords, does anybody clash
    art/.venv/bin/python art/audio/music_check.py pictures   piano rolls and spectrograms in build/audio/pictures
    art/.venv/bin/python art/audio/music_check.py sound      lengths, loudness, peaks, balance, loop joins, file sizes

`theory` compares every two notes that sound at the same time, in every layer."""

import sys
from collections import Counter

import numpy as np
import soundfile
from PIL import Image, ImageDraw, ImageFont
from scipy import signal

import instruments as band
import music
from music import BAR, BUILD, OUT, PIECES, SR

NAMES = "C C# D D# E F F# G G# A A# B".split()
UNPITCHED = {"heartbeat", "soft_kick", "brush_tap", "brush_sweep", "brush_ride", "hat_foot", "shaker",
             "tambourine", "claps", "wood_tick", "cymbal_swell", "low_drum"}
PICTURES = BUILD / "pictures"
COLOURS = [(120, 200, 255), (255, 150, 90), (130, 230, 150), (255, 210, 90), (255, 120, 170), (190, 150, 255)]


def name_of(midi):
    midi = int(round(midi))
    return f"{NAMES[midi % 12]}{midi // 12 - 1}"


def place_of(at):
    return f"bar {int(at // BAR) + 1}, beat {1 + at % BAR / 3:.2f}"


# ------------------------------------------------------------------------- theory

def chord_at(piece, at):
    return piece.chords[min(len(piece.chords) - 1, int(at // 6))]


def pitched(piece, skip=()):
    """(layer number, part, note) for every note with a pitch."""
    return [(k, name, n) for k, layer in enumerate(piece.layers.values()) for name, t in layer.items()
            if t.player not in UNPITCHED and name not in skip for n in t.notes]


def check_tune(piece, notes):
    """On every beat the tune should sit on a note of the chord or a friendly colour."""
    count, strange = Counter(), []
    for n in notes:
        if n.at % 3:
            continue
        chord = chord_at(piece, n.at)
        pc = int(n.midi) % 12
        kind = "chord tone" if pc in chord.tones or pc == chord.bass else "colour" if pc in chord.colours else "foreign"
        count[kind] += 1
        if kind == "foreign":
            strange.append(f"{name_of(n.midi)} over {chord.name} at {place_of(n.at)} for {n.units:g} units")
    return count, strange


def check_pairs(piece, shortest=1.5):
    """Every two notes sounding together: semitone rubs, flat ninths, and long foreign notes.
    Notes that only pass by (a single unit) are how tunes move, so they are allowed."""
    notes = pitched(piece)
    notes.sort(key=lambda x: x[2].at)
    rubs, foreign, pairs = Counter(), Counter(), 0
    for i, (k, part, n) in enumerate(notes):
        for chord_place in np.arange(np.floor(n.at / 6) * 6, n.end - 1.99, 6):
            chord = chord_at(piece, chord_place)
            inside = min(n.end, chord_place + 6) - max(n.at, chord_place)
            if inside >= 2 and int(n.midi) % 12 not in chord.tones + chord.colours + [chord.bass]:
                where = place_of(max(n.at, chord_place))
                foreign[f"{where}: {part} {name_of(n.midi)} ({inside:g} units) over {chord.name}"] += 1
        for _, part2, m in notes[i + 1:]:
            if m.at >= n.end:
                break
            together = min(n.end, m.end) - m.at
            if together < shortest - 1e-6:
                continue
            pairs += 1
            low, high = sorted((n.midi, m.midi))
            chord = chord_at(piece, m.at)
            step = int(high - low)
            flat_ninth = step % 12 == 1 and not (chord.name.endswith("b9") and low % 12 == chord.root)
            at_home = {int(low) % 12, int(high) % 12} <= set(chord.tones + chord.colours)
            if flat_ninth or (step == 11 and not at_home and together >= 2):
                rubs[f"{place_of(m.at)}: {part} {name_of(n.midi)} and {part2} {name_of(m.midi)}, "
                     f"{together:g} units, over {chord.name}"] += 1
    return pairs, rubs, foreign


def theory():
    tunes = {"valley": music.tune(music.THEME), "night": music.tune(music.NIGHT), "puzzle": music.tune(music.PUZZLE),
             "title": music.tune(music.A, 1) + music.tune(music.A2, 9) + music.tune(music.TITLE_END, 17)}
    for name in ("valley", "title", "night", "puzzle", "ending", "stinger_rank", "stinger_freeze"):
        piece = PIECES[name]()
        if name == "ending":  # the last refrain is written in D and sounds in E: compare in D
            for layer in piece.layers.values():
                for t in layer.values():
                    t.notes = [music.replace(n, midi=n.midi - 2) if n.at >= 17 * BAR - .01 else n for n in t.notes]
        print(f"== {name}")
        if name in tunes:
            count, strange = check_tune(piece, tunes[name])
            print("   tune on the beats:", dict(count), *strange, sep="\n     ")
        pairs, rubs, foreign = check_pairs(piece)
        print(f"   {pairs} pairs of notes sound together; {sum(rubs.values())} rub")
        for text in rubs:
            print("     rub     ", text)
        for text in foreign:
            print("     foreign ", text)


def score():
    piece = PIECES["valley"]()
    parts = {"tune": music.tune(music.THEME), "clarinet": music.tune(music.CLARINET), "celesta": music.tune(music.CELESTA),
             "bass": piece.layers["valley_1_ember"]["bass"].notes}
    for bar in range(40):
        if bar in [first - 1 for first in music.SECTIONS.values()]:
            print(f"\n[{music.section_at(bar + 1)}]")
        a, b = piece.chords[2 * bar], piece.chords[2 * bar + 1]
        print(f"{bar + 1:3} {a.name + ('  ' + b.name if b.name != a.name else ''):17}", end="")
        for part, notes in parts.items():
            cells = ["."] * BAR
            for n in notes:
                if bar * BAR <= n.at < bar * BAR + BAR:
                    cells[int(n.at % BAR)] = name_of(n.midi)
            print(f" {part[:4]}: " + " ".join(f"{c:3}" for c in cells), end="")
        print()


# ----------------------------------------------------------------------- pictures

def font(size=12):
    return ImageFont.load_default(size)


def piano_roll(piece, width=2200):
    notes = pitched(piece)
    if not notes:
        return
    low, high = int(min(n.midi for *_, n in notes)) - 1, int(max(n.midi for *_, n in notes)) + 2
    tall, units = 9, piece.bars * BAR
    image = Image.new("RGB", (width, (high - low) * tall + 40), (18, 20, 28))
    draw = ImageDraw.Draw(image)
    x = lambda u: 40 + u / units * (width - 50)
    y = lambda m: (high - m) * tall + 20
    for m in range(low, high):
        if m % 12 in (1, 3, 6, 8, 10):
            draw.rectangle([40, y(m), width, y(m) + tall], fill=(26, 28, 38))
        if m % 12 == 0:
            draw.text((4, y(m) - 2), name_of(m), fill=(150, 150, 160), font=font(10))
    for bar in range(piece.bars + 1):
        draw.line([x(bar * BAR), 18, x(bar * BAR), image.height - 18], fill=(70, 72, 90) if bar % 8 else (170, 170, 190))
        draw.text((x(bar * BAR) + 2, 3), str(bar + 1), fill=(170, 170, 180), font=font(10))
    for i, chord in enumerate(piece.chords[:piece.bars * 2]):
        if not i % 2 or chord.name != piece.chords[i - 1].name:
            draw.text((x(i * 6) + 2, image.height - 16), chord.name, fill=(200, 200, 120), font=font(9))
    for k, _, n in notes:
        shade = .45 + .55 * n.vel
        box = [x(n.at), y(n.midi) + 1, max(x(n.at) + 1, x(n.end) - 1.5), y(n.midi) + tall - 1]
        draw.rectangle(box, fill=tuple(int(c * shade) for c in COLOURS[k % 6]))
    image.save(PICTURES / f"roll_{piece.name}.png")


def spectrogram(x, width=1500, height=360, low=30, high=18000):
    x = x.mean(1)
    f, _, s = signal.stft(x, SR, nperseg=4096, noverlap=4096 - max(256, len(x) // width // 2))
    s = 20 * np.log10(np.abs(s) + 1e-7)
    rows = np.exp(np.linspace(np.log(high), np.log(low), height))
    at = np.linspace(0, s.shape[1] - 1, width).astype(int)
    grid = s[np.clip(np.searchsorted(f, rows), 0, len(f) - 1)][:, at]
    v = np.clip((grid - grid.max() + 80) / 80, 0, 1)
    red, green, blue = np.clip(v * 2.2 - .7, 0, 1), np.clip(v * 1.7 - .55, 0, 1) ** 1.2, np.clip(np.sin(v * 2.6) * .9, 0, 1)
    rgb = np.stack([red, green, blue], axis=2)
    image = Image.fromarray((rgb * 255).astype(np.uint8))
    draw = ImageDraw.Draw(image)
    for hertz in (100, 300, 1000, 3000, 10000):
        h = int(np.searchsorted(-rows, -hertz))
        draw.line([0, h, 8, h], fill=(255, 255, 255))
        draw.text((10, h - 6), f"{hertz}", fill=(230, 230, 230), font=font(10))
    return image


def pictures():
    PICTURES.mkdir(parents=True, exist_ok=True)
    for name, make in PIECES.items():
        piece = make()
        piano_roll(piece)
        sounds = [(k, load(k)) for k in piece.layers]
        if len(sounds) > 1:
            sounds.append(("all together", sum(x for _, x in sounds)))
        sheet = Image.new("RGB", (1500, 380 * len(sounds)))
        for i, (label, x) in enumerate(sounds):
            sheet.paste(spectrogram(x), (0, 380 * i + 18))
            title = f"{label}  {len(x) / SR:.2f} s"
            ImageDraw.Draw(sheet).text((6, 380 * i + 2), title, fill=(255, 255, 255), font=font(13))
        sheet.save(PICTURES / f"spectrum_{name}.png")
    print("pictures in", PICTURES)


# -------------------------------------------------------------------------- sound

def load(name):
    """Read the finished Ogg, not the master: that is what the player hears."""
    return soundfile.read(OUT / f"{name}.ogg", always_2d=True)[0]


def octaves(x):
    """Level of each octave from 31 Hz to 16 kHz relative to the whole, in dB."""
    f, p = signal.welch(x.mean(1), SR, nperseg=16384)
    edges = [22 * 2 ** k for k in range(11)]
    return [10 * np.log10(p[(f >= a) & (f < b)].sum() / p.sum() + 1e-9) for a, b in zip(edges[:-1], edges[1:])]


def seam(x, piece):
    """How well a loop joins. First the kink at the join (second difference of the samples)
    compared with the sharpest kinks at the other bar lines, where notes start just as they do
    here: a click would be far above 1. Then the change of level across the join, next to the
    usual range of changes at the other bar lines."""
    near, bar = SR // 5, len(x) // piece.bars
    piece_of = lambda a, b: np.take(x, range(a, b), axis=0, mode="wrap")
    kink = lambda at, wide: np.abs(np.diff(piece_of(at - wide, at + wide), 2, axis=0)).max()
    usual = np.median([kink(b * bar, SR // 20) for b in range(1, piece.bars)])
    level = lambda y: 10 * np.log10(np.mean(y ** 2) + 1e-12)
    change = [level(piece_of(b * bar, b * bar + near)) - level(piece_of(b * bar - near, b * bar)) for b in range(piece.bars)]
    return kink(0, 3) / usual, change[0], min(change[1:]), max(change[1:])


def stereo(x):
    """Which side is louder, and how alike the sides are (1 = mono, 0 = unrelated)."""
    left, right = x[:, 0], x[:, 1]
    return 10 * np.log10((right ** 2).mean() / (left ** 2).mean()), np.corrcoef(left, right)[0, 1]


def describe(label, x):
    print(f"{label:22}{band.loudness(x):7.1f} LUFS {band.true_peak(x):6.1f} dBFS |" + "".join(f"{v:6.1f}" for v in octaves(x)))


def shape_of(x, piece):
    """Loudness bar by bar, to see a piece grow and rest."""
    edges = [int(piece.time(b * BAR) * SR) for b in range(piece.bars + 1)]
    return " ".join(f"{band.loudness(x[a:b]):.0f}" for a, b in zip(edges[:-1], edges[1:]) if b <= len(x))


def sound():
    tone = .1 * np.sin(2 * np.pi * 997 * np.arange(5 * SR) / SR)  # by definition this measures -20 LUFS
    assert abs(band.loudness(np.stack([tone, tone], axis=1)) + 20) < .1, "the loudness meter is off"
    heads = "31 63 125 250 500 1k 2k 4k 8k 16k".split()
    print(" " * 22 + "  loudness        peak |" + "".join(f"{h:>6}" for h in heads))
    total = 0
    for name, make in PIECES.items():
        piece, mix = make(), 0
        lengths = set()
        for k, layer in enumerate(piece.layers):
            x = load(layer)
            lengths.add(len(x))
            describe(layer, x)
            if len(piece.layers) > 1:
                mix = mix + x
                if k:
                    describe(f"  layers 0 to {k}", mix)
            size = (OUT / f"{layer}.ogg").stat().st_size
            total += size
            extra = ""
            if piece.loop:
                kink, change, least, most = seam(x, piece)
                extra = f", join: kink {kink:.2f}, level {change:+.1f} dB (other bars {least:+.1f} to {most:+.1f})"
            side, alike = stereo(x)
            print(f"{'':22}{len(x)} samples = {len(x) / SR:.3f} s, {size / 1e6:.2f} MB, "
                  f"balance {side:+.1f} dB, likeness {alike:.2f}{extra}")
        print(f"{'':22}bar by bar: {shape_of(mix if len(piece.layers) > 1 else x, piece)}")
        assert lengths == {piece.length}, (name, lengths, piece.length)
    print(f"all files together {total / 1e6:.2f} MB")


if __name__ == "__main__":
    for what in sys.argv[1:] or ["theory", "pictures", "sound"]:
        {"score": score, "theory": theory, "pictures": pictures, "sound": sound}[what]()
