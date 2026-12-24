"""
Blender procedural hard-surface sculptor for Geçme — Final Concept Experiment.
Sculpts every puzzle piece strictly inside its exact [c-0.5, c+0.5]^3 voxel AABB envelope
with real 2-submesh mechanical details:
  - Submesh 0: Precision-beveled primary body (machined housing, bolt, walnut panel, travertine stone)
  - Submesh 1: Contrasting hardware accents (guide rail liners aligned to TRUE slide axes,
               dual-axis L-channel markers, tactile grip flutes/knurls on push caps,
               flush-mounted corner rivets/brackets on fixed anchor casings)

Usage:
  blender --background --python ConceptExperiment/tools/sculpt_artifact.py -- \
      <level.json> <output_dir> <theme: mechanism|secretbox|ancientseal>
"""

import json
import math
import os
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector


def parse_args():
    argv = sys.argv
    if "--" not in argv:
        raise RuntimeError("Pass -- <level.json> <output_dir> <theme>")
    args = argv[argv.index("--") + 1 :]
    if len(args) < 3:
        raise RuntimeError("Need <level.json> <output_dir> <theme>")
    return args[0], args[1], args[2]


def add_box(bm, center, size, mat_idx=0):
    hx, hy, hz = size[0] * 0.5, size[1] * 0.5, size[2] * 0.5
    cx, cy, cz = center
    verts = [
        bm.verts.new((cx + sx * hx, cy + sy * hy, cz + sz * hz))
        for sx in (-1, 1)
        for sy in (-1, 1)
        for sz in (-1, 1)
    ]
    faces_idx = [
        (0, 1, 3, 2),  # -X
        (4, 6, 7, 5),  # +X
        (0, 4, 5, 1),  # -Y
        (2, 3, 7, 6),  # +Y
        (0, 2, 6, 4),  # -Z
        (1, 5, 7, 3),  # +Z
    ]
    created = []
    for fi in faces_idx:
        f = bm.faces.new([verts[i] for i in fi])
        f.material_index = mat_idx
        created.append(f)
    return created


def add_cylinder(bm, center, axis_vec, radius, length, segments=12, mat_idx=1):
    z = Vector(axis_vec).normalized()
    up = Vector((0, 0, 1)) if abs(z.z) < 0.9 else Vector((1, 0, 0))
    x = up.cross(z).normalized()
    y = z.cross(x).normalized()
    rot = Matrix((x, y, z)).transposed().to_4x4()
    mat = Matrix.Translation(Vector(center)) @ rot
    ret = bmesh.ops.create_cone(
        bm,
        cap_ends=True,
        cap_tris=False,
        segments=segments,
        radius1=radius,
        radius2=radius,
        depth=length,
        matrix=mat,
    )
    vset = set(ret["verts"])
    for f in bm.faces:
        if all(v in vset for v in f.verts):
            f.material_index = mat_idx


def build_voxel_shell(cells, gap, bevel_width, bevel_segments):
    """Build exact outer skin of voxel union, inset by `gap`, with precision bevel."""
    cset = set(tuple(c) for c in cells)
    bm = bmesh.new()
    dirs = [
        ((1, 0, 0), [(1, -1, -1), (1, 1, -1), (1, 1, 1), (1, -1, 1)]),
        ((-1, 0, 0), [(-1, -1, -1), (-1, -1, 1), (-1, 1, 1), (-1, 1, -1)]),
        ((0, 1, 0), [(-1, 1, -1), (-1, 1, 1), (1, 1, 1), (1, 1, -1)]),
        ((0, -1, 0), [(-1, -1, -1), (1, -1, -1), (1, -1, 1), (-1, -1, 1)]),
        ((0, 0, 1), [(-1, -1, 1), (1, -1, 1), (1, 1, 1), (-1, 1, 1)]),
        ((0, 0, -1), [(-1, -1, -1), (-1, 1, -1), (1, 1, -1), (1, -1, -1)]),
    ]
    h = 0.5
    vcache = {}

    def get_v(p):
        key = (round(p[0], 4), round(p[1], 4), round(p[2], 4))
        if key not in vcache:
            vcache[key] = bm.verts.new(p)
        return vcache[key]

    for cx, cy, cz in cset:
        for (dx, dy, dz), corners in dirs:
            if (cx + dx, cy + dy, cz + dz) in cset:
                continue
            fverts = [get_v((cx + ox * h, cy + oy * h, cz + oz * h)) for (ox, oy, oz) in corners]
            try:
                f = bm.faces.new(fverts)
                f.material_index = 0
            except ValueError:
                pass

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)

    # Inset every face along its normal by `gap` so pieces never touch zero-clearance.
    # For polycube vertices, move each vertex inward along the normalized sum of adjacent face normals
    # clipped to exact per-axis `gap` so planar walls move strictly by `gap`.
    bm.normal_update()
    deltas = {}
    for v in bm.verts:
        ax = [0.0, 0.0, 0.0]
        seen = [set(), set(), set()]
        for f in v.link_faces:
            n = f.normal
            for k in range(3):
                if abs(n[k]) > 0.5:
                    s = 1 if n[k] > 0 else -1
                    seen[k].add(s)
        for k in range(3):
            if len(seen[k]) == 1:
                s = next(iter(seen[k]))
                ax[k] = -s * gap
        deltas[v] = Vector(ax)
    for v, d in deltas.items():
        v.co += d

    # Dissolve purely coplanar interior grid edges so flat multi-voxel sides stay clean plates
    coplanar_edges = []
    for e in bm.edges:
        if len(e.link_faces) == 2:
            if e.link_faces[0].normal.dot(e.link_faces[1].normal) > 0.999:
                coplanar_edges.append(e)
    if coplanar_edges:
        bmesh.ops.dissolve_edges(bm, edges=coplanar_edges, use_verts=True)

    bm.normal_update()
    convex_edges = []
    concave_edges = []
    for e in bm.edges:
        if len(e.link_faces) == 2 and e.link_faces[0].normal.dot(e.link_faces[1].normal) < 0.5:
            if e.is_convex:
                convex_edges.append(e)
            else:
                concave_edges.append(e)
    if convex_edges:
        bmesh.ops.bevel(
            bm,
            geom=convex_edges,
            offset=bevel_width,
            offset_type="OFFSET",
            segments=bevel_segments,
            profile=0.55,
            affect="EDGES",
            clamp_overlap=True,
        )
    if concave_edges:
        # Tight inner CNC fillet strictly <= gap so concave fillets NEVER protrude outside voxel AABB!
        bmesh.ops.bevel(
            bm,
            geom=[e for e in concave_edges if e.is_valid],
            offset=min(gap * 0.85, 0.014),
            offset_type="OFFSET",
            segments=1,
            profile=0.5,
            affect="EDGES",
            clamp_overlap=True,
        )
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm


def add_hardware_details(bm, piece, theme, gap):
    """
    Add precision hardware accents (Submesh 1) and recessed architectural channels strictly
    inside each cell's [c - (0.5 - gap), c + (0.5 - gap)] envelope.
    Because the body surface sits at `0.5 - gap`, we place hardware strips recessed slightly
    into the chamfered face or flush at `0.5 - gap - 0.002` with crisp depth so they read as
    real inlaid metal rails, bolts, knurled grips, and mortise brackets!
    """
    cells = [tuple(c) for c in piece["cells"]]
    cset = set(cells)
    is_anchor = bool(piece.get("anchor", False))
    ax1 = tuple(piece["axis"])
    ax2 = tuple(piece["axis2"]) if "axis2" in piece and piece["axis2"] else None

    ax1_idx = 0 if abs(ax1[0]) else (1 if abs(ax1[1]) else 2)
    ax2_idx = (0 if abs(ax2[0]) else (1 if abs(ax2[1]) else 2)) if ax2 else -1

    face_reach = 0.5 - gap  # exact outer wall of Submesh 0
    # Accent hardware proud by +0.0055 (still safely < 0.5 - 0.010 = 0.490, zero interpenetration!)
    proud = 0.0055
    embed = 0.022
    plate_thick = proud + embed
    plate_center_offset = face_reach + proud - plate_thick * 0.5

    dirs6 = [(1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1)]

    def other_axes(d_idx):
        return [k for k in range(3) if k != d_idx]

    if is_anchor:
        # FIXED HOUSING: Structural bolted frame / corner rivets / mortise brackets
        # Communicates immovable weight & craftsmanship immediately without text!
        for cx, cy, cz in cells:
            for d in dirs6:
                if (cx + d[0], cy + d[1], cz + d[2]) in cset:
                    continue
                d_idx = 0 if d[0] != 0 else (1 if d[1] != 0 else 2)
                d_sgn = d[d_idx]
                u_idx, v_idx = other_axes(d_idx)

                # Check if adjacent cells continue along u/v to find true outer perimeter corners
                has_u_pos = (cx + (1 if u_idx == 0 else 0), cy + (1 if u_idx == 1 else 0), cz + (1 if u_idx == 2 else 0)) in cset
                has_u_neg = (cx - (1 if u_idx == 0 else 0), cy - (1 if u_idx == 1 else 0), cz - (1 if u_idx == 2 else 0)) in cset
                has_v_pos = (cx + (1 if v_idx == 0 else 0), cy + (1 if v_idx == 1 else 0), cz + (1 if v_idx == 2 else 0)) in cset
                has_v_neg = (cx - (1 if v_idx == 0 else 0), cy - (1 if v_idx == 1 else 0), cz - (1 if v_idx == 2 else 0)) in cset

                # Add corner rivets/pins on genuine outer corners of this face
                corner_off = 0.30
                for su in (-1, 1):
                    if (su > 0 and has_u_pos) or (su < 0 and has_u_neg):
                        continue
                    for sv in (-1, 1):
                        if (sv > 0 and has_v_pos) or (sv < 0 and has_v_neg):
                            continue
                        pos = [float(cx), float(cy), float(cz)]
                        pos[d_idx] += d_sgn * plate_center_offset
                        pos[u_idx] += su * corner_off
                        pos[v_idx] += sv * corner_off
                        if theme == "mechanism":
                            # Clean recessed machined brass hex bolt (restraint: no messy edge hooks!)
                            add_cylinder(bm, pos, d, radius=0.068, length=plate_thick, segments=6, mat_idx=1)
                        elif theme == "secretbox":
                            # Flush-inlaid brass corner mortise bracket (L-tab)
                            sz1 = [0.0, 0.0, 0.0]
                            sz1[d_idx] = plate_thick
                            sz1[u_idx] = 0.14
                            sz1[v_idx] = 0.042
                            p1 = list(pos)
                            p1[u_idx] -= su * 0.04
                            add_box(bm, p1, sz1, mat_idx=1)
                            sz2 = [0.0, 0.0, 0.0]
                            sz2[d_idx] = plate_thick
                            sz2[u_idx] = 0.042
                            sz2[v_idx] = 0.14
                            p2 = list(pos)
                            p2[v_idx] -= sv * 0.04
                            add_box(bm, p2, sz2, mat_idx=1)
                        else:
                            # Ancient Seal: aged bronze architectural cramp stud
                            sz = [0.0, 0.0, 0.0]
                            sz[d_idx] = plate_thick
                            sz[u_idx] = 0.092
                            sz[v_idx] = 0.092
                            add_box(bm, pos, sz, mat_idx=1)
    else:
        # MOVABLE COMPONENT:
        # 1) On side faces PARALLEL to a slide axis: continuous precision guide rail / inlay track
        #    visually telling the player how the mechanism glides!
        # 2) On extreme outer push-cap faces PERPENDICULAR to a slide axis: refined tactile pull grip!
        min_ax = [min(c[k] for c in cells) for k in range(3)]
        max_ax = [max(c[k] for c in cells) for k in range(3)]
        for cx, cy, cz in cells:
            for d in dirs6:
                if (cx + d[0], cy + d[1], cz + d[2]) in cset:
                    continue
                d_idx = 0 if d[0] != 0 else (1 if d[1] != 0 else 2)
                d_sgn = d[d_idx]
                u_idx, v_idx = other_axes(d_idx)

                is_push_cap = (d_idx == ax1_idx) or (d_idx == ax2_idx)
                coord_on_d = (cx, cy, cz)[d_idx]
                is_extreme_cap = (d_sgn > 0 and coord_on_d == max_ax[d_idx]) or (d_sgn < 0 and coord_on_d == min_ax[d_idx])

                if is_push_cap:
                    if not is_extreme_cap:
                        continue  # Keep interior step faces clean & uninterrupted so brushed metal/wood breathes!
                    rib_axis = u_idx if (ax2_idx < 0 or u_idx != ax1_idx) else v_idx
                    perp_axis = v_idx if rib_axis == u_idx else u_idx
                    if theme == "mechanism":
                        # 2 crisp machined grip bars on primary push caps
                        for r_off in (-0.09, 0.09):
                            pos = [float(cx), float(cy), float(cz)]
                            pos[d_idx] += d_sgn * plate_center_offset
                            pos[perp_axis] += r_off
                            sz = [0.0, 0.0, 0.0]
                            sz[d_idx] = plate_thick
                            sz[rib_axis] = 0.36
                            sz[perp_axis] = 0.040
                            add_box(bm, pos, sz, mat_idx=1)
                    elif theme == "secretbox":
                        # Subtle inlaid brass/wood finger-pull notch
                        pos = [float(cx), float(cy), float(cz)]
                        pos[d_idx] += d_sgn * plate_center_offset
                        sz = [0.0, 0.0, 0.0]
                        sz[d_idx] = plate_thick
                        sz[rib_axis] = 0.42
                        sz[perp_axis] = 0.075
                        add_box(bm, pos, sz, mat_idx=1)
                    else:
                        # Ancient Seal: bronze architectural seal boss
                        pos = [float(cx), float(cy), float(cz)]
                        pos[d_idx] += d_sgn * plate_center_offset
                        sz = [0.0, 0.0, 0.0]
                        sz[d_idx] = plate_thick
                        sz[u_idx] = 0.32
                        sz[v_idx] = 0.32
                        add_box(bm, pos, sz, mat_idx=1)
                else:
                    # Side face parallel to slide axis(es) -> precision guide channel / brass track inlay!
                    active_axes = [ax1_idx] + ([ax2_idx] if ax2_idx >= 0 else [])
                    for slide_idx in active_axes:
                        if slide_idx == d_idx:
                            continue
                        cross_idx = [k for k in range(3) if k != d_idx and k != slide_idx][0]
                        # Check continuity along slide_idx so track extends cleanly across adjacent cells
                        n_pos = (
                            cx + (1 if slide_idx == 0 else 0),
                            cy + (1 if slide_idx == 1 else 0),
                            cz + (1 if slide_idx == 2 else 0),
                        ) in cset
                        n_neg = (
                            cx - (1 if slide_idx == 0 else 0),
                            cy - (1 if slide_idx == 1 else 0),
                            cz - (1 if slide_idx == 2 else 0),
                        ) in cset
                        t_min = -0.50 if n_neg else -0.30
                        t_max = +0.50 if n_pos else +0.30
                        t_len = t_max - t_min
                        t_mid = (t_min + t_max) * 0.5

                        # Dual parallel micro-rails (mechanism) or clean inlay spline (secretbox/seal)
                        offsets = (-0.075, 0.075) if theme == "mechanism" else (0.0,)
                        rail_w = 0.036 if theme == "mechanism" else (0.068 if theme == "secretbox" else 0.095)
                        for ro in offsets:
                            pos = [float(cx), float(cy), float(cz)]
                            pos[d_idx] += d_sgn * plate_center_offset
                            pos[slide_idx] += t_mid
                            pos[cross_idx] += ro
                            sz = [0.0, 0.0, 0.0]
                            sz[d_idx] = plate_thick
                            sz[slide_idx] = t_len
                            sz[cross_idx] = rail_w
                            add_box(bm, pos, sz, mat_idx=1)

                        # If dual-axis piece, add a crisp junction pin at the crossing!
                        if ax2_idx >= 0 and slide_idx == ax1_idx:
                            pos = [float(cx), float(cy), float(cz)]
                            pos[d_idx] += d_sgn * (plate_center_offset + 0.001)
                            add_cylinder(bm, pos, d, radius=0.072, length=plate_thick, segments=12, mat_idx=1)


def verify_aabb_envelope(bm, cells, piece_idx):
    """Guarantee mathematically that EVERY vertex lies inside the piece's voxel AABB union."""
    cset = set(tuple(c) for c in cells)
    tol = 0.002
    bad = 0
    for v in bm.verts:
        x, y, z = v.co.x, v.co.y, v.co.z
        inside = False
        for cx, cy, cz in cset:
            if (cx - 0.5 - tol <= x <= cx + 0.5 + tol and
                cy - 0.5 - tol <= y <= cy + 0.5 + tol and
                cz - 0.5 - tol <= z <= cz + 0.5 + tol):
                inside = True
                break
        if not inside:
            bad += 1
    if bad > 0:
        raise RuntimeError(f"Piece {piece_idx} has {bad} vertices outside voxel collision envelope!")


def export_bmesh_json(bm, out_path):
    """Export 2-submesh triangulated mesh with sharp-edge split normals and triplanar box UVs."""
    bmesh.ops.triangulate(bm, faces=bm.faces)
    bm.normal_update()

    # Build sharp-shaded vertex list per face-corner (clean hard-surface bevel speculars!)
    # Smooth-shade bevel faces (angle < 34 deg) while keeping crisp seams on >= 34 deg creases.
    cos_thresh = math.cos(math.radians(34.0))

    positions = []
    normals = []
    uvs = []
    sub0 = []
    sub1 = []
    vmap = {}

    def box_uv(co, n):
        ax, ay, az = abs(n.x), abs(n.y), abs(n.z)
        if ax >= ay and ax >= az:
            return (co.z * 0.45, co.y * 0.45)
        if ay >= ax and ay >= az:
            return (co.x * 0.45, co.z * 0.45)
        return (co.x * 0.45, co.y * 0.45)

    for f in bm.faces:
        fn = f.normal
        mat_idx = f.material_index
        tri = []
        for loop in f.loops:
            v = loop.vert
            # Compute smooth normal across adjacent faces within angle threshold & same material
            acc = Vector((0.0, 0.0, 0.0))
            for lf in v.link_faces:
                if lf.material_index == mat_idx and lf.normal.dot(fn) >= cos_thresh:
                    acc += lf.normal
            sn = acc.normalized() if acc.length > 1e-6 else fn.copy()
            u, vv = box_uv(v.co, fn)
            key = (
                mat_idx,
                round(v.co.x, 4), round(v.co.y, 4), round(v.co.z, 4),
                round(sn.x, 3), round(sn.y, 3), round(sn.z, 3),
                round(u, 4), round(vv, 4),
            )
            idx = vmap.get(key)
            if idx is None:
                idx = len(positions) // 3
                vmap[key] = idx
                positions.extend([round(v.co.x, 5), round(v.co.y, 5), round(v.co.z, 5)])
                normals.extend([round(sn.x, 5), round(sn.y, 5), round(sn.z, 5)])
                uvs.extend([round(u, 5), round(vv, 5)])
            tri.append(idx)
        # Right-handed Blender CCW winding around outward normal n maps directly to left-handed
        # Unity CW front-face winding when (x, y, z) coordinates are preserved directly!
        target = sub1 if mat_idx == 1 else sub0
        target.extend([tri[0], tri[1], tri[2]])

    data = {
        "positions": positions,
        "normals": normals,
        "uvs": uvs,
        "indices": sub0,
        "accentIndices": sub1,
    }
    with open(out_path, "w") as fp:
        json.dump(data, fp, separators=(",", ":"))
    return len(positions) // 3, len(sub0) // 3, len(sub1) // 3


def main():
    level_path, out_dir, theme = parse_args()
    os.makedirs(out_dir, exist_ok=True)
    with open(level_path) as fp:
        level = json.load(fp)

    gap = 0.017
    if theme == "mechanism":
        bevel_w, bevel_seg = 0.082, 2
    elif theme == "secretbox":
        bevel_w, bevel_seg = 0.058, 2
    else:
        bevel_w, bevel_seg = 0.095, 2

    for i, piece in enumerate(level["pieces"]):
        bm = build_voxel_shell(piece["cells"], gap, bevel_w, bevel_seg)
        add_hardware_details(bm, piece, theme, gap)
        verify_aabb_envelope(bm, piece["cells"], i)
        out_path = os.path.join(out_dir, f"Piece{i}.json")
        nv, nt0, nt1 = export_bmesh_json(bm, out_path)
        bm.free()
        print(f"Sculpted Piece{i} ({'ANCHOR' if piece.get('anchor') else 'MOV'}): {nv} verts, body={nt0} tris, hardware={nt1} tris -> {out_path}")


if __name__ == "__main__":
    main()
