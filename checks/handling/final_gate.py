"""Alpha Final Gate reliability checks:
1. HintSolver separates Found vs SearchLimitReached vs Unsolvable (never misreports cap as unsolvable).
2. Suboptimal player mid-state HintSolver accuracy & main-thread latency across L19, L20, L26-30.
3. Continue button targeting after level completion, replay in progress, skip-wrap, and 30/30 completion.
"""
from pathlib import Path
import json
import subprocess
import tempfile

root = Path(__file__).resolve().parents[2]
unity = Path("/Applications/Unity/Hub/Editor/6000.3.22f1/Unity.app/Contents/Resources/Scripting")
refs = list((unity / "Managed/UnityEngine").glob("*.dll"))
refs.append(unity / "MonoBleedingEdge/lib/mono/4.8-api/Facades/netstandard.dll")


def need(cond, msg):
    if not cond:
        raise SystemExit("FAIL: " + msg)


# 1. Source wiring assertions
game_src = (root / "Game/Assets/Scripts/InterlockGame.cs").read_text(encoding="utf-8")
for sym in ("HintStatus.SearchLimitReached", "hint_limit", "ResolveContinueIndex", "ContinueTargetIndex"):
    need(sym in game_src, f"InterlockGame.cs missing {sym}")

locale_src = (root / "Game/Assets/Scripts/GameLocale.cs").read_text(encoding="utf-8")
need('"hint_limit"' in locale_src, "GameLocale.cs missing localized hint_limit key")

hud_src = (root / "Game/Assets/Scripts/TableHud.cs").read_text(encoding="utf-8")
need("ContinueTargetIndex" in hud_src, "TableHud.cs must render Continue thumbnail from ContinueTargetIndex")

# 2. Prepare all 30 levels
levels = []
for lp in sorted((root / "Game/Assets/Resources/Demo").glob("*/Level.json")):
    levels.append(json.loads(lp.read_text(encoding="utf-8")))
levels.sort(key=lambda d: d["order"])
need(len(levels) == 30, f"Expected 30 levels, got {len(levels)}")

with tempfile.TemporaryDirectory() as tmp:
    tmp_path = Path(tmp)
    manifest = tmp_path / "levels.txt"
    lines = []
    for lv in levels:
        parts = []
        for pc in lv["pieces"]:
            a = pc["axis"]
            ax = f"{a['x']},{a['y']},{a['z']}"
            cs = ";".join(f"{c['x']},{c['y']},{c['z']}" for c in pc["cells"])
            anc = "1" if pc.get("anchor") else "0"
            a2 = pc.get("axis2")
            ax2 = f"{a2['x']},{a2['y']},{a2['z']}" if a2 else ""
            parts.append(f"{ax}|{cs}|{anc}|{ax2}")
        lines.append(f"{lv['id']}::{lv['order']}::" + "#".join(parts))
    manifest.write_text("\n".join(lines), encoding="utf-8")

    cs = tmp_path / "VerifyFinalGate.cs"
    cs.write_text(r"""using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;

class VerifyFinalGate
{
    static void Need(bool cond, string msg) { if (!cond) throw new Exception("FAIL: " + msg); }
    static int[] Vec(string s)
    {
        var p = s.Split(',');
        return new[] {
            int.Parse(p[0], CultureInfo.InvariantCulture),
            int.Parse(p[1], CultureInfo.InvariantCulture),
            int.Parse(p[2], CultureInfo.InvariantCulture)
        };
    }

    struct Lv
    {
        public string Id;
        public int Order;
        public int[][][] Cells;
        public int[][] Axes;
        public bool[] Anchors;
        public int[][] Axes2;
        public Motion Start() => new Motion(Cells, Axes, Anchors, Axes2);
    }

    static List<Lv> Load(string path)
    {
        var list = new List<Lv>();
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
                anchors[i] = kv[2] == "1";
                axes2[i] = kv[3].Length > 0 ? Vec(kv[3]) : null;
            }
            list.Add(new Lv { Id = top[0], Order = int.Parse(top[1]), Cells = cells, Axes = axes, Anchors = anchors, Axes2 = axes2 });
        }
        return list;
    }

    static void TestOutcomeSeparation(Lv l30)
    {
        // A. Artificial tight state budget on deep L30 MUST report SearchLimitReached (NOT Unsolvable!)
        HintStatus lim = HintSolver.TryNextDetailed(l30.Start(), out _, out _, out _, out int vis, maxStates: 3, maxMs: 5000);
        Need(lim == HintStatus.SearchLimitReached, "Expected SearchLimitReached with maxStates=3, got " + lim);
        Need(vis >= 3, "Expected visited >= 3");

        // B. Genuinely unsolvable locked 2-piece fixture (movable enclosed in anchor along its only axis X)
        // Anchor forms a cage at x=-1 and x=+1; movable sits at (0,0,0) with only X axis -> trapped!
        var lockedCells = new int[][][] {
            new[] { new[]{-1,0,0}, new[]{1,0,0} }, // fixed anchor blocking both -X and +X
            new[] { new[]{0,0,0} }                  // movable trapped between them on X
        };
        var lockedAxes = new[] { new[]{0,1,0}, new[]{1,0,0} };
        var lockedAnchors = new[] { true, false };
        Motion trapped = new Motion(lockedCells, lockedAxes, lockedAnchors, null);
        HintStatus unsolv = HintSolver.TryNextDetailed(trapped, out _, out _, out _, out _);
        Need(unsolv == HintStatus.Unsolvable, "Expected Unsolvable on genuinely trapped fixture, got " + unsolv);

        // C. Normal L30 start MUST return Found
        HintStatus ok = HintSolver.TryNextDetailed(l30.Start(), out _, out _, out _, out _);
        Need(ok == HintStatus.Found, "Expected Found on L30 start, got " + ok);
        Console.WriteLine("HintSolver outcome separation (Found / SearchLimitReached / Unsolvable) PASSED");
    }

    static void TestContinueRouting()
    {
        var done = new bool[30];
        // 1. Just completed L1 (idx 0) -> must advance to L2 (idx 1)
        done[0] = true;
        Need(InterlockGame.ResolveContinueIndex(0, currentWon: true, hasActiveProgress: false, done) == 1,
            "Continue after winning L1 must advance to L2");
        Need(InterlockGame.ResolveContinueIndex(0, currentWon: false, hasActiveProgress: false, done) == 1,
            "Continue on already-completed L1 with no active progress must advance to L2");

        // 2. Replaying completed L1 mid-puzzle -> must keep L1!
        Need(InterlockGame.ResolveContinueIndex(0, currentWon: false, hasActiveProgress: true, done) == 0,
            "Continue during active mid-puzzle replay of L1 must stay on L1");

        // 3. Unfinished L6 (idx 5) -> must stay on L6
        Need(InterlockGame.ResolveContinueIndex(5, currentWon: false, hasActiveProgress: false, done) == 5,
            "Continue on unfinished L6 must stay on L6");

        // 4. Completed L30 (idx 29) when L14 (idx 13) is still unsolved -> must wrap to L14
        for (int i = 0; i < 30; i++) done[i] = (i != 13);
        Need(InterlockGame.ResolveContinueIndex(29, currentWon: true, hasActiveProgress: false, done) == 13,
            "Continue after L30 with skipped L14 must wrap to L14");

        // 5. All 30 completed -> stay safely in bounds at 29
        done[13] = true;
        Need(InterlockGame.ResolveContinueIndex(29, currentWon: true, hasActiveProgress: false, done) == 29,
            "Continue when all 30 completed must stay safely at 29");
        Need(InterlockGame.ResolveContinueIndex(4, currentWon: true, hasActiveProgress: false, done) == 5,
            "Continue after replaying L5 when all 30 completed must step to L6");

        Console.WriteLine("Continue button post-completion routing PASSED");
    }

    static void TestSuboptimalStressAndLatency(List<Lv> levels)
    {
        var targets = new HashSet<int> { 19, 20, 26, 27, 28, 29, 30 };
        var rng = new Random(42);
        // Warm up JIT once so timings reflect steady-state runtime
        HintSolver.TryNextDetailed(levels[0].Start(), out _, out _, out _, out _);

        int totalSuboptimal = 0, totalFound = 0, totalLimit = 0, totalUnsolv = 0;
        double globalMaxMs = 0;

        foreach (var lv in levels)
        {
            if (!targets.Contains(lv.Order)) continue;
            var sw = Stopwatch.StartNew();
            HintStatus sStart = HintSolver.TryNextDetailed(lv.Start(), out int sp, out int ss, out float st, out int sVis);
            sw.Stop();
            Need(sStart == HintStatus.Found, lv.Id + ": start HintSolver returned " + sStart);
            double startMs = sw.Elapsed.TotalMilliseconds;
            double maxMs = startMs, sumMs = startMs;
            int cnt = 1, found = 0, lim = 0, tested = 0;

            for (int trial = 0; trial < 25; trial++)
            {
                Motion m = lv.Start();
                int steps = 1 + (trial % 4);
                bool moved = false;
                for (int k = 0; k < steps && !m.Won; k++)
                {
                    var legal = new List<int[]>();
                    for (int p = 0; p < m.Count; p++)
                    {
                        if (m.Removed(p) || m.Fixed(p)) continue;
                        for (int sl = 0; sl < m.AxisCount(p); sl++)
                        {
                            if (m.CanSlide(p, sl, -1)) legal.Add(new[] { p, sl, -1 });
                            if (m.CanSlide(p, sl, +1)) legal.Add(new[] { p, sl, +1 });
                        }
                    }
                    if (legal.Count == 0) break;
                    var pick = legal[rng.Next(legal.Count)];
                    float[] mags = { 0.375f, 0.625f, 1.0f, 1.5f, 2.0f };
                    float mag = mags[rng.Next(mags.Length)];
                    Motion test = m.Copy();
                    float before = test.Offset(pick[0], pick[1]);
                    test.Move(pick[0], pick[1], pick[2] * mag);
                    if (!test.Won && (test.Removed(pick[0]) || Math.Abs(test.Offset(pick[0], pick[1]) - before) > 0.05f))
                    {
                        m = test;
                        moved = true;
                    }
                }
                if (!moved || m.Won) continue;
                tested++;
                totalSuboptimal++;

                sw.Restart();
                HintStatus res = HintSolver.TryNextDetailed(m, out int hp, out int hsl, out float ht, out int vis);
                sw.Stop();
                double ms = sw.Elapsed.TotalMilliseconds;
                if (ms > maxMs) maxMs = ms;
                if (ms > globalMaxMs) globalMaxMs = ms;
                sumMs += ms; cnt++;

                Need(res != HintStatus.Unsolvable, lv.Id + ": valid suboptimal state falsely reported Unsolvable!");
                if (res == HintStatus.Found)
                {
                    Motion verify = m.Copy();
                    float before = verify.Offset(hp, hsl);
                    verify.Move(hp, hsl, ht - before);
                    Need(verify.Removed(hp) || Math.Abs(verify.Offset(hp, hsl) - before) > 0.001f,
                        lv.Id + ": Hint move did not advance valid state");
                    found++;
                    totalFound++;
                }
                else if (res == HintStatus.SearchLimitReached)
                {
                    lim++;
                    totalLimit++;
                }
                else
                {
                    totalUnsolv++;
                }
            }
            Console.WriteLine(string.Format(CultureInfo.InvariantCulture,
                "  L{0:00} {1,-10}: start={2:0.0}ms (vis={3}) | subopt {4}/{5} Found, {6} Limit | avg={7:0.0}ms max={8:0.0}ms",
                lv.Order, lv.Id, startMs, sVis, found, tested, lim, sumMs / cnt, maxMs));
        }
        Need(totalUnsolv == 0, "Zero valid suboptimal states may report Unsolvable");
        Need(totalFound >= (int)(totalSuboptimal * 0.95), "Expected >=95% Found across deep suboptimal states, got " + totalFound + "/" + totalSuboptimal);
        Need(globalMaxMs <= 95.0, "Main-thread hint latency exceeded safe bound (95ms): " + globalMaxMs.ToString("0.0", CultureInfo.InvariantCulture) + "ms");
        Console.WriteLine(string.Format(CultureInfo.InvariantCulture,
            "Suboptimal stress & main-thread latency PASSED ({0}/{1} Found, {2} Limit, 0 Unsolvable, max={3:0.0}ms)",
            totalFound, totalSuboptimal, totalLimit, globalMaxMs));
    }

    static void Main(string[] args)
    {
        var levels = Load(args[0]);
        TestOutcomeSeparation(levels.Find(x => x.Order == 30));
        TestContinueRouting();
        TestSuboptimalStressAndLatency(levels);
    }
}
""", encoding="utf-8")

    # Compile full scripts library to get InterlockGame.ResolveContinueIndex + Motion + HintSolver
    game_dll = str(tmp_path / "Game.dll")
    sources = [str(p) for p in sorted((root / "Game/Assets/Scripts").glob("*.cs"))]
    subprocess.run([
        "mcs", "-langversion:latest", "-optimize+", "-target:library",
        "-out:" + game_dll,
        *["-r:" + str(r) for r in refs],
        *sources,
    ], check=True)

    exe = str(tmp_path / "VerifyFinalGate.exe")
    subprocess.run([
        "mcs", "-langversion:latest", "-optimize+",
        "-out:" + exe,
        "-r:" + game_dll,
        *["-r:" + str(r) for r in refs],
        str(cs),
    ], check=True)

    # Copy Game.dll next to exe (already in tmp_path) and run with MONO_PATH for UnityEngine refs
    env_mono = str(unity / "Managed/UnityEngine")
    subprocess.run(["mono", exe, str(manifest)], check=True, env={**subprocess.os.environ, "MONO_PATH": env_mono})
    print("ALL ALPHA FINAL GATE RELIABILITY CHECKS PASSED")
