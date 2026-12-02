"""C# tests for both signs, partial travel and exact geometric exits."""
from pathlib import Path
import tempfile,subprocess
root=Path(__file__).resolve().parents[2]
with tempfile.TemporaryDirectory() as tmp:
 p=Path(tmp)
 (p/'Verify.cs').write_text("""using System;
class Verify {
 static void Check(bool value,string label){if(!value)throw new Exception(label);}
 static Motion Fixture(int sign) => new Motion(
    new[]{ new[]{new[]{0,0,0}},new[]{new[]{2*sign,0,0}},new[]{new[]{-3*sign,0,0}},
           new[]{new[]{0,4,1}},new[]{new[]{0,-4,1}} },
    new[]{ new[]{1,0,0},new[]{0,1,0},new[]{0,1,0},new[]{0,0,1},new[]{0,0,1} });
 static void Main(){
  foreach(int sign in new[]{-1,1}){
   var g=Fixture(sign);
   Check(g.Slide(0,sign*.375f,out bool exit)==sign*.375f && !exit,"partial");
   Check(g.Slide(0,sign*float.MaxValue,out exit,out Motion.Contact hit)==sign && !exit,
         "nearest impact on huge drag");
   Check(hit.Blockers==2 && hit.X==sign*1.5f,"contact face and owner");
   Check(g.Slide(0,-sign*float.MaxValue,out exit,out hit)==-2*sign && !exit,"reverse across zero");
   Check(hit.Blockers==4 && hit.X==-2.5f*sign,"reverse contact face and owner");
   g.Move(1,99);
   Check(g.Removed(1) && g.CanExit(0,sign),"remove blocker and open intended rail");
   var snapshot=g.Copy();
   float boundary=g.ExitTarget(0,sign);
   Check(g.Slide(0,sign*float.MaxValue,out exit)==boundary && exit && !g.Removed(0),
         "animation boundary preserves physical body");
   Check(!g.FinishExit(0,-sign) && g.FinishExit(0,sign) && g.Removed(0),
         "only outward animation completes removal");
   Check(snapshot.Offset(0)==-2*sign && !snapshot.Removed(0),"simulation does not mutate parent");
  }
  var solo=new Motion(new[]{new[]{new[]{0,0,0}}},new[]{new[]{1,0,0}});
  Check(HintSolver.TryNext(solo,out int piece,out float target) && piece==0,"hint exists");
  Check(Math.Abs(target)==.75f,"signed hint reaches separation");
  var opposite=solo.Copy();
  Check(opposite.Move(0,-Math.Sign(target)*float.MaxValue)==-target && opposite.Won,"alternate valid exit");
  Check(solo.Move(0,target)==target && solo.Won,"hint replay");
  Console.WriteLine("Both signed contacts and exits, reversal across origin, huge drag, animation, hint and alternate solution passed.");
 }}""")
 exe=str(p/'verify.exe')
 scripts=root/'Game/Assets/Scripts'
 subprocess.run(['mcs','-langversion:latest','-out:'+exe,str(p/'Verify.cs'),
                 *map(str,(scripts/'Motion.cs',scripts/'HintSolver.cs',scripts/'HintCoordinates.cs'))],check=True)
 subprocess.run(['mono',exe],check=True)
