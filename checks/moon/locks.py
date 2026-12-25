"""Replay every detent and every hint against production C# motion."""
import json
import os
import sys
from pathlib import Path
import subprocess
import tempfile

root = Path(__file__).resolve().parents[2]
assets = root / 'Game/Assets'
moon = assets / 'MoonKey'


def _load_csharp_runner():
    """Import Game Studio's hardware-aware C# runner if installed or present as sibling repo."""
    try:
        from game_studio.csharp_runner import run_csharp
        return run_csharp
    except ImportError:
        pass
    for candidate in (
        os.environ.get('GAME_STUDIO_ROOT'),
        str(root.parent / 'game-studio'),
    ):
        if not candidate:
            continue
        src_dir = Path(candidate) / 'src'
        if (src_dir / 'game_studio' / 'csharp_runner.py').is_file():
            sys.path.insert(0, str(src_dir))
            from game_studio.csharp_runner import run_csharp
            return run_csharp
    return None
def array(v):
    if isinstance(v, dict):
        return 'new[]{' + ','.join(str(v[k]) for k in 'xyz') + '}'
    return 'new[]{' + ','.join(map(array, v)) + '}'

def check_auger(cells):
    # Independent voxel oracle for the rotary joint. At each quarter turn
    # the key must fit through the actual openings in the shipped mesh data.
    key = {tuple(c[k] for k in 'xyz') for c in cells[0]}
    solid = {tuple(c[k] for k in 'xyz') for piece in cells[1:] for c in piece}
    rows = []
    for _ in range(4):
        rows.append('new[]{' + ','.join(str(all((x-step,y,z) not in solid
                                                for x,y,z in key)).lower()
                                        for step in range(7)) + '}')
        key = {(x,-z,y) for x,y,z in key}
    return 'new[]{' + ','.join(rows) + '}'


with tempfile.TemporaryDirectory() as directory:
    d = Path(directory)
    cases = []
    scene = (moon/"Moon.unity").read_text()
    assert scene.count("- level:") == 101
    for slug, length, expected in [('dawn', 2, 9), ('eclipse', 6, 26), ('shadow', 4, 21),
                                   ('tide', 6, 9), ('maze', 8, 28), ('lantern', 4, 108),
                                   ('return', 4, 14), ('twins', 5, 61), ('mosaic', 8, 139), ('orbit', 6, 176),
                                   ('echo', 6, 176), ('lift', 5, 92), ('cocoon', 7, 429), ('auger', 7, 15), ('duet', 9, 57),
                                   ('kutup', 7, 31), ('kemer', 8, 33), ('sarkac', 14, 36), ('pusula', 6, 78), ('kervan', 9, 54),
                                   ('kiragi', 6, 24), ('koz', 7, 91), ('mercan', 5, 156), ('kubbe', 8, 84), ('firtina', 9, 198),
                                   ('buzul', 9, 33), ('sarnic', 6, 83), ('can', 5, 36), ('saat', 10, 100), ('safak', 10, 422),
                                   ('usturlab', 5, 15), ('mercek', 6, 32), ('muhur', 7, 19), ('mahzen', 8, 18), ('kopru', 9, 27),
                                   ('cini', 10, 88), ('kama', 11, 60), ('terazi', 12, 41), ('kule', 13, 100), ('dolunay', 14, 433),
                                   ('emanet', 6, 48), ('nobet', 7, 96), ('iskele', 8, 80), ('medcezir', 9, 160), ('sedef', 11, 136),
                                   ('yuva', 5, 371), ('civi', 7, 265), ('soket', 8, 155), ('mengene', 9, 305), ('hazne', 10, 522),
                                   ('gezgin', 5, 151), ('kavsak', 6, 251), ('kosegen', 7, 256), ('labirent', 8, 430), ('sancak', 9, 724),
                                   ('derin', 5, 146), ('kademe', 6, 325), ('esik', 7, 628), ('dehliz', 8, 1205), ('mihrap', 9, 1501),
                                   ('galeri', 5, 198), ('sundurma', 6, 480), ('gecit', 7, 282), ('koridor', 8, 819), ('hisar', 9, 761),
                                   ('makara', 5, 39), ('denge', 6, 80), ('kefe', 7, 22), ('askida', 8, 40), ('kantar', 9, 69),
                                   ('percin', 5, 383), ('otekiyuz', 6, 1114), ('bogum', 7, 817), ('ciftemuhur', 8, 2332), ('janus', 9, 1248),
                                   ('halka', 5, 25), ('ilmek', 6, 51), ('zincir', 7, 129), ('kordugum', 8, 315), ('sonsuzluk', 9, 816),
                                   ('kefekemer', 6, 66), ('salkim', 7, 108), ('dengekapi', 7, 133), ('salinim', 9, 64), ('terazitac', 10, 106),
                                   ('ikizpercin', 7, 84), ('tersyuz', 8, 324), ('ayna', 8, 484), ('kilitliayna', 9, 1860), ('kralkapi', 10, 2412),
                                   ('dugumyolu', 6, 78), ('buka', 7, 154), ('cengel', 8, 460), ('halat', 8, 336), ('burma', 9, 992),
                                   ('rasat', 7, 103), ('goktasi', 9, 58), ('yildiztaci', 9, 171), ('aytac', 9, 1308), ('yuzuncuay', 10, 315),
                                   ('billur', 8, 1047)]:
        path = moon/'Art'/slug
        level = json.loads((path/'Level.json').read_text())
        assert level['order']==len(cases)+1 and level['id']==slug
        for asset in path.glob('*.json'):
            meta = asset.with_suffix('.json.meta').read_text().splitlines()
            guid = next(line.split()[1] for line in meta if line.startswith('guid:'))
            assert scene.count(guid)==1, asset
        pieces = level['pieces']
        cells = [p['cells'] for p in pieces]
        if slug == 'auger':
            auger_fits = check_auger(cells)
        flat = [tuple(c[k] for k in 'xyz') for group in cells for c in group]
        assert len(set(flat)) == len(flat)
        if level['order'] >= 11:
            for group in cells:
                remaining = {tuple(c[k] for k in 'xyz') for c in group}
                stack = [remaining.pop()]
                while stack:
                    cell = stack.pop()
                    for axis in range(3):
                        for sign in (-1, 1):
                            next_cell = list(cell)
                            next_cell[axis] += sign
                            neighbor = tuple(next_cell)
                            if neighbor in remaining:
                                stack.append(neighbor)
                                remaining.remove(neighbor)
                assert not remaining, (slug, "disconnected geometry", remaining)
        for i in range(len(pieces)):
            assert (path/f'Piece{i}.json').is_file()
        axes = array([p['axis'] for p in pieces])
        axes2 = array([p.get('axis2', dict(x=0,y=0,z=0)) for p in pieces])
        fixed = 'new[]{'+','.join(str(p['anchor']).lower() for p in pieces)+'}'
        model = 'null' if slug in ('orbit', 'emanet', 'nobet', 'iskele', 'medcezir', 'sedef') else f'new Motion({array(cells)},{axes},{fixed},{axes2})'
        cases.append(f'() => Run("{slug}",new MoonDrive({model},"{slug}"),{length},{expected}),')
    code = (Path(__file__).with_name('Locks.cs')).read_text()
    code = code.replace('/* fits */', auger_fits)
    (d/'Test.cs').write_text(code.replace('// CASES', '\n'.join(cases)))
    sources = [
        d/'Test.cs',
        assets/'Scripts/Motion.cs',
        moon/'MoonDrive.cs',
        moon/'MoonLinks.cs',
        moon/'MoonJournal.cs',
        moon/'KeyPath.cs',
    ]
    run_csharp = _load_csharp_runner()
    if run_csharp is not None:
        run_csharp(
            sources,
            optimize=True,
            workload='cpu',
            item_count=len(cases),
            timeout=600.0,
            prefer_backend=os.environ.get('GAME_STUDIO_CS_BACKEND') or None,
            use_build_cache=os.environ.get('GAME_STUDIO_NO_BUILD_CACHE') != '1',
        )
    else:
        subprocess.run(['mcs','-langversion:latest','-optimize+','-out:'+str(d/'test.exe'),*[str(s) for s in sources]],check=True)
        subprocess.run(['mono',str(d/'test.exe')],check=True,timeout=600)
