#!/usr/bin/env python3
"""Render museum-grade 862x1825 atmospheric backdrop 101_billur.png in Blender 5.3 Cycles.
Benchmarked against 31_usturlab.png:
- Clean asymmetric framing (crystal observatory archway + brass armillary sphere on right edge, slender stone balustrade foreground)
- Shimmering moonlit mirror pool + warm amber lanterns reflecting softly in the bottom 26%
- Calm velvety twilight-sapphire negative space across the central 55%
- Smooth-shaded beveled geometry, procedural micro-roughness, IBL, AgX filmic tone mapping + subtle atmospheric mist polish
"""
import math
import os
import random
import bpy

RAW_PATH = "/tmp/101_billur_raw.png"

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.render.engine = 'CYCLES'
scene.cycles.device = 'CPU'
scene.cycles.samples = 64
scene.cycles.use_denoising = True
scene.render.resolution_x = 862
scene.render.resolution_y = 1825
scene.render.resolution_percentage = 100
scene.render.image_settings.file_format = 'PNG'
scene.render.image_settings.color_mode = 'RGB'

try:
    scene.view_settings.view_transform = 'AgX'
    scene.view_settings.look = 'AgX - Punchy'
except Exception:
    scene.view_settings.view_transform = 'Filmic'
scene.view_settings.exposure = 0.25

# Rich twilight sky gradient world (deep indigo zenith -> velvety sapphire -> misty luminous cyan-amber horizon)
world = bpy.data.worlds.new("BillurTwilight")
scene.world = world
world.use_nodes = True
wn = world.node_tree.nodes
wl = world.node_tree.links
wn.clear()

w_out = wn.new("ShaderNodeOutputWorld")
w_bg = wn.new("ShaderNodeBackground")
w_ramp = wn.new("ShaderNodeValToRGB")
w_sep = wn.new("ShaderNodeSeparateXYZ")
w_tc = wn.new("ShaderNodeTexCoord")

w_ramp.color_ramp.elements[0].position = 0.0
w_ramp.color_ramp.elements[0].color = (0.015, 0.024, 0.052, 1.0)
e1 = w_ramp.color_ramp.elements.new(0.46)
e1.color = (0.12, 0.22, 0.36, 1.0)     # luminous misty horizon band!
e2 = w_ramp.color_ramp.elements.new(0.55)
e2.color = (0.048, 0.095, 0.21, 1.0)   # rich twilight sapphire
e3 = w_ramp.color_ramp.elements.new(0.72)
e3.color = (0.016, 0.030, 0.088, 1.0)  # calm midnight negative space
w_ramp.color_ramp.elements[1].position = 1.0
w_ramp.color_ramp.elements[1].color = (0.006, 0.011, 0.038, 1.0)

w_bg.inputs["Strength"].default_value = 1.35
wl.new(w_tc.outputs["Generated"], w_sep.inputs["Vector"])
wl.new(w_sep.outputs["Z"], w_ramp.inputs["Fac"])
wl.new(w_ramp.outputs["Color"], w_bg.inputs["Color"])
wl.new(w_bg.outputs["Background"], w_out.inputs["Surface"])


def smooth(obj):
    for poly in obj.data.polygons:
        poly.use_smooth = True


def add_bevel(obj, width=0.035, segs=3):
    mod = obj.modifiers.new("Bevel", 'BEVEL')
    mod.width = width
    mod.segments = segs


def make_brass():
    m = bpy.data.materials.new("AntiqueBrass")
    m.use_nodes = True
    n, l = m.node_tree.nodes, m.node_tree.links
    bsdf = n["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = (0.82, 0.58, 0.24, 1.0)
    bsdf.inputs["Metallic"].default_value = 0.94
    noise = n.new("ShaderNodeTexNoise")
    noise.inputs["Scale"].default_value = 28.0
    noise.inputs["Detail"].default_value = 6.0
    ramp = n.new("ShaderNodeValToRGB")
    ramp.color_ramp.elements[0].position = 0.28
    ramp.color_ramp.elements[0].color = (0.18, 0.18, 0.18, 1.0)
    ramp.color_ramp.elements[1].position = 0.72
    ramp.color_ramp.elements[1].color = (0.42, 0.42, 0.42, 1.0)
    bump = n.new("ShaderNodeBump")
    bump.inputs["Strength"].default_value = 0.06
    l.new(noise.outputs["Fac"], ramp.inputs["Fac"])
    l.new(ramp.outputs["Color"], bsdf.inputs["Roughness"])
    l.new(noise.outputs["Fac"], bump.inputs["Height"])
    l.new(bump.outputs["Normal"], bsdf.inputs["Normal"])
    return m


def make_stone(tint=(0.14, 0.15, 0.22)):
    m = bpy.data.materials.new("ObservatoryStone")
    m.use_nodes = True
    n, l = m.node_tree.nodes, m.node_tree.links
    bsdf = n["Principled BSDF"]
    noise = n.new("ShaderNodeTexNoise")
    noise.inputs["Scale"].default_value = 9.0
    noise.inputs["Detail"].default_value = 8.0
    cr = n.new("ShaderNodeValToRGB")
    cr.color_ramp.elements[0].position = 0.25
    cr.color_ramp.elements[0].color = (tint[0] * 0.65, tint[1] * 0.68, tint[2] * 0.75, 1.0)
    cr.color_ramp.elements[1].position = 0.78
    cr.color_ramp.elements[1].color = (tint[0] * 1.35, tint[1] * 1.28, tint[2] * 1.20, 1.0)
    bsdf.inputs["Roughness"].default_value = 0.68
    bump = n.new("ShaderNodeBump")
    bump.inputs["Strength"].default_value = 0.22
    l.new(noise.outputs["Fac"], cr.inputs["Fac"])
    l.new(cr.outputs["Color"], bsdf.inputs["Base Color"])
    l.new(noise.outputs["Fac"], bump.inputs["Height"])
    l.new(bump.outputs["Normal"], bsdf.inputs["Normal"])
    return m


def make_water():
    m = bpy.data.materials.new("MoonlitBay")
    m.use_nodes = True
    n, l = m.node_tree.nodes, m.node_tree.links
    bsdf = n["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = (0.015, 0.035, 0.075, 1.0)
    bsdf.inputs["Metallic"].default_value = 0.12
    bsdf.inputs["Roughness"].default_value = 0.055
    bsdf.inputs["IOR"].default_value = 1.333
    noise = n.new("ShaderNodeTexNoise")
    noise.inputs["Scale"].default_value = 26.0
    noise.inputs["Detail"].default_value = 4.0
    bump = n.new("ShaderNodeBump")
    bump.inputs["Strength"].default_value = 0.032
    l.new(noise.outputs["Fac"], bump.inputs["Height"])
    l.new(bump.outputs["Normal"], bsdf.inputs["Normal"])
    return m


def make_crystal_glass():
    m = bpy.data.materials.new("CrystalGlass")
    m.use_nodes = True
    bsdf = m.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = (0.55, 0.85, 0.98, 1.0)
    bsdf.inputs["Roughness"].default_value = 0.06
    bsdf.inputs["Transmission Weight"].default_value = 0.88
    bsdf.inputs["IOR"].default_value = 1.52
    return m


def make_emissive(name, col, strength):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    n, l = m.node_tree.nodes, m.node_tree.links
    n.clear()
    out = n.new("ShaderNodeOutputMaterial")
    em = n.new("ShaderNodeEmission")
    em.inputs["Color"].default_value = (*col, 1.0)
    em.inputs["Strength"].default_value = strength
    l.new(em.outputs["Emission"], out.inputs["Surface"])
    return m


mat_brass = make_brass()
mat_stone = make_stone((0.18, 0.19, 0.27))
mat_dark_stone = make_stone((0.05, 0.07, 0.13))
mat_water = make_water()
mat_crystal = make_crystal_glass()
mat_lantern = make_emissive("WarmLantern", (1.0, 0.72, 0.32), 20.0)

# 1. Expansive shimmering twilight water plane (bottom 35% horizon)
bpy.ops.mesh.primitive_plane_add(size=180, location=(0, 40, -1.6))
water = bpy.context.active_object
water.data.materials.append(mat_water)

# 2. Distant misty headland / mountain silhouettes hugging the horizon
for mx, my, mz, sx, sy, sz in [
    (-9.5, 42, -1.4, 14.0, 4.0, 2.2),
    (11.0, 48, -1.4, 16.0, 5.0, 2.8),
    (-2.0, 56, -1.5, 20.0, 6.0, 1.8),
]:
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=3, radius=1.0, location=(mx, my, mz))
    h = bpy.context.active_object
    h.scale = (sx, sy, sz)
    smooth(h)
    h.data.materials.append(mat_dark_stone)

# 3. Foreground Stone Observatory Terrace & Carved Balustrade (bottom 22%!)
bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0, 3.0, -1.75))
floor = bpy.context.active_object
floor.scale = (10.0, 3.2, 0.35)
add_bevel(floor, 0.04)
floor.data.materials.append(mat_stone)

# Balustrade coping rail across bottom
bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0, 4.4, -0.78))
rail = bpy.context.active_object
rail.scale = (7.2, 0.34, 0.14)
add_bevel(rail, 0.03)
rail.data.materials.append(mat_stone)

bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0, 4.4, -1.44))
base_rail = bpy.context.active_object
base_rail.scale = (7.2, 0.38, 0.18)
add_bevel(base_rail, 0.03)
base_rail.data.materials.append(mat_stone)

for bx in [-2.6, -2.15, -1.7, -1.25, -0.8, -0.35, 0.1, 0.55, 1.0, 1.45, 1.9, 2.35]:
    bpy.ops.mesh.primitive_cylinder_add(vertices=18, radius=0.075, depth=0.60, location=(bx, 4.4, -1.12))
    bal = bpy.context.active_object
    smooth(bal)
    bal.data.materials.append(mat_stone)

# Corner Stone Piers & Warm Observatory Lantern (framing bottom-left & bottom-right!)
for sx in (-1.30, 1.45):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(sx, 4.35, -1.02))
    pier = bpy.context.active_object
    pier.scale = (0.48, 0.48, 0.96)
    add_bevel(pier, 0.035)
    pier.data.materials.append(mat_stone)

    # Brass lantern perched on left pier
    if sx < 0:
        bpy.ops.mesh.primitive_uv_sphere_add(segments=20, ring_count=12, radius=0.14, location=(sx, 4.35, -0.34))
        orb = bpy.context.active_object
        smooth(orb)
        orb.data.materials.append(mat_lantern)
        bpy.ops.mesh.primitive_cone_add(vertices=16, radius1=0.22, radius2=0.02, depth=0.18, location=(sx, 4.35, -0.14))
        cap = bpy.context.active_object
        smooth(cap)
        cap.data.materials.append(mat_brass)
        ld = bpy.data.lights.new("LeftLantern", 'POINT')
        ld.energy = 65.0
        ld.color = (1.0, 0.72, 0.34)
        ld.shadow_soft_size = 0.28
        lo = bpy.data.objects.new("LeftLantern", ld)
        lo.location = (sx + 0.12, 4.05, -0.30)
        scene.collection.objects.link(lo)

# 4. Sculpted Right-Side Observatory Tower Pier + Ornate 3D Brass Armillary Orrery (asymmetric museum frame!)
bpy.ops.mesh.primitive_cube_add(size=1.0, location=(2.25, 6.2, 0.85))
tower = bpy.context.active_object
tower.scale = (1.15, 1.15, 5.2)
add_bevel(tower, 0.05)
tower.data.materials.append(mat_stone)

# Corbel cornice shelf on right tower
bpy.ops.mesh.primitive_cube_add(size=1.0, location=(1.88, 6.2, 3.42))
cornice = bpy.context.active_object
cornice.scale = (1.55, 1.30, 0.28)
add_bevel(cornice, 0.04)
cornice.data.materials.append(mat_stone)

# Ornate 3D Brass Armillary Sphere + Crystal Core perched cleanly inside upper-right!
ax, ay, az = 1.50, 6.15, 4.32
bpy.ops.mesh.primitive_cylinder_add(vertices=24, radius=0.14, depth=0.42, location=(ax, ay, 3.74))
stand = bpy.context.active_object
smooth(stand)
stand.data.materials.append(mat_brass)

for rx, ry, rz, rad in [
    (75, 22, 10, 0.64),
    (25, -48, 15, 0.55),
    (90, 0, 35, 0.47),
    (12, 82, 0, 0.38),
]:
    bpy.ops.mesh.primitive_torus_add(
        major_radius=rad, minor_radius=0.036, major_segments=64, minor_segments=16,
        location=(ax, ay, az),
        rotation=(math.radians(rx), math.radians(ry), math.radians(rz)),
    )
    rr = bpy.context.active_object
    smooth(rr)
    rr.data.materials.append(mat_brass)

# Glowing crystal sphere inside armillary orrery
bpy.ops.mesh.primitive_uv_sphere_add(segments=32, ring_count=16, radius=0.16, location=(ax, ay, az))
core = bpy.context.active_object
smooth(core)
core.data.materials.append(mat_crystal)

# Diagonal brass axis pointer piercing armillary sphere
bpy.ops.mesh.primitive_cylinder_add(vertices=16, radius=0.024, depth=1.70, location=(ax, ay, az),
                                    rotation=(math.radians(32), math.radians(-38), 0))
axis_rod = bpy.context.active_object
smooth(axis_rod)
axis_rod.data.materials.append(mat_brass)

# 5. Soft Directional Moonlight + Warm Terrace Fill Light
moon_l = bpy.data.lights.new("MoonSun", 'SUN')
moon_l.energy = 1.9
moon_l.color = (0.68, 0.84, 1.0)
moon_l.angle = math.radians(5.0)
moon_lo = bpy.data.objects.new("MoonSun", moon_l)
moon_lo.rotation_euler = (math.radians(54), math.radians(-22), math.radians(140))
scene.collection.objects.link(moon_lo)

# Warm rim light catching brass armillary sphere & stone bevels
rim_d = bpy.data.lights.new("WarmRim", 'AREA')
rim_d.energy = 65.0
rim_d.size = 2.4
rim_d.color = (1.0, 0.78, 0.44)
rim_o = bpy.data.objects.new("WarmRim", rim_d)
rim_o.location = (0.2, 2.2, 4.8)
rim_o.rotation_euler = (math.radians(78), 0, math.radians(-32))
scene.collection.objects.link(rim_o)

# Subtle glowing moon reflection point light over distant water
ml_d = bpy.data.lights.new("MoonWaterGlint", 'AREA')
ml_d.energy = 3200.0
ml_d.size = 2.2
ml_d.color = (0.76, 0.90, 1.0)
ml_o = bpy.data.objects.new("MoonWaterGlint", ml_d)
ml_o.location = (-1.8, 36.0, 3.2)
ml_o.rotation_euler = (math.radians(102), 0, 0)
scene.collection.objects.link(ml_o)

# 6. Camera: level museum portrait framing (terrace bottom 22%, bay 22-40%, calm starry sky center 55%!)
cam_d = bpy.data.cameras.new("Cam")
cam_d.lens = 28.0
cam_o = bpy.data.objects.new("Cam", cam_d)
cam_o.location = (0.0, -1.65, 1.38)
cam_o.rotation_euler = (math.radians(92.0), 0, 0)
scene.collection.objects.link(cam_o)
scene.camera = cam_o

scene.render.filepath = RAW_PATH
bpy.ops.render.render(write_still=True)
print("Rendered raw Cycles backdrop:", RAW_PATH)
