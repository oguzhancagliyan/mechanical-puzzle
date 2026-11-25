from pathlib import Path
import subprocess
import sys
import tempfile

with tempfile.TemporaryDirectory() as tmp:
    directory=Path(tmp)
    harness=Path("GestureTest.cs")
    if sys.argv[1]=="verify":
        harness=directory/"Verify.cs"
        harness.write_text("""using System;
class Verify {static void Check(bool b){if(!b)throw new Exception("gesture assertion");}
static void Main(){var g=new SlideGesture(); g.Begin(7,100,200,30,40,5);
Check(g.Drag(3,190,280)==0);Check(g.Drag(7,102,201)==0);
Check(Math.Abs(g.Drag(7,130,240)-1)<.001);Check(Math.Abs(g.Drag(7,145,260)-.5)<.001);
Check(Math.Abs(g.Drag(7,130,240)+.5)<.001);g.End(3);Check(g.Active);
g.End(7);Check(!g.Active && g.Drag(7,100,200)==0);
g.Begin(9,0,0,0,0,2);Check(g.Drag(9,80,0)==0); Console.WriteLine("pointer ownership, slop, projection, reversal and release passed");}}""")
    exe=directory/"gesture.exe"
    subprocess.run(["mcs","-out:"+str(exe),"SlideGesture.cs",str(harness)],check=True)
    subprocess.run(["mono",str(exe)],check=True,timeout=10)
