"""Generate warm, tactile studio foley WAV assets for Geçme."""
from pathlib import Path
import math
import random
import struct
import wave

SR = 44100
OUT = Path(__file__).resolve().parents[1] / "Game/Assets/Resources/Audio"


def write_wav(path: Path, samples: list[float], peak_target: float = 0.82) -> None:
    peak = max((abs(s) for s in samples), default=1.0)
    gain = peak_target / peak if peak > 1e-6 else 1.0
    frames = bytearray()
    for s in samples:
        v = max(-1.0, min(1.0, s * gain))
        frames += struct.pack("<h", int(round(v * 32767.0)))
    path.parent.mkdir(parents=True, exist_ok=True)
    with wave.open(str(path), "wb") as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(SR)
        wf.writeframes(bytes(frames))


def make_select() -> list[float]:
    """Short matte-ceramic/wood selection tap (~48 ms)."""
    n = int(SR * 0.048)
    rng = random.Random(101)
    out = []
    lp = 0.0
    for i in range(n):
        t = i / SR
        env = math.exp(-t * 95.0) * (1.0 - math.exp(-t * 1400.0))
        body = (
            0.70 * math.sin(2.0 * math.pi * 840.0 * t)
            + 0.35 * math.sin(2.0 * math.pi * 1690.0 * t) * math.exp(-t * 60.0)
            + 0.18 * math.sin(2.0 * math.pi * 340.0 * t)
        )
        noise = rng.uniform(-1.0, 1.0)
        lp += 0.22 * (noise - lp)
        click = lp * math.exp(-t * 280.0) * 0.45
        out.append(env * body + click)
    return out


def make_slide() -> list[float]:
    """Seamless 220 ms matte satin sliding friction loop."""
    n = int(SR * 0.22)
    rng = random.Random(202)
    raw = [rng.uniform(-1.0, 1.0) for _ in range(n)]
    # Circular bandpass via two-pass smoothing so endpoints loop seamlessly.
    low = [0.0] * n
    high = [0.0] * n
    a_lo, a_hi = 0.085, 0.24
    s_lo = s_hi = 0.0
    for _ in range(2):
        for i in range(n):
            s_lo += a_lo * (raw[i] - s_lo)
            s_hi += a_hi * (raw[i] - s_hi)
            low[i] = s_lo
            high[i] = s_hi
    band = [high[i] - low[i] for i in range(n)]
    # Subtle woody resonance ripple (integer cycles across loop for seamlessness)
    out = []
    for i in range(n):
        phase = 2.0 * math.pi * i / n
        mod = 0.88 + 0.12 * math.sin(phase * 3.0)
        tonal = 0.06 * math.sin(phase * 72.0) + 0.03 * math.sin(phase * 115.0)
        out.append(band[i] * mod + tonal)
    return out


def make_release() -> list[float]:
    """Satisfying tactile release pop + warm wooden rise (~230 ms)."""
    n = int(SR * 0.23)
    rng = random.Random(303)
    out = []
    lp = 0.0
    for i in range(n):
        t = i / SR
        # Low-mid mechanical unlatch thump
        thump_f = 240.0 + 140.0 * math.exp(-t * 45.0)
        thump = math.sin(2.0 * math.pi * thump_f * t) * math.exp(-t * 48.0) * 0.55
        # Soft two-tone warm ceramic/marimba lift (D5 -> A5)
        env1 = math.exp(-t * 24.0) * (1.0 - math.exp(-t * 900.0))
        note1 = (
            math.sin(2.0 * math.pi * 587.33 * t)
            + 0.25 * math.sin(2.0 * math.pi * 1174.66 * t) * math.exp(-t * 35.0)
        ) * env1 * 0.55
        t2 = max(0.0, t - 0.042)
        env2 = (math.exp(-t2 * 18.0) * (1.0 - math.exp(-t2 * 900.0))) if t >= 0.042 else 0.0
        note2 = (
            math.sin(2.0 * math.pi * 880.0 * t2)
            + 0.20 * math.sin(2.0 * math.pi * 1760.0 * t2) * math.exp(-t2 * 40.0)
        ) * env2 * 0.65
        lp += 0.28 * (rng.uniform(-1.0, 1.0) - lp)
        air = lp * math.exp(-t * 65.0) * 0.14
        out.append(thump + note1 + note2 + air)
    return out


def make_win() -> list[float]:
    """Warm, understated marimba/kalimba victory chord arpeggio (~850 ms)."""
    n = int(SR * 0.85)
    notes = [
        (0.00, 523.25, 0.52),  # C5
        (0.075, 659.25, 0.55),  # E5
        (0.150, 783.99, 0.58),  # G5
        (0.235, 1046.50, 0.68),  # C6
    ]
    out = [0.0] * n
    for start, freq, amp in notes:
        i0 = int(start * SR)
        for i in range(i0, n):
            t = (i - i0) / SR
            attack = 1.0 - math.exp(-t * 750.0)
            decay = math.exp(-t * 6.2)
            overtone = 0.28 * math.sin(2.0 * math.pi * freq * 2.0 * t) * math.exp(-t * 14.0)
            shimmer = 0.10 * math.sin(2.0 * math.pi * freq * 3.0 * t) * math.exp(-t * 24.0)
            body = math.sin(2.0 * math.pi * freq * t) + overtone + shimmer
            out[i] += amp * attack * decay * body
    # Gentle tail fade to exact zero
    fade = int(SR * 0.05)
    for k in range(fade):
        out[n - 1 - k] *= k / fade
    return out


def main() -> None:
    write_wav(OUT / "Select.wav", make_select(), peak_target=0.72)
    write_wav(OUT / "Slide.wav", make_slide(), peak_target=0.55)
    write_wav(OUT / "Release.wav", make_release(), peak_target=0.80)
    write_wav(OUT / "Win.wav", make_win(), peak_target=0.84)
    print("Generated Select.wav, Slide.wav, Release.wav, Win.wav")


if __name__ == "__main__":
    main()
