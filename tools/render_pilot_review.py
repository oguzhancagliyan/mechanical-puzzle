"""Render real Blender studio images of L16-20 pilot levels directly from production Piece*.json meshes.

Usage:
    /Applications/Blender.app/Contents/MacOS/Blender -b --factory-startup --python-exit-code 1 \
      -P tools/render_pilot_review.py -- docs/depth-review/pilot_30_audit.json docs/depth-review/renders
"""
import json
import math
from pathlib import Path
import sys

import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[1]
DEMO_DIR = ROOT / "Game/Assets/Resources/Demo"
BACKUP_DIR = ROOT / "backups/l16-20-pre-depth"
PILOT_IDS = ["cift-surgu", "dolambac", "son-gecit", "return", "master"]


def hex_to_linear(hex_str):
    hex_str = hex_str.lstrip("#")
    r = int(hex_str[0:2], 16) / 255.0
    g = int(hex_str[2:4], 16) / 255.0
    b = int(hex_str[4:6], 16) / 255.0
    def to_lin(c):
        return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4
    return (to_lin(r), to_lin(g), to_lin(b), 1.0)


def setup_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    # Use Workbench / EEVEE Next / Cycles CPU depending on what's fast and crisp in headless Blender
    if "BLENDER_EEVEE_NEXT" in [e.identifier for e in scene.render.bl_rna.properties["engine"].enum_items]:
        scene.render.engine = "BLENDER_EEVEE_NEXT"
    else:
        scene.render.engine = "CYCLES"
        scene.cycles.device = "CPU"
        scene.cycles.samples = 24
    # Cycles CPU with 24 samples + denoiser works reliably headless without OpenGL display context!
    scene.render.engine = "CYCLES"
    scene.cycles.device = "CPU"
    scene.cycles.samples = 28
    scene.cycles.use_denoising = True
    scene.cycles.max_bounces = 4
    scene.cycles.diffuse_bounces = 2
    scene.cycles.glossy_bounces = 2

    scene.render.resolution_x = 640
    scene.render.resolution_y = 640
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.view_settings.view_transform = "Standard"
    scene.view_settings.look = "None"
    scene.view_settings.exposure = 0.05

    # Warm cream studio background matching StudioArt.cs (#F1EDE5)
    world = bpy.data.worlds.new("StudioWorld")
    scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs[0].default_value = hex_to_linear("F1EDE5")
        bg.inputs[1].default_value = 0.95

    # Soft 3-point architectural studio lighting
    def add_area(name, loc, target, energy, size, color_hex="FFFDF8"):
        ld = bpy.data.lights.new(name, type="AREA")
        ld.energy = energy
        ld.size = size
        ld.color = hex_to_linear(color_hex)[:3]
        lo = bpy.data.objects.new(name, ld)
        scene.collection.objects.link(lo)
        lo.location = Vector(loc)
        direction = Vector(target) - lo.location
        lo.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()

    add_area("Key", (7.5, -8.5, 9.5), (0, 0, 0), 340.0, 6.0, "FFFDF6")
    add_area("Fill", (-8.0, -5.0, 5.5), (0, 0, 0), 130.0, 8.0, "F4F7FA")
    add_area("Rim", (-3.0, 9.0, 7.0), (0, 0, 0), 140.0, 5.5, "FFF6E8")

    # Camera
    cam_data = bpy.data.cameras.new("Cam")
    cam_data.lens = 52
    cam_obj = bpy.data.objects.new("Cam", cam_data)
    scene.collection.objects.link(cam_obj)
    scene.camera = cam_obj
    return scene, cam_obj


def make_material(name, hex_color, is_anchor):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = hex_to_linear(hex_color)
    if is_anchor:
        bsdf.inputs["Roughness"].default_value = 0.78
        if "Metallic" in bsdf.inputs:
            bsdf.inputs["Metallic"].default_value = 0.0
        if "Coat Weight" in bsdf.inputs:
            bsdf.inputs["Coat Weight"].default_value = 0.0
    else:
        bsdf.inputs["Roughness"].default_value = 0.30
        if "Metallic" in bsdf.inputs:
            bsdf.inputs["Metallic"].default_value = 0.04
        if "Coat Weight" in bsdf.inputs:
            bsdf.inputs["Coat Weight"].default_value = 0.25
    return mat


def load_puzzle_objects(scene, level_dir: Path):
    level = json.loads((level_dir / "Level.json").read_text(encoding="utf-8"))
    objs = []
    min_v = Vector((1e9, 1e9, 1e9))
    max_v = Vector((-1e9, -1e9, -1e9))
    for i, piece in enumerate(level["pieces"]):
        mesh_data = json.loads((level_dir / f"Piece{i}.json").read_text(encoding="utf-8"))
        pos = mesh_data["positions"]
        idx = mesh_data["indices"]
        # Unity (x, y, z) Y-up -> Blender (x, z, y) Z-up (reverse tri winding to keep outward normals)
        verts = [(pos[k], pos[k + 2], pos[k + 1]) for k in range(0, len(pos), 3)]
        faces = [(idx[k], idx[k + 2], idx[k + 1]) for k in range(0, len(idx), 3)]
        me = bpy.data.meshes.new(f"Piece_{i}")
        me.from_pydata(verts, [], faces)
        me.update()
        for poly in me.polygons:
            poly.use_smooth = True
        obj = bpy.data.objects.new(f"Piece_{i}", me)
        scene.collection.objects.link(obj)
        mat = make_material(f"Mat_{i}", piece.get("color", "E9674F"), bool(piece.get("anchor")))
        obj.data.materials.append(mat)
        for v in verts:
            min_v.x = min(min_v.x, v[0]); min_v.y = min(min_v.y, v[1]); min_v.z = min(min_v.z, v[2])
            max_v.x = max(max_v.x, v[0]); max_v.y = max(max_v.y, v[1]); max_v.z = max(max_v.z, v[2])
        objs.append(obj)
    center = (min_v + max_v) * 0.5
    radius = max(1.5, (max_v - min_v).length * 0.5)
    return level, objs, center, radius


def clear_puzzle_objects(objs):
    for obj in objs:
        me = obj.data
        bpy.data.objects.remove(obj, do_unlink=True)
        bpy.data.meshes.remove(me, do_unlink=True)


def place_camera(cam_obj, center, radius, azim_deg, elev_deg, dist_mult=3.15):
    az = math.radians(azim_deg)
    el = math.radians(elev_deg)
    dist = radius * dist_mult
    offset = Vector((
        dist * math.cos(el) * math.cos(az),
        dist * math.cos(el) * math.sin(az),
        dist * math.sin(el),
    ))
    cam_obj.location = center + offset
    direction = center - cam_obj.location
    cam_obj.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()


def apply_offsets(level, objs, offsets, removed_set, ghost_exit=None):
    for i, obj in enumerate(objs):
        if i in removed_set and (ghost_exit is None or ghost_exit[0] != i):
            obj.hide_render = True
            continue
        obj.hide_render = False
        ax = level["pieces"][i]["axis"]
        # Unity (ax.x, ax.y, ax.z) -> Blender (ax.x, ax.z, ax.y)
        axis_vec = Vector((ax["x"], ax["z"], ax["y"]))
        off = offsets[i]
        if ghost_exit is not None and ghost_exit[0] == i:
            off = ghost_exit[1]
        obj.location = axis_vec * off


def render_to(scene, path: Path):
    path.parent.mkdir(parents=True, exist_ok=True)
    scene.render.filepath = str(path)
    bpy.ops.render.render(write_still=True)


def main():
    argv = sys.argv
    args = argv[argv.index("--") + 1:]
    audit_path = Path(args[0])
    out_dir = Path(args[1])
    out_dir.mkdir(parents=True, exist_ok=True)

    audit_list = json.loads(audit_path.read_text(encoding="utf-8"))
    by_id = {r["id"]: r for r in audit_list}

    scene, cam = setup_scene()

    for lid in PILOT_IDS:
        info = by_id[lid]
        lvl_dir = out_dir / f"L{info['order']:02d}_{lid}"
        lvl_dir.mkdir(parents=True, exist_ok=True)

        # 1. Render OLD backup geometry at hero angle
        old_level, old_objs, old_c, old_r = load_puzzle_objects(scene, BACKUP_DIR / lid)
        place_camera(cam, old_c, old_r, azim_deg=-52, elev_deg=26)
        render_to(scene, lvl_dir / "00_old_geometry.png")
        clear_puzzle_objects(old_objs)

        # 2. Load NEW pilot geometry and render 3 distinct camera angles
        level, objs, center, radius = load_puzzle_objects(scene, DEMO_DIR / lid)
        place_camera(cam, center, radius, azim_deg=-52, elev_deg=26)
        render_to(scene, lvl_dir / "01_new_angle1_hero.png")

        place_camera(cam, center, radius, azim_deg=128, elev_deg=24)
        render_to(scene, lvl_dir / "02_new_angle2_rear.png")

        place_camera(cam, center, radius, azim_deg=38, elev_deg=52)
        render_to(scene, lvl_dir / "03_new_angle3_top.png")

        # 3. Render key mechanical solution stages from audit easiest_path
        steps = info["easiest_path"]
        offsets = [0.0] * len(objs)
        removed = set()
        place_camera(cam, center, radius, azim_deg=-52, elev_deg=26, dist_mult=3.45)

        first_prep_done = False
        first_exit_done = False
        next_lock_done = False

        for s_idx, st in enumerate(steps):
            p = st["piece"]
            if st["exit"]:
                # Render first exit with extracted piece pulled 2.2 units along its exit rail for visual clarity!
                if not first_exit_done:
                    first_exit_done = True
                    pull = st["from"] + st["dir"] * 2.2
                    apply_offsets(level, objs, offsets, removed, ghost_exit=(p, pull))
                    render_to(scene, lvl_dir / "05_stage_first_exit.png")
                removed.add(p)
                if not first_prep_done:
                    # On L18 (StEx=1), the first step IS the opening exit; save stage 04 right after it too
                    first_prep_done = True
                    apply_offsets(level, objs, offsets, removed)
                    render_to(scene, lvl_dir / "04_stage_after_step1.png")
            else:
                offsets[p] = st["to"]
                if not first_prep_done:
                    first_prep_done = True
                    apply_offsets(level, objs, offsets, removed)
                    render_to(scene, lvl_dir / "04_stage_after_step1.png")
                elif first_exit_done and not next_lock_done:
                    # First post-exit prep move -> shows the subsequent lock problem in action!
                    next_lock_done = True
                    apply_offsets(level, objs, offsets, removed)
                    render_to(scene, lvl_dir / "06_stage_next_lock.png")

        # If a level (like L17 P-P-P-E-...) had all prep BEFORE first exit, capture the 2nd/3rd latch stage as 06!
        if not next_lock_done:
            offsets2 = [0.0] * len(objs)
            removed2 = set()
            for st in steps[:min(3, len(steps))]:
                if not st["exit"]:
                    offsets2[st["piece"]] = st["to"]
                else:
                    removed2.add(st["piece"])
            apply_offsets(level, objs, offsets2, removed2)
            render_to(scene, lvl_dir / "06_stage_next_lock.png")

        clear_puzzle_objects(objs)
        print(f"Rendered 7 studio images for L{info['order']:02d} {lid}")


if __name__ == "__main__":
    main()
