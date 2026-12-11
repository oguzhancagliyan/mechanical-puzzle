using System;
using System.Collections.Generic;

class Locks
{
    static void Main()
    {
        // CASES
    }

    static void Run(string name, Motion start, int minimum)
    {
        var states = new Queue<Motion>();
        states.Enqueue(start);
        var seen = new HashSet<string>();
        int max = 0;
        while (states.Count > 0)
        {
            var state = states.Dequeue();
            state.ExportState(out float[] positions, out _, out _);
            if (!seen.Add(string.Join(",", positions))) continue;
            var path = state.Copy();
            int steps = 0;
            while (!path.Removed(0))
            {
                if (!KeyPath.Next(path, out var hint) || ++steps > 16) throw new Exception("Dead end");
                float delta = hint.Target - path.Offset(hint.Piece);
                // A clear pull runs to separation automatically in the view.
                if (hint.Piece == 0 && path.CanExit(0, Math.Sign(delta)) &&
                    hint.Target != path.ExitTarget(0, Math.Sign(delta))) throw new Exception("Premature stop");
                if (delta == 0 || path.Move(hint.Piece,delta)!=hint.Target) throw new Exception("Unreachable hint");
            }
            if (state == start && steps != minimum) throw new Exception(name+" opening path "+steps);
            max = Math.Max(max, steps);
            for (int i=0; i<state.Count; i++)
            for (int sign=-1; sign<=1; sign+=2)
            {
                var next = state.Copy();
                float offset = next.Offset(i);
                next.Move(i,sign);
                if (next.Removed(i) && i!=0) throw new Exception("Lost captive slider");
                if (!next.Removed(i) && next.Offset(i)!=offset) states.Enqueue(next);
            }
        }
        if (seen.Count != (name=="dawn" ? 9 : 26)) throw new Exception("Unexpected state count");
        Console.WriteLine($"{name}: {seen.Count} reachable stops, all solved, opening {minimum}, max {max}");
    }
}
