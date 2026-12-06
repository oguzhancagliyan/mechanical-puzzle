"""Curate and apply Review 03 catalog maturation for L6, L9, L10, L13-15, L22-30."""
from pathlib import Path
import itertools
import json
import subprocess
import sys

ROOT = Path(__file__).resolve().parents[1]
DEMO = ROOT / "Game/Assets/Resources/Demo"
BLENDER = "/Applications/Blender.app/Contents/MacOS/Blender"

sys.path.insert(0, str(ROOT / "tools"))
import pick_camera_angle as pca  # noqa: E402

# 24 proper cube rotations
ROTS = []
for perm in itertools.permutations((0, 1, 2)):
    for signs in itertools.product((-1, 1), repeat=3):
        # Determinant check (+1 for proper rotation)
        m = [[0, 0, 0], [0, 0, 0], [0, 0, 0]]
        for r in range(3):
            m[r][perm[r]] = signs[r]
        det = (
            m[0][0] * (m[1][1] * m[2][2] - m[1][2] * m[2][1])
            - m[0][1] * (m[1][0] * m[2][2] - m[1][2] * m[2][0])
            + m[0][2] * (m[1][0] * m[2][1] - m[1][1] * m[2][0])
        )
        if det == 1:
            ROTS.append((perm, signs))


def normalize_cells(cells):
    mn = [min(c[k] for c in cells) for k in range(3)]
    return frozenset((c[0] - mn[0], c[1] - mn[1], c[2] - mn[2]) for c in cells)


def all_rotations(cells):
    out = []
    for perm, signs in ROTS:
        rot = [(c[perm[0]] * signs[0], c[perm[1]] * signs[1], c[perm[2]] * signs[2]) for c in cells]
        out.append(normalize_cells(rot))
    return out


def max_jaccard(cells_a, rots_b_list):
    norm_a = normalize_cells(cells_a)
    best = 0.0
    for rots_b in rots_b_list:
        for nb in rots_b:
            inter = len(norm_a & nb)
            if inter == 0:
                continue
            union = len(norm_a | nb)
            j = inter / union
            if j > best:
                best = j
    return best


def cand_all_cells(cand):
    out = []
    for p in cand["pieces"]:
        for c in p["cells"]:
            out.append(tuple(c))
    return out


def level_all_cells(lv):
    out = []
    for p in lv["pieces"]:
        for c in p["cells"]:
            out.append((int(c["x"]), int(c["y"]), int(c["z"])))
    return out


# Curated satin lacquer palette + matte anchor colors (no duplicates within a puzzle)
LACQUER = [
    ("Turuncu", "C95A3A"),
    ("Petrol", "234D50"),
    ("Hardal", "D4963B"),
    ("Adaçayı", "5B8C6A"),
    ("Kobalt", "3B6692"),
    ("Erik", "7A4E73"),
]
ANCHOR_STYLE = {
    "captive": ("Taş Gövde", "7D7771"),
    "mastery": ("Ahşap Gövde", "8E7963"),
}

# Slot curation specs: (order, id, filter_fn, rank_fn)
SLOTS = [
    # Flow pack (0 anc, 0 2ax)
    (6, "sisli-tepe",
     lambda c: c["anc"] == 0 and c["d2"] == 0 and c["mov"] == 4 and c["prep"] == 1 and c["post"] >= 1,
     lambda c: (c["stEx"] == 1, c["post"], -abs(c["fill"] - 0.36))),
    (9, "yagmur-izleri",
     lambda c: c["anc"] == 0 and c["d2"] == 0 and c["mov"] == 4 and c["prep"] == 2 and c["post"] >= 1,
     lambda c: (c["stEx"] == 0, c["pre1"], c["rev"], c["post"], -abs(c["fill"] - 0.36))),
    (10, "dar-kavsak",
     lambda c: c["anc"] == 0 and c["d2"] == 0 and c["stEx"] == 0 and c["pre1"] >= 2 and c["prep"] >= 3 and c["post"] >= 1,
     lambda c: (c["prep"], c["post"], c["rev"], c["rvis"], -abs(c["fill"] - 0.36))),

    # Captive pack (L13, L14, L15)
    (13, "yan-kapi",
     lambda c: c["anc"] == 1 and c["d2"] == 0 and c["mov"] == 4 and c["stEx"] == 0 and c["prep"] == 2 and c["post"] >= 1,
     lambda c: (c["pre1"], c["post"], c["rev"], -abs(c["fill"] - 0.36))),
    (14, "sisli-yol",  # Must stay 0 anchors + StEx=0 so Captive Key onboarding triggers cleanly!
     lambda c: c["anc"] == 0 and c["d2"] == 0 and c["stEx"] == 0 and c["pre1"] >= 1 and c["prep"] >= 2,
     lambda c: (c["post"], c["prep"], c["pre1"], c["rev"], -abs(c["fill"] - 0.36))),
    (15, "katman",  # Captive breather: 3 mov + 1 anc, Prep=1..2 (NOT E-E-E!)
     lambda c: c["anc"] == 1 and c["d2"] == 0 and c["mov"] == 3 and c["prep"] == 1,
     lambda c: (c["stEx"] == 0, c["post"], c["rev"], -abs(c["fill"] - 0.36))),

    # Mastery pack (L22-L30)
    (22, "dirsek",
     lambda c: c["anc"] == 1 and c["d2"] == 1 and c["mov"] == 3 and c["stEx"] == 0 and c["prep"] == 2 and c["post"] >= 1 and c["axSw"] >= 1,
     lambda c: (c["pre1"], c["post"], c["rev"], -abs(c["fill"] - 0.36))),
    (23, "sapak",
     lambda c: c["anc"] == 1 and c["d2"] == 1 and c["mov"] == 4 and c["prep"] == 3 and c["post"] >= 1 and c["axSw"] >= 1,
     lambda c: (c["stEx"] == 0, c["post"], c["rev"], c["rvis"], -abs(c["fill"] - 0.36))),
    (24, "labirent",
     lambda c: c["anc"] == 1 and c["d2"] == 1 and c["mov"] == 4 and c["stEx"] == 0 and c["prep"] == 4 and c["post"] >= 1 and c["axSw"] >= 1,
     lambda c: (c["pre1"] == 2, c["post"], c["rev"], c["rvis"], -abs(c["fill"] - 0.36))),
    (25, "esinti",  # Mastery breather 1: distinct from L22!
     lambda c: c["anc"] == 1 and c["d2"] == 1 and c["mov"] == 3 and c["prep"] == 2 and c["post"] >= 1 and c["axSw"] >= 1,
     lambda c: (c["stEx"] == 0, c["post"], c["rev"], -abs(c["fill"] - 0.36))),
    (26, "donemec",
     lambda c: c["anc"] == 1 and c["d2"] >= 1 and c["mov"] in (4, 5) and c["stEx"] == 0 and c["prep"] in (5, 6) and c["post"] >= 2 and c["axSw"] >= 1,
     lambda c: (c["prep"] == 5, c["post"], c["axSw"], c["rev"], c["rvis"], -abs(c["fill"] - 0.36))),
    (27, "ic-ice",
     lambda c: c["anc"] == 1 and c["d2"] >= 1 and c["mov"] in (4, 5) and c["stEx"] == 0 and c["prep"] in (6, 7) and c["post"] >= 3 and c["axSw"] >= 1,
     lambda c: (c["axSw"], c["post"], c["pre1"], c["rev"], -abs(c["fill"] - 0.36))),
    (28, "zarafet",  # Mastery breather 2: compact 3 mov + 1 anc + 1 2ax, Prep=3, Post>=2
     lambda c: c["anc"] == 1 and c["d2"] == 1 and c["mov"] == 3 and c["stEx"] == 0 and c["prep"] == 3 and c["post"] >= 2 and c["axSw"] >= 1,
     lambda c: (c["post"], c["rev"], c["rvis"], -abs(c["fill"] - 0.36))),
    (29, "dugum",
     lambda c: c["anc"] == 1 and c["d2"] >= 1 and c["stEx"] == 0 and c["prep"] in (7, 8, 9, 10) and c["post"] >= 4 and c["axSw"] >= 1,
     lambda c: (c["prep"] in (7, 8), c["axSw"], c["post"], c["pre1"], c["rev"], -abs(c["fill"] - 0.36))),
    (30, "basyapit",  # GRAND FINALE surpassing L20 (MinM=13, Prep=8, Post=4) with 2 dual-axis + anchor!
     lambda c: c["anc"] == 1 and c["d2"] == 2 and c["mov"] == 5 and c["stEx"] == 0 and c["minM"] >= 15 and c["prep"] >= 10 and c["post"] >= 6 and c["axSw"] >= 2 and c["rev"] >= 3,
     lambda c: (c["minM"] <= 19, c["rev"], c["post"], c["axSw"], c["pre1"], -abs(c["fill"] - 0.36))),
]


def main():
    # Load evolved pool
    pool = []
    for fname in ("evolved_pool.jsonl", "evolved_pool_2.jsonl", "evolved_pool_3.jsonl"):
        p = ROOT / "docs/catalog-review" / fname
        if p.exists():
            for line in p.read_text(encoding="utf-8").splitlines():
                if not line.strip():
                    continue
                c = json.loads(line)
                c["anc"] = sum(1 for pc in c["pieces"] if pc["anchor"])
                c["d2"] = sum(1 for pc in c["pieces"] if "axis2" in pc)
                c["mov"] = len(c["pieces"]) - c["anc"]
                c["all_cells"] = cand_all_cells(c)
                pool.append(c)

    # Load all existing 30 levels; keep the 15 untouched levels in Jaccard reference set
    mod_ids = {lid for _, lid, _, _ in SLOTS}
    existing_levels = {}
    ref_rots = []
    for lp in sorted(DEMO.glob("*/Level.json")):
        lv = json.loads(lp.read_text(encoding="utf-8"))
        existing_levels[lv["id"]] = (lp, lv)
        if lv["id"] not in mod_ids:
            ref_rots.append(all_rotations(level_all_cells(lv)))

    # Sort slots by fewest matching candidates (MRV heuristic) so rare Mastery slots pick first!
    slot_cands = []
    for order, lid, filt, rank in SLOTS:
        cands = [c for c in pool if filt(c)]
        cands.sort(key=rank, reverse=True)
        slot_cands.append((len(cands), order, lid, cands))
    slot_cands.sort(key=lambda t: t[0])

    chosen = []
    for _, order, lid, cands in slot_cands:
        pick = None
        pick_jac = 1.0
        for jac_limit in (0.46, 0.49, 0.53):
            for c in cands:
                j = max_jaccard(c["all_cells"], ref_rots)
                if j <= jac_limit:
                    pick = c
                    pick_jac = j
                    break
            if pick is not None:
                break
        if pick is None:
            raise SystemExit(f"FAIL: No suitable distinct candidate found for L{order} {lid} (filtered={len(cands)})")
        ref_rots.append(all_rotations(pick["all_cells"]))
        chosen.append((order, lid, pick, pick_jac))

    chosen.sort(key=lambda t: t[0])
    for order, lid, pick, pick_jac in chosen:
        print(
            f"L{order:02d} {lid:15s}: mov={pick['mov']} anc={pick['anc']} 2ax={pick['d2']} "
            f"StEx={pick['stEx']} Pre1={pick['pre1']} MinM={pick['minM']:2d} Prep={pick['prep']:2d} "
            f"Post={pick['post']} Rev={pick['rev']} AxSw={pick['axSw']} Rvis={pick['rvis']:2d} "
            f"Fill={pick['fill']:.3f} MaxJac={pick_jac:.3f}"
        )

    # Apply updates & generate beveled Blender meshes + optimal camera angles
    for order, lid, pick, _ in chosen:
        lp, lv = existing_levels[lid]
        all_c = pick["all_cells"]
        cx = (min(c[0] for c in all_c) + max(c[0] for c in all_c)) // 2
        cy = (min(c[1] for c in all_c) + max(c[1] for c in all_c)) // 2
        cz = (min(c[2] for c in all_c) + max(c[2] for c in all_c)) // 2

        col = lv.get("collection", "flow")
        anc_name, anc_hex = ANCHOR_STYLE.get(col, ("Sabit Gövde", "7D7771"))

        # Put anchors first (consistent with existing catalog convention), then dual-axis, then 1-axis
        sorted_pcs = sorted(pick["pieces"], key=lambda p: (0 if p["anchor"] else (1 if "axis2" in p else 2)))
        new_pieces = []
        color_idx = 0
        # Vary starting color index slightly by order for rich catalog visual variety
        color_offset = (order * 2) % len(LACQUER)
        for pc in sorted_pcs:
            cells_obj = [{"x": int(c[0] - cx), "y": int(c[1] - cy), "z": int(c[2] - cz)} for c in pc["cells"]]
            cells_obj.sort(key=lambda d: (d["x"], d["y"], d["z"]))
            if pc["anchor"]:
                name, hexcol = anc_name, anc_hex
            else:
                name, hexcol = LACQUER[(color_offset + color_idx) % len(LACQUER)]
                color_idx += 1
            entry = {
                "name": name,
                "anchor": bool(pc["anchor"]),
                "axis": {"x": int(pc["axis"][0]), "y": int(pc["axis"][1]), "z": int(pc["axis"][2])},
                "cells": cells_obj,
                "color": hexcol,
            }
            if "axis2" in pc:
                entry["axis2"] = {"x": int(pc["axis2"][0]), "y": int(pc["axis2"][1]), "z": int(pc["axis2"][2])}
            new_pieces.append(entry)

        lv["pieces"] = new_pieces
        yaw, pitch, info = pca.choose_best_angle(lv)
        lv["yaw"] = int(yaw)
        lv["pitch"] = int(pitch)
        lp.write_text(json.dumps(lv, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")

        # Clean stale extra Piece*.json files if piece count changed
        lvl_dir = lp.parent
        for old_p in sorted(lvl_dir.glob("Piece*.json*")):
            # Keep meta for indices < len(new_pieces) only, remove >= len(new_pieces)
            stem = old_p.name.split(".")[0]
            try:
                pidx = int(stem.replace("Piece", ""))
                if pidx >= len(new_pieces):
                    old_p.unlink()
            except ValueError:
                pass

        # Rebuild beveled 2-manifold Piece*.json meshes with Blender!
        subprocess.run(
            [BLENDER, "-b", "--factory-startup", "--python-exit-code", "1", "-P",
             str(ROOT / "tools/make_solids.py"), "--", str(lp), str(lvl_dir)],
            check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL
        )
        print(f"  -> Built meshes & yaw={yaw}, pitch={pitch} ({info['visible_movables']}/{pick['mov']} movables visible) for L{order:02d} {lid}")

    print("Catalog maturation applied successfully for all 15 matured levels!")


if __name__ == "__main__":
    main()
