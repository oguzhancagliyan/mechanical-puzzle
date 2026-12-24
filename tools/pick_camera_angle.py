#!/usr/bin/env python3
"""Deterministic aesthetic + readability camera angle selector for Gecme Level.json files.

Evaluates oblique 3/4 orthographic views matching StudioView.cs (Quaternion.Euler(pitch, yaw, 0))
to maximize:
  1. Movable piece visibility (every movable piece visible & pickable at start)
  2. First-move piece screen visibility (opening mechanic clearly readable)
  3. All 3 spatial axes (X, Y, Z) strongly projected in 2D (clean slide arrows)
  4. Anchor + silhouette 3D depth separation (never flat 0-degree Tetris projection)
"""
import json
import math
from pathlib import Path
import sys


def euler_quat_basis(pitch_deg, yaw_deg):
    # Matches Unity Quaternion.Euler(pitch, yaw, 0): R_y(yaw) * R_x(pitch)
    px = math.radians(pitch_deg)
    py = math.radians(yaw_deg)
    cx, sx = math.cos(px), math.sin(px)
    cy, sy = math.cos(py), math.sin(py)
    # Columns of R_y(yaw) * R_x(pitch) = (right, up, forward)
    right = (cy, 0.0, -sy)
    up = (sy * sx, cx, cy * sx)
    fwd = (sy * cx, -sx, cy * cx)
    return right, up, fwd


def dot(a, b):
    return a[0] * b[0] + a[1] * b[1] + a[2] * b[2]


def score_view(level, yaw_deg, pitch_deg, first_piece=-1):
    right, up, fwd = euler_quat_basis(pitch_deg, yaw_deg)
    pieces = level["pieces"]
    all_voxels = {}
    for pi, p in enumerate(pieces):
        for c in p["cells"]:
            all_voxels[(c["x"], c["y"], c["z"])] = pi

    # Project each voxel onto a fine orthographic grid (front-most voxel wins z-buffer!)
    zbuf = {}
    for (x, y, z), pi in all_voxels.items():
        # Sample 5 points per voxel face for crisp orthographic visibility approximation
        for dx, dy, dz in ((0, 0, 0), (0.3, 0, 0), (-0.3, 0, 0), (0, 0.3, 0), (0, 0, 0.3)):
            pt = (x + dx, y + dy, z + dz)
            u = dot(pt, right)
            v = dot(pt, up)
            d = dot(pt, fwd)  # smaller d = closer to camera (camera sits at -fwd * 22 looking along +fwd)
            key = (int(round(u * 3.0)), int(round(v * 3.0)))
            if key not in zbuf or d < zbuf[key][0]:
                zbuf[key] = (d, pi)

    vis_counts = [0] * len(pieces)
    for _, pi in zbuf.values():
        vis_counts[pi] += 1

    movable_idxs = [i for i, p in enumerate(pieces) if not p.get("anchor")]
    visible_movables = sum(1 for i in movable_idxs if vis_counts[i] >= 3)
    min_mov_vis = min((vis_counts[i] for i in movable_idxs), default=0)
    first_vis = vis_counts[first_piece] if 0 <= first_piece < len(pieces) else 0

    # Check 2D projection length of X, Y, Z unit axes
    axis_min = min(
        math.hypot(dot(ax, right), dot(ax, up))
        for ax in ((1, 0, 0), (0, 1, 0), (0, 0, 1))
    )

    # Prefer classic studio front-3/4 angles (|yaw| in 34..46, pitch in 20..26) with all movable pieces clearly visible
    score = (
        visible_movables * 120.0
        + min(min_mov_vis, 18) * 6.0
        + min(first_vis, 24) * 3.5
        + axis_min * 40.0
        + len(zbuf) * 0.25
        - abs(abs(yaw_deg) - 40.0) * 0.4
        - abs(pitch_deg - 22.0) * 0.6
    )
    return score, visible_movables, min_mov_vis, first_vis


def choose_best_angle(level, first_piece=-1):
    candidates = []
    for yaw in (-46, -42, -38, -34, 34, 38, 42, 46, -138, 138):
        for pitch in (20, 22, 25):
            sc, vis_m, min_v, f_v = score_view(level, yaw, pitch, first_piece)
            # Small preference for standard front hemisphere (|yaw| <= 60) unless rear is clearly better
            if abs(yaw) > 90:
                sc -= 12.0
            candidates.append((sc, yaw, pitch, vis_m, min_v, f_v))
    candidates.sort(reverse=True)
    best = candidates[0]
    return int(best[1]), int(best[2]), {"visible_movables": best[3], "min_movable_samples": best[4], "first_piece_samples": best[5]}


def main():
    paths = [Path(p) for p in sys.argv[1:]]
    for p in paths:
        d = json.loads(p.read_text(encoding="utf-8"))
        yaw, pitch, info = choose_best_angle(d)
        d["yaw"] = yaw
        d["pitch"] = pitch
        p.write_text(json.dumps(d, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
        print(f"L{d['order']:02d} {d['id']:<15} -> yaw={yaw:>4}, pitch={pitch:>2} ({info})")


if __name__ == "__main__":
    main()
