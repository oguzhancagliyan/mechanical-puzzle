"""Verify Phase 2 Sprint 2: 2-axis Corner Slide physics/solver, Mastery pack (21..30), 360 Showcase, and Offline Daily Lock."""
import json
import subprocess
import sys
import tempfile
from pathlib import Path

root = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(root / "checks/interlock"))
import compile_overlay


def need(ok, msg):
    if not ok:
        raise SystemExit("FAIL: " + msg)


def main():
    demo = root / "Game/Assets/Resources/Demo"
    levels = sorted((json.loads(p.read_text(encoding="utf-8")) for p in demo.glob("*/Level.json")), key=lambda d: d["order"])
    need(len(levels) == 30, f"Expected 30 levels, got {len(levels)}")

    mastery = [l for l in levels if l.get("collection") == "mastery"]
    need(len(mastery) == 10 and [l["order"] for l in mastery] == list(range(21, 31)), "Mastery pack must be orders 21..30")
    for lv in mastery:
        duals = [p for p in lv["pieces"] if p.get("axis2")]
        need(len(duals) >= 1, f"{lv['id']}: Mastery level must contain at least one 2-axis Corner Slide piece")
        for p in duals:
            a1 = (p["axis"]["x"], p["axis"]["y"], p["axis"]["z"])
            a2 = (p["axis2"]["x"], p["axis2"]["y"], p["axis2"]["z"])
            need(sorted(a2) == [0, 0, 1] and a1 != a2, f"{lv['id']}: axis2 must be unit orthogonal to axis")

    # Verify Showcase & Offline Daily Lock wiring
    game = (root / "Game/Assets/Scripts/InterlockGame.cs").read_text(encoding="utf-8")
    hud = (root / "Game/Assets/Scripts/TableHud.cs").read_text(encoding="utf-8")
    for sym in ("public bool ShowcaseMode", "public void OpenShowcase()", "public void StepShowcase(", "public void StartDailyLock()", "DailyLevelIndex", "DailyCompleted", "HintAxisSlot", "dragAxisSlot"):
        need(sym in game, f"InterlockGame.cs missing {sym}")
    for sym in ("DailyButton()", "ShowcaseButton()", "ShowcasePrev()", "ShowcaseNext()", "ShowcasePlay()", "game.Puzzle.AxisCount("):
        need(sym in hud, f"TableHud.cs missing {sym}")

    # Runtime C# unit test for true 2-axis L-shaped Corner Slide + HintSolver
    with tempfile.TemporaryDirectory() as tmp:
        cs = Path(tmp) / "CornerSlideTest.cs"
        cs.write_text("""using System;
class CornerSlideTest {
    static void Need(bool ok, string msg) { if (!ok) throw new Exception(msg); }
    static void Main() {
        // Fixed L-wall blocking piece 1 in +X, -X, and -Y; piece 1 must slide +Y by 1, then exit +X!
        var cells = new[] {
            new[] { new[]{-1,0,0}, new[]{-1,1,0}, new[]{0,-1,0}, new[]{1,0,0} }, // fixed stone frame
            new[] { new[]{0,0,0} },                                              // 2-axis corner slider (X & Y)
        };
        var axes  = new[] { new[]{0,1,0}, new[]{1,0,0} };
        var axes2 = new[] { null,         new[]{0,1,0} };
        var anchors = new[] { true, false };
        var m = new Motion(cells, axes, anchors, axes2);
        Need(m.AxisCount(0) == 1 && m.AxisCount(1) == 2, "AxisCount mismatch");
        Need(!m.CanSlide(1, 0, 1) && !m.CanSlide(1, 0, -1), "Piece 1 must be blocked along X at start");
        Need(!m.CanSlide(1, 1, -1) && m.CanSlide(1, 1, 1), "Piece 1 must slide +Y only at start");
        // Slide +Y by 1 (reaches corner y=1), now +X opens up to exit!
        m.Slide(1, 1, 1f, out bool auto1);
        Need(Math.Abs(m.Offset(1, 1) - 1f) < 0.001f, "Expected Y offset 1");
        Need(m.CanExit(1, 0, 1), "After corner move +Y=1, +X exit must open");
        Need(!m.CanExit(1, 0, -1), "-X must still be blocked by stone wall at (-1,1,0)");
        // Verify HintSolver solves a fresh copy from start in 2 moves (Y then X exit)
        var fresh = new Motion(cells, axes, anchors, axes2);
        int steps = 0;
        while (!fresh.Won && steps < 10) {
            Need(HintSolver.TryNext(fresh, out int p, out int slot, out float target), "HintSolver failed on CornerSlide");
            fresh.Move(p, slot, target - fresh.Offset(p, slot));
            steps++;
        }
        Need(fresh.Won && steps >= 1 && steps <= 2, "CornerSlide should solve cleanly via HintSolver");
        Console.WriteLine("2-axis Corner Slide swept collision & HintSolver test passed");
    }
}
""")
        exe = Path(tmp) / "corner_test.exe"
        scripts = root / "Game/Assets/Scripts"
        subprocess.run([
            "mcs", "-langversion:latest", "-out:" + str(exe), str(cs),
            str(scripts / "Motion.cs"), str(scripts / "HintSolver.cs"), str(scripts / "HintCoordinates.cs")
        ], check=True)
        subprocess.run(["mono", str(exe)], check=True)

    print("Sprint 2 OK: 10 Mastery 2-axis Corner Slide levels, 360 Showcase, and Offline Daily Lock passed")


if __name__ == "__main__":
    main()
