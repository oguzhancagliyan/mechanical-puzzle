from pathlib import Path
import subprocess,tempfile
root=Path(__file__).resolve().parents[2]
with tempfile.TemporaryDirectory() as tmp:
 d=Path(tmp)
 test=d/'Verify.cs'
 test.write_text("""using System;
class Verify {
 static void Need(bool x,string name){if(!x)throw new Exception(name);}
 static Motion Make(){
 return new Motion(new[]{new[]{new[]{0,0,0},new[]{0,1,0}},
   new[]{new[]{2,0,0}},new[]{new[]{2,1,0}},new[]{new[]{4,1,0}}},
   new[]{new[]{1,0,0},new[]{0,0,1},new[]{0,1,0},new[]{0,1,0}});
 }
 static void Main(){
 var g=Make();
 Need(g.Slide(0,3,out bool auto,out Motion.Contact hit)==1 && !auto,"nearest stop");
 Need(hit.Blockers==6 && hit.X==1.5f && hit.Y==0 && hit.Z==0,"both nearest blockers, correct face");
 g.Slide(0,-.5f,out auto,out hit);Need(hit.Blockers==0,"no false contact at origin");
 g.Move(1,float.MaxValue);
 g.Slide(0,3,out auto,out hit);Need(hit.Blockers==4,"removed blocker excluded");
 // Move the first piece ahead of the blocker through a free adjacent lane.
 var rewind=new Motion(new[]{new[]{new[]{0,0,0}},new[]{new[]{0,-1,0}},new[]{new[]{4,2,1}}},
     new[]{new[]{1,0,0},new[]{0,1,0},new[]{0,0,1}});
 rewind.Move(0,2f);rewind.Move(1,1f);
 Need(rewind.Slide(0,-3,out auto,out hit)==1 && hit.Blockers==2 && hit.X==.5f,
     "backward contact");
 for(int i=0;i<100;i++)g.Slide(0,2,out auto,out hit);
 long start=GC.GetAllocatedBytesForCurrentThread();
 for(int i=0;i<10000;i++)g.Slide(0,2,out auto,out hit);
 Need(GC.GetAllocatedBytesForCurrentThread()==start,"allocated during contact sweep");
 Console.WriteLine("nearest/tied blockers, face, reverse, boundaries and zero managed allocations in the blocked-slide loop passed");
 }}""")
 exe=str(d/'test.exe')
 subprocess.run(['mcs','-out:'+exe,str(root/'Game/Assets/Scripts/Motion.cs'),str(test)],check=True)
 subprocess.run(['mono',exe],check=True)
