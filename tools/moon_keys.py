"""Build the two captive key locks from integer solids, then bevel in Blender."""
import json
import subprocess
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
ART = ROOT / 'Game/Assets/MoonKey/Art'


def part(name, color, lane, cells, fixed=False):
    axis = [0, 0, 0]
    axis[lane] = 1
    return dict(name=name, color=color, anchor=fixed, axis=dict(zip('xyz',axis)),
                cells=[dict(zip('xyz', point)) for point in sorted(cells)])


def lock(second):
    key = {(x,y,0) for x in (-4,-3,-2) for y in (-1,0,1) if (x,y)!=(-3,0)}
    key.update((x,0,0) for x in range(-1,3))
    key.add((2,-1,0))
    # Rear bridge and upper rail. The bow cannot slide through the upper rail.
    frame = {(x,y,1) for x in range(-1,2) for y in range(-3,2)}
    frame.update((x,1,0) for x in range(-1,2))
    frame.update((x,-3,z) for x in range(-1,2) for z in (-1,0))
    frame.add((0,-2,0))
    # The lower rail traps the crossbar at offsets 0 and +1.
    if second:
        frame.update((-2,-3,z) for z in (-1,0,1))
        for x in (-2,3):
            frame.update((x,-2,z) for z in range(-2,2))
            frame.update((u,-2,1) for u in range(-2,4))
    else:
        frame.update((x,-2,0) for x in (-1,))
        frame.update((-1,y,-1) for y in (-2,-1,0,1))
    parts = [part('Anahtar','FFB329',0,key),part('Gövde','9380E9',0,frame,True)]
    for x in ([1,-1] if second else [1]):
        gate = {(x,y,-1) for y in range(-1,3)}
        gate.add((x,-1,0))
        parts.append(part('Kırmızı' if x==1 else 'Mavi','FF6656' if x==1 else '53B6F5',1,gate))
    if second:
        rail = {(x,-2,-2) for x in range(-1,2)}
        rail.update((x,-2,-1) for x in (-1,0))
        parts.append(part('Yeşil','42D9B0',0,rail))
    return parts


if __name__ == '__main__':
    for index, (slug,title) in enumerate([('dawn','Ay Kapısı'),('eclipse','Tutulma')]):
        data=dict(id=slug,order=index+1,title=title,pieces=lock(index==1))
        path=ART/slug/'Level.json'
        path.write_text(json.dumps(data,indent=2,ensure_ascii=False)+'\n')
        subprocess.run(['blender','-b','--factory-startup','--python-exit-code','1',
                        '-P',str(ROOT/'tools/make_solids.py'),'--',str(path),str(path.parent)],check=True)
