from pathlib import Path
import subprocess
import sys
import tempfile
with tempfile.TemporaryDirectory() as tmp:
    code = Path(tmp) / 'Verify.cs'
    code.write_text("""using System;
class Verify {
 static int step;
 static void Check(bool b) { if (!b) throw new Exception("gesture check " + ++step); step++; }
 static void Main() {
  var s = new SlideGesture(); s.Begin(-3,0,0,10,0,5);
  Check(s.Active && s.Drag(-3,0,20)==0 && s.Drag(-2,10,0)==0);
  Check(s.Drag(-3,1,20)==0);
  Check(Math.Abs(s.Drag(-3,10,20)-1)<.001f);
  Check(Math.Abs(s.Drag(-3,5,25)+.5f)<.001f);
  s.End(-2);Check(s.Active);s.End(-3);Check(!s.Active);
  s.Begin(1,0,0,0,0,0);Check(s.Drag(1,10,10)==0);
 }
}""")
    exe = str(Path(tmp) / 'test.exe')
    subprocess.run(['mcs','-debug','-out:'+exe,'SlideGesture.cs',
                    'SlideGestureTests.cs' if sys.argv[1]=='model' else str(code)],check=True)
    result = subprocess.run(['mono','--debug',exe])
    if result.returncode:
        print("Slop is measured in pixels: compare abs(dot(startDelta, axis)) against slopPixels * sqrt(dot(axis,axis)). Divide by axis length squared only for the RETURNED world displacement.")
        sys.exit(result.returncode)
