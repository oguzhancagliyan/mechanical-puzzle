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
    subprocess.run(["mcs", "-out:" + str(output), "Motion.cs", str(test)], check=True)
    subprocess.run(["mono", str(output)], check=True, timeout=12)
