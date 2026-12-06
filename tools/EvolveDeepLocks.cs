using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

// Evolutionary Beam Designer for L16-20 Mechanical Depth Pilot.
// Loads existing deep seeds (e.g. Pre1=3 and PostAll=2 sculptures), applies 1-voxel and 2-voxel
// coordinated manifold mutations, and builds a Pareto archive of high-depth, open-silhouette puzzles.
class EvolveDeepLocks
{
    const int Grid = 5;
    static readonly int[,] Dirs6 = { {1,0,0},{-1,0,0},{0,1,0},{0,-1,0},{0,0,1},{0,0,-1} };
    static readonly int[][] Axes3 = { new[]{1,0,0}, new[]{0,1,0}, new[]{0,0,1} };

    struct Edge { public int To, Piece, Dir; public bool Exited; }
    struct RevEdge { public int From; public bool Exited; }
    struct AugItem { public ulong Key; public int Cost; }

    sealed class Candidate
    {
        public int[,,] Voxels;
        public int[] AxisIdx;
        public bool[] Anchors;
        public double Fill;
        public int StartExits, Pre1, MinMoves, MinPrep, PostAll, PostEasy, Revisits, Reversals, FreeChain, States;
        public double Score;
        public string Sig;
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

    static bool IsManifoldPiece(List<int[]> cells)
    {
        if (cells.Count < 4 || cells.Count > 14) return false;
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

    static long PackState(Motion m)
    {
        long key = 0;
        for (int i = 0; i < m.Count; i++)
        {
            int code = m.Removed(i) ? 31 : Math.Max(0, Math.Min(30, (int)Math.Round(m.Offset(i)) + 15));
            key |= ((long)code) << (i * 5);
        }
        return key;
    }

    static bool ValidateAndEvaluate(int[,,] g, int[] axisIdx, bool[] anchors, bool fullMetrics, out Candidate cand)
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
        if (fill < 0.25 || fill > 0.48) return false;

        var allCells = new List<int[]>(totalVoxels);
        for (int i = 0; i < n; i++)
        {
            int minSz = anchors[i] ? 6 : 4;
            int maxSz = anchors[i] ? 14 : 10;
            if (pLists[i].Count < minSz || pLists[i].Count > maxSz) return false;
            if (!IsManifoldPiece(pLists[i])) return false;
            allCells.AddRange(pLists[i]);
        }
        if (!IsConnected6(allCells)) return false;

        var cells = new int[n][][];
        var axes = new int[n][];
        int[][] pMin = new int[n][], pMax = new int[n][];
        int[] gMin = { minX, minY, minZ }, gMax = { maxX, maxY, maxZ };
        for (int i = 0; i < n; i++)
        {
            cells[i] = pLists[i].ToArray();
            axes[i] = Axes3[axisIdx[i]];
            pMin[i] = new[] { 99, 99, 99 }; pMax[i] = new[] { -99, -99, -99 };
            foreach (var c in cells[i])
                for (int k = 0; k < 3; k++) { if (c[k] < pMin[i][k]) pMin[i][k] = c[k]; if (c[k] > pMax[i][k]) pMax[i][k] = c[k]; }
        }

        var start = new Motion(cells, axes, anchors);
        int startExits = 0;
        for (int i = 0; i < n; i++)
            if (!anchors[i] && (start.CanExit(i, -1) || start.CanExit(i, 1))) startExits++;

        const int MaxStates = 2000;
        var idByKey = new Dictionary<long, int>(256);
        var states = new List<Motion>(256);
        var freedOf = new List<int>(256);
        var isWin = new List<bool>(256);
        var adj = new List<List<Edge>>(256);
        var revAdj = new List<List<RevEdge>>(256);

        idByKey[PackState(start)] = 0;
        states.Add(start); freedOf.Add(0); isWin.Add(start.Won);
        adj.Add(new List<Edge>()); revAdj.Add(new List<RevEdge>());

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
                        if (states.Count >= MaxStates) return false;
                        v = states.Count;
                        idByKey[key] = v;
                        states.Add(nxt);
                        int f = 0; for (int k = 0; k < n; k++) if (!anchors[k] && nxt.Removed(k)) f++;
                        freedOf.Add(f); isWin.Add(nxt.Won);
                        adj.Add(new List<Edge>()); revAdj.Add(new List<RevEdge>());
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
        if (!canWin[0]) return false;
        for (int i = 0; i < V; i++) if (!canWin[i]) return false; // 0 dead ends strictly enforced!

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

        cand = new Candidate
        {
            Voxels = (int[,,])g.Clone(),
            AxisIdx = (int[])axisIdx.Clone(),
            Anchors = (bool[])anchors.Clone(),
            Fill = fill,
            StartExits = startExits,
            Pre1 = pre1 >= INF ? 0 : pre1,
            MinMoves = minMoves,
            MinPrep = remPrep[0],
            PostAll = postAll >= INF ? 0 : postAll,
            States = V
        };

        if (fullMetrics)
        {
            // Revisits
            var vDist = new Dictionary<ulong, int>(512);
            var vDq = new LinkedList<AugItem>();
            vDist[0UL] = 0; vDq.AddFirst(new AugItem { Key = 0UL, Cost = 0 });
            while (vDq.Count > 0)
            {
                var cur = vDq.First.Value; vDq.RemoveFirst();
                if (vDist[cur.Key] != cur.Cost) continue;
                int u = (int)(cur.Key >> 32);
                int lastP = (int)((cur.Key >> 16) & 0xFu) - 1;
                uint movedMask = (uint)(cur.Key & 0xFFFFu);
                if (isWin[u]) { cand.Revisits = cur.Cost; break; }
                foreach (var e in adj[u])
                {
                    bool seenP = ((movedMask >> e.Piece) & 1u) != 0u;
                    int w = (lastP >= 0 && e.Piece != lastP && seenP) ? 1 : 0;
                    uint nm = movedMask | (1u << e.Piece);
                    ulong nk = ((ulong)(uint)e.To << 32) | ((ulong)(uint)(e.Piece + 1) << 16) | nm;
                    int nc = cur.Cost + w;
                    if (!vDist.TryGetValue(nk, out int old) || nc < old)
                    {
                        if (!vDist.ContainsKey(nk) && vDist.Count >= 120000) { cand.Revisits = -1; break; }
                        vDist[nk] = nc;
                        if (w == 0) vDq.AddFirst(new AugItem { Key = nk, Cost = nc }); else vDq.AddLast(new AugItem { Key = nk, Cost = nc });
                    }
                }
                if (cand.Revisits < 0) break;
            }
            // Reversals
            var rDist = new Dictionary<ulong, int>(512);
            var rDq = new LinkedList<AugItem>();
            rDist[0UL] = 0; rDq.AddFirst(new AugItem { Key = 0UL, Cost = 0 });
            while (rDq.Count > 0)
            {
                var cur = rDq.First.Value; rDq.RemoveFirst();
                if (rDist[cur.Key] != cur.Cost) continue;
                int u = (int)(cur.Key >> 32);
                uint dMask = (uint)(cur.Key & 0xFFFFFFFFu);
                if (isWin[u]) { cand.Reversals = cur.Cost; break; }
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
                        if (!rDist.ContainsKey(nk) && rDist.Count >= 120000) { cand.Reversals = -1; break; }
                        rDist[nk] = nc;
                        if (w == 0) rDq.AddFirst(new AugItem { Key = nk, Cost = nc }); else rDq.AddLast(new AugItem { Key = nk, Cost = nc });
                    }
                }
                if (cand.Reversals < 0) break;
            }
            // HintSolver check
            Motion sim = start.Copy();
            int hs = 0;
            while (!sim.Won && hs < 35)
            {
                if (!HintSolver.TryNext(sim, out int hp, out int hslot, out float ht)) return false;
                sim.Move(hp, hslot, ht - sim.Offset(hp, hslot));
                hs++;
            }
            if (!sim.Won) return false;
        }
        cand.Sig = ComputeGridSig(g);
        return true;
    }

    static string ComputeGridSig(int[,,] g)
    {
        var sb = new StringBuilder(125);
        for (int x = 0; x < Grid; x++)
        for (int y = 0; y < Grid; y++)
        for (int z = 0; z < Grid; z++)
            sb.Append(g[x, y, z] < 0 ? '.' : (char)('0' + g[x, y, z]));
        return sb.ToString();
    }

    static int PickNeighbor(int[,,] g, int x, int y, int z, Random rng, int exclude = -1)
    {
        int found = -1, cnt = 0;
        for (int d = 0; d < 6; d++)
        {
            int nx = x + Dirs6[d, 0], ny = y + Dirs6[d, 1], nz = z + Dirs6[d, 2];
            if (nx < 0 || nx >= Grid || ny < 0 || ny >= Grid || nz < 0 || nz >= Grid) continue;
            int v = g[nx, ny, nz];
            if (v >= 0 && v != exclude) { cnt++; if (rng.Next(cnt) == 0) found = v; }
        }
        return found;
    }

    static Candidate LoadSeed(string compactLine)
    {
        // Format: piece0;piece1;... where each piece = anchor|ax,ay,az|x,y,z:x,y,z:...
        var pStrs = compactLine.Split('#');
        int n = pStrs.Length;
        var g = new int[Grid, Grid, Grid];
        for (int x = 0; x < Grid; x++) for (int y = 0; y < Grid; y++) for (int z = 0; z < Grid; z++) g[x, y, z] = -1;
        var axisIdx = new int[n];
        var anchors = new bool[n];
        var rawCells = new List<int[]>[n];
        int minX = 99, minY = 99, minZ = 99;
        for (int i = 0; i < n; i++)
        {
            var kv = pStrs[i].Split('|');
            anchors[i] = kv[0] == "1";
            var a = kv[1].Split(',');
            axisIdx[i] = a[0] == "1" ? 0 : (a[1] == "1" ? 1 : 2);
            rawCells[i] = new List<int[]>();
            foreach (var cs in kv[2].Split(';'))
            {
                var p = cs.Split(',');
                int x = int.Parse(p[0]), y = int.Parse(p[1]), z = int.Parse(p[2]);
                if (x < minX) minX = x; if (y < minY) minY = y; if (z < minZ) minZ = z;
                rawCells[i].Add(new[] { x, y, z });
            }
        }
        for (int i = 0; i < n; i++)
            foreach (var c in rawCells[i])
            {
                int nx = c[0] - minX, ny = c[1] - minY, nz = c[2] - minZ;
                if (nx >= 0 && nx < Grid && ny >= 0 && ny < Grid && nz >= 0 && nz < Grid) g[nx, ny, nz] = i;
            }
        if (ValidateAndEvaluate(g, axisIdx, anchors, true, out var cand)) return cand;
        return null;
    }

    static double ModeScore(string mode, Candidate c)
    {
        if (mode == "breather")
        {
            // L18 breather: StEx=1, PostAll>=1, Prep=2, clean low fill
            double s = (c.StartExits == 1 ? 60 : -40) + Math.Min(c.PostAll, 2) * 80 + Math.Min(c.MinPrep, 3) * 35;
            if (c.MinPrep > 3) s -= (c.MinPrep - 3) * 20;
            return s - Math.Abs(c.Fill - 0.36) * 20;
        }
        // Deep multi-stage lock (L17 / L19 / L20): maximize StEx==0 + Pre1>=2 + PostAll>=1..2 + MinPrep!
        double sc = (c.StartExits == 0 ? 80 : -60);
        sc += Math.Min(c.Pre1, 4) * 55;
        sc += Math.Min(c.PostAll, 3) * 85;
        sc += Math.Min(c.MinPrep, 8) * 32;
        if (c.Pre1 >= 2 && c.PostAll >= 1) sc += 120; // Golden combo bonus!
        if (c.Pre1 >= 2 && c.PostAll >= 2) sc += 150; // Finale double-post-lock bonus!
        if (c.Pre1 >= 3 && c.PostAll >= 1) sc += 140;
        sc -= Math.Abs(c.Fill - 0.38) * 20;
        return sc;
    }

    static string ToJson(Candidate c)
    {
        int n = c.AxisIdx.Length;
        var pLists = new List<int[]>[n];
        for (int i = 0; i < n; i++) pLists[i] = new List<int[]>();
        int minX = 9, maxX = -1, minY = 9, maxY = -1, minZ = 9, maxZ = -1;
        for (int x = 0; x < Grid; x++)
        for (int y = 0; y < Grid; y++)
        for (int z = 0; z < Grid; z++)
        {
            int p = c.Voxels[x, y, z];
            if (p < 0) continue;
            pLists[p].Add(new[] { x, y, z });
            if (x < minX) minX = x; if (x > maxX) maxX = x;
            if (y < minY) minY = y; if (y > maxY) maxY = y;
            if (z < minZ) minZ = z; if (z > maxZ) maxZ = z;
        }
        int ox = (minX + maxX) / 2, oy = (minY + maxY) / 2, oz = (minZ + maxZ) / 2;
        var sb = new StringBuilder();
        sb.Append("{");
        sb.Append($"\"fill\":{c.Fill.ToString("0.###", CultureInfo.InvariantCulture)},");
        sb.Append($"\"metrics\":{{\"start_exits\":{c.StartExits},\"pre1\":{c.Pre1},\"min_moves\":{c.MinMoves},\"min_prep\":{c.MinPrep},\"post_all\":{c.PostAll},\"revisits\":{c.Revisits},\"reversals\":{c.Reversals},\"states\":{c.States}}},");
        sb.Append("\"pieces\":[");
        for (int p = 0; p < n; p++)
        {
            if (p > 0) sb.Append(",");
            int[] ax = Axes3[c.AxisIdx[p]];
            sb.Append($"{{\"anchor\":{(c.Anchors[p] ? "true" : "false")},\"axis\":{{\"x\":{ax[0]},\"y\":{ax[1]},\"z\":{ax[2]}}},\"cells\":[");
            for (int j = 0; j < pLists[p].Count; j++)
            {
                if (j > 0) sb.Append(",");
                var v = pLists[p][j];
                sb.Append($"{{\"x\":{v[0] - ox},\"y\":{v[1] - oy},\"z\":{v[2] - oz}}}");
            }
            sb.Append("]}");
        }
        sb.Append("]}");
        return sb.ToString();
    }

    static void Main(string[] args)
    {
        string seedFile = args[0];
        string mode = args.Length > 1 ? args[1] : "deep";
        int seedVal = args.Length > 2 ? int.Parse(args[2]) : 42;
        var rng = new Random(seedVal);

        var beam = new List<Candidate>();
        var seen = new HashSet<string>();
        foreach (var line in File.ReadAllLines(seedFile))
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            var c = LoadSeed(line.Trim());
            if (c != null && seen.Add(c.Sig))
            {
                c.Score = ModeScore(mode, c);
                beam.Add(c);
                Console.Error.WriteLine($"Seed loaded: StEx={c.StartExits} Pre1={c.Pre1} MinM={c.MinMoves} Prep={c.MinPrep} PostAll={c.PostAll} Rvis={c.Revisits} Rev={c.Reversals} Fill={c.Fill:0.00} States={c.States}");
            }
        }
        if (beam.Count == 0) return;

        var archive = new List<Candidate>(beam);
        const int BeamWidth = 22;
        const int Generations = 45;
        const int KidsPerParent = 28;

        for (int gen = 0; gen < Generations; gen++)
        {
            var nextPop = new List<Candidate>(beam);
            foreach (var parent in beam)
            {
                for (int k = 0; k < KidsPerParent; k++)
                {
                    var g = (int[,,])parent.Voxels.Clone();
                    var ax = (int[])parent.AxisIdx.Clone();
                    int n = ax.Length;
                    // Apply 1 or 2 coordinated mutations
                    int muts = rng.Next(100) < 42 ? 2 : 1;
                    bool changed = false;
                    for (int m = 0; m < muts; m++)
                    {
                        int r = rng.Next(100);
                        int x = rng.Next(Grid), y = rng.Next(Grid), z = rng.Next(Grid);
                        if (r < 5)
                        {
                            int p = rng.Next(n);
                            if (!parent.Anchors[p]) { ax[p] = (ax[p] + 1 + rng.Next(2)) % 3; changed = true; }
                        }
                        else if (r < 42 && g[x, y, z] < 0)
                        {
                            int np = PickNeighbor(g, x, y, z, rng);
                            if (np >= 0) { g[x, y, z] = np; changed = true; }
                        }
                        else if (r < 72 && g[x, y, z] >= 0)
                        {
                            g[x, y, z] = -1; changed = true;
                        }
                        else if (g[x, y, z] >= 0)
                        {
                            int np = PickNeighbor(g, x, y, z, rng, g[x, y, z]);
                            if (np >= 0) { g[x, y, z] = np; changed = true; }
                        }
                    }
                    if (!changed) continue;
                    string sig = ComputeGridSig(g);
                    if (!seen.Add(sig)) continue;
                    if (!ValidateAndEvaluate(g, ax, parent.Anchors, false, out var child)) continue;
                    child.Score = ModeScore(mode, child);
                    nextPop.Add(child);
                }
            }
            nextPop.Sort((a, b) => b.Score.CompareTo(a.Score));
            // Keep top BeamWidth with diversity (allow max 2 per (Pre1, PostAll, MinPrep) bucket)
            beam.Clear();
            var bucketCount = new Dictionary<string, int>();
            foreach (var c in nextPop)
            {
                string b = $"{c.StartExits}:{c.Pre1}:{c.PostAll}:{c.MinPrep}";
                bucketCount.TryGetValue(b, out int cnt);
                if (cnt >= 3 && beam.Count >= 10) continue;
                bucketCount[b] = cnt + 1;
                beam.Add(c);
                if (beam.Count >= BeamWidth) break;
            }
            if (gen % 15 == 14 || gen == Generations - 1)
            {
                var top = beam[0];
                Console.Error.WriteLine($"Gen {gen+1}: top StEx={top.StartExits} Pre1={top.Pre1} MinM={top.MinMoves} Prep={top.MinPrep} PostAll={top.PostAll} Fill={top.Fill:0.00} States={top.States} Score={top.Score:0.0}");
            }
        }

        // Full-verify top 12 diverse beam candidates and emit JSON lines!
        int emitted = 0;
        foreach (var c in beam)
        {
            if (ValidateAndEvaluate(c.Voxels, c.AxisIdx, c.Anchors, true, out var verified))
            {
                Console.WriteLine(ToJson(verified));
                emitted++;
                if (emitted >= 12) break;
            }
        }
    }
}
