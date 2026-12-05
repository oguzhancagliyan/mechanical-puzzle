"""Verify Alpha Release Candidate: Victory collection feel, L11/L14/L21 ghost cues, dev CinematicMode, and Alpha analytics + offline analyzer."""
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
    game = (root / "Game/Assets/Scripts/InterlockGame.cs").read_text(encoding="utf-8")
    hud = (root / "Game/Assets/Scripts/TableHud.cs").read_text(encoding="utf-8")
    locale = (root / "Game/Assets/Scripts/GameLocale.cs").read_text(encoding="utf-8")
    ana = (root / "Game/Assets/Scripts/GameAnalytics.cs").read_text(encoding="utf-8")
    cin = (root / "Game/Assets/Scripts/CinematicMode.cs").read_text(encoding="utf-8")
    analyzer = root / "tools/analyze_alpha.py"

    # 1. Victory experience & first-clear vs repeat-clear collection badge
    need("public bool WonFirstTime" in game, "InterlockGame.cs must track WonFirstTime")
    need("WonFirstTime = !Completed(LevelIndex);" in game, "WonFirstTime must be captured before saving completion")
    need("added_collection" in hud and "added_collection" in locale, "Win card must show localized first-clear collection badge")
    need("if (firstClear)" in hud, "Repeat clears must NOT show false collection acquisition")

    # 2. Mechanic-first-encounter ghost cues (works on L11/L14/L21 AND if player jumps/resumes straight to L18/L20/Daily Lock!)
    for sym in ("LevelHasAnchor", "LevelHasDualAxis", "ActiveMechanicLesson", "return 11;", "return 14;", "return 21;"):
        need(sym in game, f"InterlockGame.cs missing {sym}")
    for tut in ("orbit_basics", "fixed_anchor", "captive_key", "corner_slide"):
        need(f'"{tut}"' in game, f"InterlockGame.cs missing tutorial_complete hook for {tut}")
    for cue in ("stage == 11", "stage == 14", "stage == 21", "onboard_anchor", "onboard_captive", "onboard_corner"):
        need(cue in hud, f"TableHud.cs missing non-blocking ghost cue {cue}")

    # 3. Developer-only Cinematic Mode (hidden from normal UI, hero shortcuts, loop, auto-solve + reassemble)
    for sym in ("HeroIds", "ince-gecit", "kose", "labirent", "basyapit", "StartAutoSolve", "HandleLogoTap", "PanelHidden", "Looping"):
        need(sym in cin, f"CinematicMode.cs missing {sym}")
    need("HandleLogoTap()" in hud and "Cinematic.Active" in hud, "TableHud.cs must wire hidden dev CinematicMode")
    need("ApplyCinematicPreview" in game and "CommitCinematicStep" in game, "InterlockGame.cs must expose CinematicMode hooks")

    # 4. Alpha telemetry completeness (zero PII, zero paid/network SDK)
    for ev in ("session_start", "session_end", "level_leave", "level_resume", "tutorial_complete", "returning_next_day", "build"):
        need(ev in ana, f"GameAnalytics.cs missing Alpha metric {ev}")
    for forbidden in ("Firebase", "UnityWebRequest", "HttpClient", "deviceUniqueIdentifier"):
        need(forbidden not in ana, f"GameAnalytics.cs must not include {forbidden}")

    # 5. Offline Python analyzer smoke test
    need(analyzer.exists(), "Missing tools/analyze_alpha.py")
    with tempfile.TemporaryDirectory() as tmp:
        sample = Path(tmp) / "tester1.jsonl"
        sample.write_text("\n".join([
            '{"ts":"2026-12-05T09:00:00Z","build":"0.1.0","session":"aaa111","lang":"tr","event":"session_start","level":"","order":0,"days_since_first":1,"active_days":2,"returning_next_day":true}',
            '{"ts":"2026-12-05T09:00:01Z","build":"0.1.0","session":"aaa111","lang":"tr","event":"level_start","level":"first-touch","order":1,"attempt":1,"resumed":false}',
            '{"ts":"2026-12-05T09:00:05Z","build":"0.1.0","session":"aaa111","lang":"tr","event":"first_move_time","level":"first-touch","order":1,"seconds":4.0,"exited":false}',
            '{"ts":"2026-12-05T09:00:14Z","build":"0.1.0","session":"aaa111","lang":"tr","event":"tutorial_complete","level":"first-touch","order":1,"tutorial":"orbit_basics","seconds":13.0}',
            '{"ts":"2026-12-05T09:00:14Z","build":"0.1.0","session":"aaa111","lang":"tr","event":"level_complete","level":"first-touch","order":1,"elapsed":13.2,"moves":3,"contact_count":1,"undos":0,"hints":0}',
            '{"ts":"2026-12-05T09:00:16Z","build":"0.1.0","session":"aaa111","lang":"tr","event":"level_start","level":"ince-gecit","order":11,"attempt":1,"resumed":false}',
            '{"ts":"2026-12-05T09:00:35Z","build":"0.1.0","session":"aaa111","lang":"tr","event":"level_leave","level":"ince-gecit","order":11,"reason":"background","elapsed":19.0,"freed":1,"moves":1,"contact_count":2,"undos":0,"hints":0}',
            '{"ts":"2026-12-05T09:00:35Z","build":"0.1.0","session":"aaa111","lang":"tr","event":"session_end","level":"ince-gecit","order":11,"duration":35.0,"levels_completed":1}',
        ]) + "\n", encoding="utf-8")
        out = subprocess.check_output([sys.executable, str(analyzer), str(sample)], text=True)
        for expected in ("GECME ALPHA TELEMETRY REPORT", "Returning next-day sessions: 1", "orbit_basics", "first-touch", "ince-gecit"):
            need(expected in out, f"analyze_alpha.py output missing '{expected}'")

    print("Alpha RC checks OK: Victory collection badge, L11/L14/L21 ghost cues, hidden CinematicMode, Alpha telemetry, and offline analyzer passed")


if __name__ == "__main__":
    main()
