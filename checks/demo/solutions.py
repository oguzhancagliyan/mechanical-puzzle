"""Enumerate paths with production C# motion and replay hints against swept geometry."""
import json
from pathlib import Path
import subprocess
import tempfile

root = Path(__file__).resolve().parents[2]
scripts = root / 'Game/Assets/Scripts'
def xyz(data):
    return 'new[]{' + ','.join(str(data[k]) for k in 'xyz') + '}'

with tempfile.TemporaryDirectory() as tmp:
    tmp = Path(tmp)
    cases = []
    for path in sorted((root/'Game/Assets/Resources/Demo').glob('*/Level.json')):
        level = json.loads(path.read_text())
        parts = level['pieces']
        solids = 'new int[][][]{' + ','.join('new[]{'+','.join(map(xyz,p['cells']))+'}' for p in parts) + '}'
        axes = 'new[]{' + ','.join(xyz(p['axis']) for p in parts) + '}'
        names = 'new[]{'+','.join(json.dumps(p['name'],ensure_ascii=False) for p in parts)+'}'
        anchors = 'new[]{'+','.join('true' if p.get('anchor') else 'false' for p in parts)+'}'
        axes2 = 'new int[][]{' + ','.join(xyz(p['axis2']) if p.get('axis2') else 'null' for p in parts) + '}'
        cases.append(f'Run("{level["id"]}",{solids},{axes},{names},{anchors},{axes2});')
    data = tmp/'Cases.cs'
    data.write_text('partial class DemoCheck {static void Main() {' + ''.join(cases) + '}}')
    exe = tmp/'demo.exe'
    subprocess.run(['mcs','-langversion:latest','-out:'+str(exe),str(data),str(Path(__file__).with_name('DemoCheck.cs')),
                    str(scripts/'Motion.cs'),str(scripts/'HintSolver.cs'),str(scripts/'HintCoordinates.cs')],check=True)
    subprocess.run(['mono',str(exe)],check=True,timeout=180)
