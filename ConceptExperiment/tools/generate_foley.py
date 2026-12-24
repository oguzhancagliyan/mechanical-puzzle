"""
Synthesize 3 physically-distinct Foley audio packs for Geçme — Final Concept Experiment:
  - mech_*  : Watchmaker's Lock (brushed brass & steel horological clicks, detents, metallic glide, harmonic unlock)
  - wood_*  : Karakuri Walnut Secret Box (hollow walnut knocks, silky timber slide, wooden latch release)
  - stone_* : Travertine & Ceramic Seal (honed limestone weight, ceramic click, resonant bronze chime)
Zero external assets, 44.1 kHz 16-bit mono WAVs.
"""

import math
import os
import random
import struct
import wave

SR = 44100


def write_wav(path, samples):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    peak = max((abs(s) for s in samples), default=1.0)
    scale = 0.88 / max(peak, 1e-6)
    with wave.open(path, "w") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        frames = bytearray()
        for s in samples:
            v = int(max(-1.0, min(1.0, s * scale)) * 32767)
            frames.extend(struct.pack("<h", v))
        w.writeframes(bytes(frames))


def modal_hit(dur, modes, noise_amp=0.15, noise_decay=65.0, seed=1):
    rng = random.Random(seed)
    n = int(SR * dur)
    out = [0.0] * n
    lp = 0.0
    for i in range(n):
        t = i / SR
        s = 0.0
        for freq, amp, dec in modes:
            s += amp * math.exp(-t * dec) * math.sin(2.0 * math.pi * freq * t)
        wn = (rng.random() * 2.0 - 1.0)
        lp = lp * 0.72 + wn * 0.28
        s += lp * noise_amp * math.exp(-t * noise_decay)
        # Smooth 1.5ms attack to avoid digital click
        att = min(1.0, t / 0.0015)
        out[i] = s * att
    return out


def slide_loop(dur, center_hz, bw, roughness, seed=1):
    rng = random.Random(seed)
    n = int(SR * dur)
    out = [0.0] * n
    y1 = y2 = 0.0
    w0 = 2.0 * math.pi * center_hz / SR
    r = math.exp(-math.pi * bw / SR)
    a1 = -2.0 * r * math.cos(w0)
    a2 = r * r
    for i in range(n):
        x = (rng.random() * 2.0 - 1.0)
        y = x - a1 * y1 - a2 * y2
        y2, y1 = y1, y
        mod = 1.0 + roughness * math.sin(2.0 * math.pi * (i / SR) * 9.0)
        out[i] = y * mod
    # Crossfade ends for seamless loop
    xf = int(SR * 0.08)
    for i in range(xf):
        a = i / xf
        out[i] = out[i] * a + out[n - xf + i] * (1.0 - a)
    return out[: n - xf]


def build_pack(out_dir):
    # 1. MECHANISM (Horological Brass & Steel)
    write_wav(f"{out_dir}/mech_select.wav", modal_hit(0.10, [(2480, 0.7, 55), (4120, 0.45, 70), (6380, 0.25, 95)], 0.12, 120, 1))
    write_wav(f"{out_dir}/mech_stop.wav", modal_hit(0.14, [(780, 0.85, 42), (1920, 0.65, 58), (3640, 0.35, 78)], 0.25, 90, 2))
    write_wav(f"{out_dir}/mech_fixed.wav", modal_hit(0.15, [(240, 1.0, 32), (510, 0.55, 44), (1180, 0.25, 65)], 0.22, 85, 3))
    write_wav(f"{out_dir}/mech_exit.wav", modal_hit(0.28, [(1140, 0.7, 16), (2280, 0.55, 22), (3420, 0.35, 28), (5120, 0.2, 36)], 0.10, 80, 4))
    # Harmonic horological chord on unlock
    n = int(SR * 1.15)
    win = [0.0] * n
    notes = [(523.25, 0.0), (659.25, 0.06), (783.99, 0.12), (1046.5, 0.20)]
    for freq, delay in notes:
        for i in range(n):
            t = i / SR - delay
            if t < 0:
                continue
            att = min(1.0, t / 0.004)
            win[i] += att * (0.65 * math.exp(-t * 3.8) * math.sin(2 * math.pi * freq * t)
                             + 0.28 * math.exp(-t * 7.2) * math.sin(2 * math.pi * freq * 2.0 * t)
                             + 0.12 * math.exp(-t * 14.0) * math.sin(2 * math.pi * freq * 3.01 * t))
    write_wav(f"{out_dir}/mech_win.wav", win)
    write_wav(f"{out_dir}/mech_slide.wav", slide_loop(1.2, 1650, 520, 0.14, 5))

    # 2. SECRET BOX (Oiled Walnut & Brass Joinery)
    write_wav(f"{out_dir}/wood_select.wav", modal_hit(0.11, [(640, 0.85, 48), (1280, 0.40, 66), (2150, 0.18, 90)], 0.18, 110, 11))
    write_wav(f"{out_dir}/wood_stop.wav", modal_hit(0.14, [(310, 1.0, 34), (690, 0.55, 46), (1440, 0.22, 68)], 0.30, 85, 12))
    write_wav(f"{out_dir}/wood_fixed.wav", modal_hit(0.16, [(165, 1.0, 26), (340, 0.65, 34), (620, 0.25, 50)], 0.28, 70, 13))
    write_wav(f"{out_dir}/wood_exit.wav", modal_hit(0.26, [(440, 0.8, 16), (880, 0.5, 24), (1760, 0.25, 36)], 0.14, 75, 14))
    win_w = [0.0] * n
    for freq, delay in [(392.0, 0.0), (493.88, 0.07), (587.33, 0.14), (783.99, 0.22)]:
        for i in range(n):
            t = i / SR - delay
            if t < 0:
                continue
            att = min(1.0, t / 0.005)
            win_w[i] += att * (0.8 * math.exp(-t * 4.5) * math.sin(2 * math.pi * freq * t)
                               + 0.22 * math.exp(-t * 9.5) * math.sin(2 * math.pi * freq * 2.0 * t))
    write_wav(f"{out_dir}/wood_win.wav", win_w)
    write_wav(f"{out_dir}/wood_slide.wav", slide_loop(1.2, 620, 340, 0.18, 15))

    # 3. ANCIENT SEAL (Honed Travertine & Glazed Ceramic / Bronze)
    write_wav(f"{out_dir}/stone_select.wav", modal_hit(0.12, [(1120, 0.8, 44), (2420, 0.45, 62)], 0.20, 100, 21))
    write_wav(f"{out_dir}/stone_stop.wav", modal_hit(0.16, [(210, 0.95, 28), (540, 0.6, 38), (1380, 0.3, 55)], 0.38, 75, 22))
    write_wav(f"{out_dir}/stone_fixed.wav", modal_hit(0.18, [(135, 1.0, 22), (285, 0.6, 30)], 0.35, 65, 23))
    write_wav(f"{out_dir}/stone_exit.wav", modal_hit(0.32, [(520, 0.75, 12), (1040, 0.45, 18), (1820, 0.25, 26)], 0.18, 65, 24))
    win_s = [0.0] * n
    for freq, delay in [(293.66, 0.0), (440.0, 0.08), (587.33, 0.16), (880.0, 0.24)]:
        for i in range(n):
            t = i / SR - delay
            if t < 0:
                continue
            att = min(1.0, t / 0.006)
            win_s[i] += att * (0.75 * math.exp(-t * 3.0) * math.sin(2 * math.pi * freq * t)
                               + 0.30 * math.exp(-t * 5.2) * math.sin(2 * math.pi * freq * 1.995 * t))
    write_wav(f"{out_dir}/stone_win.wav", win_s)
    write_wav(f"{out_dir}/stone_slide.wav", slide_loop(1.2, 420, 260, 0.22, 25))
    print(f"Generated 18 theme-specific Foley WAVs in {out_dir}")


if __name__ == "__main__":
    build_pack("ConceptExperiment/Game/Assets/Resources/Audio")
