using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

// Deterministic Random / Greedy / Solver Player Simulation using production Motion.cs & HintSolver.cs
// including exact production ReadyForAutoExit rules.
class PlayerSim
{
    struct MoveChoice
    {
        public int Piece, Slot, Dir;
        public float Target;
        public bool IsExit;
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

    static List<MoveChoice> EnumerateLegalMoves(Motion s, int[] gMin, int[] gMax, int[][] pMin, int[][] pMax)
    {
        var list = new List<MoveChoice>(32);
        for (int p = 0; p < s.Count; p++)
        {
            if (s.Removed(p) || s.Fixed(p)) continue;
            for (int sl = 0; sl < s.AxisCount(p); sl++)
            {
                float cur = s.Offset(p, sl);
                int lane = s.AxisLane(p, sl);
                int minB = gMin[lane] - pMax[p][lane];
                int maxB = gMax[lane] - pMin[p][lane];
                bool canNeg = s.CanExit(p, sl, -1);
                bool canPos = s.CanExit(p, sl, +1);
                float left = s.ExitTarget(p, sl, -1);
                float right = s.ExitTarget(p, sl, +1);
                if (canNeg) list.Add(new MoveChoice { Piece = p, Slot = sl, Dir = -1, Target = left, IsExit = true });
                if (canPos) list.Add(new MoveChoice { Piece = p, Slot = sl, Dir = +1, Target = right, IsExit = true });

                float lo = Math.Max(Math.Min(left, right), minB);
                float hi = Math.Min(Math.Max(left, right), maxB);
                for (int iv = (int)Math.Ceiling(lo); iv <= (int)Math.Floor(hi); iv++)
                {
                    float delta = iv - cur;
                    if (Math.Abs(delta) < 0.1f) continue;
                    int dir = delta > 0 ? 1 : -1;
                    // Skip partial stops in a clear exit direction that already trigger auto-exit
                    if ((dir < 0 && canNeg) || (dir > 0 && canPos)) continue;
                    Motion probe = s.Copy();
                    float reached = probe.Slide(p, sl, delta, out bool autoEx);
                    if (!autoEx && Math.Abs(reached - cur) < 0.1f) continue;
                    list.Add(new MoveChoice { Piece = p, Slot = sl, Dir = dir, Target = reached, IsExit = autoEx });
                }
            }
        }
        return list;
    }

    static bool ApplyWithProductionAutoExit(Motion s, MoveChoice mv)
    {
        float startOff = s.Offset(mv.Piece, mv.Slot);
        float delta = mv.Target - startOff;
        s.Slide(mv.Piece, mv.Slot, delta, out bool autoEx);
        if (autoEx || s.ReadyForAutoExit(mv.Piece, mv.Slot, mv.Dir, startOff, onRelease: true))
        {
            s.Slide(mv.Piece, mv.Slot, mv.Dir * float.MaxValue, out _);
            s.FinishExit(mv.Piece, mv.Slot, mv.Dir);
            return true;
        }
        return false;
    }

    static void RunSolver(Motion start, out bool won, out int moves, out int prepMoves, out int directConsecExits, out int postFirstExitPrep)
    {
        Motion m = start.Copy();
        moves = 0; prepMoves = 0; directConsecExits = 0; postFirstExitPrep = 0;
        bool seenExit = false;
        int curChain = 0;
        while (!m.Won && moves < 50)
        {
            if (!HintSolver.TryNext(m, out int p, out int sl, out float target)) break;
            float before = m.Offset(p, sl);
            int dir = target >= before ? 1 : -1;
            bool isExit = m.CanExit(p, sl, dir);
            m.Move(p, sl, target - before);
            moves++;
            if (m.Removed(p) || isExit)
            {
                seenExit = true;
                curChain++;
                if (curChain > directConsecExits) directConsecExits = curChain;
            }
            else
            {
                prepMoves++;
                if (seenExit) postFirstExitPrep++;
                curChain = 0;
            }
        }
        won = m.Won;
    }

    static void RunTrial(
        Motion start, int[] gMin, int[] gMax, int[][] pMin, int[][] pMax,
        bool greedy, int moveBudget, Random rng,
        out bool won, out int moves, out int directExits, out int totalExits)
    {
        Motion m = start.Copy();
        moves = 0; directExits = 0; totalExits = 0;
        int lastP = -1, lastSl = -1, lastDir = 0;

        while (!m.Won && moves < moveBudget)
        {
            var legal = EnumerateLegalMoves(m, gMin, gMax, pMin, pMax);
            if (legal.Count == 0) break;

            MoveChoice chosen;
            if (greedy)
            {
                var exits = legal.FindAll(x => x.IsExit);
                if (exits.Count > 0)
                {
                    chosen = exits[rng.Next(exits.Count)];
                }
                else
                {
                    // Avoid trivial immediate reversal on the same piece/slot if alternatives exist
                    var nonRev = legal.FindAll(x => !(x.Piece == lastP && x.Slot == lastSl && x.Dir == -lastDir));
                    var pool = nonRev.Count > 0 ? nonRev : legal;
                    chosen = pool[rng.Next(pool.Count)];
                }
            }
            else
            {
                chosen = legal[rng.Next(legal.Count)];
            }

            bool prevWasExit = (moves == 0) || (lastP == -2);
            bool exited = ApplyWithProductionAutoExit(m, chosen);
            moves++;
            if (exited)
            {
                totalExits++;
                if (prevWasExit) directExits++;
                lastP = -2; lastSl = -1; lastDir = 0;
            }
            else
            {
                lastP = chosen.Piece; lastSl = chosen.Slot; lastDir = chosen.Dir;
            }
        }
        won = m.Won;
    }

    static void Main(string[] args)
    {
        string path = args[0];
        int trials = args.Length > 1 ? int.Parse(args[1], CultureInfo.InvariantCulture) : 100;
        int budgetMult = args.Length > 2 ? int.Parse(args[2], CultureInfo.InvariantCulture) : 3;

        var rows = new List<string>();
        foreach (var line in File.ReadAllLines(path))
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            var top = line.Split(new[] { "::" }, StringSplitOptions.None);
            string id = top[0];
            int order = int.Parse(top[1], CultureInfo.InvariantCulture);
            var pStrs = top[2].Split('#');
            int n = pStrs.Length;
            var cells = new int[n][][];
            var axes = new int[n][];
            var anchors = new bool[n];
            var axes2 = new int[n][];
            var gMin = new[] { int.MaxValue, int.MaxValue, int.MaxValue };
            var gMax = new[] { int.MinValue, int.MinValue, int.MinValue };
            var pMin = new int[n][];
            var pMax = new int[n][];
            for (int i = 0; i < n; i++)
            {
                var kv = pStrs[i].Split('|');
                axes[i] = ParseVec(kv[0]);
                var cStrs = kv[1].Split(';');
                cells[i] = new int[cStrs.Length][];
                pMin[i] = new[] { int.MaxValue, int.MaxValue, int.MaxValue };
                pMax[i] = new[] { int.MinValue, int.MinValue, int.MinValue };
                for (int j = 0; j < cStrs.Length; j++)
                {
                    cells[i][j] = ParseVec(cStrs[j]);
                    for (int k = 0; k < 3; k++)
                    {
                        if (cells[i][j][k] < pMin[i][k]) pMin[i][k] = cells[i][j][k];
                        if (cells[i][j][k] > pMax[i][k]) pMax[i][k] = cells[i][j][k];
                        if (cells[i][j][k] < gMin[k]) gMin[k] = cells[i][j][k];
                        if (cells[i][j][k] > gMax[k]) gMax[k] = cells[i][j][k];
                    }
                }
                anchors[i] = kv[2] == "1";
                axes2[i] = kv[3].Length > 0 ? ParseVec(kv[3]) : null;
            }

            Motion start = new Motion(cells, axes, anchors, axes2);
            RunSolver(start, out bool sWon, out int sMoves, out int sPrep, out int sMaxChain, out int sPostPrep);
            // Meaningful human-scale move budget: max(12, solver_moves * budgetMult) capped at 40
            int budget = Math.Min(40, Math.Max(12, sMoves * budgetMult));

            int rWins = 0, rMoveSum = 0, rDirect = 0, rTotalEx = 0;
            int gWins = 0, gMoveSum = 0, gDirect = 0, gTotalEx = 0;

            for (int t = 0; t < trials; t++)
            {
                RunTrial(start, gMin, gMax, pMin, pMax, false, budget, new Random(10000 + order * 1000 + t),
                    out bool rw, out int rm, out int rde, out int rte);
                if (rw) { rWins++; rMoveSum += rm; }
                rDirect += rde; rTotalEx += rte;

                RunTrial(start, gMin, gMax, pMin, pMax, true, budget, new Random(50000 + order * 1000 + t),
                    out bool gw, out int gm, out int gde, out int gte);
                if (gw) { gWins++; gMoveSum += gm; }
                gDirect += gde; gTotalEx += gte;
            }

            double rRate = (double)rWins / trials;
            double gRate = (double)gWins / trials;
            double rAvg = rWins > 0 ? (double)rMoveSum / rWins : -1.0;
            double gAvg = gWins > 0 ? (double)gMoveSum / gWins : -1.0;
            double rDirRatio = rTotalEx > 0 ? (double)rDirect / rTotalEx : 0.0;
            double gDirRatio = gTotalEx > 0 ? (double)gDirect / gTotalEx : 0.0;
            // Efficiency ratio: expected moves per win (or budget / rRate if wins > 0) vs Solver moves
            double rEff = rWins > 0 ? ((double)(rMoveSum + (trials - rWins) * budget) / rWins) / Math.Max(1, sMoves) : 99.9;
            double gEff = gWins > 0 ? ((double)(gMoveSum + (trials - gWins) * budget) / gWins) / Math.Max(1, sMoves) : 99.9;

            var sb = new StringBuilder();
            sb.Append("{");
            sb.Append($"\"order\":{order},\"id\":\"{id}\",\"budget\":{budget},\"trials\":{trials},");
            sb.Append($"\"solver_won\":{(sWon ? "true" : "false")},\"solver_moves\":{sMoves},\"solver_prep\":{sPrep},\"solver_post_prep\":{sPostPrep},\"solver_max_chain\":{sMaxChain},");
            sb.Append($"\"random_win_rate\":{rRate.ToString("0.000", CultureInfo.InvariantCulture)},\"random_avg_moves\":{rAvg.ToString("0.0", CultureInfo.InvariantCulture)},\"random_direct_exit_ratio\":{rDirRatio.ToString("0.000", CultureInfo.InvariantCulture)},\"random_vs_solver_cost\":{rEff.ToString("0.00", CultureInfo.InvariantCulture)},");
            sb.Append($"\"greedy_win_rate\":{gRate.ToString("0.000", CultureInfo.InvariantCulture)},\"greedy_avg_moves\":{gAvg.ToString("0.0", CultureInfo.InvariantCulture)},\"greedy_direct_exit_ratio\":{gDirRatio.ToString("0.000", CultureInfo.InvariantCulture)},\"greedy_vs_solver_cost\":{gEff.ToString("0.00", CultureInfo.InvariantCulture)}");
            sb.Append("}");
            rows.Add(sb.ToString());
        }
        Console.WriteLine("[" + string.Join(",\n", rows) + "]");
    }
}
