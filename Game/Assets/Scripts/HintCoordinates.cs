using System;
using System.Collections.Generic;

public static class HintCoordinates
{
    public static IEnumerable<float> Targets(Motion state, int piece)
    {
        if (state == null) throw new ArgumentNullException(nameof(state));

        var seen = new HashSet<float>();
        var results = new List<float>();

        float left = state.ExitTarget(piece, -1);
        float right = state.ExitTarget(piece, +1);

        if (seen.Add(left)) results.Add(left);
        if (seen.Add(right)) results.Add(right);

        float min = Math.Min(left, right);
        float max = Math.Max(left, right);

        for (int i = (int)Math.Ceiling(min); i <= (int)Math.Floor(max); i++)
        {
            float value = (float)i;
            if (seen.Add(value)) results.Add(value);
        }

        for (int other = 0; other < state.Count; other++)
        {
            if (other == piece) continue;
            if (state.Removed(other)) continue;
            if (!state.SharesLane(piece, other)) continue;

            float offset = state.Offset(other);
            float frac = offset - (float)Math.Floor(offset);
            int start = (int)Math.Ceiling(min - frac);
            int end = (int)Math.Floor(max - frac);

            for (int x = start; x <= end; x++)
            {
                float value = x + frac;
                if (seen.Add(value)) results.Add(value);
            }
        }

        return results;
    }
}
