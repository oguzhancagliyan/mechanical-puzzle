"""Check the Blender output actually shipped by the demo."""
from collections import Counter
import json
import math
import os
from pathlib import Path

root = Path(os.environ.get('MESH_ROOT', Path(__file__).resolve().parents[2] / 'Game/Assets/Resources/Demo'))
assert any(root.glob('*/Level.json')), root
level_ids, orders = set(), set()
total = 0
for path in sorted(root.glob('*/Level.json')):
    level = json.loads(path.read_text())
    assert level['id'] == path.parent.name and level['id'] not in level_ids
    assert level['order'] not in orders
    level_ids.add(level['id'])
    orders.add(level['order'])
    occupied = set()
    for index, part in enumerate(level['pieces']):
        cells = {tuple(cell[k] for k in 'xyz') for cell in part['cells']}
        assert not cells & occupied
        occupied.update(cells)
        assert sorted(part['axis'].values()) == [0, 0, 1]
        mesh = json.loads(path.with_name(f'Piece{index}.json').read_text())
        points = [tuple(round(x,5) for x in p) for p in zip(*[iter(mesh['positions'])]*3)]
        normals = list(zip(*[iter(mesh['normals'])]*3))
        assert len(points) == len(normals) and all(abs(math.hypot(*n)-1)<.01 for n in normals)
        ring = part.get('ring')
        if ring:
            radii = [math.hypot(x-1,y) for x,y,z in points]
            assert abs(min(radii)-ring-.60)<.02 and abs(max(radii)-ring-1.39)<.02
            assert all(abs(y)>.61 for x,y,z in points if x<1)
            assert abs(min(p[2] for p in points)+1.46)<.02 and abs(max(p[2] for p in points)+.54)<.02
        for k in range(0 if ring else 3):
            assert abs(min(p[k] for p in points)-min(c[k] for c in cells)+.5)<.02
            assert abs(max(p[k] for p in points)-max(c[k] for c in cells)-.5)<.02
        edges = Counter()
        volume = 0
        indices = mesh['indices']
        assert len(indices)%3 == 0 and 0 < len(indices)//3 <= 12000
        for ids in zip(*[iter(indices)]*3):
            a,b,c = [points[i] for i in ids]
            assert len({a,b,c}) == 3
            for u,v in ((a,b),(b,c),(c,a)):
                edges[tuple(sorted((u,v)))] += 1
            volume += sum(a[k]*(b[(k+1)%3]*c[(k+2)%3]-b[(k+2)%3]*c[(k+1)%3]) for k in range(3))/6
        solid = .79 * (2*math.pi*(ring+.995)-1.24) * .92 if ring else len(cells)
        assert set(edges.values()) == {2} and .9*solid<volume<1.01*solid, (path,index,volume)
        total += 1
print(f'{len(level_ids)} levels, {total} closed beveled meshes, valid normals and bounds')
