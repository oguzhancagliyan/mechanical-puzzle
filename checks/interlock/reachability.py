"""Compare the shipped C# solver against a half-cell configuration-space search."""
from collections import deque, defaultdict
import json
from pathlib import Path
import subprocess
import tempfile

ROOT=Path(__file__).resolve().parents[2]
level=json.loads(Path(__file__).with_name("three-piece.json").read_text())["pieces"]
axes=[tuple(p["axis"][k] for k in "xyz") for p in level]
cells=[[tuple(c[k] for k in "xyz") for c in p["cells"]] for p in level]
EXIT=999 # detached sentinel, positions use half-cell units

def solid(i,offset):
    return [tuple(2*c[k]+offset*axes[i][k] for k in range(3)) for c in cells[i]]

def step(state,i,d):
    if state[i]==EXIT:return state
    lane=axes[i].index(1)
    others=[p[lane] for j,off in enumerate(state) if i!=j and off!=EXIT for p in solid(j,off)]
    current=state[i]
    if others and d>0: edge=max(others)-min(p[lane]*2 for p in cells[i])+2
    elif others: edge=min(others)-max(p[lane]*2 for p in cells[i])-2
    else: edge=d*1.5
    if (edge-current)*d<=0:
        target=current+d*.25
    else:
        target=min(edge,current+d) if d>0 else max(edge,current+d)
    x=target
    for j in range(3):
        if j==i or state[j]==EXIT:continue
        for a in solid(i,x):
            for b in solid(j,state[j]):
                if all(abs(a[k]-b[k])<2 for k in range(3)):
                    return state
    s=list(state);s[i]=EXIT if (x-edge)*d>=0 else x
    return tuple(s)

def array(vals):
    if isinstance(vals[0],(tuple,list)):
        return "new int[][]{"+",".join(array(v) for v in vals)+"}"
    return "new int[]{"+",".join(map(str,vals))+"}"

initial=(0,0,0)
paths={initial:[]}
queue=deque([initial]);parents=defaultdict(set);cases=[]
while queue:
    state=queue.popleft()
    for i in range(3):
        for d in (-1,1):
            dest=step(state,i,d)
            cases.append((state,i,d,dest))
            parents[dest].add(state)
            if dest not in paths:
                paths[dest]=paths[state]+[(i,d)]
                queue.append(dest)

solved=(EXIT,EXIT,EXIT)
assert solved in paths
can_finish={solved};queue=deque(can_finish)
while queue:
    for prev in parents[queue.popleft()]-can_finish:
        can_finish.add(prev);queue.append(prev)
assert set(paths)==can_finish, "A reachable configuration is a dead end"
with tempfile.TemporaryDirectory() as d:
    tmp=Path(d);driver=tmp/"Replay.cs";exe=tmp/"Replay.exe"
    driver.write_text("""using System;
class Replay {
 static Motion New(){return new Motion(CELLS,AXES);}
 static void Main(){string line;while((line=Console.ReadLine())!=null){var g=New();
 foreach(string word in line.Split(' ')){int v=int.Parse(word);g.Move(Math.Abs(v)-1,v>0?.5f:-.5f);}
 Console.WriteLine(Read(g,0)+","+Read(g,1)+","+Read(g,2));}}
 static int Read(Motion g,int i)=>g.Removed(i)?999:(int)(g.Offset(i)*2);
}""".replace("CELLS","new int[][][]{"+",".join(array(c) for c in cells)+"}").replace("AXES",array(axes)))
    subprocess.run(["mcs","-out:"+str(exe),str(ROOT/"Game/Assets/Scripts/Motion.cs"),str(driver)],check=True)
    moves=[" ".join(str((idx+1)*dr) for idx,dr in paths[s]+[(i,d)]) for s,i,d,_ in cases]
    actual=subprocess.check_output(["mono",str(exe)],input="\n".join(moves)+"\n",text=True).splitlines()
    assert len(actual)==len(cases)
    for line,(s,i,d,dest) in zip(actual,cases):
        assert tuple(map(int,line.split(',')))==dest,(s,i,d,dest,line)
print(f"{len(paths)} reachable half-cell states; all can finish. {len(cases)} C# transitions matched the geometry oracle.")
