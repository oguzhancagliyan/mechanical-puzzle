from pathlib import Path
import re
import subprocess
import sys
import tempfile

root = Path(__file__).resolve().parents[2]
unity = Path("/Applications/Unity/Hub/Editor/6000.3.22f1/Unity.app/Contents/Resources/Scripting")
refs = list((unity / "Managed/UnityEngine").glob("*.dll"))
refs.append(unity / "MonoBleedingEdge/lib/mono/4.8-api/Facades/netstandard.dll")

game_path = Path("InterlockGame.cs").resolve() if Path("InterlockGame.cs").exists() else (root / "Game/Assets/Scripts/InterlockGame.cs")
src = game_path.read_text(encoding="utf-8")

def need(cond, msg):
    if not cond:
        raise SystemExit("FAIL: " + msg)

# Preserve core public surface and Phase 1 Step 1 scope
for token in (
    "public TableData Level",
    "public Motion Puzzle",
    "public StudioView Studio",
    "public bool Won => Freed == Level.pieces.Length;",
    "public bool HintsAvailable => Level.order <= 5;",
    "public void LoadLevel(int index)",
    "public void Restart()",
    "public void Hint()",
    "public void ResetView()",
):
    need(token in src, f"Missing required InterlockGame member: {token}")

# ExitDuration compatibility with DemoPlaytest (0.25..0.38s)
m = re.search(r"ExitDuration\s*=\s*([0-9]*\.?[0-9]+)f?", src)
need(m is not None, "ExitDuration constant must be preserved")
dur = float(m.group(1))
need(0.25 <= dur <= 0.38, f"ExitDuration {dur} outside DemoPlaytest-safe range [0.25, 0.38]")

# Smooth centroid-preserving exit animation
need("PieceCenter(" in src, "Exit animation must use Studio.PieceCenter for centroid-preserving shrink")
need("SetPieceVisual(" in src, "InterlockGame must drive Studio.SetPieceVisual during exit and victory transitions")

# Animated victory transition that saves immediately and cancels cleanly on Restart
need("UpdateWinAnimation(" in src, "InterlockGame must implement UpdateWinAnimation")
need("LerpUnclamped(" in src, "Victory overshoot scaling must use Mathf.LerpUnclamped so EaseOutBack is not clamped")
need("winScale - scale" in src or "winScale-scale" in src,
     "Victory centroid scaling adjustment must use (winScale - scale)")
win_anim_block = src[src.index("void UpdateWinAnimation"):]
need("GetComponent" not in win_anim_block, "UpdateWinAnimation must use Studio.PieceCenter(i) instead of GetComponent")
need("PlayerPrefs.SetInt(\"gecme.done.\"+Level.id,1);" in src or "PlayerPrefs.SetInt(\"gecme.done.\" + Level.id, 1);" in src,
     "Win() must still save completion immediately")

# Compile full script overlay with Mono (normal or QA)
sources = [
    str(Path(p.name).resolve() if Path(p.name).exists() else p)
    for p in sorted((root / "Game/Assets/Scripts").glob("*.cs"))
]

with tempfile.TemporaryDirectory() as tmp:
    dll = str(Path(tmp) / "Game.dll")
    flags = ["-define:INTERLOCK_QA"] if "qa" in sys.argv else []
    subprocess.run([
        "mcs", "-langversion:latest", "-target:library",
        "-out:" + dll, *flags,
        *["-r:" + str(r) for r in refs],
        *sources
    ], check=True)

print("InterlockGame visual feel checks passed")
