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
    for slug, length in [('dawn', 2), ('eclipse', 6)]:
        path = moon/'Art'/slug
        level = json.loads((path/'Level.json').read_text())
        pieces = level['pieces']
        cells = [p['cells'] for p in pieces]
        flat = [tuple(c[k] for k in 'xyz') for group in cells for c in group]
        assert len(set(flat)) == len(flat)
        for i in range(len(pieces)):
            assert (path/f'Piece{i}.json').is_file()
        axes = array([p['axis'] for p in pieces])
        fixed = 'new[]{'+','.join(str(p['anchor']).lower() for p in pieces)+'}'
        cases.append(f'Run("{slug}",new Motion({array(cells)},{axes},{fixed}),{length});')
    code = (Path(__file__).with_name('Locks.cs')).read_text()
    (d/'Test.cs').write_text(code.replace('// CASES', '\n'.join(cases)))
    subprocess.run(['mcs','-langversion:latest','-out:'+str(d/'test.exe'),str(d/'Test.cs'),
                    str(assets/'Scripts/Motion.cs'),str(moon/'KeyPath.cs')],check=True)
    subprocess.run(['mono',str(d/'test.exe')],check=True,timeout=20)
