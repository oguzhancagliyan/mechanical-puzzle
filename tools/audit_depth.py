#!/usr/bin/env python3
"""Deterministic Mechanical Depth Audit Tool for Gecme levels.

Compiles and runs tools/DepthAudit.cs against the ACTUAL production C# engine
(Motion.cs, HintCoordinates.cs, HintSolver.cs), then adds geometric (24-rotation
voxel Jaccard) and mechanical pattern similarity metrics across all levels.

Usage:
    python3 tools/audit_depth.py [--json out.json] [--dir Game/Assets/Resources/Demo]
"""
import argparse
from collections import defaultdict
import json
from pathlib import Path
import subprocess
import sys
import tempfile

ROOT = Path(__file__).resolve().parents[1]
SCRIPTS = ROOT / "Game/Assets/Scripts"


def all_rotations():
    mats = []
    basis = [(1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1)]
    for x in basis:
        for y in basis:
            if sum(a * b for a, b in zip(x, y)) != 0:
                continue
            z = (
                x[1] * y[2] - x[2] * y[1],
                x[2] * y[0] - x[0] * y[2],
                x[0] * y[1] - x[1] * y[0],
            )
            mats.append((x, y, z))
    return mats


ROTATIONS = all_rotations()


def normalize_voxels(cells):
    mn = tuple(min(c[k] for c in cells) for k in range(3))
    return frozenset((c[0] - mn[0], c[1] - mn[1], c[2] - mn[2]) for c in cells)


def canonical_rotations(cells):
    forms = []
    for rx, ry, rz in ROTATIONS:
        rot = [
            (
                c[0] * rx[0] + c[1] * rx[1] + c[2] * rx[2],
                c[0] * ry[0] + c[1] * ry[1] + c[2] * ry[2],
                c[0] * rz[0] + c[1] * rz[1] + c[2] * rz[2],
            )
            for c in cells
        ]
        forms.append(normalize_voxels(rot))
    return forms


def rot_jaccard(forms_a, base_b):
    best = 0.0
    for fa in forms_a:
        inter = len(fa & base_b)
        union = len(fa | base_b)
        if union > 0:
            j = inter / union
            if j > best:
                best = j
    return best


def audit_levels(level_paths):
    levels = []
    for p in level_paths:
        d = json.loads(Path(p).read_text(encoding="utf-8"))
        d["_path"] = str(p)
        levels.append(d)
    levels.sort(key=lambda d: (d.get("order", 999), d["id"]))

    lines = []
    for lv in levels:
        parts = []
        for pc in lv["pieces"]:
            ax = f"{pc['axis']['x']},{pc['axis']['y']},{pc['axis']['z']}"
            cs = ";".join(f"{c['x']},{c['y']},{c['z']}" for c in pc["cells"])
            anc = "1" if pc.get("anchor") else "0"
            ax2 = f"{pc['axis2']['x']},{pc['axis2']['y']},{pc['axis2']['z']}" if pc.get("axis2") else ""
            name = pc.get("name", "Piece").replace("|", "").replace("#", "")
            parts.append(f"{ax}|{cs}|{anc}|{ax2}|{name}")
        lines.append(f"{lv['id']}::{lv['order']}::" + "#".join(parts))

    with tempfile.TemporaryDirectory() as tmp:
        payload = Path(tmp) / "levels.txt"
        payload.write_text("\n".join(lines), encoding="utf-8")
        exe = Path(tmp) / "DepthAudit.exe"
        subprocess.run(
            [
                "mcs",
                "-langversion:latest",
                "-out:" + str(exe),
                str(SCRIPTS / "Motion.cs"),
                str(SCRIPTS / "HintCoordinates.cs"),
                str(SCRIPTS / "HintSolver.cs"),
                str(ROOT / "tools/DepthAudit.cs"),
            ],
            check=True,
        )
        raw_out = subprocess.check_output(["mono", str(exe), str(payload)], text=True)

    results = [json.loads(line) for line in raw_out.splitlines() if line.strip()]
    by_id = {r["id"]: r for r in results}

    # Add metadata, voxel bounding/fill, geometric similarity, and mechanical pattern similarity
    rot_cache = {}
    base_cache = {}
    for lv in levels:
        all_cells = [(c["x"], c["y"], c["z"]) for pc in lv["pieces"] for c in pc["cells"]]
        xs = [c[0] for c in all_cells]
        ys = [c[1] for c in all_cells]
        zs = [c[2] for c in all_cells]
        dx = max(xs) - min(xs) + 1
        dy = max(ys) - min(ys) + 1
        dz = max(zs) - min(zs) + 1
        vol = dx * dy * dz
        fill = len(all_cells) / vol if vol > 0 else 0.0
        r = by_id[lv["id"]]
        r["title"] = lv.get("title", "")
        r["collection"] = lv.get("collection", "")
        r["voxels"] = len(all_cells)
        r["bounds"] = f"{dx}x{dy}x{dz}"
        r["fill_ratio"] = round(fill, 3)
        rot_cache[lv["id"]] = canonical_rotations(all_cells)
        base_cache[lv["id"]] = normalize_voxels(all_cells)

    pattern_groups = defaultdict(list)
    for r in results:
        pattern_groups[r["pattern"]].append(f"L{r['order']:02d}")

    for i, r in enumerate(results):
        best_j = 0.0
        best_other = ""
        for j, o in enumerate(results):
            if i == j:
                continue
            jac = rot_jaccard(rot_cache[r["id"]], base_cache[o["id"]])
            if jac > best_j:
                best_j = jac
                best_other = f"L{o['order']:02d}({o['id']})"
        r["max_rot_jaccard"] = round(best_j, 3)
        r["nearest_geom"] = best_other
        peers = [x for x in pattern_groups[r["pattern"]] if x != f"L{r['order']:02d}"]
        r["same_pattern_count"] = len(peers)
        r["same_pattern_peers"] = peers

    return results


def format_table(results):
    hdr = (
        f"{'Ord':>3} {'ID':<15} {'Pack':<7} {'Mov':>3} {'Anc':>3} {'2Ax':>3} "
        f"{'StEx':>4} {'Pre1':>4} {'MinM':>4} {'Prep':>4} {'Rev':>3} {'AxSw':>4} "
        f"{'Rvis':>4} {'Post':>4} {'Free':>4} {'OptSt':>6} {'T2':>2} {'T3':>2} {'Dead':>4} {'Pattern':<22} {'Jac':>5}"
    )
    rows = [hdr, "-" * len(hdr)]
    for r in results:
        t2 = "Y" if (r.get("tier2_exact_mandatory") and r["solvable"] and r["hint_solver_ok"]) else "N"
        t3 = "Y" if r.get("tier3_exact_dead_ends") else "N"
        dead = str(r["dead_ends"]) if r.get("tier3_exact_dead_ends") else "cap"
        rows.append(
            f"{r['order']:>3} {r['id']:<15} {r['collection']:<7} {r['movable']:>3} {r['anchors']:>3} {r['dual_axis']:>3} "
            f"{r['start_exits']:>4} {r['min_prep_before_first_exit']:>4} {r['min_total_moves']:>4} {r['min_prep_moves']:>4} "
            f"{r['mandatory_reversals']:>3} {r['mandatory_axis_switches']:>4} {r['mandatory_revisits']:>4} "
            f"{r['post_first_exit_min_prep_all']:>4} {r['max_free_extraction_chain']:>4} "
            f"{r.get('optimal_states', r['reachable_states']):>6} {t2:>2} {t3:>2} {dead:>4} {r['pattern']:<22} {r['max_rot_jaccard']:>5.3f}"
        )
    return "\n".join(rows)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--dir", default=str(ROOT / "Game/Assets/Resources/Demo"))
    ap.add_argument("--json", default="")
    args = ap.parse_args()
    paths = sorted(Path(args.dir).glob("*/Level.json"))
    results = audit_levels(paths)
    print(format_table(results))
    if args.json:
        Path(args.json).write_text(json.dumps(results, indent=2, ensure_ascii=False), encoding="utf-8")
        print(f"\nSaved audit JSON to {args.json}")


if __name__ == "__main__":
    main()
