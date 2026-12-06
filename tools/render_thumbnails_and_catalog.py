"""Render all 30 studio thumbnails (Game/Assets/Resources/Thumbnails/<id>.png) and
build the 30-level master visual catalog contact sheet + before/after renders.

Usage:
    /Applications/Blender.app/Contents/MacOS/Blender -b --factory-startup --python-exit-code 1 \
      -P tools/render_thumbnails_and_catalog.py --
"""
import json
import math
from pathlib import Path
import sys

import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[1]
DEMO_DIR = ROOT / "Game/Assets/Resources/Demo"
BACKUP_DIR = ROOT / "backups/catalog-pre-r03"
THUMB_DIR = ROOT / "Game/Assets/Resources/Thumbnails"
OUT_DIR = ROOT / "docs/catalog-review"
RENDER_DIR = OUT_DIR / "renders"


def hex_to_linear(hex_str):
    hex_str = hex_str.lstrip("#")
    r = int(hex_str[0:2], 16) / 255.0
    g = int(hex_str[2:4], 16) / 255.0
    b = int(hex_str[4:6], 16) / 255.0
    def to_lin(c):
        return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4
    return (to_lin(r), to_lin(g), to_lin(b), 1.0)


def setup_scene(bg_hex="F1EDE5"):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.device = "CPU"
    scene.cycles.samples = 24
    scene.cycles.use_denoising = True
    scene.cycles.max_bounces = 4
    scene.cycles.diffuse_bounces = 2
    scene.cycles.glossy_bounces = 2
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA"
    scene.view_settings.view_transform = "Standard"
    scene.view_settings.look = "None"
    scene.view_settings.exposure = 0.04

    world = bpy.data.worlds.new("StudioWorld")
    scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs[0].default_value = hex_to_linear(bg_hex)
        bg.inputs[1].default_value = 0.96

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
        return lo

    add_area("Key", (7.5, -8.5, 9.5), (0, 0, 0), 350.0, 6.0, "FFFDF6")
    add_area("Fill", (-8.0, -5.0, 5.5), (0, 0, 0), 145.0, 8.0, "F4F7FA")
    add_area("Rim", (-3.0, 9.0, 7.0), (0, 0, 0), 150.0, 5.5, "FFF6E8")

    cam_data = bpy.data.cameras.new("Cam")
    cam_data.type = "ORTHO"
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
        bsdf.inputs["Roughness"].default_value = 0.28
        if "Metallic" in bsdf.inputs:
            bsdf.inputs["Metallic"].default_value = 0.04
        if "Coat Weight" in bsdf.inputs:
            bsdf.inputs["Coat Weight"].default_value = 0.26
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
    radius = max(1.4, (max_v - min_v).length * 0.5)
    return level, objs, center, radius


def clear_puzzle_objects(objs):
    for obj in objs:
        me = obj.data
        mats = list(me.materials)
        bpy.data.objects.remove(obj, do_unlink=True)
        bpy.data.meshes.remove(me, do_unlink=True)
        for m in mats:
            if m and m.users == 0:
                bpy.data.materials.remove(m, do_unlink=True)


def place_camera_unity_angle(cam_obj, center, radius, yaw_deg, pitch_deg):
    # Match Unity StudioView.cs: Quaternion.Euler(pitch, yaw, 0) * (0, 0, -1), mapped (x, y, z) -> Blender (x, z, y)
    yr = math.radians(yaw_deg)
    pr = math.radians(pitch_deg)
    ux = -math.sin(yr) * math.cos(pr)
    uy = math.sin(pr)
    uz = -math.cos(yr) * math.cos(pr)
    offset = Vector((ux, uz, uy)).normalized() * (radius * 5.0)
    cam_obj.location = center + offset
    direction = center - cam_obj.location
    cam_obj.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()
    # Tight architectural studio framing inside square thumbnail
    cam_obj.data.ortho_scale = radius * 2.25


def main():
    THUMB_DIR.mkdir(parents=True, exist_ok=True)
    RENDER_DIR.mkdir(parents=True, exist_ok=True)

    scene, cam_obj = setup_scene("F1EDE5")

    levels = []
    for lp in sorted(DEMO_DIR.glob("*/Level.json")):
        lv = json.loads(lp.read_text(encoding="utf-8"))
        levels.append((lv["order"], lv["id"], lp.parent))
    levels.sort()

    for order, lid, ldir in levels:
        lv, objs, center, radius = load_puzzle_objects(scene, ldir)
        yaw = lv.get("yaw", -38)
        pitch = lv.get("pitch", 22)
        if yaw == 0 and pitch == 0:
            yaw, pitch = -38, 22
        place_camera_unity_angle(cam_obj, center, radius, yaw, pitch)

        # Render 384x384 high-crispness studio image (used for catalog sheet & downsampled to 256x256 in-game thumbnail)
        scene.render.resolution_x = 384
        scene.render.resolution_y = 384
        scene.render.filepath = str(RENDER_DIR / f"L{order:02d}_{lid}.png")
        bpy.ops.render.render(write_still=True)

        clear_puzzle_objects(objs)
        print(f"Rendered L{order:02d} {lid} (yaw={yaw}, pitch={pitch})")

    # Also render BEFORE snapshots for 6 representative matured levels from backups/catalog-pre-r03/
    before_ids = ["sisli-tepe", "dar-kavsak", "katman", "dirsek", "donemec", "basyapit"]
    for lid in before_ids:
        bdir = BACKUP_DIR / lid
        if not (bdir / "Level.json").exists():
            continue
        lv, objs, center, radius = load_puzzle_objects(scene, bdir)
        yaw = lv.get("yaw", -38)
        pitch = lv.get("pitch", 22)
        if yaw == 0 and pitch == 0:
            yaw, pitch = -38, 22
        place_camera_unity_angle(cam_obj, center, radius, yaw, pitch)
        scene.render.resolution_x = 384
        scene.render.resolution_y = 384
        scene.render.filepath = str(RENDER_DIR / f"before_{lid}.png")
        bpy.ops.render.render(write_still=True)
        clear_puzzle_objects(objs)
        print(f"Rendered BEFORE {lid}")


if __name__ == "__main__":
    main()
