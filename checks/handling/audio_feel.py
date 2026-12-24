"""Verify Phase 1 Step 2 audio assets, haptics, mute toggle, and compilation."""
from pathlib import Path
import struct
import subprocess
import sys
import tempfile
import wave

root = Path(__file__).resolve().parents[2]
audio_dir = root / "Game/Assets/Resources/Audio"
unity = Path("/Applications/Unity/Hub/Editor/6000.3.22f1/Unity.app/Contents/Resources/Scripting")
refs = list((unity / "Managed/UnityEngine").glob("*.dll"))
refs.append(unity / "MonoBleedingEdge/lib/mono/4.8-api/Facades/netstandard.dll")

def need(cond, msg):
    if not cond:
        raise SystemExit("FAIL: " + msg)

expected_clips = {
    "Contact.wav": (0.02, 0.25),
    "Select.wav": (0.02, 0.15),
    "Slide.wav": (0.10, 0.50),
    "Release.wav": (0.12, 0.45),
    "Win.wav": (0.45, 1.50),
}

for name, (min_d, max_d) in expected_clips.items():
    p = audio_dir / name
    need(p.exists(), f"Missing audio asset: {name}")
    with wave.open(str(p), "rb") as wf:
        ch, sw, sr, n = wf.getnchannels(), wf.getsampwidth(), wf.getframerate(), wf.getnframes()
        need(ch == 1 and sw == 2 and sr >= 22050, f"Unexpected WAV format for {name}")
        dur = n / sr
        need(min_d <= dur <= max_d, f"{name} duration {dur:.3f}s outside [{min_d}, {max_d}]")
        raw = wf.readframes(n)
        samples = struct.unpack(f"<{n}h", raw)
        peak = max(abs(s) for s in samples) / 32767.0
        need(0.15 <= peak <= 0.99, f"{name} peak amplitude {peak:.3f} out of healthy range")

fb = (root / "Game/Assets/Scripts/ContactFeedback.cs").read_text(encoding="utf-8")
for sym in ("AudioListener", "spatialBlend", "Muted", "ToggleMute", "PlaySelect", "UpdateSlide", "PlayRelease", "PlayWin", "GecmeSelectTick", "GecmeReleasePop", "GecmeWinPulse"):
    need(sym in fb, f"ContactFeedback.cs missing {sym}")

mm = (root / "Game/Assets/Plugins/iOS/GecmeContact.mm").read_text(encoding="utf-8")
for sym in ("GecmeContactTick", "GecmeSelectTick", "GecmeReleasePop", "GecmeWinPulse"):
    need(sym in mm, f"GecmeContact.mm missing {sym}")

game = (root / "Game/Assets/Scripts/InterlockGame.cs").read_text(encoding="utf-8")
for call in ("Feedback.PlaySelect()", "Feedback.UpdateSlide(", "Feedback.PlayRelease()", "Feedback.PlayWin()", "ToggleMute()"):
    need(call in game, f"InterlockGame.cs missing {call}")

hud = (root / "Game/Assets/Scripts/TableHud.cs").read_text(encoding="utf-8")
for sym in ("muteButton", "MuteIcon()", "ToggleMute()"):
    need(sym in hud, f"TableHud.cs missing {sym}")

sources = [str(p) for p in sorted((root / "Game/Assets/Scripts").glob("*.cs"))]
with tempfile.TemporaryDirectory() as tmp:
    for flags in ([], ["-define:INTERLOCK_QA"]):
        subprocess.run([
            "mcs", "-langversion:latest", "-target:library",
            "-out:" + tmp + "/Game.dll", *flags,
            *["-r:" + str(r) for r in refs],
            *sources
        ], check=True)

print("Audio assets (5 WAVs), haptics, mute toggle and compilation passed")
