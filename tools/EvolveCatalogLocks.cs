using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

// Multi-Profile Evolutionary Beam Designer for Product Review 03 Catalog Maturation.
// Supports 0/1 anchors and 0/1/2 dual-axis pieces with Per-Piece Exit Dominance evaluation,
// strict 2-manifold geometry, open silhouette (0.26..0.46 fill), all-3-axes coverage,
// and exact Tier-2 mandatory metrics (Pre1, MinM, Prep, PostAll, Rev, AxSw, Rvis).
class EvolveCatalogLocks
{
    const int Grid = 5;
    static readonly int[,] Dirs6 = { {1,0,0},{-1,0,0},{0,1,0},{0,-1,0},{0,0,1},{0,0,-1} };
    static readonly int[][] Axes3 = { new[]{1,0,0}, new[]{0,1,0}, new[]{0,0,1} };

    struct Edge { public int To, Piece, Slot, Dir; public bool Exited; }
    struct RevEdge { public int From; public bool Exited; }
    struct AugItem { public ulong Key; public int Cost; }

    sealed class Candidate
    {
        public int[,,] Voxels;
        public int[] AxisIdx;
        public int[] Axis2Idx; // -1 if 1-axis
        public bool[] Anchors;
        public double Fill;
        public int StartExits, Pre1, MinMoves, MinPrep, PostAll, Revisits, Reversals, AxisSwitches, States;
        public double Score;
        public string Sig;
        public string Profile;
    }

    static bool IsConnected6(List<int[]> cells)
    {
        int n = cells.Count;
        if (n <= 1) return true;
        var vis = new bool[n];
        var q = new Queue<int>();
        vis[0] = true; q.Enqueue(0);
        int seen = 1;
        while (q.Count > 0)
        {
            int u = q.Dequeue();
            var a = cells[u];
            for (int v = 0; v < n; v++)
            {
                if (vis[v]) continue;
                var b = cells[v];
                if (Math.Abs(a[0] - b[0]) + Math.Abs(a[1] - b[1]) + Math.Abs(a[2] - b[2]) == 1)
                { vis[v] = true; seen++; q.Enqueue(v); }
            }
        }
        return seen == n;
    }

    static bool MaskConnected6(int mask)
    {
        if (mask == 0) return true;
        int start = 0;
        while (((mask >> start) & 1) == 0) start++;
        int seen = 1 << start, frontier = seen;
        while (frontier != 0)
        {
            int next = 0;
            for (int b = 0; b < 8; b++)
            {
                if (((frontier >> b) & 1) == 0) continue;
                int n1 = b ^ 1, n2 = b ^ 2, n3 = b ^ 4;
                if (((mask >> n1) & 1) != 0 && ((seen >> n1) & 1) == 0) next |= (1 << n1);
                if (((mask >> n2) & 1) != 0 && ((seen >> n2) & 1) == 0) next |= (1 << n2);
                if (((mask >> n3) & 1) != 0 && ((seen >> n3) & 1) == 0) next |= (1 << n3);
            }
            seen |= next; frontier = next;
        }
        return seen == mask;
    }

    static bool IsManifoldCells(List<int[]> cells)
    {
        if (!IsConnected6(cells)) return false;
        var occ = new bool[7, 7, 7];
        foreach (var c in cells) occ[c[0] + 1, c[1] + 1, c[2] + 1] = true;
        for (int x = 0; x < 6; x++)
        for (int y = 0; y < 6; y++)
        for (int z = 0; z < 6; z++)
        {
            if (occ[x,y,z] == occ[x+1,y+1,z] && occ[x+1,y,z] == occ[x,y+1,z] && occ[x,y,z] != occ[x+1,y,z]) return false;
            if (occ[x,y,z] == occ[x+1,y,z+1] && occ[x+1,y,z] == occ[x,y,z+1] && occ[x,y,z] != occ[x+1,y,z]) return false;
            if (occ[x,y,z] == occ[x,y+1,z+1] && occ[x,y+1,z] == occ[x,y,z+1] && occ[x,y,z] != occ[x,y+1,z]) return false;
            int mask = 0;
            for (int i = 0; i < 8; i++)
                if (occ[x + (i & 1), y + ((i >> 1) & 1), z + ((i >> 2) & 1)]) mask |= (1 << i);
            if (!MaskConnected6(mask) || !MaskConnected6(0xFF ^ mask)) return false;
        }
        var bg = new bool[7, 7, 7];
        var q = new Queue<int>();
        bg[0, 0, 0] = true; q.Enqueue(0);
        int bgCount = 1;
        while (q.Count > 0)
        {
            int idx = q.Dequeue();
            int cx = idx / 49, cy = (idx / 7) % 7, cz = idx % 7;
            for (int d = 0; d < 6; d++)
            {
                int nx = cx + Dirs6[d, 0], ny = cy + Dirs6[d, 1], nz = cz + Dirs6[d, 2];
                if (nx < 0 || nx >= 7 || ny < 0 || ny >= 7 || nz < 0 || nz >= 7) continue;
                if (occ[nx, ny, nz] || bg[nx, ny, nz]) continue;
                bg[nx, ny, nz] = true; bgCount++;
                q.Enqueue(nx * 49 + ny * 7 + nz);
            }
        }
        return bgCount + cells.Count == 343;
    }

    static bool IsManifoldPiece(List<int[]> cells)
    {
        if (cells.Count < 4 || cells.Count > 14) return false;
        return IsManifoldCells(cells);
    }

    static string ExactKey(Motion m)
    {
        var sb = new StringBuilder(m.Count * 6);
        for (int i = 0; i < m.Count; i++)
        {
            if (m.Removed(i)) sb.Append('x');
            else
            {
                int o0 = (int)Math.Round(m.Offset(i, 0));
                sb.Append(o0);
                if (m.AxisCount(i) > 1)
                {
                    sb.Append(':');
                    sb.Append((int)Math.Round(m.Offset(i, 1)));
                }
            }
            sb.Append(',');
        }
        return sb.ToString();
    }

    static bool Evaluate(int[,,] g, int[] axisIdx, int[] axis2Idx, bool[] anchors, string profile, bool computeExtra, out Candidate cand)
    {
        cand = null;
        int n = axisIdx.Length;
        var pLists = new List<int[]>[n];
        for (int i = 0; i < n; i++) pLists[i] = new List<int[]>(10);
        int totalVoxels = 0;
        int minX = 9, maxX = -1, minY = 9, maxY = -1, minZ = 9, maxZ = -1;
        for (int x = 0; x < Grid; x++)
        for (int y = 0; y < Grid; y++)
        for (int z = 0; z < Grid; z++)
        {
            int p = g[x, y, z];
            if (p < 0) continue;
            pLists[p].Add(new[] { x, y, z });
            totalVoxels++;
            if (x < minX) minX = x; if (x > maxX) maxX = x;
            if (y < minY) minY = y; if (y > maxY) maxY = y;
            if (z < minZ) minZ = z; if (z > maxZ) maxZ = z;
        }
        if ((maxX - minX + 1) < 3 || (maxY - minY + 1) < 3 || (maxZ - minZ + 1) < 3) return false;
        int vol = (maxX - minX + 1) * (maxY - minY + 1) * (maxZ - minZ + 1);
        double fill = (double)totalVoxels / vol;
        if (fill < 0.25 || fill > 0.46) return false;

        // Ensure all 3 axes are represented across the puzzle (catalog_quality requirement)
        int axisMask = 0;
        for (int i = 0; i < n; i++) axisMask |= (1 << axisIdx[i]);
        if (axisMask != 7) return false;

        var allCells = new List<int[]>(totalVoxels);
        for (int i = 0; i < n; i++)
        {
            int minSz = anchors[i] ? 6 : 4;
            int maxSz = anchors[i] ? 13 : 10;
            if (pLists[i].Count < minSz || pLists[i].Count > maxSz) return false;
            if (!IsManifoldPiece(pLists[i])) return false;
            allCells.AddRange(pLists[i]);
        }
        if (!IsConnected6(allCells)) return false;

        var cells = new int[n][][];
        var axes = new int[n][];
        var axes2 = new int[n][];
        var pMin = new int[n][];
        var pMax = new int[n][];
        var gMin = new int[] { minX, minY, minZ };
        var gMax = new int[] { maxX, maxY, maxZ };
        for (int i = 0; i < n; i++)
        {
            cells[i] = pLists[i].ToArray();
            axes[i] = Axes3[axisIdx[i]];
            axes2[i] = axis2Idx[i] >= 0 ? Axes3[axis2Idx[i]] : null;
            pMin[i] = new[] { 9, 9, 9 };
            pMax[i] = new[] { -1, -1, -1 };
            foreach (var c in cells[i])
                for (int k = 0; k < 3; k++)
                {
                    if (c[k] < pMin[i][k]) pMin[i][k] = c[k];
                    if (c[k] > pMax[i][k]) pMax[i][k] = c[k];
                }
        }

        Motion start = new Motion(cells, axes, anchors, axes2);
        int startExits = 0;
        for (int i = 0; i < n; i++)
        {
            if (anchors[i]) continue;
            bool ex = false;
            for (int sl = 0; sl < start.AxisCount(i); sl++)
                if (start.CanExit(i, sl, -1) || start.CanExit(i, sl, +1)) { ex = true; break; }
            if (ex) startExits++;
        }

        // Build Per-Piece Exit-Dominance graph (exact for all Tier-2 mandatory metrics, super fast!)
        int maxStates = 1200;
        var idByKey = new Dictionary<string, int>(256);
        var states = new List<Motion>(256);
        var freedOf = new List<int>(256);
        var isWin = new List<bool>(256);
        var adj = new List<List<Edge>>(256);
        var revAdj = new List<List<RevEdge>>(256);

        idByKey[ExactKey(start)] = 0;
        states.Add(start);
        freedOf.Add(0);
        isWin.Add(false);
        adj.Add(new List<Edge>());
        revAdj.Add(new List<RevEdge>());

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
                int ac = s.AxisCount(p);
                bool canExitAny = false;
                for (int sl = 0; sl < ac; sl++)
                    if (s.CanExit(p, sl, -1) || s.CanExit(p, sl, +1)) { canExitAny = true; break; }

                for (int sl = 0; sl < ac; sl++)
                {
                    float cur = s.Offset(p, sl);
                    int lane = s.AxisLane(p, sl);
                    var seenDest = new HashSet<int>();
                    if (canExitAny)
                    {
                        for (int dir = -1; dir <= 1; dir += 2)
                        {
                            if (!s.CanExit(p, sl, dir)) continue;
                            float dest = s.ExitTarget(p, sl, dir);
                            Motion nxt = s.Copy();
                            nxt.Move(p, sl, dest - cur);
                            if (!nxt.Removed(p)) continue;
                            string k = ExactKey(nxt);
                            if (!idByKey.TryGetValue(k, out int v))
                            {
                                if (states.Count >= maxStates) return false;
                                v = states.Count;
                                idByKey[k] = v;
                                states.Add(nxt);
                                int fr = 0; for (int i = 0; i < n; i++) if (!anchors[i] && nxt.Removed(i)) fr++;
                                freedOf.Add(fr);
                                isWin.Add(nxt.Won);
                                adj.Add(new List<Edge>());
                                revAdj.Add(new List<RevEdge>());
                            }
                            if (v != u && seenDest.Add(v))
                            {
                                edges.Add(new Edge { To = v, Piece = p, Slot = sl, Dir = dir, Exited = true });
                                revAdj[v].Add(new RevEdge { From = u, Exited = true });
                            }
                        }
                    }
                    else
                    {
                        float left = s.ExitTarget(p, sl, -1);
                        float right = s.ExitTarget(p, sl, +1);
                        int lo = Math.Max((int)Math.Ceiling(Math.Min(left, right)), gMin[lane] - pMax[p][lane]);
                        int hi = Math.Min((int)Math.Floor(Math.Max(left, right)), gMax[lane] - pMin[p][lane]);
                        for (int iv = lo; iv <= hi; iv++)
                        {
                            float delta = iv - cur;
                            if (Math.Abs(delta) < 1e-4f) continue;
                            Motion nxt = s.Copy();
                            float reached = nxt.Move(p, sl, delta);
                            if (Math.Abs(reached - cur) < 1e-4f) continue;
                            if (Math.Abs(reached - Math.Round(reached)) > 1e-4f) continue;
                            string k = ExactKey(nxt);
                            if (!idByKey.TryGetValue(k, out int v))
                            {
                                if (states.Count >= maxStates) return false;
                                v = states.Count;
                                idByKey[k] = v;
                                states.Add(nxt);
                                int fr = 0; for (int i = 0; i < n; i++) if (!anchors[i] && nxt.Removed(i)) fr++;
                                freedOf.Add(fr);
                                isWin.Add(nxt.Won);
                                adj.Add(new List<Edge>());
                                revAdj.Add(new List<RevEdge>());
                            }
                            if (v != u && seenDest.Add(v))
                            {
                                edges.Add(new Edge { To = v, Piece = p, Slot = sl, Dir = delta > 0 ? 1 : -1, Exited = false });
                                revAdj[v].Add(new RevEdge { From = u, Exited = false });
                            }
                        }
                    }
                }
            }
        }

        int V = states.Count;
        // 1. Reverse BFS for win reachability (zero optimal dead-ends check)
        var canWin = new bool[V];
        var rq = new Queue<int>();
        for (int i = 0; i < V; i++) if (isWin[i]) { canWin[i] = true; rq.Enqueue(i); }
        if (rq.Count == 0) return false;
        while (rq.Count > 0)
        {
            int v = rq.Dequeue();
            foreach (var re in revAdj[v]) if (!canWin[re.From]) { canWin[re.From] = true; rq.Enqueue(re.From); }
        }
        if (!canWin[0]) return false;
        for (int i = 0; i < V; i++) if (!canWin[i]) return false; // ZERO dead ends in optimal graph!

        // 2. Min total moves (BFS) & Min prep before first exit
        var distMoves = new int[V];
        for (int i = 0; i < V; i++) distMoves[i] = int.MaxValue;
        distMoves[0] = 0;
        var mq = new Queue<int>();
        mq.Enqueue(0);
        int minMoves = int.MaxValue;
        while (mq.Count > 0)
        {
            int u = mq.Dequeue();
            if (isWin[u]) { minMoves = distMoves[u]; break; }
            foreach (var e in adj[u])
                if (distMoves[e.To] == int.MaxValue) { distMoves[e.To] = distMoves[u] + 1; mq.Enqueue(e.To); }
        }
        if (minMoves == int.MaxValue) return false;

        // 3. Reverse 0-1 BFS for min prep-to-win from every state
        var prepToWin = new int[V];
        for (int i = 0; i < V; i++) prepToWin[i] = int.MaxValue;
        var d0 = new Queue<int>();
        var d1 = new Queue<int>();
        for (int i = 0; i < V; i++) if (isWin[i]) { prepToWin[i] = 0; d0.Enqueue(i); }
        while (d0.Count > 0 || d1.Count > 0)
        {
            int v = d0.Count > 0 ? d0.Dequeue() : d1.Dequeue();
            int dv = prepToWin[v];
            foreach (var re in revAdj[v])
            {
                int w = re.Exited ? 0 : 1;
                if (dv + w < prepToWin[re.From])
                {
                    prepToWin[re.From] = dv + w;
                    if (w == 0) d0.Enqueue(re.From); else d1.Enqueue(re.From);
                }
            }
        }
        int minPrep = prepToWin[0];

        // 4. Pre1 & PostAll
        int pre1 = int.MaxValue;
        int postAll = int.MaxValue;
        var dist0 = new int[V];
        for (int i = 0; i < V; i++) dist0[i] = int.MaxValue;
        dist0[0] = 0;
        var q0 = new Queue<int>();
        q0.Enqueue(0);
        while (q0.Count > 0)
        {
            int u = q0.Dequeue();
            if (freedOf[u] > 0) continue;
            foreach (var e in adj[u])
            {
                if (e.Exited)
                {
                    if (dist0[u] < pre1) pre1 = dist0[u];
                    if (prepToWin[e.To] < postAll) postAll = prepToWin[e.To];
                }
                else if (dist0[e.To] == int.MaxValue)
                {
                    dist0[e.To] = dist0[u] + 1;
                    q0.Enqueue(e.To);
                }
            }
        }
        if (pre1 == int.MaxValue) pre1 = 0;
        if (postAll == int.MaxValue) postAll = 0;

        int axSw = 0, rev = 0, rvis = 0;
        if (computeExtra)
        {
            axSw = MinAxisSwitches(n, isWin, adj);
            rev = MinReversals(n, isWin, adj);
            rvis = MinRevisits(n, isWin, adj);
        }

        // Verify HintSolver actually solves this puzzle (crucial for production gameplay!)
        if (computeExtra)
        {
            Motion sim = start.Copy();
            int steps = 0;
            while (!sim.Won && steps < 40)
            {
                if (!HintSolver.TryNext(sim, out int hp, out int hsl, out float ht)) return false;
                sim.Move(hp, hsl, ht - sim.Offset(hp, hsl));
                steps++;
            }
            if (!sim.Won) return false;
        }

        double score = ScoreForProfile(profile, startExits, pre1, minMoves, minPrep, postAll, rev, axSw, rvis, fill);
        cand = new Candidate
        {
            Voxels = (int[,,])g.Clone(),
            AxisIdx = (int[])axisIdx.Clone(),
            Axis2Idx = (int[])axis2Idx.Clone(),
            Anchors = (bool[])anchors.Clone(),
            Fill = fill,
            StartExits = startExits,
            Pre1 = pre1,
            MinMoves = minMoves,
            MinPrep = minPrep,
            PostAll = postAll,
            Reversals = rev,
            AxisSwitches = axSw,
            Revisits = rvis,
            States = V,
            Score = score,
            Sig = BuildSig(g),
            Profile = profile
        };
        return true;
    }

    static double ScoreForProfile(string profile, int stEx, int pre1, int minM, int prep, int post, int rev, int axSw, int rvis, double fill)
    {
        double fillBonus = -Math.Abs(fill - 0.36) * 8.0;
        switch (profile)
        {
            case "flow_gentle": // L6: Prep=1, Post>=1
                return (prep == 1 ? 20 : -Math.Abs(prep - 1) * 10) + post * 12 + (stEx == 1 ? 8 : 0) + fillBonus;
            case "flow_mid": // L9: StEx=0, Pre1=1..2, Prep=2, Post>=1
                return (stEx == 0 ? 18 : -10) + Math.Min(pre1, 2) * 8 + (prep == 2 ? 20 : -Math.Abs(prep - 2) * 8) + post * 14 + rev * 5 + fillBonus;
            case "flow_finale": // L10: StEx=0, Pre1>=2, Prep=3..4, Post>=1
                return (stEx == 0 ? 20 : -15) + Math.Min(pre1, 3) * 10 + Math.Min(prep, 4) * 10 + Math.Min(post, 2) * 16 + rev * 4 + fillBonus;
            case "captive_mid": // L13/L14: StEx=0, Pre1=1..2, Prep=2..3, Post>=1
                return (stEx == 0 ? 20 : -12) + Math.Min(pre1, 2) * 10 + (prep >= 2 && prep <= 3 ? 22 : -Math.Abs(prep - 2.5) * 8) + Math.Min(post, 2) * 16 + rev * 5 + fillBonus;
            case "captive_breather": // L15: 3 mov + 1 anc, Prep=1..2, Post>=1
                return (prep >= 1 && prep <= 2 ? 22 : -Math.Abs(prep - 1.5) * 10) + Math.Min(post, 2) * 16 + rev * 5 + fillBonus;
            case "mastery_early": // L22/L25/L28: 3 mov + 1 anc + 1 2ax, AxSw>=1, Prep=2..3, Post>=1..2
                return (stEx == 0 ? 16 : 0) + Math.Min(axSw, 2) * 28 + Math.Min(post, 3) * 18 + Math.Min(prep, 4) * 10 + Math.Min(pre1, 2) * 8 + rev * 4 + fillBonus;
            case "mastery_mid": // L23/L24/L26: 4 mov + 1 anc + 1 2ax, StEx=0, AxSw>=1, Prep=3..6, Post>=2
                return (stEx == 0 ? 24 : -12) + Math.Min(axSw, 2) * 30 + Math.Min(post, 4) * 20 + Math.Min(prep, 7) * 10 + Math.Min(pre1, 3) * 10 + rev * 4 + rvis * 3 + fillBonus;
            case "mastery_deep": // L27/L29/L30: 4-5 mov + 1 anc + 2 2ax, StEx=0, AxSw>=2, Post>=3..4, Prep>=7..10
                return (stEx == 0 ? 30 : -20) + Math.Min(axSw, 3) * 42 + Math.Min(post, 6) * 24 + Math.Min(prep, 12) * 14 + Math.Min(pre1, 4) * 14 + Math.Min(rev, 6) * 6 + Math.Min(rvis, 8) * 4 + fillBonus;
            case "flow_deep0": // L10 / L14: 0 anc, StEx=0, Pre1=1..2, Prep=2..3, Post>=1
                return (stEx == 0 ? 45 : -25) + Math.Min(pre1, 2) * 14 + (prep >= 2 && prep <= 3 ? 28 : -Math.Abs(prep - 2.5) * 10) + Math.Min(post, 2) * 16 + rev * 5 + fillBonus;
            case "mastery_sweet2": // L22 / L25: 3 mov + 1 anc + 1 2ax, Prep=2, Post=1..2, AxSw>=1
                return (stEx == 0 ? 22 : 6) + (prep == 2 ? 32 : -Math.Abs(prep - 2) * 14) + (post >= 1 && post <= 2 ? 22 : -Math.Abs(post - 1.5) * 10) + Math.Min(axSw, 1) * 28 + Math.Min(pre1, 1) * 8 + fillBonus;
            case "mastery_sweet3": // L23 / L28: 3-4 mov + 1 anc + 1 2ax, Prep=3, Post=1..2, AxSw>=1
                return (stEx == 0 ? 24 : 4) + (prep == 3 ? 34 : -Math.Abs(prep - 3) * 14) + (post >= 1 && post <= 2 ? 24 : -Math.Abs(post - 1.5) * 10) + Math.Min(axSw, 2) * 28 + Math.Min(pre1, 2) * 8 + rev * 4 + fillBonus;
            default:
                return prep * 10 + post * 15 + axSw * 20 + fillBonus;
        }
    }

    static int MinAxisSwitches(int n, List<bool> isWin, List<List<Edge>> adj)
    {
        var dist = new Dictionary<ulong, int>(512);
        var buckets = new Queue<AugItem>[20];
        for (int i = 0; i < buckets.Length; i++) buckets[i] = new Queue<AugItem>();
        ulong startKey = 0UL;
        dist[startKey] = 0;
        buckets[0].Enqueue(new AugItem { Key = startKey, Cost = 0 });
        int curCost = 0;
        while (curCost < buckets.Length)
        {
            if (buckets[curCost].Count == 0) { curCost++; continue; }
            var item = buckets[curCost].Dequeue();
            if (dist[item.Key] < item.Cost) continue;
            int u = (int)(item.Key >> 16);
            int mask = (int)(item.Key & 0xFFFFUL);
            if (isWin[u]) return item.Cost;
            foreach (var e in adj[u])
            {
                int shift = e.Piece * 2;
                int prev = (mask >> shift) & 3;
                int cur = e.Slot + 1;
                int w = (prev != 0 && prev != cur) ? 1 : 0;
                int nc = item.Cost + w;
                if (nc >= buckets.Length) continue;
                int nmask = (mask & ~(3 << shift)) | (cur << shift);
                ulong nk = ((ulong)e.To << 16) | (uint)nmask;
                if (!dist.TryGetValue(nk, out int old) || nc < old)
                {
                    if (dist.Count > 25000) return -1;
                    dist[nk] = nc;
                    buckets[nc].Enqueue(new AugItem { Key = nk, Cost = nc });
                }
            }
        }
        return -1;
    }

    static int MinReversals(int n, List<bool> isWin, List<List<Edge>> adj)
    {
        var dist = new Dictionary<ulong, int>(512);
        var buckets = new Queue<AugItem>[24];
        for (int i = 0; i < buckets.Length; i++) buckets[i] = new Queue<AugItem>();
        ulong startKey = 0UL;
        dist[startKey] = 0;
        buckets[0].Enqueue(new AugItem { Key = startKey, Cost = 0 });
        int curCost = 0;
        while (curCost < buckets.Length)
        {
            if (buckets[curCost].Count == 0) { curCost++; continue; }
            var item = buckets[curCost].Dequeue();
            if (dist[item.Key] < item.Cost) continue;
            int u = (int)(item.Key >> 24);
            int mask = (int)(item.Key & 0xFFFFFFUL);
            if (isWin[u]) return item.Cost;
            foreach (var e in adj[u])
            {
                int shift = (e.Piece * 2 + e.Slot) * 2;
                int prev = (mask >> shift) & 3;
                int cur = e.Dir > 0 ? 1 : 2;
                int w = (prev != 0 && prev != cur) ? 1 : 0;
                int nc = item.Cost + w;
                if (nc >= buckets.Length) continue;
                int nmask = (mask & ~(3 << shift)) | (cur << shift);
                ulong nk = ((ulong)e.To << 24) | (uint)nmask;
                if (!dist.TryGetValue(nk, out int old) || nc < old)
                {
                    if (dist.Count > 25000) return -1;
                    dist[nk] = nc;
                    buckets[nc].Enqueue(new AugItem { Key = nk, Cost = nc });
                }
            }
        }
        return -1;
    }

    static int MinRevisits(int n, List<bool> isWin, List<List<Edge>> adj)
    {
        var dist = new Dictionary<ulong, int>(512);
        var buckets = new Queue<AugItem>[24];
        for (int i = 0; i < buckets.Length; i++) buckets[i] = new Queue<AugItem>();
        ulong startKey = 15UL;
        dist[startKey] = 0;
        buckets[0].Enqueue(new AugItem { Key = startKey, Cost = 0 });
        int curCost = 0;
        while (curCost < buckets.Length)
        {
            if (buckets[curCost].Count == 0) { curCost++; continue; }
            var item = buckets[curCost].Dequeue();
            if (dist[item.Key] < item.Cost) continue;
            int u = (int)(item.Key >> 12);
            int seen = (int)((item.Key >> 4) & 0xFFUL);
            int last = (int)(item.Key & 0xFUL);
            if (isWin[u]) return item.Cost;
            foreach (var e in adj[u])
            {
                bool isRevisit = last != 15 && last != e.Piece && ((seen >> e.Piece) & 1) != 0;
                int nc = item.Cost + (isRevisit ? 1 : 0);
                if (nc >= buckets.Length) continue;
                int nseen = seen | (1 << e.Piece);
                ulong nk = ((ulong)e.To << 12) | ((ulong)nseen << 4) | (uint)e.Piece;
                if (!dist.TryGetValue(nk, out int old) || nc < old)
                {
                    if (dist.Count > 25000) return -1;
                    dist[nk] = nc;
                    buckets[nc].Enqueue(new AugItem { Key = nk, Cost = nc });
                }
            }
        }
        return -1;
    }

    static string BuildSig(int[,,] g)
    {
        var sb = new StringBuilder(125);
        for (int x = 0; x < Grid; x++)
        for (int y = 0; y < Grid; y++)
        for (int z = 0; z < Grid; z++)
            sb.Append(g[x, y, z] < 0 ? '.' : (char)('0' + g[x, y, z]));
        return sb.ToString();
    }

    static int[,,] RandomSeed(Random rng, int n, bool[] anchors)
    {
        var g = new int[Grid, Grid, Grid];
        for (int x = 0; x < Grid; x++)
        for (int y = 0; y < Grid; y++)
        for (int z = 0; z < Grid; z++) g[x, y, z] = -1;

        var occupied = new List<int[]>();
        for (int p = 0; p < n; p++)
        {
            int sx = -1, sy = -1, sz = -1;
            if (occupied.Count == 0)
            {
                sx = 1 + rng.Next(3); sy = 1 + rng.Next(3); sz = 1 + rng.Next(3);
            }
            else
            {
                for (int tries = 0; tries < 50; tries++)
                {
                    var b = occupied[rng.Next(occupied.Count)];
                    int d = rng.Next(6);
                    int nx = b[0] + Dirs6[d, 0], ny = b[1] + Dirs6[d, 1], nz = b[2] + Dirs6[d, 2];
                    if (nx >= 0 && nx < Grid && ny >= 0 && ny < Grid && nz >= 0 && nz < Grid && g[nx, ny, nz] < 0)
                    { sx = nx; sy = ny; sz = nz; break; }
                }
            }
            if (sx < 0) return null;
            g[sx, sy, sz] = p;
            int targetSz = anchors[p] ? (7 + rng.Next(4)) : (5 + rng.Next(4));
            var list = new List<int[]> { new[] { sx, sy, sz } };
            occupied.Add(new[] { sx, sy, sz });
            for (int step = 0; step < 50 && list.Count < targetSz; step++)
            {
                var b = list[rng.Next(list.Count)];
                int d = rng.Next(6);
                int nx = b[0] + Dirs6[d, 0], ny = b[1] + Dirs6[d, 1], nz = b[2] + Dirs6[d, 2];
                if (nx < 0 || nx >= Grid || ny < 0 || ny >= Grid || nz < 0 || nz >= Grid) continue;
                if (g[nx, ny, nz] >= 0) continue;
                g[nx, ny, nz] = p;
                list.Add(new[] { nx, ny, nz });
                if (!IsManifoldCells(list))
                {
                    g[nx, ny, nz] = -1;
                    list.RemoveAt(list.Count - 1);
                }
                else
                {
                    occupied.Add(new[] { nx, ny, nz });
                }
            }
        }
        return g;
    }

    static int[,,] Mutate(int[,,] src, int n, Random rng)
    {
        var g = (int[,,])src.Clone();
        int ops = rng.Next(100) < 60 ? 1 : 2;
        for (int op = 0; op < ops; op++)
        {
            int mode = rng.Next(3);
            int x = rng.Next(Grid), y = rng.Next(Grid), z = rng.Next(Grid);
            if (mode == 0) // Add adjacent voxel to a piece
            {
                int p = rng.Next(n);
                // pick empty cell adjacent to p
                for (int tries = 0; tries < 25; tries++)
                {
                    x = rng.Next(Grid); y = rng.Next(Grid); z = rng.Next(Grid);
                    if (g[x, y, z] >= 0) continue;
                    bool adjP = false;
                    for (int d = 0; d < 6; d++)
                    {
                        int nx = x + Dirs6[d, 0], ny = y + Dirs6[d, 1], nz = z + Dirs6[d, 2];
                        if (nx >= 0 && nx < Grid && ny >= 0 && ny < Grid && nz >= 0 && nz < Grid && g[nx, ny, nz] == p)
                        { adjP = true; break; }
                    }
                    if (adjP) { g[x, y, z] = p; break; }
                }
            }
            else if (mode == 1) // Remove voxel from a piece
            {
                for (int tries = 0; tries < 25; tries++)
                {
                    x = rng.Next(Grid); y = rng.Next(Grid); z = rng.Next(Grid);
                    if (g[x, y, z] >= 0) { g[x, y, z] = -1; break; }
                }
            }
            else // Swap ownership between adjacent pieces
            {
                for (int tries = 0; tries < 25; tries++)
                {
                    x = rng.Next(Grid); y = rng.Next(Grid); z = rng.Next(Grid);
                    int p = g[x, y, z];
                    if (p < 0) continue;
                    int d = rng.Next(6);
                    int nx = x + Dirs6[d, 0], ny = y + Dirs6[d, 1], nz = z + Dirs6[d, 2];
                    if (nx >= 0 && nx < Grid && ny >= 0 && ny < Grid && nz >= 0 && nz < Grid && g[nx, ny, nz] >= 0 && g[nx, ny, nz] != p)
                    {
                        g[x, y, z] = g[nx, ny, nz];
                        break;
                    }
                }
            }
        }
        return g;
    }

    static List<Candidate> EvolveProfile(
        string profile, int[] axisIdx, int[] axis2Idx, bool[] anchors,
        int seedNum, int gens, int beamWidth, int childrenPerParent)
    {
        var rng = new Random(seedNum);
        int n = axisIdx.Length;
        var seen = new HashSet<string>();
        var beam = new List<Candidate>();
        var archive = new List<Candidate>();

        // Bootstrap seeds
        for (int tries = 0; tries < 4000 && beam.Count < beamWidth; tries++)
        {
            var g = RandomSeed(rng, n, anchors);
            if (g == null) continue;
            if (Evaluate(g, axisIdx, axis2Idx, anchors, profile, false, out var c) && seen.Add(c.Sig))
                beam.Add(c);
        }
        if (beam.Count == 0) return archive;

        for (int gen = 0; gen < gens; gen++)
        {
            var pool = new List<Candidate>(beam);
            foreach (var parent in beam)
            {
                for (int ch = 0; ch < childrenPerParent; ch++)
                {
                    var mg = Mutate(parent.Voxels, n, rng);
                    int[] ax = (int[])parent.AxisIdx.Clone();
                    int[] ax2 = (int[])parent.Axis2Idx.Clone();
                    // Occasional axis tweak on non-anchor pieces
                    if (rng.Next(100) < 12)
                    {
                        int pi = rng.Next(n);
                        if (!anchors[pi])
                        {
                            int na = rng.Next(3);
                            if (ax2[pi] >= 0)
                            {
                                int na2 = (na + 1 + rng.Next(2)) % 3;
                                ax[pi] = na; ax2[pi] = na2;
                            }
                            else ax[pi] = na;
                        }
                    }
                    if (Evaluate(mg, ax, ax2, anchors, profile, false, out var c) && seen.Add(c.Sig))
                        pool.Add(c);
                }
            }
            pool.Sort((a, b) => b.Score.CompareTo(a.Score));
            // Diverse beam: keep top candidates with distinct (Pre1, Prep, PostAll, FillBucket) + top raw scores
            beam = new List<Candidate>(beamWidth);
            var buckets = new Dictionary<string, int>();
            foreach (var c in pool)
            {
                string bk = c.Pre1 + "_" + c.MinPrep + "_" + c.PostAll + "_" + c.StartExits;
                buckets.TryGetValue(bk, out int cnt);
                if (cnt < 3)
                {
                    beam.Add(c);
                    buckets[bk] = cnt + 1;
                    if (beam.Count >= beamWidth) break;
                }
            }
            if (beam.Count < beamWidth)
            {
                foreach (var c in pool)
                {
                    if (!beam.Contains(c)) beam.Add(c);
                    if (beam.Count >= beamWidth) break;
                }
            }
        }

        // Full re-evaluation (with AxSw, Rev, Rvis, HintSolver check!) of top unique candidates
        foreach (var c in beam)
        {
            if (Evaluate(c.Voxels, c.AxisIdx, c.Axis2Idx, c.Anchors, profile, true, out var full))
                archive.Add(full);
        }
        archive.Sort((a, b) => b.Score.CompareTo(a.Score));
        return archive;
    }

    static string FormatCandidateJson(Candidate c)
    {
        var sb = new StringBuilder();
        sb.Append("{");
        sb.Append($"\"profile\":\"{c.Profile}\",\"score\":{c.Score.ToString("0.##", CultureInfo.InvariantCulture)},");
        sb.Append($"\"fill\":{c.Fill.ToString("0.###", CultureInfo.InvariantCulture)},\"states\":{c.States},");
        sb.Append($"\"stEx\":{c.StartExits},\"pre1\":{c.Pre1},\"minM\":{c.MinMoves},\"prep\":{c.MinPrep},");
        sb.Append($"\"post\":{c.PostAll},\"rev\":{c.Reversals},\"axSw\":{c.AxisSwitches},\"rvis\":{c.Revisits},");
        sb.Append("\"pieces\":[");
        int n = c.AxisIdx.Length;
        for (int p = 0; p < n; p++)
        {
            if (p > 0) sb.Append(",");
            var ax = Axes3[c.AxisIdx[p]];
            sb.Append($"{{\"axis\":[{ax[0]},{ax[1]},{ax[2]}],");
            if (c.Axis2Idx[p] >= 0)
            {
                var a2 = Axes3[c.Axis2Idx[p]];
                sb.Append($"\"axis2\":[{a2[0]},{a2[1]},{a2[2]}],");
            }
            sb.Append($"\"anchor\":{(c.Anchors[p] ? "true" : "false")},\"cells\":[");
            bool first = true;
            for (int x = 0; x < Grid; x++)
            for (int y = 0; y < Grid; y++)
            for (int z = 0; z < Grid; z++)
                if (c.Voxels[x, y, z] == p)
                {
                    if (!first) sb.Append(",");
                    first = false;
                    sb.Append($"[{x},{y},{z}]");
                }
            sb.Append("]}");
        }
        sb.Append("]}");
        return sb.ToString();
    }

    static void Main(string[] args)
    {
        string outPath = args.Length > 0 ? args[0] : "docs/catalog-review/evolved_pool.jsonl";
        bool targeted = args.Length > 1 && args[1] == "--targeted";
        var allOut = new List<string>();

        if (targeted)
        {
            RunBatch("flow_deep0",     new[]{0,1,2,0},     new[]{-1,-1,-1,-1},     new[]{false,false,false,false}, 611, 40, 22, 14, allOut);
            RunBatch("flow_deep0",     new[]{2,0,1,2},     new[]{-1,-1,-1,-1},     new[]{false,false,false,false}, 612, 40, 22, 14, allOut);
            RunBatch("mastery_sweet2", new[]{0,2,1,0},     new[]{1,-1,-1,-1},      new[]{false,false,false,true},  711, 25, 22, 12, allOut);
            RunBatch("mastery_sweet2", new[]{2,1,0,1},     new[]{0,-1,-1,-1},      new[]{false,false,false,true},  712, 25, 22, 12, allOut);
            RunBatch("mastery_sweet2", new[]{1,0,2,0},     new[]{2,-1,-1,-1},      new[]{false,false,false,true},  713, 25, 22, 12, allOut);
            RunBatch("mastery_sweet2", new[]{0,1,2,2},     new[]{1,-1,-1,-1},      new[]{false,false,false,true},  714, 25, 22, 12, allOut);
            File.WriteAllLines(outPath, allOut);
            Console.WriteLine($"Wrote {allOut.Count} targeted candidates to {outPath}");
            return;
        }

        // 1. Flow (L6, L9, L10) — 0 anchors, 1-axis
        RunBatch("flow_gentle",   new[]{0,1,2,0},       new[]{-1,-1,-1,-1},     new[]{false,false,false,false}, 101, 25, 16, 12, allOut);
        RunBatch("flow_mid",      new[]{0,1,2,0},       new[]{-1,-1,-1,-1},     new[]{false,false,false,false}, 102, 35, 20, 14, allOut);
        RunBatch("flow_finale",   new[]{0,1,2,0,1},     new[]{-1,-1,-1,-1,-1},  new[]{false,false,false,false,false}, 103, 40, 22, 14, allOut);

        // 2. Captive (L13, L14, L15)
        RunBatch("captive_breather", new[]{0,1,2,1},    new[]{-1,-1,-1,-1},     new[]{false,false,false,true},  201, 30, 18, 12, allOut);
        RunBatch("captive_mid",   new[]{0,1,2,0,1},     new[]{-1,-1,-1,-1,-1},  new[]{false,false,false,false,true}, 202, 40, 22, 14, allOut);
        RunBatch("captive_mid",   new[]{0,1,2,0},       new[]{-1,-1,-1,-1},     new[]{false,false,false,false}, 203, 40, 22, 14, allOut); // L14 0-anchor captive key

        // 3. Mastery Early & Breathers (L22, L25, L28) — 3 mov + 1 anc + 1 2ax
        RunBatch("mastery_early", new[]{0,1,2,1},       new[]{2,-1,-1,-1},      new[]{false,false,false,true},  301, 40, 24, 14, allOut);
        RunBatch("mastery_early", new[]{1,2,0,2},       new[]{0,-1,-1,-1},      new[]{false,false,false,true},  302, 40, 24, 14, allOut);

        // 4. Mastery Mid (L23, L24, L26) — 4 mov + 1 anc + 1 2ax
        RunBatch("mastery_mid",   new[]{0,1,2,0,1},     new[]{2,-1,-1,-1,-1},   new[]{false,false,false,false,true}, 401, 45, 26, 16, allOut);
        RunBatch("mastery_mid",   new[]{1,2,0,2,0},     new[]{0,-1,-1,-1,-1},   new[]{false,false,false,false,true}, 402, 45, 26, 16, allOut);

        // 5. Mastery Deep & Grand Finale (L27, L29, L30) — 4-5 mov + 1 anc + 2 2ax
        RunBatch("mastery_deep",  new[]{0,1,2,0,1},     new[]{2,0,-1,-1,-1},    new[]{false,false,false,false,true}, 501, 55, 28, 18, allOut);
        RunBatch("mastery_deep",  new[]{0,1,2,1,2,0},   new[]{2,0,-1,-1,-1,-1}, new[]{false,false,false,false,false,true}, 502, 60, 30, 18, allOut);
        RunBatch("mastery_deep",  new[]{1,2,0,2,0,1},   new[]{0,1,-1,-1,-1,-1}, new[]{false,false,false,false,false,true}, 503, 60, 30, 18, allOut);

        File.WriteAllLines(outPath, allOut);
        Console.WriteLine($"Wrote {allOut.Count} verified evolved candidates to {outPath}");
    }

    static void RunBatch(string profile, int[] ax, int[] ax2, bool[] anc, int seed, int gens, int beam, int ch, List<string> allOut)
    {
        var list = EvolveProfile(profile, ax, ax2, anc, seed, gens, beam, ch);
        int take = Math.Min(list.Count, 10);
        for (int i = 0; i < take; i++) allOut.Add(FormatCandidateJson(list[i]));
        if (take > 0)
        {
            var top = list[0];
            Console.WriteLine($"[{profile} s={seed}] found={list.Count} best: StEx={top.StartExits} Pre1={top.Pre1} MinM={top.MinMoves} Prep={top.MinPrep} Post={top.PostAll} Rev={top.Reversals} AxSw={top.AxisSwitches} Rvis={top.Revisits} Fill={top.Fill:0.000}");
        }
        else Console.WriteLine($"[{profile} s={seed}] found=0");
    }
}
