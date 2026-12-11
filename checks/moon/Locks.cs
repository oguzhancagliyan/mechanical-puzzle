using System;
using System.Collections.Generic;

class Locks
{
    static void Main()
    {
        // CASES
    }

    // Golden paths are independent of the hint search. Replay the UI sweep + detach contract.
    static void Replay(Motion start, params (int piece, int slot, int delta)[] moves)
    {
        var test=start.Copy();
        foreach(var m in moves)
        {
            float from=test.Offset(m.piece,m.slot);
            float at=test.Slide(m.piece,m.slot,m.delta,out bool exit);
            if(at!=from+m.delta) throw new Exception("Blocked reference path");
            if(exit && !test.FinishExit(m.piece,m.slot,Math.Sign(m.delta)))
                throw new Exception("Exit did not detach");
        }
        if(!test.Removed(0)) throw new Exception("Key did not leave the lock");
    }

    static void Run(string name, Motion start, int minimum, int expected)
    {
        if(name=="shadow")Replay(start,(2,0,1),(3,0,-1),(4,0,-1),(0,0,-5));
        if(name=="tide")Replay(start,(2,0,-1),(0,0,-2),(2,0,1),(0,0,-2),(2,0,-1),(0,0,-2));
        if(name=="maze")Replay(start,(0,1,2),(0,0,-2),(2,0,-1),(0,1,-4),(0,0,-2),(2,0,1),(0,1,2),(0,0,-2));
        var states = new Queue<Motion>();
        states.Enqueue(start);
        var seen = new HashSet<string>();
        int max = 0;
        while (states.Count > 0)
        {
            var state = states.Dequeue();
            state.ExportState(out float[] positions, out float[] second, out _);
            if (!seen.Add(string.Join(",", positions)+":"+string.Join(",",second))) continue;
            var path = state.Copy();
            int steps = 0;
            while (!path.Removed(0))
            {
                if (!KeyPath.Next(path, out var hint) || ++steps > 16) throw new Exception("Dead end");
                float delta = hint.Target - path.Offset(hint.Piece,hint.Slot);

                // A clear pull runs to separation automatically in the view.
                if (hint.Piece == 0 && path.CanExit(0, hint.Slot, Math.Sign(delta)) &&
                    hint.Target != path.ExitTarget(0, hint.Slot, Math.Sign(delta))) throw new Exception("Premature stop");
                if (delta == 0 || path.Move(hint.Piece,hint.Slot,delta)!=hint.Target) throw new Exception("Unreachable hint");
            }
            if (state == start && steps != minimum) throw new Exception(name+" opening path "+steps);
            max = Math.Max(max, steps);
            for (int i=0; i<state.Count; i++)
            for (int slot=0; slot<state.AxisCount(i); slot++)
            for (int sign=-1; sign<=1; sign+=2)
            {
                var next = state.Copy();
                float offset = next.Offset(i,slot);
                next.Move(i,slot,sign);
                // A long swipe must not jump over any stop that blocks a sequence of short swipes.
                var fast=state.Copy();
                fast.Move(i,slot,sign*64);
                var slow=state.Copy();
                for(int n=0; n<64 && !slow.Removed(i); n++)
                {
                    float prior=slow.Offset(i,slot);
                    slow.Move(i,slot,sign);
                    if(slow.Offset(i,slot)==prior)break;
                }
                if(fast.Removed(i)!=slow.Removed(i) || fast.Offset(i,slot)!=slow.Offset(i,slot))
                    throw new Exception(name+" sweep mismatch");
                if(!next.Removed(i) && next.Offset(i,slot)!=offset)
                {
                    var reverse=next.Copy();
                    if(reverse.Move(i,slot,-sign)!=offset || reverse.Removed(i))
                        throw new Exception(name+" irreversible move");
                }
                if (next.Removed(i) && i!=0) throw new Exception("Lost captive slider");
                if (!next.Removed(i) && next.Offset(i,slot)!=offset) states.Enqueue(next);
            }
        }
        if(seen.Count!=expected) throw new Exception(name+" reachable count "+seen.Count);
        Console.WriteLine($"{name}: {seen.Count} reachable stops, all solved, opening {minimum}, max {max}");
    }
}
