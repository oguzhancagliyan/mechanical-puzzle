"""Generate warm, physically-modeled studio Foley WAV assets for Geçme (100% procedural, zero external packs)."""
from pathlib import Path
import math
import random
import struct
import wave

SR = 44100
OUT = Path(__file__).resolve().parents[1] / "Game/Assets/Resources/Audio"


def write_wav(path: Path, samples: list[float], peak_target: float = 0.80) -> None:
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


def modal_hit(n: int, modes: list[tuple[float, float, float]], noise_amp: float, noise_decay: float, noise_lp: float, seed: int) -> list[float]:
    """Synthesize a physically plausible solid body tap using damped resonant modes + filtered transient."""
    rng = random.Random(seed)
    out = [0.0] * n
    lp = 0.0
    hp_prev = 0.0
    for i in range(n):
        t = i / SR
        atk = 1.0 - math.exp(-t * 1800.0)
        s = 0.0
        for freq, amp, decay in modes:
            s += amp * math.sin(2.0 * math.pi * freq * t) * math.exp(-t * decay)
        raw = rng.uniform(-1.0, 1.0)
        lp += noise_lp * (raw - lp)
        hp = lp - hp_prev * 0.65
        hp_prev = lp
        s += hp * noise_amp * math.exp(-t * noise_decay)
        out[i] = s * atk
    # Clean fade-out tail
    tail = min(n // 5, int(SR * 0.008))
    for k in range(tail):
        out[n - 1 - k] *= k / tail
    return out


def make_select() -> list[float]:
    """Crisp lacquered rosewood/ceramic piece pickup tap (~45 ms)."""
    n = int(SR * 0.045)
    modes = [
        (460.0, 0.34, 92.0),
        (920.0, 0.62, 118.0),
        (1780.0, 0.28, 175.0),
        (2940.0, 0.12, 260.0),
    ]
    return modal_hit(n, modes, noise_amp=0.38, noise_decay=320.0, noise_lp=0.30, seed=101)


def make_settle() -> list[float]:
    """Soft, warm wooden resting click when a piece settles after a partial move (~38 ms)."""
    n = int(SR * 0.038)
    modes = [
        (310.0, 0.50, 105.0),
        (640.0, 0.42, 145.0),
        (1240.0, 0.14, 220.0),
    ]
    return modal_hit(n, modes, noise_amp=0.22, noise_decay=280.0, noise_lp=0.18, seed=109)


def make_contact() -> list[float]:
    """Solid, dry lacquered-wood knock on physical blocker collision (~62 ms)."""
    n = int(SR * 0.062)
    modes = [
        (265.0, 0.65, 68.0),
        (540.0, 0.55, 88.0),
        (1090.0, 0.30, 145.0),
        (2150.0, 0.14, 240.0),
    ]
    return modal_hit(n, modes, noise_amp=0.45, noise_decay=260.0, noise_lp=0.26, seed=205)


def make_anchor_thud() -> list[float]:
    """Heavy, damped stone/timber immovable thud when tapping a fixed frame (~95 ms)."""
    n = int(SR * 0.095)
    modes = [
        (118.0, 0.85, 36.0),
        (195.0, 0.58, 52.0),
        (340.0, 0.24, 95.0),
        (610.0, 0.08, 180.0),
    ]
    return modal_hit(n, modes, noise_amp=0.30, noise_decay=160.0, noise_lp=0.10, seed=277)


def make_ui_tap() -> list[float]:
    """Whisper-soft mechanical switch tick for calm menu navigation (~26 ms)."""
    n = int(SR * 0.026)
    modes = [
        (1180.0, 0.48, 220.0),
        (2360.0, 0.20, 340.0),
    ]
    return modal_hit(n, modes, noise_amp=0.20, noise_decay=420.0, noise_lp=0.35, seed=313)


def make_slide() -> list[float]:
    """Seamless 260 ms velvety machined-wood sliding friction loop (zero buzzy tonal whine)."""
    n = int(SR * 0.26)
    rng = random.Random(202)
    raw = [rng.uniform(-1.0, 1.0) for _ in range(n)]
    # Two-pass circular pink/bandpass filter for warm satin rail friction
    lo = [0.0] * n
    hi = [0.0] * n
    a_lo, a_hi = 0.055, 0.175
    s_lo = s_hi = 0.0
    for _ in range(3):
        for i in range(n):
            s_lo += a_lo * (raw[i] - s_lo)
            s_hi += a_hi * (raw[i] - s_hi)
            lo[i] = s_lo
            hi[i] = s_hi
    out = []
    for i in range(n):
        phase = 2.0 * math.pi * i / n
        # Gentle micro-grain modulation (exact integer cycles for seamless loop)
        mod = 0.90 + 0.10 * math.sin(phase * 2.0)
        out.append((hi[i] - lo[i]) * mod)
    return out


def make_release() -> list[float]:
    """Tactile mechanical unlatch click followed by airy warm wooden harmonic lift (~280 ms)."""
    n = int(SR * 0.28)
    rng = random.Random(303)
    out = [0.0] * n
    lp = 0.0
    for i in range(n):
        t = i / SR
        # Mechanical unlatch click + hollow pop
        pop_f = 220.0 + 160.0 * math.exp(-t * 55.0)
        pop = math.sin(2.0 * math.pi * pop_f * t) * math.exp(-t * 52.0) * 0.50
        lp += 0.26 * (rng.uniform(-1.0, 1.0) - lp)
        latch = lp * math.exp(-t * 210.0) * 0.24
        # Warm marimba two-step fifth (D5 -> A5) with organic overtone decay
        e1 = math.exp(-t * 20.0) * (1.0 - math.exp(-t * 1100.0))
        n1 = (math.sin(2.0 * math.pi * 587.33 * t)
              + 0.22 * math.sin(2.0 * math.pi * 1174.66 * t) * math.exp(-t * 36.0)
              + 0.07 * math.sin(2.0 * math.pi * 1762.0 * t) * math.exp(-t * 60.0)) * e1 * 0.52
        t2 = max(0.0, t - 0.045)
        e2 = (math.exp(-t2 * 14.5) * (1.0 - math.exp(-t2 * 1100.0))) if t >= 0.045 else 0.0
        n2 = (math.sin(2.0 * math.pi * 880.0 * t2)
              + 0.18 * math.sin(2.0 * math.pi * 1760.0 * t2) * math.exp(-t2 * 38.0)) * e2 * 0.62
        out[i] = pop + latch + n1 + n2
    tail = int(SR * 0.02)
    for k in range(tail):
        out[n - 1 - k] *= k / tail
    return out


def make_win() -> list[float]:
    """Calm, resonant wooden kalimba/vibraphone arpeggio with warm room tail (~1.05 s)."""
    n = int(SR * 1.05)
    # Warm major-9th voicing (C5 - E5 - G5 - B5 - D6) — sophisticated, serene museum feel
    notes = [
        (0.000, 523.25, 0.46, 4.6),   # C5
        (0.078, 659.25, 0.48, 4.9),   # E5
        (0.156, 783.99, 0.52, 5.1),   # G5
        (0.240, 987.77, 0.42, 5.4),   # B5
        (0.330, 1174.66, 0.58, 4.2),  # D6
    ]
    out = [0.0] * n
    for start, freq, amp, decay in notes:
        i0 = int(start * SR)
        for i in range(i0, n):
            t = (i - i0) / SR
            atk = 1.0 - math.exp(-t * 950.0)
            env = math.exp(-t * decay)
            # Gentle vibraphone shimmer
            vib = 1.0 + 0.0018 * math.sin(2.0 * math.pi * 4.5 * t)
            body = (
                math.sin(2.0 * math.pi * freq * vib * t)
                + 0.24 * math.sin(2.0 * math.pi * freq * 2.0 * t) * math.exp(-t * 13.0)
                + 0.08 * math.sin(2.0 * math.pi * freq * 3.0 * t) * math.exp(-t * 24.0)
            )
            out[i] += amp * atk * env * body
    # Simple subtle early reflection comb for acoustic studio warmth
    d1, d2 = int(SR * 0.023), int(SR * 0.041)
    wet = list(out)
    for i in range(d2, n):
        wet[i] += 0.14 * out[i - d1] + 0.09 * out[i - d2]
    fade = int(SR * 0.07)
    for k in range(fade):
        wet[n - 1 - k] *= k / fade
    return wet


def main() -> None:
    write_wav(OUT / "Select.wav", make_select(), peak_target=0.68)
    write_wav(OUT / "Settle.wav", make_settle(), peak_target=0.58)
    write_wav(OUT / "Contact.wav", make_contact(), peak_target=0.72)
    write_wav(OUT / "AnchorThud.wav", make_anchor_thud(), peak_target=0.76)
    write_wav(OUT / "UiTap.wav", make_ui_tap(), peak_target=0.52)
    write_wav(OUT / "Slide.wav", make_slide(), peak_target=0.46)
    write_wav(OUT / "Release.wav", make_release(), peak_target=0.78)
    write_wav(OUT / "Win.wav", make_win(), peak_target=0.82)
    print("Generated 8 physically-modeled studio Foley WAV assets in", OUT)


if __name__ == "__main__":
    main()
