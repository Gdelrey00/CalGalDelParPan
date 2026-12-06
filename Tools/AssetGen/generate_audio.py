"""
CalGalDelParPan - audio generator.

Synthesises every sound effect and the chiptune music loops into Assets/Audio.
No samples are used, so everything here is original and free to ship.

    python Tools/AssetGen/generate_audio.py

Requires: numpy.
"""
import os
import wave
import numpy as np

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "Assets", "Audio")
SR = 22050
rng = np.random.default_rng(7)


def write(sub, name, sig, peak=0.85):
    d = os.path.join(OUT, sub)
    os.makedirs(d, exist_ok=True)
    sig = np.asarray(sig, np.float64)
    m = np.max(np.abs(sig)) or 1.0
    sig = sig / m * peak
    data = (np.clip(sig, -1, 1) * 32767).astype("<i2")
    with wave.open(os.path.join(d, name), "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(data.tobytes())
    print("wrote", sub + "/" + name, f"{len(sig) / SR:.2f}s")


def t(dur):
    return np.arange(int(SR * dur)) / SR


def env(n, a=0.005, d=0.1, s=0.0, r=0.05, sus_time=0.0):
    a_n, d_n, s_n, r_n = int(a * SR), int(d * SR), int(sus_time * SR), int(r * SR)
    e = np.concatenate([
        np.linspace(0, 1, max(a_n, 1)),
        np.linspace(1, s, max(d_n, 1)),
        np.full(s_n, s),
        np.linspace(s, 0, max(r_n, 1)),
    ])
    if len(e) < n:
        e = np.concatenate([e, np.zeros(n - len(e))])
    return e[:n]


def square(freq, tt, duty=0.5):
    ph = np.cumsum(np.broadcast_to(freq, tt.shape) / SR)
    return np.where((ph % 1.0) < duty, 1.0, -1.0)


def tri(freq, tt):
    ph = np.cumsum(np.broadcast_to(freq, tt.shape) / SR)
    return 4 * np.abs((ph % 1.0) - 0.5) - 1


def noise(n):
    return rng.uniform(-1, 1, n)


def lowpass(sig, k):
    # cheap one-pole low-pass, k in (0,1], smaller = darker
    out = np.empty_like(sig)
    acc = 0.0
    for i, v in enumerate(sig):
        acc += k * (v - acc)
        out[i] = acc
    return out


def sweep(f0, f1, dur, curve=1.0):
    x = np.linspace(0, 1, int(SR * dur)) ** curve
    return f0 + (f1 - f0) * x


# ---------------------------------------------------------------- SFX
def sfx():
    d = 0.14
    tt = t(d)
    s = square(sweep(900, 180, d, 0.5), tt, 0.3) * 0.6 + noise(len(tt)) * 0.5
    write("SFX", "shoot.wav", s * env(len(tt), 0.001, 0.13), 0.55)

    d = 0.5
    tt = t(d)
    click1 = noise(len(tt)) * env(len(tt), 0.001, 0.03)
    click2 = np.roll(square(1400, tt, 0.5) * env(len(tt), 0.001, 0.04), int(0.32 * SR))
    write("SFX", "reload.wav", click1 * 0.7 + click2 * 0.6, 0.5)

    d = 0.12
    tt = t(d)
    write("SFX", "empty.wav", square(220, tt, 0.25) * env(len(tt), 0.001, 0.1), 0.35)

    d = 0.12
    tt = t(d)
    s = square(sweep(500, 120, d), tt, 0.5) * 0.5 + noise(len(tt)) * 0.6
    write("SFX", "enemy_hit.wav", s * env(len(tt), 0.001, 0.11), 0.5)

    d = 0.45
    tt = t(d)
    s = square(sweep(420, 60, d, 0.6), tt, 0.5) * 0.6 + lowpass(noise(len(tt)), 0.25) * 1.2
    write("SFX", "enemy_die.wav", s * env(len(tt), 0.001, 0.44), 0.6)

    d = 0.35
    tt = t(d)
    s = square(sweep(300, 90, d), tt, 0.5) * 0.7 + noise(len(tt)) * 0.3
    s *= 1 + 0.5 * np.sin(2 * np.pi * 30 * tt)
    write("SFX", "player_hurt.wav", s * env(len(tt), 0.001, 0.34), 0.6)

    notes = [660, 880, 1320]
    s = np.concatenate([square(f, t(0.06), 0.25) * env(int(0.06 * SR), 0.001, 0.055) for f in notes])
    write("SFX", "pickup.wav", s, 0.45)

    notes = [523, 659, 784, 1046]
    s = np.concatenate([square(f, t(0.05), 0.5) * env(int(0.05 * SR), 0.001, 0.045) for f in notes])
    write("SFX", "powerup.wav", s, 0.45)

    tt = t(0.05)
    write("SFX", "ui_hover.wav", square(1200, tt, 0.25) * env(len(tt), 0.001, 0.045), 0.25)
    tt = t(0.09)
    write("SFX", "ui_click.wav", square(sweep(700, 1400, 0.09), tt, 0.5) * env(len(tt), 0.001, 0.085), 0.4)

    d = 0.28
    tt = t(d)
    s = lowpass(noise(len(tt)), 0.35) + square(sweep(260, 90, d), tt, 0.5) * 0.4
    write("SFX", "fireball.wav", s * env(len(tt), 0.01, 0.27), 0.5)

    d = 0.16
    tt = t(d)
    s = square(sweep(1200, 500, d), tt, 0.25) * 0.6 + tri(sweep(600, 250, d), tt) * 0.5
    write("SFX", "enemy_shot.wav", s * env(len(tt), 0.001, 0.15), 0.4)

    d = 0.9
    tt = t(d)
    s = lowpass(noise(len(tt)), 0.12) * 1.5 + square(sweep(140, 35, d, 0.5), tt, 0.5) * 0.4
    write("SFX", "explosion.wav", s * env(len(tt), 0.002, 0.88), 0.75)

    d = 1.4
    tt = t(d)
    f = 90 + 25 * np.sin(2 * np.pi * 7 * tt) + sweep(40, -30, d)
    s = square(f, tt, 0.4) * 0.6 + lowpass(noise(len(tt)), 0.2) * 0.8
    s *= 1 + 0.6 * np.sin(2 * np.pi * 13 * tt)
    write("SFX", "boss_roar.wav", s * env(len(tt), 0.05, 0.2, 0.7, 0.4, 0.75), 0.7)

    d = 0.5
    tt = t(d)
    s = square(sweep(200, 900, d, 2), tt, 0.5) * env(len(tt), 0.01, 0.1, 0.6, 0.1, 0.3)
    write("SFX", "dash_warn.wav", s, 0.35)

    def jingle(seq, name, dur=0.12, duty=0.5, peak=0.5):
        parts = []
        for f, k in seq:
            n = t(dur * k)
            parts.append((square(f, n, duty) * 0.6 + tri(f / 2, n) * 0.5) * env(len(n), 0.003, dur * k * 0.9, 0.3, 0.02, 0))
        write("SFX", name, np.concatenate(parts), peak)

    jingle([(523, 1), (659, 1), (784, 1), (1046, 3)], "level_clear.wav")
    jingle([(784, 1), (659, 1), (523, 1), (392, 2), (330, 4)], "game_over.wav", 0.16, 0.5)
    jingle([(523, 1), (523, 1), (523, 1), (659, 2), (784, 1), (659, 1), (784, 2), (1046, 6)], "victory.wav", 0.13)
    jingle([(392, 1), (523, 1), (659, 2)], "level_start.wav", 0.1, 0.25, 0.4)
    tt = t(0.03)
    write("SFX", "typewriter.wav", square(1800, tt, 0.25) * env(len(tt), 0.001, 0.028), 0.15)


def companion_sfx():
    """Support companion: heal chime, reinforcement fanfare, downed and revive cues."""
    # heal: soft rising sparkle (triangle + quiet square shimmer)
    notes = [784, 988, 1175, 1568]
    parts = []
    for i, f in enumerate(notes):
        n = t(0.075 if i < 3 else 0.32)
        parts.append((tri(f, n) * 0.8 + square(f * 2, n, 0.125) * 0.15) * env(len(n), 0.004, len(n) / SR * 0.9, 0.0, 0.02))
    write("SFX", "heal.wav", np.concatenate(parts), 0.45)

    # reinforcement: radio click + bright two-chord fanfare
    click = lowpass(noise(int(0.04 * SR)), 0.5) * env(int(0.04 * SR), 0.001, 0.035)
    seq = [(392, 0.09), (523, 0.09), (659, 0.09), (784, 0.16), (659, 0.08), (784, 0.36)]
    parts = [click]
    for f, d in seq:
        n = t(d)
        parts.append((square(f, n, 0.25) * 0.5 + tri(f / 2, n) * 0.5) * env(len(n), 0.003, d * 0.9, 0.35, 0.02))
    write("SFX", "reinforce.wav", np.concatenate(parts), 0.5)

    # companion down: falling tone
    d = 0.55
    tt = t(d)
    s = square(sweep(520, 140, d), tt, 0.5) * 0.5 + tri(sweep(260, 70, d), tt) * 0.5
    write("SFX", "companion_down.wav", s * env(len(tt), 0.003, 0.5), 0.45)

    # revive: rising sweep that resolves on a chord
    d = 0.4
    tt = t(d)
    s = square(sweep(300, 900, d, 0.7), tt, 0.25) * env(len(tt), 0.005, 0.38)
    n = t(0.3)
    chord = (tri(659, n) + tri(784, n) + tri(1046, n)) * 0.4 * env(len(n), 0.002, 0.28)
    write("SFX", "revive.wav", np.concatenate([s, chord]), 0.45)


# ---------------------------------------------------------------- music
NOTE = {n: i for i, n in enumerate(["C", "C#", "D", "D#", "E", "F", "F#", "G", "G#", "A", "A#", "B"])}


def hz(name):
    # e.g. "A4", "C#3"
    pitch, octave = name[:-1], int(name[-1])
    return 440.0 * 2 ** ((NOTE[pitch] + 12 * (octave + 1) - 69) / 12)


def song(name, bpm, chords, lead_pattern, bass_oct=2, duty=0.25, bars_per_chord=1, repeats=4,
         drum="rock", lead_gain=0.32):
    beat = 60.0 / bpm
    step = beat / 2  # eighth notes
    steps_per_bar = 8
    total_steps = len(chords) * bars_per_chord * steps_per_bar * repeats
    n_step = int(step * SR)
    out = np.zeros(total_steps * n_step + SR)

    def place(sig, idx):
        s0 = idx * n_step
        out[s0:s0 + len(sig)] += sig[: max(0, len(out) - s0)]

    for i in range(total_steps):
        bar = i // steps_per_bar
        chord = chords[(bar // bars_per_chord) % len(chords)]
        root = chord[0]
        pos = i % steps_per_bar
        # bass: root / fifth pulse
        bnote = root if pos % 4 != 2 else chord[2]
        bf = hz(bnote + str(bass_oct))
        tt = t(step * 0.95)
        place(tri(bf, tt) * env(len(tt), 0.003, step * 0.8, 0.4, 0.02) * 0.55, i)
        # lead arpeggio pattern (indices into the chord, -1 = rest)
        li = lead_pattern[(i + bar * 3) % len(lead_pattern)]
        if li >= 0:
            nname = chord[li % len(chord)]
            octv = 4 + li // len(chord)
            lf = hz(nname + str(octv))
            vib = 1 + 0.004 * np.sin(2 * np.pi * 6 * tt)
            place(square(lf * vib, tt, duty) * env(len(tt), 0.003, step * 0.6, 0.35, 0.03) * lead_gain, i)
        # pad: soft chord on bar start
        if pos == 0:
            pt = t(step * steps_per_bar * bars_per_chord)
            pad = sum(square(hz(nn + "3"), pt, 0.5) for nn in chord[:3]) / 3
            pad = lowpass(pad, 0.08)
            place(pad * env(len(pt), 0.05, 0.4, 0.5, 0.2, len(pt) / SR - 0.65) * 0.22, i)
        # drums
        dt = t(0.12)
        if drum == "rock":
            if pos in (0, 3, 4):
                kick = np.sin(2 * np.pi * np.cumsum(sweep(140, 40, 0.12)) / SR) * env(len(dt), 0.001, 0.11)
                place(kick * 0.9, i)
            if pos in (2, 6):
                place(noise(len(dt)) * env(len(dt), 0.001, 0.09) * 0.45, i)
            place(noise(int(0.03 * SR)) * env(int(0.03 * SR), 0.001, 0.028) * 0.15, i)
        elif drum == "march":
            if pos % 2 == 0:
                kick = np.sin(2 * np.pi * np.cumsum(sweep(120, 45, 0.12)) / SR) * env(len(dt), 0.001, 0.11)
                place(kick * 0.8, i)
            if pos in (2, 6, 7):
                place(noise(len(dt)) * env(len(dt), 0.001, 0.07) * 0.4, i)
        elif drum == "soft":
            if pos == 0:
                kick = np.sin(2 * np.pi * np.cumsum(sweep(110, 45, 0.12)) / SR) * env(len(dt), 0.001, 0.11)
                place(kick * 0.6, i)
            if pos == 4:
                place(noise(len(dt)) * env(len(dt), 0.001, 0.06) * 0.2, i)
    out = out[: total_steps * n_step]
    write("Music", name, out, 0.7)


def music():
    # chords as (root, third, fifth[, seventh])
    song("music_menu.wav", 96,
         [("A", "C", "E", "G"), ("F", "A", "C", "E"), ("C", "E", "G", "B"), ("G", "B", "D", "F#")],
         [0, -1, 1, 2, -1, 3, 2, 1], duty=0.5, bars_per_chord=2, repeats=2, drum="soft", lead_gain=0.22)
    song("music_school.wav", 132,
         [("C", "E", "G"), ("A", "C", "E"), ("F", "A", "C"), ("G", "B", "D")],
         [0, 1, 2, 3, 2, 1, 4, 2], duty=0.25, bars_per_chord=1, drum="rock")
    song("music_hospital.wav", 118,
         [("D", "F", "A"), ("A#", "D", "F"), ("G", "A#", "D"), ("A", "C#", "E")],
         [0, -1, 2, 1, -1, 3, 2, -1], duty=0.125, bars_per_chord=1, drum="march")
    song("music_police.wav", 144,
         [("E", "G", "B"), ("C", "E", "G"), ("D", "F#", "A"), ("B", "D#", "F#")],
         [0, 2, 1, 3, 0, 4, 2, 5], duty=0.25, bars_per_chord=1, drum="rock")
    song("music_boss.wav", 160,
         [("E", "G", "B"), ("F", "A", "C"), ("E", "G", "B"), ("D#", "F#", "A#")],
         [0, 3, 1, 4, 2, 5, 3, 1], duty=0.5, bars_per_chord=1, drum="rock", lead_gain=0.36)


if __name__ == "__main__":
    import sys
    if "--companion-only" in sys.argv:
        companion_sfx()
    else:
        sfx()
        companion_sfx()
        music()
