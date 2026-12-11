using System;
using System.Collections.Generic;

// Every release clicks onto a whole-cell detent. The live sweep is continuous.
// Search the same stops, including every intermediate stop along a free rail.
public static class KeyPath
{
    public readonly struct Step
    {
        public readonly int Piece, Slot;
        public readonly int Target;
        public Step(int piece, int slot, int target) { Piece = piece; Slot = slot; Target = target; }
    }

    public static bool Escaped(MoonDrive state) => state.Removed(0);

    public static bool Next(MoonDrive state, out Step step)
    {
        step = default;
        if (Escaped(state)) return false;
        var queue = new Queue<(MoonDrive state, Step first)>();
        var seen = new HashSet<string> { Key(state) };
        queue.Enqueue((state, default));
        while (queue.Count > 0)
        {
            var node = queue.Dequeue();
            for (int i = 0; i < state.Count; ++i)
            {
                if (node.state.Fixed(i) || node.state.Removed(i)) continue;
                for (int slot = 0; slot < state.AxisCount(i); slot++)
                for (int dir = -1; dir <= 1; dir += 2)
                {
                    var trial = node.state.Copy();
                    while (trial.CanSlide(i, slot, dir))
                    {
                        float before = trial.Offset(i, slot);
                        bool release=trial.CanExit(i,slot,dir);
                        float after = trial.Move(i, slot, release ? trial.ExitTarget(i,slot,dir)-before : dir);
                        if (after == before && !trial.Removed(i)) break;
                        var first = node.state == state ? new Step(i, slot, (int)Math.Round(after)) : node.first;
                        if (Escaped(trial)) { step = first; return true; }
                        if (seen.Add(Key(trial))) queue.Enqueue((trial.Copy(), first));
                        if (trial.Removed(i) || trial.Dial(i) || trial.Turning(i,slot)) break;
                    }
                }
            }
        }
        return false;
    }

    public static string Key(MoonDrive state)
    {
        var points = new char[state.Count * 2];
        points[1]=(char)(128+(int)Math.Round(state.Offset(0,1)));
        for (int i = 0; i < state.Count; i++)
        for (int slot = 0; slot < state.AxisCount(i); slot++)
        {
            int value=(int)Math.Round(state.Offset(i,slot));
            if(state.Dial(i) || state.Turning(i,slot))value &= 3;
            points[i*2+slot]=state.Removed(i)?char.MaxValue:(char)(128+value);
        }
        return new string(points);
    }
}
