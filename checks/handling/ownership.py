from pathlib import Path
import subprocess,tempfile
with tempfile.TemporaryDirectory() as tmp:
 p=Path(tmp); q=p/'Verify.cs'
 q.write_text("""using System;
class Verify {
 static void Need(int a,int b) { if(a!=b)throw new Exception(a+" != "+b); }
 static void Main() {
 var g=new TouchOwnership();
 Need(g.Update(1,7,0),1); Need(g.Update(1,7,0),2);
 Need(g.Update(2,7,9),3); Need(g.Update(2,9,7),4);
 Need(g.Update(2,9,10),3); Need(g.Update(1,9,0),0);Need(g.Update(2,9,10),3);Need(g.Update(1,9,0),0);
 Need(g.Update(0,0,0),0);Need(g.Update(1,11,0),1);
 Need(g.Update(3,11,12),0);Need(g.Update(2,11,12),3);Need(g.Update(2,11,12),4);
 Need(g.Update(0,0,0),0);Need(g.Update(1,20,0),1);
 g.Cancel();Need(g.Update(1,20,0),0);Need(g.Update(0,0,0),0);
 Need(g.Update(1,-2,0),1);Need(g.Update(1,44,0),0);
 g.Update(0,0,0);g.Update(2,4,5);g.Update(2,4,5);
 long bytes=GC.GetAllocatedBytesForCurrentThread();
 for(int i=0;i<10000;i++) g.Update(2,5,4);
 if(GC.GetAllocatedBytesForCurrentThread()!=bytes)throw new Exception("touch loop allocates");
 Console.WriteLine("ownership, reordered pair, rebase, cancellation, lift and no managed allocations passed");
 }}""")
 ex=str(p/'test.exe')
 subprocess.run(['mcs','-out:'+ex,'TouchOwnership.cs',str(q)],check=True)
 subprocess.run(['mono',ex],check=True)
