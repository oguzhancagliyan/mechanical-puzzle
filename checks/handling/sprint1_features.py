"""Verify Phase 2 Sprint 1: Fixed Anchor physics/visuals, 2-pack collections, Reverse Assembly, and analytics export."""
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

    # 1. Verify Collection 01 (Flow 1..10, 0 anchors), Collection 02 (Captive 11..20), Collection 03 (Mastery 21..30)
    flow = [l for l in levels if l.get("collection") == "flow"]
    captive = [l for l in levels if l.get("collection") == "captive"]
    mastery = [l for l in levels if l.get("collection") == "mastery"]
    need(len(flow) == 10 and [l["order"] for l in flow] == list(range(1, 11)), "Pack 1 'flow' must be orders 1..10")
    need(len(captive) == 10 and [l["order"] for l in captive] == list(range(11, 21)), "Pack 2 'captive' must be orders 11..20")
    need(len(mastery) == 10 and [l["order"] for l in mastery] == list(range(21, 31)), "Pack 3 'mastery' must be orders 21..30")
    need(all(not any(p.get("anchor") for p in l["pieces"]) for l in flow), "Flow pack (1..10) must not contain fixed anchors")
    anchor_levels = [l for l in captive if any(p.get("anchor") for p in l["pieces"])]
    need(len(anchor_levels) >= 6, f"Expected >= 6 fixed-anchor levels in Captive pack, got {len(anchor_levels)}")

    # 2. Verify Reverse Assembly, Fixed Anchor material, Collection headers, and Analytics export wiring
    art = (root / "Game/Assets/Scripts/StudioArt.cs").read_text(encoding="utf-8")
    view = (root / "Game/Assets/Scripts/StudioView.cs").read_text(encoding="utf-8")
    game = (root / "Game/Assets/Scripts/InterlockGame.cs").read_text(encoding="utf-8")
    hud = (root / "Game/Assets/Scripts/TableHud.cs").read_text(encoding="utf-8")
    ana = (root / "Game/Assets/Scripts/GameAnalytics.cs").read_text(encoding="utf-8")

    need("StudioArt.Anchor(" in view and "public static Material Anchor(" in art, "Fixed anchors must use matte Anchor material")
    for sym in ("public void Reassemble()", "UpdateReassembleAnimation(", "public bool CanReassemble", "CopyAnalyticsLog()", "Puzzle.Fixed("):
        need(sym in game, f"InterlockGame.cs missing {sym}")
    for sym in ("game.Reassemble()", "CollectionName(", "CopyLogButton()", "game.CopyAnalyticsLog()", "game.Puzzle.Fixed("):
        need(sym in hud, f"TableHud.cs missing {sym}")
    need("public string ExportLogText(" in ana, "GameAnalytics.cs missing ExportLogText")

    # 3. Runtime C# unit test: Fixed anchor cannot slide/exit, blocks movable pieces, and Won ignores fixed anchors
    with tempfile.TemporaryDirectory() as tmp:
        cs = Path(tmp) / "FixedAnchorTest.cs"
        cs.write_text("""using System;
class FixedAnchorTest {
    static void Need(bool ok, string msg) { if (!ok) throw new Exception(msg); }
    static void Main() {
        var cells = new[] {
            new[] { new[]{0,0,0}, new[]{0,1,0} },   // anchor at x=0
            new[] { new[]{1,0,0} },                 // movable along X (blocked in -X by anchor, free in +X)
        };
        var axes = new[] { new[]{0,1,0}, new[]{1,0,0} };
        var anchors = new[] { true, false };
        var m = new Motion(cells, axes, anchors);
        Need(m.Fixed(0) && !m.Fixed(1), "Fixed flags mismatch");
        Need(m.MovableCount == 1, "MovableCount should be 1");
        Need(!m.CanSlide(0, 1) && !m.CanSlide(0, -1), "Fixed anchor must not slide");
        Need(!m.CanExit(0, 1) && !m.CanExit(0, -1), "Fixed anchor must not exit");
        Need(m.Slide(0, 5f, out bool auto0) == 0f && !auto0, "Slide on fixed anchor must be no-op");
        Need(!m.CanSlide(1, -1), "Anchor must block movable piece in -X");
        Need(m.CanExit(1, 1), "Movable piece should exit in +X");
        Need(HintSolver.TryNext(m, out int p, out float target) && p == 1 && target > 0f, "HintSolver must pick movable piece");
        m.Move(p, target);
        Need(m.Removed(1) && !m.Removed(0) && m.Won, "Puzzle must be Won once all movable pieces exit");
        Console.WriteLine("Fixed anchor runtime physics & HintSolver test passed");
    }
}
""")
        exe = Path(tmp) / "anchor_test.exe"
        scripts = root / "Game/Assets/Scripts"
        subprocess.run([
            "mcs", "-langversion:latest", "-out:" + str(exe), str(cs),
            str(scripts / "Motion.cs"), str(scripts / "HintSolver.cs"), str(scripts / "HintCoordinates.cs")
        ], check=True)
        subprocess.run(["mono", str(exe)], check=True)

    print(f"Sprint 1 features OK: 2 collections (10 Flow + 10 Captive, {len(anchor_levels)} fixed-anchor levels), Reverse Assembly, and analytics copy passed")


if __name__ == "__main__":
    main()
