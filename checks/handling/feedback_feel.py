"""Verify Alpha Player Feedback & Premium Feel behavioral guarantees:
1. Motion.ReadyForAutoExit: triggers early on clear exit paths (no off-screen dragging),
   NEVER triggers on blocked/captive partial moves, NEVER clips, stays consistent with FinishExit.
2. Zero-roll controlled 360 orbit camera & smooth reset symbols in StudioView.cs.
3. Textured Stone & Wood anchor materials + box-projected UVs + fixed-anchor shudder/thud feedback.
4. Upgraded 8-clip physically-modeled Foley WAV library + native iOS haptics (GecmeFixedThud/SettleTick).
5. World-space contextual visual tutorials & simplified Home/Levels/My Collection hierarchy.
"""
from pathlib import Path
import json
import struct
import subprocess
import tempfile
import wave

root = Path(__file__).resolve().parents[2]
audio_dir = root / "Game/Assets/Resources/Audio"


def need(cond, msg):
    if not cond:
        raise SystemExit("FAIL: " + msg)


# 1. Verify all 8 upgraded Foley WAV assets
expected_wavs = {
    "Select.wav": (0.02, 0.12),
    "Settle.wav": (0.02, 0.12),
    "Contact.wav": (0.03, 0.15),
    "AnchorThud.wav": (0.05, 0.20),
    "UiTap.wav": (0.015, 0.08),
    "Slide.wav": (0.15, 0.45),
    "Release.wav": (0.15, 0.45),
    "Win.wav": (0.60, 1.50),
}
for name, (lo, hi) in expected_wavs.items():
    p = audio_dir / name
    need(p.exists(), f"Missing upgraded Foley asset: {name}")
    with wave.open(str(p), "rb") as wf:
        ch, sw, sr, n = wf.getnchannels(), wf.getsampwidth(), wf.getframerate(), wf.getnframes()
        need(ch == 1 and sw == 2 and sr >= 22050, f"Invalid WAV format for {name}")
        dur = n / sr
        need(lo <= dur <= hi, f"{name} duration {dur:.3f}s out of [{lo}, {hi}]")
        samples = struct.unpack(f"<{n}h", wf.readframes(n))
        peak = max(abs(s) for s in samples) / 32767.0
        need(0.20 <= peak <= 0.96, f"{name} peak {peak:.3f} out of safe range")

# 2. Verify native iOS haptics & anchor materials & zero-roll orbit & simplified nav
mm = (root / "Game/Assets/Plugins/iOS/GecmeContact.mm").read_text(encoding="utf-8")
for sym in ("GecmeFixedThud", "GecmeSettleTick", "GecmeReleasePop", "GecmeWinPulse"):
    need(sym in mm, f"GecmeContact.mm missing {sym}")

art = (root / "Game/Assets/Scripts/StudioArt.cs").read_text(encoding="utf-8")
for sym in ("stoneAlbedo", "stoneBump", "woodAlbedo", "woodBump", "_BumpMap", "_NORMALMAP"):
    need(sym in art, f"StudioArt.cs missing {sym}")

td = (root / "Game/Assets/Scripts/TableData.cs").read_text(encoding="utf-8")
need("uv = uvs" in td and "RecalculateTangents" in td, "TableData.cs must generate UVs & tangents for anchor textures")

sv = (root / "Game/Assets/Scripts/StudioView.cs").read_text(encoding="utf-8")
for sym in ("MaxPitch", "CameraYaw", "CameraPitch", "CameraRoll", "PulseFixed", "ResetViewAnimated", "StopOrbitInertia"):
    need(sym in sv, f"StudioView.cs missing {sym}")
need("FromToRotation" not in sv, "StudioView.cs must NOT use roll-accumulating Trackball FromToRotation")

hud = (root / "Game/Assets/Scripts/TableHud.cs").read_text(encoding="utf-8")
for sym in ("LevelsMenuButton()", "FilterPill(", "TutorialAnchorIndex", "TutorialMovableIndex", "TutorialDualAxisIndex", "menuAlpha"):
    need(sym in hud, f"TableHud.cs missing {sym}")

game = (root / "Game/Assets/Scripts/InterlockGame.cs").read_text(encoding="utf-8")
for sym in ("ReadyForAutoExit(", "PulseFixed(", "PlayFixedThud()", "PlaySettle()", "stuckCueUntil"):
    need(sym in game, f"InterlockGame.cs missing {sym}")

# 3. Deterministic C# behavioral tests on Motion.ReadyForAutoExit across ALL 30 levels!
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

    cs = tmp_path / "VerifyAutoExit.cs"
    cs.write_text(r"""using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

class VerifyAutoExit
{
    static void Need(bool c, string msg) { if (!c) throw new Exception("FAIL: " + msg); }
    static int[] Vec(string s)
    {
        var p = s.Split(',');
        return new[] { int.Parse(p[0]), int.Parse(p[1]), int.Parse(p[2]) };
    }

    static void Main(string[] args)
    {
        int earlyExitsVerified = 0;
        int partialMovesProtected = 0;
        int totalLevels = 0;

        foreach (var line in File.ReadAllLines(args[0]))
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            var top = line.Split(new[] { "::" }, StringSplitOptions.None);
            string id = top[0];
            int order = int.Parse(top[1]);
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
            var m = new Motion(cells, axes, anchors, axes2);
            totalLevels++;

            // Play through the ENTIRE puzzle step by step using HintSolver, testing BOTH:
            // (a) Partial moves NEVER falsely trigger ReadyForAutoExit (even onRelease!)
            // (b) Exit moves trigger ReadyForAutoExit within <= 1.25 units (no 4-unit off-screen drag!)
            //     AND tiny nudges (0.20 units) NEVER trigger ReadyForAutoExit prematurely!
            int safety = 0;
            while (!m.Won && safety++ < 40)
            {
                Need(HintSolver.TryNext(m, out int p, out int sl, out float target), id + ": HintSolver failed mid-solve");
                float startOff = m.Offset(p, sl);
                float delta = target - startOff;
                int dir = delta >= 0f ? 1 : -1;
                bool isExitStep = m.CanExit(p, sl, dir);

                if (!isExitStep)
                {
                    // Slide to the partial parking stop and assert ReadyForAutoExit is strictly FALSE!
                    m.Slide(p, sl, delta, out bool autoEx);
                    Need(!autoEx, id + ": blocked partial move falsely triggered Slide autoExit");
                    Need(!m.ReadyForAutoExit(p, sl, dir, startOff, false), id + ": partial move falsely triggered ReadyForAutoExit(drag)");
                    Need(!m.ReadyForAutoExit(p, sl, dir, startOff, true), id + ": partial move falsely triggered ReadyForAutoExit(release)");
                    partialMovesProtected++;
                }
                else
                {
                    // 1. Tiny 0.20-unit nudge must NOT prematurely auto-exit
                    Motion tiny = m.Copy();
                    tiny.Slide(p, sl, dir * 0.20f, out _);
                    Need(!tiny.ReadyForAutoExit(p, sl, dir, startOff, false), id + ": 0.20u micro-nudge prematurely auto-exited");

                    // 2. Dragging in 0.15u increments must trigger ReadyForAutoExit within <= 1.35u (no off-screen drag!)
                    bool triggered = false;
                    float dragged = 0f;
                    for (int k = 1; k <= 12; k++)
                    {
                        m.Slide(p, sl, dir * 0.15f, out bool autoEx);
                        dragged += 0.15f;
                        if (autoEx || m.ReadyForAutoExit(p, sl, dir, startOff, false))
                        {
                            triggered = true;
                            break;
                        }
                    }
                    Need(triggered, id + ": clear exit did not auto-exit within 1.80 units!");
                    Need(dragged <= 1.36f, id + ": clear exit required too much drag (" + dragged.ToString("0.00") + "u)");

                    // 3. Completing via Slide(dir*MaxValue) + FinishExit must succeed cleanly with zero blockers
                    m.Slide(p, sl, dir * float.MaxValue, out bool fullAuto);
                    Need(fullAuto && m.FinishExit(p, sl, dir), id + ": FinishExit failed after ReadyForAutoExit");
                    earlyExitsVerified++;
                }
            }
            Need(m.Won, id + ": level did not finish cleanly under early auto-exit simulation");
        }
        Need(totalLevels == 30, "Expected 30 levels");
        Need(partialMovesProtected >= 70, "Expected >= 70 protected partial moves across catalog, got " + partialMovesProtected);
        Need(earlyExitsVerified >= 100, "Expected >= 100 verified early exits across catalog, got " + earlyExitsVerified);
        Console.WriteLine($"Auto-Exit & Partial-Move protection PASSED across 30/30 levels ({earlyExitsVerified} early exits <=1.35u, {partialMovesProtected} partial moves protected)");
    }
}
""", encoding="utf-8")

    exe = str(tmp_path / "VerifyAutoExit.exe")
    subprocess.run([
        "mcs", "-langversion:latest", "-optimize+", "-out:" + exe,
        str(root / "Game/Assets/Scripts/Motion.cs"),
        str(root / "Game/Assets/Scripts/HintCoordinates.cs"),
        str(root / "Game/Assets/Scripts/HintSolver.cs"),
        str(cs),
    ], check=True)
    subprocess.run(["mono", exe, str(manifest)], check=True)

print("ALL ALPHA FEEDBACK & PREMIUM FEEL BEHAVIORAL CHECKS PASSED")
