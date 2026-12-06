"""Verify level catalog uniqueness, architectural openness, piece balance, and topology."""
import itertools
import json
from collections import deque
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2] / "Game/Assets/Resources/Demo"
DIRS6 = ((1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1))


def build_rotations_24():
    rots = []
    for perm in itertools.permutations((0, 1, 2)):
        for signs in itertools.product((-1, 1), repeat=3):
            m = [[0, 0, 0], [0, 0, 0], [0, 0, 0]]
            for r in range(3):
                m[r][perm[r]] = signs[r]
            det = (
                m[0][0] * (m[1][1] * m[2][2] - m[1][2] * m[2][1])
                - m[0][1] * (m[1][0] * m[2][2] - m[1][2] * m[2][0])
                + m[0][2] * (m[1][0] * m[2][1] - m[1][1] * m[2][0])
            )
            if det == 1:
                rots.append(m)
    return rots


ROTATIONS_24 = build_rotations_24()


def normalize(cells):
    cells = list(cells)
    mx = min(c[0] for c in cells)
    my = min(c[1] for c in cells)
    mz = min(c[2] for c in cells)
    return frozenset((c[0] - mx, c[1] - my, c[2] - mz) for c in cells)


def max_rot_jaccard(cells_a, cells_b):
    na = normalize(cells_a)
    best = 0.0
    for m in ROTATIONS_24:
        nb = normalize(
            (
                m[0][0] * x + m[0][1] * y + m[0][2] * z,
                m[1][0] * x + m[1][1] * y + m[1][2] * z,
                m[2][0] * x + m[2][1] * y + m[2][2] * z,
            )
            for x, y, z in cells_b
        )
        inter = len(na & nb)
        jac = inter / len(na | nb)
        if jac > best:
            best = jac
    return best


def is_6_connected(cells):
    if not cells:
        return False
    start = next(iter(cells))
    seen = {start}
    q = deque([start])
    while q:
        x, y, z = q.popleft()
        for dx, dy, dz in DIRS6:
            nb = (x + dx, y + dy, z + dz)
            if nb in cells and nb not in seen:
                seen.add(nb)
                q.append(nb)
    return len(seen) == len(cells)


def is_manifold_voxel_piece(cells):
    if not is_6_connected(cells):
        return False
    xs = [c[0] for c in cells]
    ys = [c[1] for c in cells]
    zs = [c[2] for c in cells]
    min_x, max_x = min(xs), max(xs)
    min_y, max_y = min(ys), max(ys)
    min_z, max_z = min(zs), max(zs)

    # Edge-manifold check in all 2x2 axis-aligned squares
    for x in range(min_x, max_x + 1):
        for y in range(min_y, max_y + 1):
            for z in range(min_z, max_z + 1):
                a = (x, y, z) in cells
                for b_c, c_c, d_c in (
                    ((x + 1, y, z), (x, y + 1, z), (x + 1, y + 1, z)),
                    ((x + 1, y, z), (x, y, z + 1), (x + 1, y, z + 1)),
                    ((x, y + 1, z), (x, y, z + 1), (x, y + 1, z + 1)),
                ):
                    b, c, d = b_c in cells, c_c in cells, d_c in cells
                    if (a and d and not b and not c) or (b and c and not a and not d):
                        return False

    # Vertex-manifold check in every 2x2x2 cube (both occupied AND empty cells must be 6-connected)
    all8 = {(dx, dy, dz) for dx in (0, 1) for dy in (0, 1) for dz in (0, 1)}
    for x in range(min_x - 1, max_x + 1):
        for y in range(min_y - 1, max_y + 1):
            for z in range(min_z - 1, max_z + 1):
                sub = {c for c in all8 if (x + c[0], y + c[1], z + c[2]) in cells}
                if len(sub) > 1 and not is_6_connected(sub):
                    return False
                comp = all8 - sub
                if len(comp) > 1 and not is_6_connected(comp):
                    return False
    return True


def main():
    levels = []
    for path in sorted(ROOT.glob("*/Level.json")):
        levels.append(json.loads(path.read_text(encoding="utf-8")))
    levels.sort(key=lambda d: d["order"])

    assert len(levels) == 30, f"Expected 30 levels, found {len(levels)}"
    assert [d["order"] for d in levels] == list(range(1, 31)), "Orders must be contiguous 1..30"

    unions = []
    max_fill = 0.0
    max_piece_cells = 0
    min_piece_cells = 999

    for d in levels:
        lid = d["id"]
        order = d["order"]
        pieces = d["pieces"]
        assert 3 <= len(pieces) <= 6, f"{lid}: unexpected piece count {len(pieces)}"
        yaw = d.get("yaw")
        pitch = d.get("pitch")
        assert isinstance(yaw, (int, float)) and isinstance(pitch, (int, float)), f"{lid}: missing numeric yaw/pitch camera metadata"
        assert abs(yaw) >= 20 and 14 <= abs(pitch) <= 38, f"{lid}: flat or extreme camera angle yaw={yaw}, pitch={pitch}"

        union = set()
        axes_used = set()
        for pi, p in enumerate(pieces):
            cells = {(c["x"], c["y"], c["z"]) for c in p["cells"]}
            assert 3 <= len(cells) <= 16, f"{lid} piece {pi}: cell count {len(cells)} out of [3..16]"
            assert is_manifold_voxel_piece(cells), f"{lid} piece {pi}: not 6-connected manifold"
            assert not (union & cells), f"{lid} piece {pi}: overlaps another piece"
            union |= cells
            axes_used.add((p["axis"]["x"], p["axis"]["y"], p["axis"]["z"]))
            max_piece_cells = max(max_piece_cells, len(cells))
            min_piece_cells = min(min_piece_cells, len(cells))

        assert is_6_connected(union), f"{lid}: assembled puzzle is disconnected"
        if 4 <= order <= 20:
            assert len(axes_used) == 3, f"{lid}: expected all 3 axes used, got {axes_used}"

        xs = [c[0] for c in union]
        ys = [c[1] for c in union]
        zs = [c[2] for c in union]
        bx, by, bz = max(xs) - min(xs) + 1, max(ys) - min(ys) + 1, max(zs) - min(zs) + 1
        fill = len(union) / (bx * by * bz)
        max_fill = max(max_fill, fill)
        assert fill <= 0.60, f"{lid}: fill ratio {fill:.1%} exceeds 60% open-silhouette cap"
        assert max(bx, by, bz) <= 6, f"{lid}: bbox {bx}x{by}x{bz} exceeds max span 6"

        unions.append((order, lid, union))

    max_sim = 0.0
    worst_pair = None
    for i in range(len(unions)):
        for j in range(i + 1, len(unions)):
            sim = max_rot_jaccard(unions[i][2], unions[j][2])
            if sim > max_sim:
                max_sim = sim
                worst_pair = (unions[i][1], unions[j][1])
            assert sim < 0.55, f"Near-clone pair {unions[i][1]} vs {unions[j][1]}: rot-Jaccard={sim:.3f}"

    print(
        f"Catalog quality OK: {len(levels)} unique open-silhouette levels, "
        f"piece cells {min_piece_cells}..{max_piece_cells}, "
        f"max fill {max_fill:.1%}, max rot-Jaccard {max_sim:.3f} ({worst_pair[0]} vs {worst_pair[1]})"
    )


if __name__ == "__main__":
    main()
