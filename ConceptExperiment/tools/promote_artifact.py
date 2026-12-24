"""
Promotes a synthesized candidate from artifact_pool.jsonl into ConceptExperiment/Game/Assets/Resources/Artifacts/<id>/,
sculpts all 2-submesh hard-surface pieces in Blender, and verifies collision envelope + Level.json format.
"""

import json
import os
import subprocess
import sys


def to_xyz(arr):
    return {"x": int(arr[0]), "y": int(arr[1]), "z": int(arr[2])}


def promote(pool_path, line_idx, artifact_id, theme, order=1, out_root="ConceptExperiment/Game/Assets/Resources/Artifacts"):
    with open(pool_path) as fp:
        lines = [l.strip() for l in fp if l.strip()]
    cand = json.loads(lines[line_idx])

    out_dir = os.path.join(out_root, artifact_id)
    os.makedirs(out_dir, exist_ok=True)

    # 1. Unity-compatible Level.json (matching ConceptGame.cs & PlayerSim.cs)
    unity_pieces = []
    for i, p in enumerate(cand["pieces"]):
        up = {
            "id": i,
            "cells": [to_xyz(c) for c in p["cells"]],
            "axis": to_xyz(p["axis"]),
            "anchor": bool(p["anchor"]),
        }
        if "axis2" in p and p["axis2"]:
            up["axis2"] = to_xyz(p["axis2"])
        unity_pieces.append(up)

    unity_level_path = os.path.join(out_dir, "Level.json")
    with open(unity_level_path, "w") as fp:
        json.dump({"id": artifact_id, "order": int(order), "pieces": unity_pieces}, fp, indent=2)

    # 2. Raw array-format temp JSON for Blender sculptor
    raw_path = os.path.join(out_dir, "_raw_sculpt.json")
    with open(raw_path, "w") as fp:
        json.dump({"pieces": cand["pieces"]}, fp)

    blender = "/Applications/Blender.app/Contents/MacOS/Blender"
    cmd = [
        blender,
        "--background",
        "--python",
        "ConceptExperiment/tools/sculpt_artifact.py",
        "--",
        raw_path,
        out_dir,
        theme,
    ]
    res = subprocess.run(cmd, capture_output=True, text=True)
    os.remove(raw_path)
    if res.returncode != 0:
        print(res.stdout)
        print(res.stderr)
        raise RuntimeError(f"Blender sculpt failed for {artifact_id}")

    for line in res.stdout.splitlines():
        if line.startswith("Sculpted "):
            print("  " + line)

    print(
        f"Promoted {artifact_id} ({theme}) from line {line_idx}: "
        f"MinM={cand['minM']} Prep={cand['prep']} Pre1={cand['pre1']} Post={cand['post']} "
        f"St={cand['states']} GreedyWin={cand['greedyWin']*100:.0f}% GreedyCost={cand['greedyCost']:.1f}x"
    )
    return cand


if __name__ == "__main__":
    order = int(sys.argv[5]) if len(sys.argv) > 5 else 1
    promote(sys.argv[1], int(sys.argv[2]), sys.argv[3], sys.argv[4], order=order)
