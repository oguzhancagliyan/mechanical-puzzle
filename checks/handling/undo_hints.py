"""Verify Phase 1 Step 3: Undo snapshot integrity, 20-level HintSolver availability, and compilation."""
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

game = (root / "Game/Assets/Scripts/InterlockGame.cs").read_text(encoding="utf-8")
need("public bool HintsAvailable => true;" in game, "HintsAvailable must be enabled for all levels")
for sym in ("public bool CanUndo", "public int UndoCount", "public void Undo()", "CommitPendingUndo(", "Puzzle.Copy()"):
    need(sym in game, f"InterlockGame.cs missing {sym}")

hud = (root / "Game/Assets/Scripts/TableHud.cs").read_text(encoding="utf-8")
for sym in ("UndoButton()", "game.Undo()", "action==\"undo\""):
    need(sym in hud, f"TableHud.cs missing {sym}")

# 1. Compile full script set (normal + QA)
sources = [str(p) for p in sorted((root / "Game/Assets/Scripts").glob("*.cs"))]
with tempfile.TemporaryDirectory() as tmp:
    for flags in ([], ["-define:INTERLOCK_QA"]):
        subprocess.run([
            "mcs", "-langversion:latest", "-target:library",
            "-out:" + tmp + "/Game.dll", *flags,
            *["-r:" + str(r) for r in refs],
            *sources
        ], check=True)

    # 2. Run real C# Motion + HintSolver Undo & 20-level Hint test
    levels_data = []
    for p in sorted((root / "Game/Assets/Resources/Demo").glob("*/Level.json")):
        levels_data.append(json.loads(p.read_text(encoding="utf-8")))
    levels_data.sort(key=lambda d: d["order"])
    need(len(levels_data) == 30, f"Expected 30 levels, found {len(levels_data)}")

    payload = Path(tmp) / "levels.json"
    # Compact custom format parsed without external JSON library
    lines = []
    for lv in levels_data:
        parts = []
        for pc in lv["pieces"]:
            ax = f"{pc['axis']['x']},{pc['axis']['y']},{pc['axis']['z']}"
            cs = ";".join(f"{c['x']},{c['y']},{c['z']}" for c in pc["cells"])
            anc = "1" if pc.get("anchor") else "0"
            ax2 = f"{pc['axis2']['x']},{pc['axis2']['y']},{pc['axis2']['z']}" if pc.get("axis2") else ""
            parts.append(ax + "|" + cs + "|" + anc + "|" + ax2)
        lines.append(lv["id"] + "::" + "#".join(parts))
    payload.write_text("\n".join(lines), encoding="utf-8")

    cs = Path(tmp) / "VerifyUndoHints.cs"
    cs.write_text("""using System;
using System.Collections.Generic;
using System.IO;
class VerifyUndoHints {
    static void Need(bool c, string m) { if (!c) throw new Exception(m); }
    static int[] Vec(string s) {
        var p = s.Split(',');
        return new[] { int.Parse(p[0]), int.Parse(p[1]), int.Parse(p[2]) };
    }
    static void Main(string[] args) {
        int checkedLevels = 0;
        foreach (var line in File.ReadAllLines(args[0])) {
            var top = line.Split(new[] { "::" }, StringSplitOptions.None);
            string id = top[0];
            var pStrs = top[1].Split('#');
            var axes = new int[pStrs.Length][];
            var axes2 = new int[pStrs.Length][];
            var cells = new int[pStrs.Length][][];
            var anchors = new bool[pStrs.Length];
            for (int i = 0; i < pStrs.Length; i++) {
                var kv = pStrs[i].Split('|');
                axes[i] = Vec(kv[0]);
                var cStrs = kv[1].Split(';');
                cells[i] = new int[cStrs.Length][];
                for (int j = 0; j < cStrs.Length; j++) cells[i][j] = Vec(cStrs[j]);
                anchors[i] = kv.Length > 2 && kv[2] == "1";
                axes2[i] = kv.Length > 3 && kv[3].Length > 0 ? Vec(kv[3]) : null;
            }
            var m = new Motion(cells, axes, anchors, axes2);
            var stack = new Stack<Motion>();
            // Verify HintSolver produces a valid move on every single level (1..30)
            Need(HintSolver.TryNext(m, out int piece, out int slot, out float target), id + ": HintSolver failed from start");
            stack.Push(m.Copy());
            float before = m.Offset(piece, slot);
            m.Move(piece, slot, target - before);
            Need(m.Removed(piece) || Math.Abs(m.Offset(piece, slot) - before) > 0.001f, id + ": Hint move did not advance");
            // Do a second move (partial or exit) if not won
            if (!m.Won && HintSolver.TryNext(m, out int p2, out int s2, out float t2)) {
                stack.Push(m.Copy());
                m.Move(p2, s2, t2 - m.Offset(p2, s2));
            }
            // Unwind stack completely and verify exact restoration + HintSolver consistency
            while (stack.Count > 0) {
                m = stack.Pop().Copy();
                Need(HintSolver.TryNext(m, out _, out _), id + ": HintSolver failed after undo");
            }
            for (int i = 0; i < m.Count; i++) {
                Need(!m.Removed(i) && Math.Abs(m.Offset(i)) < 1e-6f, id + ": Undo did not restore start state");
            }
            checkedLevels++;
        }
        Need(checkedLevels == 30, "Expected 30 checked levels");
        Console.WriteLine("30-level live hints and multi-step Undo snapshot restoration passed");
    }
}
""", encoding="utf-8")
    exe = str(Path(tmp) / "VerifyUndoHints.exe")
    subprocess.run([
        "mcs", "-langversion:latest", "-out:" + exe,
        str(root / "Game/Assets/Scripts/Motion.cs"),
        str(root / "Game/Assets/Scripts/HintCoordinates.cs"),
        str(root / "Game/Assets/Scripts/HintSolver.cs"),
        str(cs),
    ], check=True)
    subprocess.run(["mono", exe, str(payload)], check=True)
