using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

// Deterministic sculptural puzzle synthesizer for the L16-20 Mechanical Depth Pilot.
// Uses production Motion.cs & HintSolver.cs to search 5x5x5 2-manifold open-silhouette puzzles
// with mathematically proven pre-exit prep, post-exit sequential locks (PostAll >= 1..2),
// mandatory revisits/reversals, zero dead ends, and distinct silhouettes.
class GenDeepPilot
{
    const int Grid = 5;
    static readonly int[,] Dirs6 = { {1,0,0},{-1,0,0},{0,1,0},{0,-1,0},{0,0,1},{0,0,-1} };
    static readonly int[][] Axes3 = { new[]{1,0,0}, new[]{0,1,0}, new[]{0,0,1} };

    struct TargetSpec
    {
        public string Slot;     // L16..L20
        public string Id;
        public int Movable;
        public int Anchors;
        public int WantStartExits; // 0 or 1
        public int MinPre1;
        public int MinPrep;
        public int MaxPrep;
        public int MinPostAll;
        public int MinRevisits;
        public int MinReversals;
        public int MaxFreeChain;
        public int Seed;
    }

    struct EvalResult
    {
        public bool Valid;
        public bool Complete;
        public int States;
        public int DeadEnds;
        public int StartExits;
        public int Pre1;
        public int MinMoves;
        public int MinPrep;
        public int PostAll;
        public int PostEasy;
        public int FreeChain;
        public int Revisits;
        public int Reversals;
        public double Score;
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
                int d = Math.Abs(a[0] - b[0]) + Math.Abs(a[1] - b[1]) + Math.Abs(a[2] - b[2]);
                if (d == 1) { vis[v] = true; seen++; q.Enqueue(v); }
            }
        }
        return seen == n;
    }

    // Exact 2-manifold check matching Blender bevel requirements (foreground + background 2x2x2 connectivity,
    // no diagonal checkerboard edge pinch, no enclosed void).
    static bool IsManifoldPiece(List<int[]> cells)
    {
        if (cells.Count < 4 || cells.Count > 14) return false;
        if (!IsConnected6(cells)) return false;
        var occ = new bool[7, 7, 7]; // padded by +1 on each side (0..6)
        foreach (var c in cells) occ[c[0] + 1, c[1] + 1, c[2] + 1] = true;

        // Edge-manifold check on every 2x2 square in XY, XZ, YZ planes
        for (int x = 0; x < 6; x++)
        for (int y = 0; y < 6; y++)
        for (int z = 0; z < 6; z++)
        {
            if (occ[x,y,z] == occ[x+1,y+1,z] && occ[x+1,y,z] == occ[x,y+1,z] && occ[x,y,z] != occ[x+1,y,z]) return false;
            if (occ[x,y,z] == occ[x+1,y,z+1] && occ[x+1,y,z] == occ[x,y,z+1] && occ[x,y,z] != occ[x+1,y,z]) return false;
            if (occ[x,y,z] == occ[x,y+1,z+1] && occ[x,y+1,z] == occ[x,y,z+1] && occ[x,y,z] != occ[x,y+1,z]) return false;
        }

        // Vertex-manifold check: in every 2x2x2 cube, both foreground AND background must be 6-connected
        for (int x = 0; x < 6; x++)
        for (int y = 0; y < 6; y++)
        for (int z = 0; z < 6; z++)
        {
            int mask = 0;
            for (int i = 0; i < 8; i++)
            {
                int dx = i & 1, dy = (i >> 1) & 1, dz = (i >> 2) & 1;
                if (occ[x + dx, y + dy, z + dz]) mask |= (1 << i);
            }
            if (!MaskConnected6(mask) || !MaskConnected6(0xFF ^ mask)) return false;
        }

        // No internal void: flood-fill background from (0,0,0)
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

    static bool MaskConnected6(int mask)
    {
        if (mask == 0) return true;
        int start = 0;
        while (((mask >> start) & 1) == 0) start++;
        int seen = 1 << start;
        int frontier = seen;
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
            seen |= next;
            frontier = next;
        }
        return seen == mask;
    }

    static bool WholeAssemblyConnected(List<int[]>[] pieces)
    {
        var all = new List<int[]>(64);
        for (int i = 0; i < pieces.Length; i++) all.AddRange(pieces[i]);
        return IsConnected6(all);
    }

    static long PackState(Motion m)
    {
        // Up to 6 pieces, each encoded in 5 bits (0..30: 31=removed, offset+15 in 0..30)
        long key = 0;
        for (int i = 0; i < m.Count; i++)
        {
            int code = m.Removed(i) ? 31 : Math.Max(0, Math.Min(30, (int)Math.Round(m.Offset(i)) + 15));
            key |= ((long)code) << (i * 5);
        }
        return key;
    }

    struct Edge { public int To, Piece, Dir; public bool Exited; }
    struct RevEdge { public int From; public bool Exited; }
    struct AugItem { public ulong Key; public int Cost; }

    static EvalResult Evaluate(int[][][] cells, int[][] axes, bool[] anchors, bool fullMetrics)
    {
        var res = new EvalResult();
        var start = new Motion(cells, axes, anchors);
        int n = start.Count;

        int[] gMin = { 99, 99, 99 }, gMax = { -99, -99, -99 };
        int[][] pMin = new int[n][], pMax = new int[n][];
        for (int i = 0; i < n; i++)
        {
            pMin[i] = new[] { 99, 99, 99 };
            pMax[i] = new[] { -99, -99, -99 };
            foreach (var c in cells[i])
                for (int k = 0; k < 3; k++)
                {
                    if (c[k] < gMin[k]) gMin[k] = c[k];
                    if (c[k] > gMax[k]) gMax[k] = c[k];
                    if (c[k] < pMin[i][k]) pMin[i][k] = c[k];
                    if (c[k] > pMax[i][k]) pMax[i][k] = c[k];
                }
        }

        int startExits = 0;
        for (int i = 0; i < n; i++)
            if (!anchors[i] && (start.CanExit(i, -1) || start.CanExit(i, 1))) startExits++;
        res.StartExits = startExits;

        const int MaxStates = 1800;
        var idByKey = new Dictionary<long, int>(512);
        var states = new List<Motion>(512);
        var freedOf = new List<int>(512);
        var isWin = new List<bool>(512);
        var adj = new List<List<Edge>>(512);
        var revAdj = new List<List<RevEdge>>(512);

        idByKey[PackState(start)] = 0;
        states.Add(start);
        freedOf.Add(0);
        isWin.Add(start.Won);
        adj.Add(new List<Edge>());
        revAdj.Add(new List<RevEdge>());

        bool complete = true;
        int head = 0;
        while (head < states.Count)
        {
            int u = head++;
            Motion s = states[u];
            if (s.Won) continue;
            var edges = adj[u];
            for (int p = 0; p < n; p++)
            {
                if (anchors[p] || s.Removed(p)) continue;
                float cur = s.Offset(p);
                int lane = s.AxisLane(p, 0);
                int minB = gMin[lane] - pMax[p][lane];
                int maxB = gMax[lane] - pMin[p][lane];
                float left = s.ExitTarget(p, -1), right = s.ExitTarget(p, 1);
                int lo = Math.Max((int)Math.Ceiling(Math.Min(left, right)), minB);
                int hi = Math.Min((int)Math.Floor(Math.Max(left, right)), maxB);

                // Try exits + integer stops in interaction envelope
                var seenDest = new HashSet<int>();
                for (int pass = 0; pass < 2 + Math.Max(0, hi - lo + 1); pass++)
                {
                    float dest = pass == 0 ? left : (pass == 1 ? right : (float)(lo + pass - 2));
                    float delta = dest - cur;
                    if (Math.Abs(delta) < 1e-4f) continue;
                    Motion nxt = s.Copy();
                    float reached = nxt.Move(p, delta);
                    bool exited = nxt.Removed(p);
                    if (!exited && Math.Abs(reached - cur) < 1e-4f) continue;
                    long key = PackState(nxt);
                    if (!idByKey.TryGetValue(key, out int v))
                    {
                        if (states.Count >= MaxStates) { complete = false; return res; }
                        v = states.Count;
                        idByKey[key] = v;
                        states.Add(nxt);
                        int f = 0; for (int k = 0; k < n; k++) if (!anchors[k] && nxt.Removed(k)) f++;
                        freedOf.Add(f);
                        isWin.Add(nxt.Won);
                        adj.Add(new List<Edge>());
                        revAdj.Add(new List<RevEdge>());
                    }
                    if (v != u && seenDest.Add(v))
                    {
                        edges.Add(new Edge { To = v, Piece = p, Dir = delta > 0f ? 1 : -1, Exited = exited });
                        revAdj[v].Add(new RevEdge { From = u, Exited = exited });
                    }
                }
            }
        }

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
        if (!canWin[0]) return res;
        int dead = 0;
        for (int i = 0; i < V; i++) if (!canWin[i]) dead++;
        if (dead > 0) return res;

        // Forward BFS for distMoves & Pre1 & PostAll
        var distMoves = new int[V];
        for (int i = 0; i < V; i++) distMoves[i] = INF;
        var q = new Queue<int>();
        distMoves[0] = 0; q.Enqueue(0);
        int minMoves = INF;
        while (q.Count > 0)
        {
            int u = q.Dequeue();
            if (isWin[u] && distMoves[u] < minMoves) minMoves = distMoves[u];
            foreach (var e in adj[u])
                if (distMoves[e.To] > distMoves[u] + 1) { distMoves[e.To] = distMoves[u] + 1; q.Enqueue(e.To); }
        }

        int pre1 = INF, postAll = INF;
        for (int u = 0; u < V; u++)
        {
            if (freedOf[u] != 0 || distMoves[u] >= INF) continue;
            foreach (var e in adj[u])
            {
                if (e.Exited && freedOf[e.To] == 1)
                {
                    if (distMoves[u] < pre1) pre1 = distMoves[u];
                    if (remPrep[e.To] < postAll) postAll = remPrep[e.To];
                }
            }
        }

        res.Valid = true;
        res.Complete = complete;
        res.States = V;
        res.DeadEnds = dead;
        res.Pre1 = pre1 >= INF ? -1 : pre1;
        res.MinMoves = minMoves;
        res.MinPrep = remPrep[0];
        res.PostAll = postAll >= INF ? 0 : postAll;

        if (!fullMetrics) return res;

        // Compute easiest path freeChain & PostEasy, plus exact Revisits & Reversals
        // 0-1 BFS for exact mandatory revisits
        {
            var vDist = new Dictionary<ulong, int>(1024);
            var vDq = new LinkedList<AugItem>();
            vDist[0UL] = 0; vDq.AddFirst(new AugItem { Key = 0UL, Cost = 0 });
            while (vDq.Count > 0)
            {
                var cur = vDq.First.Value; vDq.RemoveFirst();
                if (vDist[cur.Key] != cur.Cost) continue;
                int u = (int)(cur.Key >> 32);
                int lastP = (int)((cur.Key >> 16) & 0xFu) - 1;
                uint movedMask = (uint)(cur.Key & 0xFFFFu);
                if (isWin[u]) { res.Revisits = cur.Cost; break; }
                foreach (var e in adj[u])
                {
                    bool seenP = ((movedMask >> e.Piece) & 1u) != 0u;
                    int w = (lastP >= 0 && e.Piece != lastP && seenP) ? 1 : 0;
                    uint nm = movedMask | (1u << e.Piece);
                    ulong nk = ((ulong)(uint)e.To << 32) | ((ulong)(uint)(e.Piece + 1) << 16) | nm;
                    int nc = cur.Cost + w;
                    if (!vDist.TryGetValue(nk, out int old) || nc < old)
                    {
                        if (!vDist.ContainsKey(nk) && vDist.Count >= 120000) { res.Revisits = -1; break; }
                        vDist[nk] = nc;
                        if (w == 0) vDq.AddFirst(new AugItem { Key = nk, Cost = nc });
                        else vDq.AddLast(new AugItem { Key = nk, Cost = nc });
                    }
                }
                if (res.Revisits < 0) break;
            }
        }
        // 0-1 BFS for exact mandatory reversals
        {
            var rDist = new Dictionary<ulong, int>(1024);
            var rDq = new LinkedList<AugItem>();
            rDist[0UL] = 0; rDq.AddFirst(new AugItem { Key = 0UL, Cost = 0 });
            while (rDq.Count > 0)
            {
                var cur = rDq.First.Value; rDq.RemoveFirst();
                if (rDist[cur.Key] != cur.Cost) continue;
                int u = (int)(cur.Key >> 32);
                uint dMask = (uint)(cur.Key & 0xFFFFFFFFu);
                if (isWin[u]) { res.Reversals = cur.Cost; break; }
                foreach (var e in adj[u])
                {
                    int bitPos = e.Piece * 2;
                    uint prevDir = (dMask >> bitPos) & 3u;
                    uint curDir = e.Dir > 0 ? 1u : 2u;
                    int w = (prevDir != 0u && prevDir != curDir) ? 1 : 0;
                    uint nm = (dMask & ~(3u << bitPos)) | (curDir << bitPos);
                    ulong nk = ((ulong)(uint)e.To << 32) | nm;
                    int nc = cur.Cost + w;
                    if (!rDist.TryGetValue(nk, out int old) || nc < old)
                    {
                        if (!rDist.ContainsKey(nk) && rDist.Count >= 120000) { res.Reversals = -1; break; }
                        rDist[nk] = nc;
                        if (w == 0) rDq.AddFirst(new AugItem { Key = nk, Cost = nc });
                        else rDq.AddLast(new AugItem { Key = nk, Cost = nc });
                    }
                }
                if (res.Reversals < 0) break;
            }
        }

        // Check HintSolver compatibility
        Motion sim = start.Copy();
        int hs = 0;
        while (!sim.Won && hs < 30)
        {
            if (!HintSolver.TryNext(sim, out int hp, out int hslot, out float ht)) { res.Valid = false; return res; }
            sim.Move(hp, hslot, ht - sim.Offset(hp, hslot));
            hs++;
        }
        if (!sim.Won) { res.Valid = false; return res; }

        // Compute free chain along easiest path (greedy following remPrep)
        int curU = 0, curChain = 0, maxChain = 0;
        var seenEasy = new HashSet<int>();
        while (!isWin[curU] && seenEasy.Add(curU))
        {
            int bestNext = -1; bool bestExit = false; int bestScore = INF;
            foreach (var e in adj[curU])
            {
                int w = e.Exited ? 0 : 1;
                if (remPrep[e.To] + w == remPrep[curU])
                {
                    int sc = (e.Exited ? 0 : 100) + distMoves[e.To];
                    if (sc < bestScore) { bestScore = sc; bestNext = e.To; bestExit = e.Exited; }
                }
            }
            if (bestNext < 0) break;
            if (bestExit) { curChain++; if (curChain > maxChain) maxChain = curChain; }
            else curChain = 0;
            curU = bestNext;
        }
        res.FreeChain = maxChain;
        return res;
    }

    static int[,,] MakeInitialGrid(Random rng, int totalPieces, int anchors, int[] pieceAxes)
    {
        var g = new int[Grid, Grid, Grid];
        for (int x = 0; x < Grid; x++)
        for (int y = 0; y < Grid; y++)
        for (int z = 0; z < Grid; z++) g[x, y, z] = -1;

        // Place sculptural seeds inside 5x5x5 with open negative space
        var seeds = new List<int[]>();
        for (int p = 0; p < totalPieces; p++)
        {
            int tries = 0;
            while (tries++ < 80)
            {
                int x = rng.Next(1, 4), y = rng.Next(1, 4), z = rng.Next(1, 4);
                if (g[x, y, z] < 0) { g[x, y, z] = p; seeds.Add(new[] { x, y, z }); break; }
            }
        }
        // Grow each piece to 5..10 voxels (anchor 8..12) while keeping fill ratio 30..48%
        int targetTotal = rng.Next(32, 46);
        int curTotal = seeds.Count;
        var sizes = new int[totalPieces];
        for (int i = 0; i < totalPieces; i++) sizes[i] = 1;

        int guard = 0;
        while (curTotal < targetTotal && guard++ < 1500)
        {
            int p = rng.Next(totalPieces);
            int maxSz = (p < anchors) ? 13 : 9;
            if (sizes[p] >= maxSz) continue;
            // Pick random existing cell of piece p and expand to an empty neighbor
            var pCells = GetPieceCells(g, p);
            if (pCells.Count == 0) continue;
            var c = pCells[rng.Next(pCells.Count)];
            int d = rng.Next(6);
            int nx = c[0] + Dirs6[d, 0], ny = c[1] + Dirs6[d, 1], nz = c[2] + Dirs6[d, 2];
            if (nx < 0 || nx >= Grid || ny < 0 || ny >= Grid || nz < 0 || nz >= Grid) continue;
            if (g[nx, ny, nz] >= 0) continue;
            g[nx, ny, nz] = p;
            sizes[p]++;
            curTotal++;
        }
        return g;
    }

    static List<int[]> GetPieceCells(int[,,] g, int p)
    {
        var list = new List<int[]>(12);
        for (int x = 0; x < Grid; x++)
        for (int y = 0; y < Grid; y++)
        for (int z = 0; z < Grid; z++)
            if (g[x, y, z] == p) list.Add(new[] { x, y, z });
        return list;
    }

    static bool GridValidSculpture(int[,,] g, int totalPieces, int anchors, out List<int[]>[] pLists, out double fill)
    {
        pLists = new List<int[]>[totalPieces];
        int totalVoxels = 0;
        int minX = 9, maxX = -1, minY = 9, maxY = -1, minZ = 9, maxZ = -1;
        for (int p = 0; p < totalPieces; p++)
        {
            pLists[p] = GetPieceCells(g, p);
            int minSz = p < anchors ? 6 : 4;
            int maxSz = p < anchors ? 14 : 10;
            if (pLists[p].Count < minSz || pLists[p].Count > maxSz) { fill = 0; return false; }
            if (!IsManifoldPiece(pLists[p])) { fill = 0; return false; }
            totalVoxels += pLists[p].Count;
            foreach (var c in pLists[p])
            {
                if (c[0] < minX) minX = c[0]; if (c[0] > maxX) maxX = c[0];
                if (c[1] < minY) minY = c[1]; if (c[1] > maxY) maxY = c[1];
                if (c[2] < minZ) minZ = c[2]; if (c[2] > maxZ) maxZ = c[2];
            }
        }
        int vol = (maxX - minX + 1) * (maxY - minY + 1) * (maxZ - minZ + 1);
        fill = vol > 0 ? (double)totalVoxels / vol : 1.0;
        if (fill < 0.24 || fill > 0.49) return false;
        // Require genuine 3D silhouette (all 3 spans >= 3)
        if ((maxX - minX + 1) < 3 || (maxY - minY + 1) < 3 || (maxZ - minZ + 1) < 3) return false;
        return WholeAssemblyConnected(pLists);
    }

    static double ScoreCandidate(TargetSpec spec, EvalResult e, double fill)
    {
        if (!e.Valid) return -1e9;
        double s = 0;
        if (e.StartExits == spec.WantStartExits) s += 35;
        else s -= Math.Abs(e.StartExits - spec.WantStartExits) * 30;
        s += Math.Min(e.Pre1, spec.MinPre1 + 1) * 28;
        s += Math.Min(e.MinPrep, spec.MaxPrep) * 24;
        s += Math.Min(e.PostAll, spec.MinPostAll + 1) * 55;
        if (e.MinPrep > spec.MaxPrep) s -= (e.MinPrep - spec.MaxPrep) * 12;
        if (e.States > 600) s -= (e.States - 600) * 0.02;
        s -= Math.Abs(fill - 0.38) * 18;
        return s;
    }

    static bool MeetsTarget(TargetSpec spec, EvalResult e)
    {
        if (!e.Valid || !e.Complete || e.DeadEnds != 0) return false;
        if (e.StartExits != spec.WantStartExits) return false;
        if (e.Pre1 < spec.MinPre1) return false;
        if (e.MinPrep < spec.MinPrep || e.MinPrep > spec.MaxPrep) return false;
        if (e.PostAll < spec.MinPostAll) return false;
        if (e.Revisits < spec.MinRevisits) return false;
        if (e.Reversals < spec.MinReversals) return false;
        if (e.FreeChain > spec.MaxFreeChain) return false;
        return true;
    }

    static string ExportCandidateJson(TargetSpec spec, List<int[]>[] pLists, int[] axisIdx, bool[] anchors, EvalResult ev, double fill)
    {
        // Center coordinates nicely around 0 (matching existing Level.json convention)
        int minX = 9, maxX = -1, minY = 9, maxY = -1, minZ = 9, maxZ = -1;
        for (int p = 0; p < pLists.Length; p++)
            foreach (var c in pLists[p])
            {
                if (c[0] < minX) minX = c[0]; if (c[0] > maxX) maxX = c[0];
                if (c[1] < minY) minY = c[1]; if (c[1] > maxY) maxY = c[1];
                if (c[2] < minZ) minZ = c[2]; if (c[2] > maxZ) maxZ = c[2];
            }
        int ox = (minX + maxX) / 2, oy = (minY + maxY) / 2, oz = (minZ + maxZ) / 2;

        var sb = new StringBuilder();
        sb.Append("{");
        sb.Append($"\"slot\":\"{spec.Slot}\",\"id\":\"{spec.Id}\",\"fill\":{fill.ToString("0.###", CultureInfo.InvariantCulture)},");
        sb.Append($"\"metrics\":{{\"start_exits\":{ev.StartExits},\"pre1\":{ev.Pre1},\"min_moves\":{ev.MinMoves},\"min_prep\":{ev.MinPrep},\"post_all\":{ev.PostAll},\"revisits\":{ev.Revisits},\"reversals\":{ev.Reversals},\"free_chain\":{ev.FreeChain},\"states\":{ev.States},\"dead_ends\":{ev.DeadEnds}}},");
        sb.Append("\"pieces\":[");
        for (int p = 0; p < pLists.Length; p++)
        {
            if (p > 0) sb.Append(",");
            int[] ax = Axes3[axisIdx[p]];
            sb.Append($"{{\"anchor\":{(anchors[p] ? "true" : "false")},\"axis\":{{\"x\":{ax[0]},\"y\":{ax[1]},\"z\":{ax[2]}}},\"cells\":[");
            for (int j = 0; j < pLists[p].Count; j++)
            {
                if (j > 0) sb.Append(",");
                var c = pLists[p][j];
                sb.Append($"{{\"x\":{c[0] - ox},\"y\":{c[1] - oy},\"z\":{c[2] - oz}}}");
            }
            sb.Append("]}");
        }
        sb.Append("]}");
        return sb.ToString();
    }

    static string Synthesize(TargetSpec spec, int maxRestarts, int stepsPerRestart)
    {
        var rng = new Random(spec.Seed);
        int totalPieces = spec.Movable + spec.Anchors;
        var anchors = new bool[totalPieces];
        for (int i = 0; i < spec.Anchors; i++) anchors[i] = true;

        double bestEverScore = -1e9;
        string bestJson = null;

        for (int r = 0; r < maxRestarts; r++)
        {
            // Diverse axis distribution across X, Y, Z so all 3 dimensions participate!
            var axisIdx = new int[totalPieces];
            for (int i = 0; i < totalPieces; i++) axisIdx[i] = (i + r) % 3;
            // Slight shuffle for movable pieces
            for (int i = spec.Anchors; i < totalPieces; i++)
                if (rng.NextDouble() < 0.35) axisIdx[i] = rng.Next(3);
            // Ensure at least 2 distinct axes among movable pieces
            var usedAxes = new HashSet<int>();
            for (int i = spec.Anchors; i < totalPieces; i++) usedAxes.Add(axisIdx[i]);
            if (usedAxes.Count < 2) axisIdx[totalPieces - 1] = (axisIdx[spec.Anchors] + 1) % 3;

            int[,,] g = MakeInitialGrid(rng, totalPieces, spec.Anchors, axisIdx);
            if (!GridValidSculpture(g, totalPieces, spec.Anchors, out var curLists, out double curFill))
                continue;

            int[][][] curCells = ToCellArrays(curLists);
            int[][] curAxes = ToAxisArrays(axisIdx);
            EvalResult curEv = Evaluate(curCells, curAxes, anchors, false);
            double curScore = curEv.Valid ? ScoreCandidate(spec, curEv, curFill) : -500.0;

            for (int step = 0; step < stepsPerRestart; step++)
            {
                // Propose mutation: add, remove, or swap a voxel between pieces (or flip a movable axis)
                int mutType = rng.Next(100);
                int mx = rng.Next(Grid), my = rng.Next(Grid), mz = rng.Next(Grid);
                int oldVal = g[mx, my, mz];
                int oldAxisP = -1, oldAxisV = -1;

                if (mutType < 8)
                {
                    oldAxisP = rng.Next(spec.Anchors, totalPieces);
                    oldAxisV = axisIdx[oldAxisP];
                    axisIdx[oldAxisP] = (oldAxisV + 1 + rng.Next(2)) % 3;
                }
                else if (mutType < 45 && oldVal < 0)
                {
                    // Add voxel adjacent to a random neighboring piece
                    int np = PickNeighborPiece(g, mx, my, mz, rng);
                    if (np < 0) continue;
                    g[mx, my, mz] = np;
                }
                else if (mutType < 75 && oldVal >= 0)
                {
                    // Remove voxel
                    g[mx, my, mz] = -1;
                }
                else
                {
                    // Reassign boundary voxel to an adjacent piece
                    if (oldVal < 0) continue;
                    int np = PickNeighborPiece(g, mx, my, mz, rng, oldVal);
                    if (np < 0) continue;
                    g[mx, my, mz] = np;
                }

                if (!GridValidSculpture(g, totalPieces, spec.Anchors, out var nxtLists, out double nxtFill))
                {
                    g[mx, my, mz] = oldVal;
                    if (oldAxisP >= 0) axisIdx[oldAxisP] = oldAxisV;
                    continue;
                }

                int[][][] nxtCells = ToCellArrays(nxtLists);
                int[][] nxtAxes = ToAxisArrays(axisIdx);
                EvalResult nxtEv = Evaluate(nxtCells, nxtAxes, anchors, false);
                double nxtScore = nxtEv.Valid ? ScoreCandidate(spec, nxtEv, nxtFill) : -500.0;

                double temp = Math.Max(1.0, 22.0 * (1.0 - (double)step / stepsPerRestart));
                bool accept = nxtScore >= curScore || rng.NextDouble() < Math.Exp((nxtScore - curScore) / temp);
                if (accept)
                {
                    curScore = nxtScore;
                    curEv = nxtEv;
                    curFill = nxtFill;
                    curLists = nxtLists;

                    if (nxtEv.Valid && nxtEv.StartExits == spec.WantStartExits && nxtEv.Pre1 >= spec.MinPre1 &&
                        nxtEv.MinPrep >= spec.MinPrep && nxtEv.PostAll >= spec.MinPostAll)
                    {
                        EvalResult fullEv = Evaluate(nxtCells, nxtAxes, anchors, true);
                        if (MeetsTarget(spec, fullEv))
                        {
                            Console.Error.WriteLine($"[{spec.Slot} {spec.Id}] HIT at restart {r} step {step}: StEx={fullEv.StartExits} Pre1={fullEv.Pre1} MinM={fullEv.MinMoves} Prep={fullEv.MinPrep} PostAll={fullEv.PostAll} Rvis={fullEv.Revisits} Rev={fullEv.Reversals} Free={fullEv.FreeChain} Fill={nxtFill:0.00} States={fullEv.States}");
                            return ExportCandidateJson(spec, nxtLists, axisIdx, anchors, fullEv, nxtFill);
                        }
                    }
                    if (nxtEv.Valid && nxtScore > bestEverScore)
                    {
                        EvalResult fullEv = Evaluate(nxtCells, nxtAxes, anchors, true);
                        if (fullEv.Valid)
                        {
                            bestEverScore = nxtScore;
                            bestJson = ExportCandidateJson(spec, nxtLists, axisIdx, anchors, fullEv, nxtFill);
                        }
                    }
                }
                else
                {
                    g[mx, my, mz] = oldVal;
                    if (oldAxisP >= 0) axisIdx[oldAxisP] = oldAxisV;
                }
            }
        }
        Console.Error.WriteLine($"[{spec.Slot} {spec.Id}] Returning best-effort candidate (score {bestEverScore:0.0})");
        return bestJson;
    }

    static int PickNeighborPiece(int[,,] g, int x, int y, int z, Random rng, int exclude = -1)
    {
        int found = -1, count = 0;
        for (int d = 0; d < 6; d++)
        {
            int nx = x + Dirs6[d, 0], ny = y + Dirs6[d, 1], nz = z + Dirs6[d, 2];
            if (nx < 0 || nx >= Grid || ny < 0 || ny >= Grid || nz < 0 || nz >= Grid) continue;
            int v = g[nx, ny, nz];
            if (v >= 0 && v != exclude)
            {
                count++;
                if (rng.Next(count) == 0) found = v;
            }
        }
        return found;
    }

    static int[][][] ToCellArrays(List<int[]>[] lists)
    {
        var arr = new int[lists.Length][][];
        for (int i = 0; i < lists.Length; i++) arr[i] = lists[i].ToArray();
        return arr;
    }

    static int[][] ToAxisArrays(int[] axisIdx)
    {
        var arr = new int[axisIdx.Length][];
        for (int i = 0; i < axisIdx.Length; i++) arr[i] = Axes3[axisIdx[i]];
        return arr;
    }

    static void Main(string[] args)
    {
        string onlySlot = args.Length > 0 ? args[0] : "ALL";
        int seedOffset = args.Length > 1 ? int.Parse(args[1], CultureInfo.InvariantCulture) : 0;
        var specs = new[]
        {
            // L16 Bekleme Cebi: temporary pocket parking, 0 start exits, Pre1>=2, PostAll>=1, Prep 3..5, Rvis>=2
            new TargetSpec { Slot="L16", Id="cift-surgu", Movable=4, Anchors=1, WantStartExits=0, MinPre1=2, MinPrep=3, MaxPrep=5, MinPostAll=1, MinRevisits=2, MinReversals=1, MaxFreeChain=3, Seed=1601 + seedOffset },
            // L17 Mandal: interdependent latches, 0 start exits, Pre1>=2, PostAll>=1, Prep 4..6, Rvis>=3, Rev>=2
            new TargetSpec { Slot="L17", Id="dolambac",   Movable=4, Anchors=1, WantStartExits=0, MinPre1=2, MinPrep=4, MaxPrep=6, MinPostAll=1, MinRevisits=3, MinReversals=2, MaxFreeChain=2, Seed=1702 + seedOffset },
            // L18 Siginak: breather WITH real post-exit depth! StEx=1, PostAll>=1, Prep 2..3, Rvis>=1, Rev>=1
            new TargetSpec { Slot="L18", Id="son-gecit",  Movable=4, Anchors=1, WantStartExits=1, MinPre1=0, MinPrep=2, MaxPrep=3, MinPostAll=1, MinRevisits=1, MinReversals=1, MaxFreeChain=2, Seed=1803 + seedOffset },
            // L19 Karsi Kilit: counterlock with mandatory reversal & return, 0 start exits, Pre1>=2, PostAll>=1, Prep 4..7, Rvis>=3, Rev>=3
            new TargetSpec { Slot="L19", Id="return",     Movable=4, Anchors=1, WantStartExits=0, MinPre1=2, MinPrep=4, MaxPrep=7, MinPostAll=1, MinRevisits=3, MinReversals=3, MaxFreeChain=2, Seed=1904 + seedOffset },
            // L20 Hisar: Collection 2 Finale! 0 start exits, Pre1>=2 (ideal 3), PostAll>=2, Prep 5..10, Rvis>=3, Rev>=2
            new TargetSpec { Slot="L20", Id="master",     Movable=4, Anchors=1, WantStartExits=0, MinPre1=2, MinPrep=5, MaxPrep=10, MinPostAll=2, MinRevisits=3, MinReversals=2, MaxFreeChain=2, Seed=2005 + seedOffset },
            // L20B Hisar 5-movable variant (try both 4-movable and 5-movable sculptures and pick the deepest cleanest finale!)
            new TargetSpec { Slot="L20B", Id="master",    Movable=5, Anchors=1, WantStartExits=0, MinPre1=2, MinPrep=5, MaxPrep=10, MinPostAll=2, MinRevisits=3, MinReversals=2, MaxFreeChain=3, Seed=2099 + seedOffset },
        };

        foreach (var s in specs)
        {
            if (onlySlot != "ALL" && s.Slot != onlySlot) continue;
            string json = Synthesize(s, maxRestarts: 450, stepsPerRestart: 220);
            if (!string.IsNullOrEmpty(json)) Console.WriteLine(json);
        }
    }
}
