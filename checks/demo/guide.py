from pathlib import Path
import tempfile,subprocess
with tempfile.TemporaryDirectory() as tmp:
 p=Path(tmp); t=p/'Verify.cs'
 t.write_text("""using System;
class Verify { static void Main() {
 var a=GuideMath.Axis(0,0,1,900); var b=GuideMath.Axis(0,0,-1,900); var c=GuideMath.Axis(200,0,0,900);
 if(!a.Depth || !b.Depth || a.Y<=0 || b.Y>=0 || c.Depth || c.X<130 || c.X>150) throw new Exception("axis");
 var d=GuideMath.Axis(30,0,0,900);
 if(d.Depth || d.X<67 || d.X>68 || d.Y!=0) throw new Exception("minimum gain");
 if(GuideMath.Yaw(179,20,100)>-150 || GuideMath.Yaw(0,-10,100)>=0 || GuideMath.Pitch(40,10,100)>=40 || GuideMath.Pitch(70,-100,100)!=72 || GuideMath.Pitch(9,100,100)!=7) throw new Exception("orbit");
} }""")
 exe=str(p/'test.exe')
 subprocess.run(['mcs','-out:'+exe,'GuideMath.cs',str(t)],check=True)
 subprocess.run(['mono',exe],check=True)
