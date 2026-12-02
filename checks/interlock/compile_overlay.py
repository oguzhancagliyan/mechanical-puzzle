
from pathlib import Path
import subprocess, tempfile, sys

root = Path(__file__).resolve().parents[2]
unity = Path("/Applications/Unity/Hub/Editor/6000.3.22f1/Unity.app/Contents/Resources/Scripting")
refs = list((unity / "Managed/UnityEngine").glob("*.dll"))
refs.append(unity / "MonoBleedingEdge/lib/mono/4.8-api/Facades/netstandard.dll")

sources = [
    str(Path(p.name).resolve() if Path(p.name).exists() else p)
    for p in (root / "Game/Assets/Scripts").glob("*.cs")
]

with tempfile.TemporaryDirectory() as tmp:
    flags = ["-define:INTERLOCK_QA"] if "qa" in sys.argv else []
    subprocess.run([
        "mcs", "-langversion:latest", "-target:library",
        "-out:" + tmp + "/Game.dll", *flags,
        *["-r:" + str(r) for r in refs],
        *sources
    ], check=True)

print("Compilation passed")
