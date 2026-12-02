from pathlib import Path
import subprocess,tempfile
with tempfile.TemporaryDirectory() as tmp:
 d=Path(tmp)
 (d/'Verify.cs').write_text("""using System;using System.Linq;
public class Motion {public int Count=>3; public float Offset(int i)=>i==1 ? -.25f : 0f;
 public bool Removed(int i)=>i==2; public bool SharesLane(int a,int b)=>b==1;
 public float ExitTarget(int i,int direction)=>direction<0?-3.25f:2.5f;}
class Verify {static void Main(){
 var t=HintCoordinates.Targets(new Motion(),0).ToArray();
 foreach(float x in new[]{-3.25f,2.5f,-3,-2,-1,0,1,2,-2.25f,-.25f,1.75f})
  if(!t.Contains(x))throw new Exception("missing "+x);
 if(t.Any(x=>x< -3.25f||x>2.5f)||t.Distinct().Count()!=t.Length)throw new Exception("bounds or duplicate");
 }}""")
 exe=str(d/'verify.exe')
 subprocess.run(['mcs','-out:'+exe,'HintCoordinates.cs',str(d/'Verify.cs')],check=True)
 subprocess.run(['mono',exe],check=True)
