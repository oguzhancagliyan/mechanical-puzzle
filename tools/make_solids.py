import sys, json, os, math
import bpy
import bmesh
from mathutils import Vector

def build_mesh(cells):
    cell_set = set()
    for c in cells:
        cx = int(round(float(c['x'])))
        cy = int(round(float(c['y'])))
        cz = int(round(float(c['z'])))
        cell_set.add((cx, cy, cz))
    if not cell_set:
        raise SystemExit('piece has no cells')

    verts = {}
    vert_list = []
    faces = []

    def vert_index(p):
        key = (round(p[0], 6), round(p[1], 6), round(p[2], 6))
        idx = verts.get(key)
        if idx is None:
            idx = len(vert_list)
            verts[key] = idx
            vert_list.append(key)
        return idx

    def emit_quad(k, sign, cell):
        u = (k + 1) % 3
        v = (k + 2) % 3
        if sign > 0:
            seq = [(-1, -1), (1, -1), (1, 1), (-1, 1)]
        else:
            seq = [(-1, 1), (1, 1), (1, -1), (-1, -1)]
        idxs = []
        for su, sv in seq:
            p = [0.0, 0.0, 0.0]
            p[k] = cell[k] + sign * 0.5
            p[u] = cell[u] + su * 0.5
            p[v] = cell[v] + sv * 0.5
            idxs.append(vert_index(p))
        faces.append(idxs)

    for cell in sorted(cell_set):
        for k in range(3):
            for sign in (1, -1):
                nb = list(cell)
                nb[k] = cell[k] + sign
                nb = (nb[0], nb[1], nb[2])
                if nb in cell_set:
                    continue
                emit_quad(k, sign, cell)

    me = bpy.data.meshes.new('solid')
    me.from_pydata(vert_list, [], faces)
    me.update()
    return me

def split_ring(n):
    # Common centre (1,0). Flat parallel cut faces give the pin 0.12 clearance per side.
    steps = 80
    verts, faces = [], []
    for i in range(steps + 1):
        for radius, z in ((n+.60,-1.46),(n+1.39,-1.46),(n+1.39,-.54),(n+.60,-.54)):
            half = math.pi - math.asin(.62/radius)
            a = (2*i/steps-1)*half
            verts.append((1+radius*math.cos(a),radius*math.sin(a),z))
        if i:
            for k in range(4):
                j, l = i*4+k, i*4+(k+1)%4
                faces.append((j-4,l-4,l,j))
    faces.extend([(3,2,1,0),tuple(range(steps*4,steps*4+4))])
    mesh=bpy.data.meshes.new('split_ring')
    mesh.from_pydata(verts,[],[face[::-1] for face in faces])
    mesh.update()
    return mesh

def main():
    argv = sys.argv
    if '--' not in argv:
        raise SystemExit('Usage: blender -b --factory-startup --python-exit-code 1 -P make_solids.py -- level.json outputDir')
    args = argv[argv.index('--') + 1:]
    if len(args) < 2:
        raise SystemExit('Need level.json and outputDir')
    level_path, out_dir = args[0], args[1]
    with open(level_path, 'r', encoding='utf-8') as f:
        level = json.load(f)

    os.makedirs(out_dir, exist_ok=True)

    pieces = level.get('pieces', [])
    if not isinstance(pieces, list):
        raise SystemExit('level.json must contain a pieces array')

    for idx, piece in enumerate(pieces):
        cells = piece.get('cells', [])
        if not isinstance(cells, list) or (not cells and not piece.get('ring')):
            raise SystemExit(f'Piece {idx}: cells must be a non-empty array')

        me = split_ring(piece['ring']) if piece.get('ring') else build_mesh(cells)
        obj = bpy.data.objects.new(f'solid_{idx}', me)
        bpy.context.collection.objects.link(obj)

        # Dissolve planar seams before bevel
        bm = bmesh.new()
        bm.from_mesh(me)
        bmesh.ops.dissolve_limit(bm, verts=bm.verts[:], edges=bm.edges[:], angle_limit=math.radians(1.0))
        bm.to_mesh(me)
        bm.free()
        me.update()

        # Bevel exterior and reentrant edges
        bev = obj.modifiers.new(name='bevel', type='BEVEL')
        bev.affect = 'EDGES'
        bev.limit_method = 'ANGLE'
        bev.angle_limit = math.radians(20.0)
        bev.width = .055 if piece.get('ring') else 0.105
        bev.segments = 5
        bev.profile = 0.5
        bev.use_clamp_overlap = bool(piece.get('ring'))
        try:
            bev.harden_normals = False
        except Exception:
            pass

        if hasattr(me, 'use_auto_smooth'):
            me.use_auto_smooth = True
            me.auto_smooth_angle = math.radians(30.0)
        for p in me.polygons:
            p.use_smooth = True

        wn = obj.modifiers.new(name='weighted_normal', type='WEIGHTED_NORMAL')
        try:
            wn.keep_sharp = True
        except Exception:
            pass

        dg = bpy.context.evaluated_depsgraph_get()
        ev = obj.evaluated_get(dg)
        me_ev = ev.to_mesh()
        me_ev.calc_loop_triangles()

        loop_count = len(me_ev.loops)

        # Per-loop corner normals from the evaluated mesh (Blender 4.1+ corner_normals or Blender 4.0 split normals)
        loop_normals = []
        if hasattr(me_ev, 'corner_normals'):
            try:
                cn = me_ev.corner_normals
                for i in range(loop_count):
                    loop_normals.append(Vector((cn[i].vector.x, cn[i].vector.y, cn[i].vector.z)))
            except Exception:
                loop_normals = []
        elif hasattr(me_ev, 'calc_normals_split'):
            try:
                me_ev.calc_normals_split()
                for l in me_ev.loops:
                    loop_normals.append(l.normal.copy())
            except Exception:
                loop_normals = []

        if len(loop_normals) != loop_count:
            loop_normals = [Vector((0.0, 0.0, 1.0))] * loop_count
            for poly in me_ev.polygons:
                fn = poly.normal.copy()
                for li in poly.loop_indices:
                    loop_normals[li] = fn

        positions = []
        normals = []
        for li in range(loop_count):
            loop = me_ev.loops[li]
            v = me_ev.vertices[loop.vertex_index].co
            positions.extend([round(v.x, 6), round(v.y, 6), round(v.z, 6)])
            n = loop_normals[li]
            ln = n.length
            if ln < 1e-12:
                n = Vector((0.0, 0.0, 1.0))
            else:
                n = n / ln
            normals.extend([round(n.x, 6), round(n.y, 6), round(n.z, 6)])

        # Triangulate loop triangles directly; loop_triangles is reliable
        valid = [i for t in me_ev.loop_triangles for i in t.loops]
        tri_count = len(valid) // 3
        if tri_count < 1 or tri_count > 12000:
            raise SystemExit(f'Piece {idx} produced {tri_count} triangles, out of range')

        out_dict = {
            'positions': positions,
            'normals': normals,
            'indices': valid,
        }
        out_path = os.path.join(out_dir, f'Piece{idx}.json')
        with open(out_path, 'w', encoding='utf-8') as f:
            json.dump(out_dict, f, separators=(',', ':'))

        ev.to_mesh_clear() if hasattr(ev, 'to_mesh_clear') else None
        bpy.data.objects.remove(obj, do_unlink=True)

    raise SystemExit(0)

if __name__ == '__main__':
    main()
