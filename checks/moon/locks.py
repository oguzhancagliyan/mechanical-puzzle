"""Replay every detent and every hint against production C# motion."""
import json
from pathlib import Path
import subprocess
import tempfile

root = Path(__file__).resolve().parents[2]
assets = root / 'Game/Assets'
moon = assets / 'MoonKey'
def array(v):
    if isinstance(v, dict):
        return 'new[]{' + ','.join(str(v[k]) for k in 'xyz') + '}'
    return 'new[]{' + ','.join(map(array, v)) + '}'

with tempfile.TemporaryDirectory() as directory:
    d = Path(directory)
    cases = []
    scene = (moon/"Moon.unity").read_text()
    assert scene.count("- level:") == 10
    for slug, length, expected in [('dawn', 2, 9), ('eclipse', 6, 26), ('shadow', 4, 21),
                                   ('tide', 6, 9), ('maze', 8, 28), ('lantern', 4, 108),
                                   ('return', 4, 14), ('twins', 5, 61), ('mosaic', 8, 139), ('orbit', 6, 176)]:
        path = moon/'Art'/slug
        level = json.loads((path/'Level.json').read_text())
        assert level['order']==len(cases)+1 and level['id']==slug
        for asset in path.glob('*.json'):
            meta = asset.with_suffix('.json.meta').read_text().splitlines()
            guid = next(line.split()[1] for line in meta if line.startswith('guid:'))
            assert scene.count(guid)==1, asset
        pieces = level['pieces']
        cells = [p['cells'] for p in pieces]
        flat = [tuple(c[k] for k in 'xyz') for group in cells for c in group]
        assert len(set(flat)) == len(flat)
        for i in range(len(pieces)):
            assert (path/f'Piece{i}.json').is_file()
        axes = array([p['axis'] for p in pieces])
        axes2 = array([p.get('axis2', dict(x=0,y=0,z=0)) for p in pieces])
        fixed = 'new[]{'+','.join(str(p['anchor']).lower() for p in pieces)+'}'
        model = 'null' if slug=='orbit' else f'new Motion({array(cells)},{axes},{fixed},{axes2})'
        cases.append(f'Run("{slug}",new MoonDrive({model}),{length},{expected});')
    code = (Path(__file__).with_name('Locks.cs')).read_text()
    (d/'Test.cs').write_text(code.replace('// CASES', '\n'.join(cases)))
    subprocess.run(['mcs','-langversion:latest','-out:'+str(d/'test.exe'),str(d/'Test.cs'),
                    str(assets/'Scripts/Motion.cs'),str(moon/'MoonDrive.cs'),str(moon/'KeyPath.cs')],check=True)
    subprocess.run(['mono',str(d/'test.exe')],check=True,timeout=20)
