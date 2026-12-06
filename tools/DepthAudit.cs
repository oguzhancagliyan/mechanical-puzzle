using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

// Deterministic multi-tier mechanical depth analyzer built directly on production Motion.cs & HintSolver.cs.
//
// Verification Tiers (explicitly separated, never conflated):
//   Tier 1: Solvability & live HintSolver.TryNext verification.
//   Tier 2: Exact mandatory metrics across ALL winning paths using provably sound Exit-Dominance
//           (skipping strictly dominated partial stops along any (piece, slot, dir) where CanExit is already true)
//           with bit-exact IEEE-754 float state keys (zero rounding collisions).
//   Tier 3: Full unpruned reachable-space dead-end verification (including suboptimal player parking).
class DepthAudit
{
    const int MaxOptimalStates = 60000;
    const int MaxDeadEndStates = 200000;
    const int MaxAugmentedStates = 200000;

    struct Edge
    {
        public int To;
        public int Piece;
        public int AxisSlot;
        public int Dir;      // +1 or -1
        public float From;
        public float Target;
        public bool Exited;
    }

    struct RevEdge
    {
        public int From;
        public bool Exited;
    }

    struct CostNode : IComparable<CostNode>
    {
        public long Cost;
        public int Node;
        public int CompareTo(CostNode other)
        {
            int c = Cost.CompareTo(other.Cost);
            return c != 0 ? c : Node.CompareTo(other.Node);
        }
    }

    struct AugItem
    {
        public ulong Key;
        public int Cost;
    }

    static int[] ParseVec(string s)
    {
        var p = s.Split(',');
        return new[] {
            int.Parse(p[0], CultureInfo.InvariantCulture),
            int.Parse(p[1], CultureInfo.InvariantCulture),
            int.Parse(p[2], CultureInfo.InvariantCulture)
        };
    }

    // Bit-exact IEEE-754 state key: normalizes -0.0f to +0.0f and encodes exact float bits (zero rounding collisions!).
    public static string ExactStateKey(Motion m)
    {
        var sb = new StringBuilder(m.Count * 10);
        for (int i = 0; i < m.Count; i++)
        {
            if (m.Removed(i)) sb.Append('x');
            else
            {
                float o0 = m.Offset(i, 0);
                if (o0 == 0f) o0 = 0f;
                sb.Append(BitConverter.SingleToInt32Bits(o0).ToString("X8", CultureInfo.InvariantCulture));
                if (m.AxisCount(i) > 1)
                {
                    float o1 = m.Offset(i, 1);
                    if (o1 == 0f) o1 = 0f;
                    sb.Append(':');
                    sb.Append(BitConverter.SingleToInt32Bits(o1).ToString("X8", CultureInfo.InvariantCulture));
                }
            }
            sb.Append(';');
        }
        return sb.ToString();
    }

    static int FreedCount(Motion m)
    {
        int f = 0;
        for (int i = 0; i < m.Count; i++) if (!m.Fixed(i) && m.Removed(i)) f++;
        return f;
    }

    // Computes valid single-drag targets for (piece, axisSlot) within the active interaction envelope
    // of remaining unremoved pieces. When useExitDominance == true, any direction where CanExit is
    // already true emits ONLY the exit move (provably dominating all partial stops in that direction).
    static void AddUnique(HashSet<int> seen, List<float> results, float v)
    {
        if (v == 0f) v = 0f;
        if (seen.Add(BitConverter.SingleToInt32Bits(v))) results.Add(v);
    }

    static List<float> AxisTargets(Motion state, int piece, int axisSlot, int minBound, int maxBound, bool useExitDominance)
    {
        var seen = new HashSet<int>();
        var results = new List<float>();

        float cur = state.Offset(piece, axisSlot);
        bool canExitNeg = state.CanExit(piece, axisSlot, -1);
        bool canExitPos = state.CanExit(piece, axisSlot, +1);
        float left = state.ExitTarget(piece, axisSlot, -1);
        float right = state.ExitTarget(piece, axisSlot, +1);

        if (canExitNeg) AddUnique(seen, results, left);
        if (canExitPos) AddUnique(seen, results, right);

        float minStop = Math.Max(Math.Min(left, right), minBound);
        float maxStop = Math.Min(Math.Max(left, right), maxBound);

        if (!useExitDominance || !canExitNeg)
        {
            int lo = (int)Math.Ceiling(minStop);
            int hi = (int)Math.Floor(Math.Min(maxStop, cur));
            for (int v = lo; v <= hi; v++) AddUnique(seen, results, (float)v);
            if (!canExitNeg && left >= minBound && left <= maxBound) AddUnique(seen, results, left);
        }
        if (!useExitDominance || !canExitPos)
        {
            int lo = (int)Math.Ceiling(Math.Max(minStop, cur));
            int hi = (int)Math.Floor(maxStop);
            for (int v = lo; v <= hi; v++) AddUnique(seen, results, (float)v);
            if (!canExitPos && right >= minBound && right <= maxBound) AddUnique(seen, results, right);
        }

        int k = state.AxisLane(piece, axisSlot);
        for (int other = 0; other < state.Count; other++)
        {
            if (other == piece || state.Removed(other) || !state.SharesLane(piece, axisSlot, other)) continue;
            int otherSlot = state.AxisLane(other, 0) == k ? 0 : 1;
            float offset = state.Offset(other, otherSlot);
            float frac = offset - (float)Math.Floor(offset);
            if (Math.Abs(frac) < 1e-6f) continue;
            for (int x = (int)Math.Ceiling(minStop - frac); x <= (int)Math.Floor(maxStop - frac); x++)
            {
                float val = x + frac;
                if (val < cur && useExitDominance && canExitNeg) continue;
                if (val > cur && useExitDominance && canExitPos) continue;
                if (val >= minBound && val <= maxBound) AddUnique(seen, results, val);
            }
        }
        return results;
    }

    static void BuildGraph(
        Motion start, int[] gMin, int[] gMax, int[][] pMin, int[][] pMax,
        bool useExitDominance, int maxStates,
        out List<Motion> states, out List<int> freedOf, out List<bool> isWin,
        out List<List<Edge>> adj, out List<List<RevEdge>> revAdj, out bool complete)
    {
        int n = start.Count;
        var idByKey = new Dictionary<string, int>(1024);
        states = new List<Motion>(1024);
        freedOf = new List<int>(1024);
        isWin = new List<bool>(1024);
        adj = new List<List<Edge>>(1024);
        revAdj = new List<List<RevEdge>>(1024);

        idByKey[ExactStateKey(start)] = 0;
        states.Add(start.Copy());
        freedOf.Add(0);
        isWin.Add(start.Won);
        adj.Add(new List<Edge>());
        revAdj.Add(new List<RevEdge>());

        complete = true;
        int head = 0;
        while (head < states.Count)
        {
            int u = head++;
            Motion s = states[u];
            if (s.Won) continue;

            var edges = adj[u];
            for (int p = 0; p < n; p++)
            {
                if (s.Removed(p) || s.Fixed(p)) continue;
                int axes = s.AxisCount(p);
                bool pieceCanExitAny = false;
                if (useExitDominance)
                {
                    for (int slot = 0; slot < axes; slot++)
                    {
                        if (s.CanExit(p, slot, -1) || s.CanExit(p, slot, +1))
                        {
                            pieceCanExitAny = true;
                            break;
                        }
                    }
                }
                for (int slot = 0; slot < axes; slot++)
                {
                    float cur = s.Offset(p, slot);
                    int lane = s.AxisLane(p, slot);
                    // Static initial-assembly interaction envelope (prevents two free pieces drifting to infinity).
                    int minB = gMin[lane] - pMax[p][lane];
                    int maxB = gMax[lane] - pMin[p][lane];
                    List<float> targets;
                    if (pieceCanExitAny)
                    {
                        // Per-Piece Exit Dominance: once piece p can exit along ANY axis/dir,
                        // removing p strictly dominates every partial move on any slot of p.
                        // Emit all valid exit moves of p (preserving axis-switch choice if multiple slots exit).
                        var exitSeen = new HashSet<int>();
                        targets = new List<float>(2);
                        if (s.CanExit(p, slot, -1)) AddUnique(exitSeen, targets, s.ExitTarget(p, slot, -1));
                        if (s.CanExit(p, slot, +1)) AddUnique(exitSeen, targets, s.ExitTarget(p, slot, +1));
                    }
                    else
                    {
                        targets = AxisTargets(s, p, slot, minB, maxB, useExitDominance);
                    }
                    var seenDest = new HashSet<int>();
                    foreach (float dest in targets)
                    {
                        float delta = dest - cur;
                        if (Math.Abs(delta) < 1e-5f) continue;
                        Motion nxt = s.Copy();
                        float reached = nxt.Move(p, slot, delta);
                        bool exited = nxt.Removed(p);
                        if (!exited && Math.Abs(reached - cur) < 1e-5f) continue;
                        string key = ExactStateKey(nxt);
                        if (!idByKey.TryGetValue(key, out int v))
                        {
                            if (states.Count >= maxStates)
                            {
                                complete = false;
                                continue;
                            }
                            v = states.Count;
                            idByKey[key] = v;
                            states.Add(nxt);
                            freedOf.Add(FreedCount(nxt));
                            isWin.Add(nxt.Won);
                            adj.Add(new List<Edge>());
                            revAdj.Add(new List<RevEdge>());
                        }
                        if (v != u && seenDest.Add(v))
                        {
                            edges.Add(new Edge
                            {
                                To = v,
                                Piece = p,
                                AxisSlot = slot,
                                Dir = delta > 0f ? 1 : -1,
                                From = cur,
                                Target = reached,
                                Exited = exited
                            });
                            revAdj[v].Add(new RevEdge { From = u, Exited = exited });
                        }
                    }
                }
            }
        }
    }

    static string Esc(string s) => s.Replace("\\", "\\\\").Replace("\"", "\\\"");

    static string AnalyzeLevel(string id, int order, string[] pieceNames, int[][][] cells, Motion start, bool skipTier3)
    {
        int n = start.Count;
        int[] gMin = { int.MaxValue, int.MaxValue, int.MaxValue };
        int[] gMax = { int.MinValue, int.MinValue, int.MinValue };
        int[][] pMin = new int[n][];
        int[][] pMax = new int[n][];
        for (int i = 0; i < n; i++)
        {
            pMin[i] = new[] { int.MaxValue, int.MaxValue, int.MaxValue };
            pMax[i] = new[] { int.MinValue, int.MinValue, int.MinValue };
            foreach (var c in cells[i])
                for (int k = 0; k < 3; k++)
                {
                    if (c[k] < gMin[k]) gMin[k] = c[k];
                    if (c[k] > gMax[k]) gMax[k] = c[k];
                    if (c[k] < pMin[i][k]) pMin[i][k] = c[k];
                    if (c[k] > pMax[i][k]) pMax[i][k] = c[k];
                }
        }

        int movableCount = start.MovableCount;
        int anchorCount = n - movableCount;
        int dualAxisCount = 0;
        var dualIdx = new int[n];
        for (int i = 0; i < n; i++)
        {
            if (!start.Fixed(i) && start.AxisCount(i) > 1) dualIdx[i] = dualAxisCount++;
            else dualIdx[i] = -1;
        }

        int startExits = 0;
        for (int i = 0; i < n; i++)
        {
            if (start.Fixed(i)) continue;
            bool can = false;
            for (int slot = 0; slot < start.AxisCount(i); slot++)
                if (start.CanExit(i, slot, -1) || start.CanExit(i, slot, 1)) { can = true; break; }
            if (can) startExits++;
        }

        // TIER 2: Exit-Dominance Reduced Optimal Graph (provably exact for all winning-path minimum metrics!)
        BuildGraph(start, gMin, gMax, pMin, pMax, true, MaxOptimalStates,
            out var states, out var freedOf, out var isWin, out var adj, out var revAdj, out bool optimalGraphComplete);

        int V = states.Count;
        const int INF = 1000000;
        var canWin = new bool[V];
        var remPrep = new int[V];
        for (int i = 0; i < V; i++) remPrep[i] = INF;
        var dq = new LinkedList<int>();
        for (int i = 0; i < V; i++)
            if (isWin[i]) { canWin[i] = true; remPrep[i] = 0; dq.AddLast(i); }
        while (dq.Count > 0)
        {
            int v = dq.First.Value; dq.RemoveFirst();
            int dv = remPrep[v];
            foreach (var e in revAdj[v])
            {
                int w = e.Exited ? 0 : 1;
                if (dv + w < remPrep[e.From])
                {
                    remPrep[e.From] = dv + w;
                    canWin[e.From] = true;
                    if (w == 0) dq.AddFirst(e.From); else dq.AddLast(e.From);
                }
            }
        }

        bool solvable = canWin[0];
        int optimalDeadEnds = 0;
        for (int i = 0; i < V; i++) if (!canWin[i]) optimalDeadEnds++;

        // TIER 3: Full Unpruned Dead-End Verification (checks suboptimal player parking too!)
        bool deadEndSearchComplete = false;
        int fullReachableStates = V;
        int fullDeadEnds = -1;
        if (!skipTier3)
        {
            BuildGraph(start, gMin, gMax, pMin, pMax, false, MaxDeadEndStates,
                out var fStates, out _, out var fWin, out _, out var fRev, out deadEndSearchComplete);
            int FV = fStates.Count;
            fullReachableStates = FV;
            if (deadEndSearchComplete)
            {
                var fCanWin = new bool[FV];
                var fq = new Queue<int>();
                for (int i = 0; i < FV; i++) if (fWin[i]) { fCanWin[i] = true; fq.Enqueue(i); }
                while (fq.Count > 0)
                {
                    int v = fq.Dequeue();
                    foreach (var e in fRev[v])
                        if (!fCanWin[e.From]) { fCanWin[e.From] = true; fq.Enqueue(e.From); }
                }
                int d = 0;
                for (int i = 0; i < FV; i++) if (!fCanWin[i]) d++;
                fullDeadEnds = d;
            }
        }

        // Shortest total moves + Pre1 + PostAll on Tier 2 optimal graph
        var distMoves = new int[V];
        var parentNode = new int[V];
        var parentEdge = new int[V];
        for (int i = 0; i < V; i++) { distMoves[i] = INF; parentNode[i] = -1; parentEdge[i] = -1; }
        var q = new Queue<int>();
        distMoves[0] = 0; q.Enqueue(0);
        int winShortestNode = -1;
        while (q.Count > 0)
        {
            int u = q.Dequeue();
            if (isWin[u] && winShortestNode < 0) winShortestNode = u;
            var edges = adj[u];
            for (int ei = 0; ei < edges.Count; ei++)
            {
                int v = edges[ei].To;
                if (distMoves[v] > distMoves[u] + 1)
                {
                    distMoves[v] = distMoves[u] + 1;
                    parentNode[v] = u;
                    parentEdge[v] = ei;
                    q.Enqueue(v);
                }
            }
        }
        int minTotalMoves = winShortestNode >= 0 ? distMoves[winShortestNode] : -1;

        int minPrepBeforeFirstExit = INF;
        int postFirstExitMinPrepAll = INF;
        for (int u = 0; u < V; u++)
        {
            if (freedOf[u] != 0 || distMoves[u] >= INF) continue;
            foreach (var e in adj[u])
            {
                if (e.Exited && canWin[e.To] && freedOf[e.To] == 1)
                {
                    if (distMoves[u] < minPrepBeforeFirstExit) minPrepBeforeFirstExit = distMoves[u];
                    if (remPrep[e.To] < postFirstExitMinPrepAll) postFirstExitMinPrepAll = remPrep[e.To];
                }
            }
        }
        if (minPrepBeforeFirstExit >= INF) minPrepBeforeFirstExit = -1;
        if (postFirstExitMinPrepAll >= INF) postFirstExitMinPrepAll = -1;

        // Easiest solution: lexicographically minimize (prep_moves, total_moves)
        var bestCost = new long[V];
        var easyParent = new int[V];
        var easyEdge = new int[V];
        for (int i = 0; i < V; i++) { bestCost[i] = long.MaxValue; easyParent[i] = -1; easyEdge[i] = -1; }
        var pq = new SortedSet<CostNode>();
        bestCost[0] = 0;
        pq.Add(new CostNode { Cost = 0, Node = 0 });
        int winEasiestNode = -1;
        while (pq.Count > 0)
        {
            var top = pq.Min; pq.Remove(top);
            int u = top.Node;
            if (top.Cost != bestCost[u]) continue;
            if (isWin[u]) { winEasiestNode = u; break; }
            var edges = adj[u];
            for (int ei = 0; ei < edges.Count; ei++)
            {
                var e = edges[ei];
                if (!canWin[e.To]) continue;
                long nc = top.Cost + (e.Exited ? 0L : 10000L) + 1L;
                if (nc < bestCost[e.To])
                {
                    bestCost[e.To] = nc;
                    easyParent[e.To] = u;
                    easyEdge[e.To] = ei;
                    pq.Add(new CostNode { Cost = nc, Node = e.To });
                }
            }
        }

        int minPrepMoves = winEasiestNode >= 0 ? (int)(bestCost[winEasiestNode] / 10000L) : -1;
        int easiestTotalMoves = winEasiestNode >= 0 ? (int)(bestCost[winEasiestNode] % 10000L) : -1;
        var shortestSteps = ReconstructPath(winShortestNode, parentNode, parentEdge, adj);
        var easiestSteps = ReconstructPath(winEasiestNode, easyParent, easyEdge, adj);

        int maxFreeChainEasiest = 0, curChain = 0, postFirstExitPrepEasiest = 0;
        bool seenFirstExit = false;
        foreach (var e in easiestSteps)
        {
            if (e.Exited) { seenFirstExit = true; curChain++; if (curChain > maxFreeChainEasiest) maxFreeChainEasiest = curChain; }
            else { curChain = 0; if (seenFirstExit) postFirstExitPrepEasiest++; }
        }

        // Mandatory reversals (0-1 BFS on (state, dirMask))
        int mandatoryReversals = -1;
        bool revExact = false;
        if (solvable)
        {
            var slotBase = new int[n];
            int totalSlots = 0;
            for (int i = 0; i < n; i++) { slotBase[i] = totalSlots; if (!start.Fixed(i)) totalSlots += start.AxisCount(i); }
            if (totalSlots <= 16)
            {
                var rDist = new Dictionary<ulong, int>(4096);
                var rDq = new LinkedList<AugItem>();
                rDist[0UL] = 0; rDq.AddFirst(new AugItem { Key = 0UL, Cost = 0 });
                revExact = optimalGraphComplete;
                bool capHit = false;
                while (rDq.Count > 0)
                {
                    var cur = rDq.First.Value; rDq.RemoveFirst();
                    if (rDist[cur.Key] != cur.Cost) continue;
                    int u = (int)(cur.Key >> 32);
                    uint dMask = (uint)(cur.Key & 0xFFFFFFFFu);
                    if (isWin[u]) { mandatoryReversals = cur.Cost; break; }
                    foreach (var e in adj[u])
                    {
                        if (!canWin[e.To]) continue;
                        int bitPos = (slotBase[e.Piece] + e.AxisSlot) * 2;
                        uint prevDir = (dMask >> bitPos) & 3u;
                        uint curDir = e.Dir > 0 ? 1u : 2u;
                        int w = (prevDir != 0u && prevDir != curDir) ? 1 : 0;
                        uint nm = (dMask & ~(3u << bitPos)) | (curDir << bitPos);
                        ulong nk = ((ulong)(uint)e.To << 32) | nm;
                        int nc = cur.Cost + w;
                        if (!rDist.TryGetValue(nk, out int old) || nc < old)
                        {
                            if (!rDist.ContainsKey(nk) && rDist.Count >= MaxAugmentedStates) { capHit = true; break; }
                            rDist[nk] = nc;
                            if (w == 0) rDq.AddFirst(new AugItem { Key = nk, Cost = nc }); else rDq.AddLast(new AugItem { Key = nk, Cost = nc });
                        }
                    }
                    if (capHit) { revExact = false; break; }
                }
            }
        }

        // Mandatory axis switches (0-1 BFS on (state, axisMask))
        int mandatoryAxisSwitches = 0;
        bool axisExact = optimalGraphComplete;
        if (solvable && dualAxisCount > 0 && dualAxisCount <= 12)
        {
            mandatoryAxisSwitches = -1;
            var aDist = new Dictionary<ulong, int>(4096);
            var aDq = new LinkedList<AugItem>();
            aDist[0UL] = 0; aDq.AddFirst(new AugItem { Key = 0UL, Cost = 0 });
            bool capHit = false;
            while (aDq.Count > 0)
            {
                var cur = aDq.First.Value; aDq.RemoveFirst();
                if (aDist[cur.Key] != cur.Cost) continue;
                int u = (int)(cur.Key >> 32);
                uint aMask = (uint)(cur.Key & 0xFFFFFFFFu);
                if (isWin[u]) { mandatoryAxisSwitches = cur.Cost; break; }
                foreach (var e in adj[u])
                {
                    if (!canWin[e.To]) continue;
                    int dIdx = dualIdx[e.Piece];
                    int w = 0; uint nm = aMask;
                    if (dIdx >= 0)
                    {
                        int bitPos = dIdx * 2;
                        uint prevA = (aMask >> bitPos) & 3u;
                        uint curA = e.AxisSlot == 0 ? 1u : 2u;
                        if (prevA != 0u && prevA != curA) w = 1;
                        nm = (aMask & ~(3u << bitPos)) | (curA << bitPos);
                    }
                    ulong nk = ((ulong)(uint)e.To << 32) | nm;
                    int nc = cur.Cost + w;
                    if (!aDist.TryGetValue(nk, out int old) || nc < old)
                    {
                        if (!aDist.ContainsKey(nk) && aDist.Count >= MaxAugmentedStates) { capHit = true; break; }
                        aDist[nk] = nc;
                        if (w == 0) aDq.AddFirst(new AugItem { Key = nk, Cost = nc }); else aDq.AddLast(new AugItem { Key = nk, Cost = nc });
                    }
                }
                if (capHit) { axisExact = false; break; }
            }
        }

        // Mandatory piece revisits (0-1 BFS on (state, lastPiece, movedMask))
        int mandatoryRevisits = -1;
        bool revisitExact = false;
        if (solvable && n <= 12)
        {
            var vDist = new Dictionary<ulong, int>(4096);
            var vDq = new LinkedList<AugItem>();
            vDist[0UL] = 0; vDq.AddFirst(new AugItem { Key = 0UL, Cost = 0 });
            revisitExact = optimalGraphComplete;
            bool capHit = false;
            while (vDq.Count > 0)
            {
                var cur = vDq.First.Value; vDq.RemoveFirst();
                if (vDist[cur.Key] != cur.Cost) continue;
                int u = (int)(cur.Key >> 32);
                int lastP = (int)((cur.Key >> 16) & 0xFu) - 1;
                uint movedMask = (uint)(cur.Key & 0xFFFFu);
                if (isWin[u]) { mandatoryRevisits = cur.Cost; break; }
                foreach (var e in adj[u])
                {
                    if (!canWin[e.To]) continue;
                    bool alreadyMoved = ((movedMask >> e.Piece) & 1u) != 0u;
                    int w = (lastP >= 0 && e.Piece != lastP && alreadyMoved) ? 1 : 0;
                    uint nm = movedMask | (1u << e.Piece);
                    ulong nk = ((ulong)(uint)e.To << 32) | ((ulong)(uint)(e.Piece + 1) << 16) | nm;
                    int nc = cur.Cost + w;
                    if (!vDist.TryGetValue(nk, out int old) || nc < old)
                    {
                        if (!vDist.ContainsKey(nk) && vDist.Count >= MaxAugmentedStates) { capHit = true; break; }
                        vDist[nk] = nc;
                        if (w == 0) vDq.AddFirst(new AugItem { Key = nk, Cost = nc }); else vDq.AddLast(new AugItem { Key = nk, Cost = nc });
                    }
                }
                if (capHit) { revisitExact = false; break; }
            }
        }

        // TIER 1: Live HintSolver verification
        bool hintSolverOk = true;
        int hintSolverSteps = 0;
        {
            Motion sim = start.Copy();
            while (!sim.Won && hintSolverSteps < 45)
            {
                if (!HintSolver.TryNext(sim, out int hp, out int hslot, out float htarget))
                {
                    hintSolverOk = false;
                    break;
                }
                sim.Move(hp, hslot, htarget - sim.Offset(hp, hslot));
                hintSolverSteps++;
            }
            if (!sim.Won) hintSolverOk = false;
        }

        string pattern = BuildPattern(easiestSteps);
        bool tier2Exact = optimalGraphComplete && revExact && axisExact && revisitExact;

        var sb = new StringBuilder();
        sb.Append("{");
        sb.Append($"\"id\":\"{Esc(id)}\",\"order\":{order},");
        sb.Append($"\"pieces\":{n},\"movable\":{movableCount},\"anchors\":{anchorCount},\"dual_axis\":{dualAxisCount},");
        sb.Append($"\"start_exits\":{startExits},\"start_exit_ratio\":{(movableCount > 0 ? (double)startExits / movableCount : 0.0).ToString("0.###", CultureInfo.InvariantCulture)},");
        // Separate verification tiers explicitly
        sb.Append($"\"solvable\":{(solvable ? "true" : "false")},\"hint_solver_ok\":{(hintSolverOk ? "true" : "false")},\"hint_solver_steps\":{hintSolverSteps},");
        sb.Append($"\"tier2_exact_mandatory\":{(tier2Exact ? "true" : "false")},\"optimal_graph_complete\":{(optimalGraphComplete ? "true" : "false")},\"optimal_states\":{V},\"optimal_dead_ends\":{optimalDeadEnds},");
        sb.Append($"\"tier3_exact_dead_ends\":{(deadEndSearchComplete ? "true" : "false")},\"reachable_states\":{fullReachableStates},\"dead_ends\":{(deadEndSearchComplete ? fullDeadEnds : -1)},");
        sb.Append($"\"search_complete\":{((tier2Exact && deadEndSearchComplete) ? "true" : "false")},");
        sb.Append($"\"min_prep_before_first_exit\":{(optimalGraphComplete ? minPrepBeforeFirstExit : -1)},");
        sb.Append($"\"min_total_moves\":{(optimalGraphComplete ? minTotalMoves : -1)},");
        sb.Append($"\"min_prep_moves\":{(optimalGraphComplete ? minPrepMoves : -1)},");
        sb.Append($"\"easiest_total_moves\":{(optimalGraphComplete ? easiestTotalMoves : -1)},");
        sb.Append($"\"mandatory_partial_moves\":{(optimalGraphComplete ? minPrepMoves : -1)},");
        sb.Append($"\"mandatory_reversals\":{(revExact ? mandatoryReversals : -1)},");
        sb.Append($"\"mandatory_axis_switches\":{(axisExact ? mandatoryAxisSwitches : -1)},");
        sb.Append($"\"mandatory_revisits\":{(revisitExact ? mandatoryRevisits : -1)},");
        sb.Append($"\"post_first_exit_min_prep_all\":{(optimalGraphComplete ? postFirstExitMinPrepAll : -1)},");
        sb.Append($"\"post_first_exit_prep_easiest\":{postFirstExitPrepEasiest},");
        sb.Append($"\"max_free_extraction_chain\":{maxFreeChainEasiest},");
        sb.Append($"\"pattern\":\"{Esc(pattern)}\",");
        sb.Append($"\"shortest_path\":{FormatSteps(shortestSteps, pieceNames)},");
        sb.Append($"\"easiest_path\":{FormatSteps(easiestSteps, pieceNames)}");
        sb.Append("}");
        return sb.ToString();
    }

    static List<Edge> ReconstructPath(int winNode, int[] parentNode, int[] parentEdge, List<List<Edge>> adj)
    {
        var steps = new List<Edge>();
        if (winNode < 0) return steps;
        int cur = winNode;
        while (parentNode[cur] >= 0)
        {
            int p = parentNode[cur];
            steps.Add(adj[p][parentEdge[cur]]);
            cur = p;
        }
        steps.Reverse();
        return steps;
    }

    static string BuildPattern(List<Edge> steps)
    {
        var parts = new List<string>(steps.Count);
        var seen = new HashSet<int>();
        var lastAxis = new Dictionary<int, int>();
        int lastPiece = -1;
        foreach (var e in steps)
        {
            bool revisit = lastPiece >= 0 && e.Piece != lastPiece && seen.Contains(e.Piece);
            bool axisSwitch = lastAxis.TryGetValue(e.Piece, out int pa) && pa != e.AxisSlot;
            string tok = (revisit ? "R" : "") + (axisSwitch ? "A" : "") + (e.Exited ? "E" : "P");
            parts.Add(tok);
            seen.Add(e.Piece);
            lastAxis[e.Piece] = e.AxisSlot;
            lastPiece = e.Piece;
        }
        return string.Join("-", parts);
    }

    static string FormatSteps(List<Edge> steps, string[] names)
    {
        var sb = new StringBuilder("[");
        for (int i = 0; i < steps.Count; i++)
        {
            if (i > 0) sb.Append(",");
            var e = steps[i];
            string pname = (e.Piece >= 0 && e.Piece < names.Length) ? names[e.Piece] : ("P" + e.Piece);
            sb.Append($"{{\"piece\":{e.Piece},\"name\":\"{Esc(pname)}\",\"slot\":{e.AxisSlot},\"dir\":{e.Dir},\"from\":{e.From.ToString("0.##", CultureInfo.InvariantCulture)},\"to\":{e.Target.ToString("0.##", CultureInfo.InvariantCulture)},\"exit\":{(e.Exited ? "true" : "false")}}}");
        }
        sb.Append("]");
        return sb.ToString();
    }

    static void Main(string[] args)
    {
        bool skipTier3 = args.Length > 1 && args[1] == "--fast";
        foreach (var line in File.ReadAllLines(args[0]))
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            var top = line.Split(new[] { "::" }, StringSplitOptions.None);
            string id = top[0];
            int order = int.Parse(top[1], CultureInfo.InvariantCulture);
            var pStrs = top[2].Split('#');
            var axes = new int[pStrs.Length][];
            var axes2 = new int[pStrs.Length][];
            var cells = new int[pStrs.Length][][];
            var anchors = new bool[pStrs.Length];
            var names = new string[pStrs.Length];
            for (int i = 0; i < pStrs.Length; i++)
            {
                var kv = pStrs[i].Split('|');
                axes[i] = ParseVec(kv[0]);
                var cStrs = kv[1].Split(';');
                cells[i] = new int[cStrs.Length][];
                for (int j = 0; j < cStrs.Length; j++) cells[i][j] = ParseVec(cStrs[j]);
                anchors[i] = kv[2] == "1";
                axes2[i] = kv[3].Length > 0 ? ParseVec(kv[3]) : null;
                names[i] = kv.Length > 4 ? kv[4] : ("P" + i);
            }
            var m = new Motion(cells, axes, anchors, axes2);
            Console.WriteLine(AnalyzeLevel(id, order, names, cells, m, skipTier3));
        }
    }
}
