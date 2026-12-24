"""Verify lightweight zero-cost MVP analytics and interactive L1 onboarding."""
import sys
from pathlib import Path

root = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(root / "checks/interlock"))
import compile_overlay


def need(ok, msg):
    if not ok:
        raise SystemExit(msg)


def main():
    ana = (root / "Game/Assets/Scripts/GameAnalytics.cs").read_text(encoding="utf-8")
    game = (root / "Game/Assets/Scripts/InterlockGame.cs").read_text(encoding="utf-8")
    hud = (root / "Game/Assets/Scripts/TableHud.cs").read_text(encoding="utf-8")

    # 1. Verify all 7 MVP telemetry events & zero-cost local JSONL sink + pluggable IAnalyticsSink
    for ev in (
        "level_start",
        "first_move_time",
        "contact_count",
        "undo_used",
        "hint_used",
        "level_restart",
        "level_complete",
    ):
        need(f'"{ev}"' in ana or f'\\"{ev}\\"' in ana, f"GameAnalytics.cs missing event/field {ev}")
    need("interface IAnalyticsSink" in ana, "GameAnalytics.cs must expose pluggable IAnalyticsSink")
    need("events.jsonl" in ana, "GameAnalytics.cs must persist buffered local events.jsonl")
    need("HttpClient" not in ana and "UnityWebRequest" not in ana, "No paid/unapproved network SDK should be hardcoded")

    # 2. Verify InterlockGame wiring for analytics and onboarding
    for call in (
        "TrackLevelStart",
        "TrackMove",
        "TrackContact",
        "TrackUndo",
        "TrackHint",
        "TrackRestart",
        "TrackComplete",
        "Analytics?.Flush()",
        "OnboardingStage",
        "HasOrbited",
    ):
        need(call in game, f"InterlockGame.cs missing {call}")

    # 3. Verify TableHud renders non-blocking onboarding overlay
    need("DrawOnboarding()" in hud, "TableHud.cs missing DrawOnboarding()")
    need("onboard_orbit" in hud, "TableHud.cs missing localized onboard_orbit cue")

    print("Analytics (7 MVP telemetry hooks, local JSONL + IAnalyticsSink) & L1 interactive onboarding passed")


if __name__ == "__main__":
    main()
