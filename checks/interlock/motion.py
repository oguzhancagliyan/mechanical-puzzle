"""Compile the delivered C# and assert gameplay constraints against the shipped level."""
import json
from pathlib import Path
import subprocess
import sys
import tempfile

ROOT = Path(__file__).resolve().parents[2]
DATA = ROOT / "Game/Assets/Resources/Interlock.json"

def array(value):
    if isinstance(value[0], list):
        return "new int[][]{" + ",".join(array(x) for x in value) + "}"
    return "new int[]{" + ",".join(map(str, value)) + "}"

with tempfile.TemporaryDirectory() as temp:
    output = Path(temp) / "test.exe"
    test = Path("MotionTest.cs")
    if sys.argv[1] == "acceptance":
        pieces = json.loads(DATA.read_text())["pieces"]
        xyz = lambda v: [v[k] for k in "xyz"]
        cells = "new int[][][]{" + ",".join(array([xyz(c) for c in p["cells"]]) for p in pieces) + "}"
        axes = array([xyz(p["axis"]) for p in pieces])
        test = Path(temp) / "Verifier.cs"
        test.write_text("""using System;
class Verifier {
 static void Eq(float a,float b) {if(Math.Abs(a-b)>.0002f || float.IsNaN(a))throw new Exception(a+" != "+b);}
 static void Main(){ var g=new Motion(CELLS,AXES);
 Eq(g.Move(0,100),0);Eq(g.Move(1,100),0);Eq(g.Move(2,.55f),.55f);
 Eq(g.Move(1,40),0);Eq(g.Move(2,-4),0);
 Eq(g.Move(2,999),5);if(!g.Removed(2)||g.Won)throw new Exception("early win");
 Eq(g.Move(1,.4f),.4f);Eq(g.Move(0,3),0);Eq(g.Move(1,1.1f),1.5f);
 Eq(g.Move(0,.5f),.5f);Eq(g.Move(1,-50),1f);
 Eq(g.Move(1,999),5);Eq(g.Move(0,float.NaN),.5f);Eq(g.Move(0,999),5);
 if(!g.Won)throw new Exception("not solved");Eq(g.Move(0,-999),5);
 Console.WriteLine("Shipped geometry: locked starts, fractional reversal, swept contacts and solution passed");
 }}""".replace("CELLS", cells).replace("AXES", axes))
    print("Contract: axes[p] is one-hot [1,0,0], [0,1,0] or [0,0,1]. For each cube center use c[d] + axis[d]*offset. If both transverse absolute differences are <1, limit travel by forward center gap minus 1 (or backward gap plus 1). Exit is always absolute offset 5; Offset remains 5 after removal.", flush=True)
    compiler = subprocess.run(["mcs", "-out:" + str(output), "Motion.cs", str(test)])
    passed = compiler.returncode == 0 and subprocess.run(["mono", str(output)], timeout=12).returncode == 0
    if not passed:
        print("""FINAL DESIGN REVIEW: replace previous Move, AnalyzePair and CheckExit entirely. Do not keep the earlier helpers or length limit. Use the following C# Move body verbatim with fields cells,axes,offsets,removed and property public bool Won {get; private set;}:
float cur=offsets[piece]; if(removed[piece] || float.IsNaN(delta) || float.IsInfinity(delta))return cur;
float step=Math.Min(Exit,Math.Max(0f,cur+delta))-cur;
int k=Array.IndexOf(axes[piece],1), u=(k+1)%3, v=(k+2)%3;
for(int q=0;q<cells.Length;q++){if(q==piece||removed[q])continue;
foreach(int[] a in cells[piece])foreach(int[] b in cells[q]){
float gu=b[u]+axes[q][u]*offsets[q]-a[u], gv=b[v]+axes[q][v]*offsets[q]-a[v];
if(Math.Abs(gu)>=1f || Math.Abs(gv)>=1f)continue;
float g=b[k]+axes[q][k]*offsets[q]-a[k]-cur;
if(step>0 && g>=1f)step=Math.Min(step,g-1f);
else if(step<0 && g<=-1f)step=Math.Max(step,g+1f);
}}
offsets[piece]=cur+step;if(offsets[piece]>=Exit){removed[piece]=true; Won=Array.TrueForAll(removed,r=>r);}
return offsets[piece];
Rewrite tests too: mover at (0,0,0) axis X, blocker at (2,0,0) axis Y. Move mover by .5 => .5, by 10 => 1, by -.5 => .5. Move blocker by 1 => 1; mover by 99 => 5, mover removed but Won false. Move blocker by 99 => 5, Won true. All unit cubes have side 1 and centers in integer coordinates.""", flush=True)
        sys.exit(1)
