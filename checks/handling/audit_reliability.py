"""Verify DepthAudit reliability, bit-exact state keys, Exit-Dominance soundness, and fractional-offset playtest consistency."""
from pathlib import Path
import json
import subprocess
import tempfile

root = Path(__file__).resolve().parents[2]


def need(cond, msg):
    if not cond:
        raise SystemExit("FAIL: " + msg)


# 1. Verify DepthAudit.cs exposes explicit verification tiers and bit-exact keys (never silently hiding caps).
audit_src = (root / "tools/DepthAudit.cs").read_text(encoding="utf-8")
for sym in (
    "SingleToInt32Bits",
    "hint_solver_ok",
    "tier2_exact_mandatory",
    "optimal_graph_complete",
    "tier3_exact_dead_ends",
):
    need(sym in audit_src, f"DepthAudit.cs missing explicit reliability/tier symbol: {sym}")

levels = []
for p in sorted((root / "Game/Assets/Resources/Demo").glob("*/Level.json")):
    levels.append(json.loads(p.read_text(encoding="utf-8")))
levels.sort(key=lambda d: d["order"])
need(len(levels) == 30, f"Expected 30 levels, found {len(levels)}")

with tempfile.TemporaryDirectory() as tmp:
    tmp_path = Path(tmp)
    # Build input manifest
    manifest = tmp_path / "levels.txt"
    lines = []
    for lv in levels:
        parts = []
        for pc in lv["pieces"]:
            ax = f"{pc['axis']['x']},{pc['axis']['y']},{pc['axis']['z']}"
            cs = ";".join(f"{c['x']},{c['y']},{c['z']}" for c in pc["cells"])
            anc = "1" if pc.get("anchor") else "0"
            ax2 = f"{pc['axis2']['x']},{pc['axis2']['y']},{pc['axis2']['z']}" if pc.get("axis2") else ""
            parts.append(ax + "|" + cs + "|" + anc + "|" + ax2)
        lines.append(f"{lv['id']}::{lv['order']}::" + "#".join(parts))
    manifest.write_text("\n".join(lines), encoding="utf-8")

    # 2. Run DepthAudit on a sample of 1-axis, Anchor, Deep, and 2-axis levels and verify against
    #    an independent unpruned exhaustive verifier + bit-exact key test + fractional-offset playtests.
    harness = tmp_path / "VerifyAuditReliability.cs"
    harness.write_text(r"""using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

class VerifyAuditReliability
{
    static void Need(bool cond, string msg)
    {
        if (!cond) throw new Exception("FAIL: " + msg);
    }

    static int[] Vec(string s)
    {
        var p = s.Split(',');
        return new[] {
            int.Parse(p[0], CultureInfo.InvariantCulture),
            int.Parse(p[1], CultureInfo.InvariantCulture),
            int.Parse(p[2], CultureInfo.InvariantCulture)
        };
    }

    struct LevelSpec
    {
        public int Order;
        public string Id;
        public int[][][] Cells;
        public int[][] Axes;
        public bool[] Anchors;
        public int[][] Axes2;
        public Motion Create() => new Motion(Cells, Axes, Anchors, Axes2);
    }

    static List<LevelSpec> LoadLevels(string path)
    {
        var list = new List<LevelSpec>();
        foreach (var line in File.ReadAllLines(path))
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            var top = line.Split(new[] { "::" }, StringSplitOptions.None);
            var pStrs = top[2].Split('#');
            var cells = new int[pStrs.Length][][];
            var axes = new int[pStrs.Length][];
            var anchors = new bool[pStrs.Length];
            var axes2 = new int[pStrs.Length][];
            for (int i = 0; i < pStrs.Length; i++)
            {
                var kv = pStrs[i].Split('|');
                axes[i] = Vec(kv[0]);
                var cStrs = kv[1].Split(';');
                cells[i] = new int[cStrs.Length][];
                for (int j = 0; j < cStrs.Length; j++) cells[i][j] = Vec(cStrs[j]);
                anchors[i] = kv.Length > 2 && kv[2] == "1";
                axes2[i] = kv.Length > 3 && kv[3].Length > 0 ? Vec(kv[3]) : null;
            }
            list.Add(new LevelSpec
            {
                Id = top[0],
                Order = int.Parse(top[1], CultureInfo.InvariantCulture),
                Cells = cells,
                Axes = axes,
                Anchors = anchors,
                Axes2 = axes2
            });
        }
        return list;
    }

    static void TestExactStateKey(LevelSpec lv)
    {
        Motion a = lv.Create();
        Motion b = lv.Create();
        // Find a movable piece with positive or negative free travel >= 1.0
        int targetP = -1, targetSlot = 0;
        float dir = 0f;
        for (int p = 0; p < a.Count && targetP < 0; p++)
        {
            if (a.Fixed(p)) continue;
            for (int s = 0; s < a.AxisCount(p); s++)
            {
                float rPos = a.Copy().Move(p, s, 0.8f);
                if (Math.Abs(rPos) >= 0.6f && !a.Copy().Removed(p))
                {
                    targetP = p; targetSlot = s; dir = 1f; break;
                }
                float rNeg = a.Copy().Move(p, s, -0.8f);
                if (Math.Abs(rNeg) >= 0.6f && !a.Copy().Removed(p))
                {
                    targetP = p; targetSlot = s; dir = -1f; break;
                }
            }
        }
        Need(targetP >= 0, lv.Id + ": could not find piece with >= 0.6 free travel for key test");

        // Move a by 0.5001f and b by 0.5004f (would collide under 1e-3 rounding!)
        a.Move(targetP, targetSlot, dir * 0.5001f);
        b.Move(targetP, targetSlot, dir * 0.5004f);
        string ka = DepthAudit.ExactStateKey(a);
        string kb = DepthAudit.ExactStateKey(b);
        Need(ka != kb, "ExactStateKey collided on 0.5001f vs 0.5004f!");

        // Return both to 0 and verify -0.0f/+0.0f canonicalization
        a.Move(targetP, targetSlot, -a.Offset(targetP, targetSlot));
        Motion fresh = lv.Create();
        Need(DepthAudit.ExactStateKey(a) == DepthAudit.ExactStateKey(fresh),
            "ExactStateKey failed -0/+0 canonicalization");
    }

    static void TestFractionalOffsetPlaytests(List<LevelSpec> levels)
    {
        float[] fracs = new[] { 0.25f, 0.375f, 0.625f };
        int testedMidStates = 0;
        foreach (var lv in levels)
        {
            Motion baseM = lv.Create();
            // Verify baseline HintSolver solves cleanly from start
            Need(SolveWithHints(baseM.Copy(), 40), lv.Id + ": HintSolver failed from start state");

            // Try applying each fractional offset along the first valid hint move, then solving from mid-drag!
            if (HintSolver.TryNext(baseM, out int hp, out int hslot, out float htarget))
            {
                float delta = htarget - baseM.Offset(hp, hslot);
                float sign = delta >= 0f ? 1f : -1f;
                foreach (float f in fracs)
                {
                    if (Math.Abs(delta) <= f + 0.05f) continue;
                    Motion mid = baseM.Copy();
                    float before = mid.Offset(hp, hslot);
                    float moved = mid.Move(hp, hslot, sign * f);
                    if (mid.Removed(hp)) continue;
                    // Verify fractional position actually landed accurately (not snapped away)
                    Need(Math.Abs(mid.Offset(hp, hslot) - (before + sign * f)) < 1e-4f,
                        lv.Id + ": Motion.Move did not preserve fractional offset " + f);
                    // Verify HintSolver can still solve from this fractional mid-state
                    Need(SolveWithHints(mid.Copy(), 45),
                        lv.Id + ": HintSolver failed from fractional mid-state " + f + " on piece " + hp);
                    testedMidStates++;
                }
            }
        }
        Need(testedMidStates >= 40, "Too few fractional mid-states tested: " + testedMidStates);
        Console.WriteLine("Fractional-offset playtest reliability passed (" + testedMidStates + " mid-states across 30 levels)");
    }

    static bool SolveWithHints(Motion m, int maxSteps)
    {
        for (int step = 0; step < maxSteps; step++)
        {
            if (m.Won) return true;
            if (!HintSolver.TryNext(m, out int p, out int s, out float target)) return false;
            float before = m.Offset(p, s);
            m.Move(p, s, target - before);
            if (!m.Removed(p) && Math.Abs(m.Offset(p, s) - before) < 1e-5f) return false;
        }
        return m.Won;
    }

    // Independent unpruned exhaustive BFS for minimum total moves on small/medium levels to cross-check Exit-Dominance.
    static int UnprunedMinMoves(LevelSpec lv, int maxStates, out bool complete)
    {
        Motion start = lv.Create();
        int n = start.Count;
        var gMin = new int[] { int.MaxValue, int.MaxValue, int.MaxValue };
        var gMax = new int[] { int.MinValue, int.MinValue, int.MinValue };
        var pMin = new int[n][];
        var pMax = new int[n][];
        for (int i = 0; i < n; i++)
        {
            pMin[i] = new int[] { int.MaxValue, int.MaxValue, int.MaxValue };
            pMax[i] = new int[] { int.MinValue, int.MinValue, int.MinValue };
            foreach (var c in lv.Cells[i])
            {
                for (int k = 0; k < 3; k++)
                {
                    if (c[k] < pMin[i][k]) pMin[i][k] = c[k];
                    if (c[k] > pMax[i][k]) pMax[i][k] = c[k];
                    if (c[k] < gMin[k]) gMin[k] = c[k];
                    if (c[k] > gMax[k]) gMax[k] = c[k];
                }
            }
        }

        var dist = new Dictionary<string, int>(2048);
        var q = new Queue<Motion>();
        dist[DepthAudit.ExactStateKey(start)] = 0;
        q.Enqueue(start);
        complete = true;
        int bestWin = int.MaxValue;

        while (q.Count > 0)
        {
            Motion s = q.Dequeue();
            int d = dist[DepthAudit.ExactStateKey(s)];
            if (d >= bestWin) continue;
            if (s.Won) { bestWin = d; continue; }

            for (int p = 0; p < n; p++)
            {
                if (s.Removed(p) || s.Fixed(p)) continue;
                for (int slot = 0; slot < s.AxisCount(p); slot++)
                {
                    float cur = s.Offset(p, slot);
                    int lane = s.AxisLane(p, slot);
                    int minB = gMin[lane] - pMax[p][lane];
                    int maxB = gMax[lane] - pMin[p][lane];
                    float left = s.ExitTarget(p, slot, -1);
                    float right = s.ExitTarget(p, slot, +1);
                    var targets = new List<float>();
                    if (s.CanExit(p, slot, -1)) targets.Add(left);
                    if (s.CanExit(p, slot, +1)) targets.Add(right);
                    float lo = Math.Max(Math.Min(left, right), minB);
                    float hi = Math.Min(Math.Max(left, right), maxB);
                    if (lo <= hi)
                    {
                        for (int iv = (int)Math.Ceiling(lo - 1e-4f); iv <= (int)Math.Floor(hi + 1e-4f); iv++)
                            targets.Add(iv);
                    }
                    foreach (float dest in targets)
                    {
                        float delta = dest - cur;
                        if (Math.Abs(delta) < 1e-5f) continue;
                        Motion nxt = s.Copy();
                        float reached = nxt.Move(p, slot, delta);
                        if (!nxt.Removed(p) && Math.Abs(reached - cur) < 1e-5f) continue;
                        string key = DepthAudit.ExactStateKey(nxt);
                        if (!dist.ContainsKey(key))
                        {
                            if (dist.Count >= maxStates) { complete = false; continue; }
                            dist[key] = d + 1;
                            if (nxt.Won && d + 1 < bestWin) bestWin = d + 1;
                            else q.Enqueue(nxt);
                        }
                    }
                }
            }
        }
        return bestWin;
    }

    static void Main(string[] args)
    {
        var levels = LoadLevels(args[0]);
        Need(levels.Count == 30, "Expected 30 levels");

        // Test 1: Bit-exact state keys
        TestExactStateKey(levels[0]);
        Console.WriteLine("Bit-exact IEEE-754 ExactStateKey collision resistance passed");

        // Test 2: Fractional-offset mid-state playtests across all 30 levels
        TestFractionalOffsetPlaytests(levels);

        // Test 3: Cross-check unpruned min_total_moves vs DepthAudit JSON on representative levels
        string auditJson = File.ReadAllText(args[1]);
        int[] sampleOrders = new[] { 1, 7, 11, 16, 19, 21 };
        foreach (int ord in sampleOrders)
        {
            var lv = levels[ord - 1];
            int unpruned = UnprunedMinMoves(lv, 30000, out bool comp);
            Need(comp, lv.Id + ": unpruned verifier hit cap");
            // Extract min_total_moves for this level id from DepthAudit JSON
            string marker = "\"id\":\"" + lv.Id + "\"";
            int idx = auditJson.IndexOf(marker, StringComparison.Ordinal);
            Need(idx >= 0, lv.Id + ": missing from DepthAudit output");
            int mIdx = auditJson.IndexOf("\"min_total_moves\":", idx, StringComparison.Ordinal);
            Need(mIdx >= 0, lv.Id + ": missing min_total_moves");
            int startNum = mIdx + "\"min_total_moves\":".Length;
            int endNum = startNum;
            while (endNum < auditJson.Length && (char.IsDigit(auditJson[endNum]) || auditJson[endNum] == '-')) endNum++;
            int reported = int.Parse(auditJson.Substring(startNum, endNum - startNum), CultureInfo.InvariantCulture);
            Need(reported == unpruned,
                lv.Id + ": Exit-Dominance min_total_moves (" + reported + ") != Unpruned (" + unpruned + ")");
        }
        Console.WriteLine("Exit-Dominance Tier 2 vs Unpruned Exhaustive cross-check passed on " + sampleOrders.Length + " levels");
    }
}
""", encoding="utf-8")

    # Compile DepthAudit.exe and run it on the 6 sample levels (or all 30? Wait - let's run on sample 6 quickly!)
    sample_manifest = tmp_path / "sample_levels.txt"
    sample_lines = [l for l in lines if int(l.split("::")[1]) in (1, 7, 11, 16, 19, 21)]
    sample_manifest.write_text("\n".join(sample_lines), encoding="utf-8")

    audit_exe = str(tmp_path / "DepthAudit.exe")
    subprocess.run([
        "mcs", "-langversion:latest", "-optimize+", "-out:" + audit_exe,
        str(root / "Game/Assets/Scripts/Motion.cs"),
        str(root / "Game/Assets/Scripts/HintCoordinates.cs"),
        str(root / "Game/Assets/Scripts/HintSolver.cs"),
        str(root / "tools/DepthAudit.cs"),
    ], check=True)
    res = subprocess.run(["mono", audit_exe, str(sample_manifest)], check=True, capture_output=True, text=True)
    audit_out = tmp_path / "sample_audit.json"
    audit_out.write_text(res.stdout, encoding="utf-8")

    # Compile and run VerifyAuditReliability.exe
    rel_exe = str(tmp_path / "VerifyAuditReliability.exe")
    subprocess.run([
        "mcs", "-langversion:latest", "-optimize+", "-main:VerifyAuditReliability",
        "-out:" + rel_exe,
        str(root / "Game/Assets/Scripts/Motion.cs"),
        str(root / "Game/Assets/Scripts/HintCoordinates.cs"),
        str(root / "Game/Assets/Scripts/HintSolver.cs"),
        str(root / "tools/DepthAudit.cs"),
        str(harness),
    ], check=True)
    subprocess.run(["mono", rel_exe, str(manifest), str(audit_out)], check=True)
    print("Audit reliability & fractional-offset playtest checks PASSED")
