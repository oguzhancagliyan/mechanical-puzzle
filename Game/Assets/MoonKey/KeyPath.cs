using System;
using System.Collections.Generic;

// Every release clicks onto a whole-cell detent. The live sweep is continuous.
// Search the same stops, including every intermediate stop along a free rail.
public static class KeyPath
{
    public readonly struct Step
    {
        public readonly int Piece;
        public readonly int Target;
        public Step(int piece, int target) { Piece = piece; Target = target; }
    }

    public static bool Escaped(Motion state) => state.Removed(0);

    public static bool Next(Motion state, out Step step)
    {
        step = default;
        if (Escaped(state)) return false;
        var queue = new Queue<(Motion state, Step first)>();
        var seen = new HashSet<string> { Key(state) };
        queue.Enqueue((state, default));
        while (queue.Count > 0)
        {
            var node = queue.Dequeue();
            for (int i = 0; i < state.Count; ++i)
            {
                if (node.state.Fixed(i) || node.state.Removed(i)) continue;
                for (int dir = -1; dir <= 1; dir += 2)
                {
                    var trial = node.state.Copy();
                    while (trial.CanSlide(i, dir))
                    {
                        float before = trial.Offset(i);
                        float after = trial.Move(i, dir);
                        if (after == before && !trial.Removed(i)) break;
                        var first = node.state == state ? new Step(i, (int)Math.Round(after)) : node.first;
                        if (Escaped(trial)) { step = first; return true; }
                        if (seen.Add(Key(trial))) queue.Enqueue((trial.Copy(), first));
                        if (trial.Removed(i)) break;
                    }
                }
            }
        }
        return false;
    }

    static string Key(Motion state)
    {
        var points = new char[state.Count];
        for (int i = 0; i < points.Length; i++)
            points[i] = state.Removed(i) ? char.MaxValue : (char)(128 + (int)Math.Round(state.Offset(i)));
        return new string(points);
    }
}
