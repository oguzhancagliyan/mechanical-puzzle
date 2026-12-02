import json
from pathlib import Path
import subprocess
import sys
import tempfile

root = Path(__file__).resolve().parents[2]
pieces = json.loads((root / "Game/Assets/Resources/Interlock.json").read_text())["pieces"]
def xyz(v):
    return "new[]{" + ",".join(str(v[k]) for k in "xyz") + "}"

with tempfile.TemporaryDirectory() as tmp:
    test = Path(tmp) / "Verify.cs"
    text = """using System;
class Verify {
static void Need(bool ok) { if (!ok) throw new Exception("hint path mismatch"); }
static readonly int[][][] Cells=CELLS;
static readonly int[][] Axes=AXES;
static void CheckSweep(Motion state,int piece,float end) {
 double start=state.Offset(piece);
 for(int other=0;other<state.Count;other++) {
   if(other==piece || state.Removed(other)) continue;
   foreach(var a in Cells[piece]) foreach(var b in Cells[other]) {
     double lo=0,hi=1;
     for(int k=0;k<3 && lo<hi;k++) {
       double gap=a[k]+Axes[piece][k]*start - (b[k]+Axes[other][k]*(double)state.Offset(other));
       double travel=Axes[piece][k]*(end-start);
       const double inside=.99999;
       if(travel==0) { if(Math.Abs(gap)>=inside) hi=lo; continue; }
       double first=(-inside-gap)/travel,last=(inside-gap)/travel;
       lo=Math.Max(lo,Math.Min(first,last));hi=Math.Min(hi,Math.Max(first,last));
     }
     Need(lo>=hi);
   }
 }
}
static void Follow(Motion m, bool complex) {
 bool reverse=false, partial=false; int count=0;
 while (!m.Won && count++ < 40) {
   var old=m.Copy();
   Need(HintSolver.TryNext(m,out int p,out float target));
   for(int i=0;i<m.Count;i++) Need(m.Offset(i)==old.Offset(i) && m.Removed(i)==old.Removed(i));
   float delta=target-m.Offset(p); Need(delta!=0);
   reverse|=delta<0;
   float after=m.Slide(p,delta,out bool exit);
   Need(Math.Abs(after-target)<.00001f);
   CheckSweep(old,p,after);
   if(exit) { Need(m.FinishExit(p,delta>0?1:-1)); Need(m.Removed(p)); }
   else partial|=delta>0;
 }
 Need(m.Won && (!complex || (reverse && partial)));
}
static void CheckAutoExit() {
 var m=new Motion(new[]{new[]{new[]{0,0,0}}},new[]{new[]{1,0,0}});
 Need(m.Slide(0,-.2f,out bool exit)==-.2f && !exit);
 Need(m.Slide(0,-99f,out exit)==-.75f && exit && !m.Removed(0));
 Need(!m.FinishExit(0,1) && m.FinishExit(0,-1) && m.Won);
}
static void Main() {
 CheckAutoExit();
 var initial=new Motion(Cells,Axes);
 Need(initial.Count==6);
 Follow(initial.Copy(),false);
 var rng=new Random(27);
 for(int n=0;n<18;n++) {
   var m=initial.Copy();
   for(int i=0;i<18;i++) {
     int p=rng.Next(m.Count);
     float delta=(float)(rng.NextDouble()*3-1.5);
     m.Slide(p,delta,out bool exit);
     if(exit)Need(m.FinishExit(p,delta>0?1:-1));
   }
   Follow(m,false);
 }
 Console.WriteLine("Six pieces: solved from start and 18 fractional starts; replay confirmed partial, reverse and automatic removal.");
}
}"""
    cells = "new int[][][]{" + ",".join("new[]{" + ",".join(map(xyz,p["cells"])) + "}" for p in pieces) + "}"
    axes = "new[]{" + ",".join(xyz(p["axis"]) for p in pieces) + "}"
    test.write_text(text.replace("CELLS",cells).replace("AXES",axes))
    exe = str(Path(tmp) / "hint.exe")
    result = subprocess.run(["mcs","-langversion:latest","-out:"+exe,
                    str(root/"Game/Assets/Scripts/Motion.cs"),"HintSolver.cs",str(root/"Game/Assets/Scripts/HintCoordinates.cs"),
                    "HintSolverTests.cs" if sys.argv[1]=="model" else str(test)])
    if result.returncode:
        print("Use a single Move constructor (piece, value), not two constructors with identical C# signatures. Each child node inherits its parent's FIRST move; set the first move from this edge only at the root. Use MathF.Floor or an explicit cast for fractional offset calculations. Avoid redeclaration of out variables inside a method.", flush=True)
        sys.exit(result.returncode)
    subprocess.run(["mono",exe],check=True,timeout=35)
