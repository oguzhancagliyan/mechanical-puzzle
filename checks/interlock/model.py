"""Build meshes in Blender, then verify extents, winding, normals and closed solids."""
import collections
import json
import math
from pathlib import Path
import subprocess
import sys
import tempfile

ROOT = Path(__file__).resolve().parents[2]
level = ROOT / "Game/Assets/Resources/Interlock.json"
with tempfile.TemporaryDirectory() as tmp:
    path = Path(tmp)
    subprocess.run(["blender", "--factory-startup", "-b", "--python-exit-code", "1",
                    "-P", str(Path("make_solids.py").resolve()), "--", str(level), tmp], check=True)
    for i, p in enumerate(json.loads(level.read_text())["pieces"]):
        mesh = json.loads((path / f"Piece{i}.json").read_text())
        flat, normals, ids = (mesh[k] for k in ("positions", "normals", "indices"))
        vertices = [tuple(round(x, 5) for x in flat[j:j+3]) for j in range(0, len(flat), 3)]
        assert len(flat) == len(normals) and all(math.isfinite(x) for x in flat + normals)
        assert 100 < len(ids) // 3 < 12000 and len(ids) % 3 == 0
        for j in range(0, len(normals), 3):
            assert abs(math.sqrt(sum(x*x for x in normals[j:j+3]))-1)<.01
        for axis, key in enumerate("xyz"):
            vals = [c[key] for c in p["cells"]]
            assert abs(min(v[axis] for v in vertices) - (min(vals)-.5)) < .025
            assert abs(max(v[axis] for v in vertices) - (max(vals)+.5)) < .025
        edges = collections.Counter()
        volume = 0.
        for j in range(0, len(ids), 3):
            a,b,c = [vertices[t] for t in ids[j:j+3]]
            assert len(set((a,b,c))) == 3
            for q,r in ((a,b),(b,c),(c,a)): edges[tuple(sorted((q,r)))] += 1
            volume += (a[0]*(b[1]*c[2]-b[2]*c[1])+a[1]*(b[2]*c[0]-b[0]*c[2])+a[2]*(b[0]*c[1]-b[1]*c[0]))/6
        assert set(edges.values()) == {2}, f"Piece{i}: open or nonmanifold edge"
        assert len(p["cells"])*.93 < volume < len(p["cells"])*1.01, f"Piece{i}: signed volume {volume}"
        print(f"Piece{i}: {len(ids)//3} triangles, solid volume {volume:.3f}, closed")
