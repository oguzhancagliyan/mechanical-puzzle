from pathlib import Path
import re
import subprocess
import sys
import tempfile

root = Path(__file__).resolve().parents[2]
unity = Path("/Applications/Unity/Hub/Editor/6000.3.22f1/Unity.app/Contents/Resources/Scripting")
refs = list((unity / "Managed/UnityEngine").glob("*.dll"))
refs.append(unity / "MonoBleedingEdge/lib/mono/4.8-api/Facades/netstandard.dll")

def resolve_source(name):
    local = Path(name)
    return local.resolve() if local.exists() else (root / "Game/Assets/Scripts" / name)

art_path = resolve_source("StudioArt.cs")
view_path = resolve_source("StudioView.cs")
art = art_path.read_text(encoding="utf-8")
view = view_path.read_text(encoding="utf-8")

def need(cond, msg):
    if not cond:
        raise SystemExit("FAIL: " + msg)

# StudioArt depth & lighting checks
need("ShadowQuality.Disable" not in art, "StudioArt must not disable shadows")
need("ShadowQuality.All" in art, "StudioArt must enable ShadowQuality.All")
need("LightShadows.Soft" in art, "StudioArt key light must use LightShadows.Soft")
need("shadowStrength" in art, "StudioArt must configure key.shadowStrength")
need("shadowBias" in art and "shadowNormalBias" in art, "StudioArt must configure shadowBias and shadowNormalBias")
need("shadowDistance" in art, "StudioArt must configure QualitySettings.shadowDistance")
need("AmbientMode.Trilight" in art, "StudioArt must use AmbientMode.Trilight for hemisphere depth")
need("ambientSkyColor" in art and "ambientEquatorColor" in art and "ambientGroundColor" in art,
     "StudioArt must set sky, equator, and ground ambient colors")
for hex_code in ("E9674F", "228783", "EBAF3E", "F1EDE5"):
    need(hex_code in art, f"StudioArt must preserve color {hex_code}")

# StudioView shadow & visual polish API checks
need("ShadowCastingMode.On" in view and "receiveShadows" in view,
     "StudioView must enable shadow casting and receiving on piece renderers")
need(re.search(r"public\s+Vector3\s+PieceCenter\s*\(\s*int\s+\w+\s*\)", view),
     "StudioView must expose public Vector3 PieceCenter(int i)")
need(re.search(r"public\s+void\s+SetPieceVisual\s*\(\s*int\s+\w+\s*,\s*float\s+\w+\s*,\s*float\s+\w+(?:\s*,\s*bool\s+\w+\s*=\s*true)?\s*\)", view),
     "StudioView must expose public void SetPieceVisual(int i, float scale, float flash, bool castShadows = true)")
need("UpdateEmission" in view and "ShadowCastingMode.Off" in view,
     "StudioView must update emission flash and toggle shadow casting in SetPieceVisual")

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

print("Studio depth & visual helper checks passed")
