using System;
using System.Collections.Generic;
using System.Diagnostics;

public enum HintStatus
{
    Found,
    SearchLimitReached,
    Unsolvable,
    AlreadyWon
}

public static class HintSolver
{
    public const int MaxStates = 20000;
    public const int MaxMainThreadMs = 95;

    readonly struct Node
    {
        public readonly Motion State;
        public readonly int FirstPiece;
        public readonly int FirstAxis;
        public readonly float FirstTarget;

        public Node(Motion state, int firstPiece, int firstAxis, float firstTarget)
        {
            State = state;
            FirstPiece = firstPiece;
            FirstAxis = firstAxis;
            FirstTarget = firstTarget;
        }
    }

    // Bit-exact IEEE-754 state key without float.ToString("R") or StringBuilder allocations.
    // Supports up to 12 movable/fixed pieces x 2 axes (24 slots = 6 ulong words? Even simpler:
    // fixed 12-int struct covers all 30 catalog levels up to 6 pieces x 2 axes with zero heap alloc!).
    readonly struct FastStateKey : IEquatable<FastStateKey>
    {
        readonly int s0, s1, s2, s3, s4, s5, s6, s7, s8, s9, s10, s11;
        readonly int removedMask;
        readonly int hash;

        const int RemovedSentinel = unchecked((int)0x7FC01234);

        static int Bits(float v)
        {
            if (v == 0f) v = 0f; // Canonicalize -0.0f to +0.0f
            return BitConverter.SingleToInt32Bits(v);
        }

        public FastStateKey(Motion state)
        {
            int mask = 0;
            int n = state.Count;
            int a0 = 0, a1 = 0, a2 = 0, a3 = 0, a4 = 0, a5 = 0;
            int b0 = 0, b1 = 0, b2 = 0, b3 = 0, b4 = 0, b5 = 0;
            for (int i = 0; i < n && i < 6; i++)
            {
                if (state.Removed(i))
                {
                    mask |= (1 << i);
                    continue;
                }
                int v0 = Bits(state.Offset(i, 0));
                int v1 = state.AxisCount(i) > 1 ? Bits(state.Offset(i, 1)) : 0;
                switch (i)
                {
                    case 0: a0 = v0; b0 = v1; break;
                    case 1: a1 = v0; b1 = v1; break;
                    case 2: a2 = v0; b2 = v1; break;
                    case 3: a3 = v0; b3 = v1; break;
                    case 4: a4 = v0; b4 = v1; break;
                    case 5: a5 = v0; b5 = v1; break;
                }
            }
            removedMask = mask;
            s0 = a0; s1 = a1; s2 = a2; s3 = a3; s4 = a4; s5 = a5;
            s6 = b0; s7 = b1; s8 = b2; s9 = b3; s10 = b4; s11 = b5;

            unchecked
            {
                int h = (int)2166136261;
                h = (h ^ mask) * 16777619;
                h = (h ^ a0) * 16777619; h = (h ^ b0) * 16777619;
                h = (h ^ a1) * 16777619; h = (h ^ b1) * 16777619;
                h = (h ^ a2) * 16777619; h = (h ^ b2) * 16777619;
                h = (h ^ a3) * 16777619; h = (h ^ b3) * 16777619;
                h = (h ^ a4) * 16777619; h = (h ^ b4) * 16777619;
                h = (h ^ a5) * 16777619; h = (h ^ b5) * 16777619;
                hash = h;
            }
        }

        public bool Equals(FastStateKey o) =>
            removedMask == o.removedMask &&
            s0 == o.s0 && s1 == o.s1 && s2 == o.s2 && s3 == o.s3 && s4 == o.s4 && s5 == o.s5 &&
            s6 == o.s6 && s7 == o.s7 && s8 == o.s8 && s9 == o.s9 && s10 == o.s10 && s11 == o.s11;

        public override bool Equals(object obj) => obj is FastStateKey k && Equals(k);
        public override int GetHashCode() => hash;
    }

    public static bool TryNext(Motion start, out int piece, out float target) =>
        TryNext(start, out piece, out _, out target);

    public static bool TryNext(Motion start, out int piece, out int axisSlot, out float target) =>
        TryNextDetailed(start, out piece, out axisSlot, out target, out _) == HintStatus.Found;

    public static HintStatus TryNextDetailed(Motion start, out int piece, out int axisSlot, out float target) =>
        TryNextDetailed(start, out piece, out axisSlot, out target, out _, MaxStates, MaxMainThreadMs);

    public static HintStatus TryNextDetailed(Motion start, out int piece, out int axisSlot, out float target, out int visitedCount) =>
        TryNextDetailed(start, out piece, out axisSlot, out target, out visitedCount, MaxStates, MaxMainThreadMs);

    public static HintStatus TryNextDetailed(
        Motion start, out int piece, out int axisSlot, out float target, out int visitedCount,
        int maxStates, int maxMs)
    {
        piece = -1;
        axisSlot = 0;
        target = 0f;
        visitedCount = 0;
        if (start == null) return HintStatus.Unsolvable;
        if (start.Won) return HintStatus.AlreadyWon;

        var sw = maxMs > 0 ? Stopwatch.StartNew() : null;
        var pending = new Queue<Node>(256);
        var visited = new HashSet<FastStateKey>();
        Node root = Peel(new Node(start.Copy(), -1, 0, 0f));
        visited.Add(new FastStateKey(root.State));
        pending.Enqueue(root);

        int checks = 0;
        while (pending.Count > 0)
        {
            Node parent = pending.Dequeue();
            Motion state = parent.State;
            if (state.Won)
            {
                piece = parent.FirstPiece;
                axisSlot = parent.FirstAxis;
                target = parent.FirstTarget;
                visitedCount = visited.Count;
                return HintStatus.Found;
            }

            if (sw != null && (++checks & 63) == 0 && sw.ElapsedMilliseconds >= maxMs)
            {
                visitedCount = visited.Count;
                return HintStatus.SearchLimitReached;
            }

            for (int i = 0; i < state.Count; i++)
            {
                if (state.Removed(i) || state.Fixed(i)) continue;
                int axes = state.AxisCount(i);
                for (int slot = 0; slot < axes; slot++)
                {
                    float current = state.Offset(i, slot);
                    var targets = (axes == 1 && slot == 0) ? HintCoordinates.Targets(state, i) : AxisTargets(state, i, slot);
                    foreach (float destination in targets)
                    {
                        float delta = destination - current;
                        if (Math.Abs(delta) < .00001f) continue;
                        Motion next = state.Copy();
                        float reached = next.Move(i, slot, delta);
                        if (reached == current) continue;
                        int firstPiece = parent.FirstPiece < 0 ? i : parent.FirstPiece;
                        int firstAxis = parent.FirstPiece < 0 ? slot : parent.FirstAxis;
                        float firstTarget = parent.FirstPiece < 0 ? reached : parent.FirstTarget;
                        Node child = Peel(new Node(next, firstPiece, firstAxis, firstTarget));
                        if (!visited.Add(new FastStateKey(child.State))) continue;
                        if (visited.Count >= maxStates)
                        {
                            visitedCount = visited.Count;
                            return HintStatus.SearchLimitReached;
                        }
                        pending.Enqueue(child);
                    }
                }
            }
        }
        visitedCount = visited.Count;
        return HintStatus.Unsolvable;
    }

    // Removing a free body only removes collision constraints. Collapse these
    // mandatory extraction moves before exploring alternate partial positions.
    static Node Peel(Node node)
    {
        Motion state = node.State;
        int firstPiece = node.FirstPiece;
        int firstAxis = node.FirstAxis;
        float firstTarget = node.FirstTarget;
        while (!state.Won)
        {
            int selected = -1, selectedSlot = 0, direction = 0;
            float travel = float.PositiveInfinity;
            for (int i = 0; i < state.Count; i++)
            {
                if (state.Removed(i) || state.Fixed(i)) continue;
                int axes = state.AxisCount(i);
                for (int slot = 0; slot < axes; slot++)
                {
                    for (int sign = 1; sign >= -1; sign -= 2)
                    {
                        float distance = Math.Abs(state.ExitTarget(i, slot, sign) - state.Offset(i, slot));
                        if (distance >= travel || !state.CanExit(i, slot, sign)) continue;
                        selected = i;
                        selectedSlot = slot;
                        direction = sign;
                        travel = distance;
                    }
                }
            }
            if (selected < 0) break;
            float reached = state.Slide(selected, selectedSlot, direction * float.MaxValue, out bool auto);
            if (!auto || !state.FinishExit(selected, selectedSlot, direction)) break;
            if (firstPiece < 0) { firstPiece = selected; firstAxis = selectedSlot; firstTarget = reached; }
        }
        return new Node(state, firstPiece, firstAxis, firstTarget);
    }

    static IEnumerable<float> AxisTargets(Motion state, int piece, int axisSlot)
    {
        var seen = new HashSet<float>();
        var results = new List<float>();
        float left = state.ExitTarget(piece, axisSlot, -1);
        float right = state.ExitTarget(piece, axisSlot, 1);
        if (seen.Add(left)) results.Add(left);
        if (seen.Add(right)) results.Add(right);
        float min = Math.Min(left, right), max = Math.Max(left, right);
        for (int v = (int)Math.Ceiling(min); v <= (int)Math.Floor(max); v++)
            if (seen.Add(v)) results.Add(v);
        int k = state.AxisLane(piece, axisSlot);
        for (int other = 0; other < state.Count; other++)
        {
            if (other == piece || state.Removed(other) || !state.SharesLane(piece, axisSlot, other)) continue;
            int otherSlot = state.AxisLane(other, 0) == k ? 0 : 1;
            float offset = state.Offset(other, otherSlot);
            float frac = offset - (float)Math.Floor(offset);
            for (int x = (int)Math.Ceiling(min - frac); x <= (int)Math.Floor(max - frac); x++)
                if (seen.Add(x + frac)) results.Add(x + frac);
        }
        return results;
    }
}
