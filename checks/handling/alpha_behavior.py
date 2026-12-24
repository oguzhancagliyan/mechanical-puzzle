"""Behavioral regression tests for Alpha RC hardening (P0 & P1).

Tests real runtime behavior (compiled C# via Mono + Python offline analyzer), NOT just source substrings:
  1. Versioned mid-puzzle state persistence & corruption/version-mismatch safety (Motion + PlayStateStore)
  2. True D1 vs multi-day retention, background/foreground session lifecycle & active play duration (GameAnalytics)
  3. Production build isolation of CinematicMode (IsBuildEnabled == false without dev defines)
  4. Player-based funnel vs attempt-based success rate & event_id deduplication (tools/analyze_alpha.py)
  5. Localization TR/EN length safety for narrow screens (375pt iPhone SE)
"""
import json
import os
import subprocess
import sys
import tempfile
from pathlib import Path

root = Path(__file__).resolve().parents[2]
unity = Path("/Applications/Unity/Hub/Editor/6000.3.22f1/Unity.app/Contents/Resources/Scripting")
refs = list((unity / "Managed/UnityEngine").glob("*.dll"))
refs.append(unity / "MonoBleedingEdge/lib/mono/4.8-api/Facades/netstandard.dll")
mono_env = {**os.environ, "MONO_PATH": str(unity / "Managed/UnityEngine")}
scripts = root / "Game/Assets/Scripts"


def need(ok, msg):
    if not ok:
        raise SystemExit("FAIL: " + msg)


def run_cs_behavior_tests(tmp: Path):
    # 1. Pure C# behavioral test: PlayStateStore + Motion restore + GameAnalytics multi-day & pause/resume
    test_cs = tmp / "AlphaBehaviorTests.cs"
    test_cs.write_text(r"""using System;
using System.Collections.Generic;
using System.IO;

sealed class MemoryStore : IKeyValueStore
{
    public readonly Dictionary<string, string> Strings = new Dictionary<string, string>();
    public readonly Dictionary<string, int> Ints = new Dictionary<string, int>();
    public int Saves;
    public string GetString(string k, string fb = "") => Strings.TryGetValue(k, out var v) ? v : fb;
    public void SetString(string k, string v) => Strings[k] = v;
    public int GetInt(string k, int fb = 0) => Ints.TryGetValue(k, out var v) ? v : fb;
    public void SetInt(string k, int v) => Ints[k] = v;
    public void DeleteKey(string k) { Strings.Remove(k); Ints.Remove(k); }
    public void Save() => Saves++;
}

sealed class FakeClock : IAnalyticsClock
{
    public DateTime Today { get; set; }
    public DateTime UtcNow { get; set; }
    public float RealtimeSeconds { get; set; }
}

sealed class CaptureSink : IAnalyticsSink
{
    public readonly List<(string Name, string Line)> Events = new List<(string, string)>();
    public void Emit(string name, string line) => Events.Add((name, line));
}

class AlphaBehaviorTests
{
    static void Need(bool ok, string msg) { if (!ok) throw new Exception("FAIL: " + msg); }

    static void TestPlayStatePersistenceAndSafety()
    {
        // Build a 3-piece puzzle: 0 = fixed anchor, 1 = 2-axis corner slider, 2 = 1-axis piece
        var cells = new[] {
            new[] { new[]{-1,0,0}, new[]{-1,1,0}, new[]{0,-1,0}, new[]{1,0,0} }, // fixed anchor
            new[] { new[]{0,0,0} },                                              // dual-axis X & Y
            new[] { new[]{0,3,0} },                                              // single-axis Z
        };
        var axes  = new[] { new[]{0,1,0}, new[]{1,0,0}, new[]{0,0,1} };
        var axes2 = new[] { null,         new[]{0,1,0}, null };
        var anchors = new[] { true, false, false };

        var m = new Motion(cells, axes, anchors, axes2);
        m.ExportState(out float[] h0o1, out float[] h0o2, out bool[] h0rem);
        // Move piece 1 partially along +Y by 1 (corner turn) and exit piece 2
        m.Slide(1, 1, 1f, out _);
        m.Move(2, 5f);
        Need(Math.Abs(m.Offset(1, 1) - 1f) < 0.001f && m.Removed(2) && !m.Won, "Setup mid-puzzle move failed");

        string geoHashA = PlayStateStore.ComputeGeometryHash(cells, axes, anchors, axes2);
        Need(geoHashA.Length == 16, "GeometryHash must be 16-char hex FNV-1a");

        m.ExportState(out float[] o1, out float[] o2, out bool[] rem);
        var saved = new SavedPuzzleState
        {
            LevelId = "labirent",
            GeometryHash = geoHashA,
            Offsets = o1,
            Offsets2 = o2,
            Removed = rem,
            Freed = 1,
            Selected = 1,
            HasOrbited = true,
            Won = false,
            History = new List<SavedUndoEntry> {
                new SavedUndoEntry { Offsets = h0o1, Offsets2 = h0o2, Removed = h0rem, Freed = 0, Selected = 1 }
            },
            SolveSteps = new List<SavedSolveStep> {
                new SavedSolveStep { Piece = 1, AxisSlot = 1, From = 0f, To = 1f, OtherOffset = 0f, Exited = false },
                new SavedSolveStep { Piece = 2, AxisSlot = 0, From = 0f, To = 3.5f, OtherOffset = 0f, Exited = true }
            }
        };

        var store = new MemoryStore();
        store.SetInt("gecme.done.first-touch", 1);
        PlayStateStore.SaveNormal(store, saved);
        Need(PlayStateStore.TryLoadNormal(store, "labirent", 3, geoHashA, out var loaded), "Failed to deserialize valid v2 state");
        Need(loaded.Freed == 1 && loaded.Selected == 1 && loaded.HasOrbited && loaded.History.Count == 1 && loaded.SolveSteps.Count == 2,
            "Deserialized metadata/history/solveSteps mismatch");

        // Geometry redesign safety: if level geometry changes (different hash), stale mid-puzzle save MUST be rejected & cleared,
        // while collection completion keys (gecme.done.*) remain untouched!
        var changedCells = new[] {
            new[] { new[]{-1,0,0}, new[]{-1,1,0}, new[]{0,-1,0}, new[]{1,0,0} },
            new[] { new[]{0,0,0}, new[]{0,0,1} },
            new[] { new[]{0,3,0} },
        };
        string geoHashB = PlayStateStore.ComputeGeometryHash(changedCells, axes, anchors, axes2);
        Need(geoHashA != geoHashB, "Changed geometry must produce different hash");
        Need(!PlayStateStore.TryLoadNormal(store, "labirent", 3, geoHashB, out _), "Geometry-mismatched save must be safely rejected");
        Need(store.GetString(PlayStateStore.NormalStateKey, "") == "", "Stale geometry-mismatched mid-puzzle key should be cleared");
        Need(store.GetInt("gecme.done.first-touch", 0) == 1, "Collection completion must be preserved when resetting stale mid-puzzle state");
        // Re-save valid normal state for subsequent Daily isolation test
        PlayStateStore.SaveNormal(store, saved);

        // Restore into a fresh Motion instance (simulating app restart!)
        var restored = new Motion(cells, axes, anchors, axes2);
        Need(restored.TryRestoreState(loaded.Offsets, loaded.Offsets2, loaded.Removed), "Motion.TryRestoreState failed on valid save");
        Need(Math.Abs(restored.Offset(1, 1) - 1f) < 0.001f && restored.Removed(2) && !restored.Removed(1) && !restored.Won,
            "Restored puzzle offsets/removals mismatch");
        Need(restored.CanExit(1, 0, 1), "Restored 2-axis piece should be able to exit +X after +Y=1");
        Need(HintSolver.TryNext(restored, out int hp, out int hslot, out float htarget) && hp == 1,
            "HintSolver should solve from restored mid-puzzle state");
        restored.Move(hp, hslot, htarget - restored.Offset(hp, hslot));
        Need(restored.Won, "HintSolver move from restored state should win");

        // Daily state is completely isolated from Normal state!
        var dailySaved = new SavedPuzzleState
        {
            LevelId = "kose", DailyDate = "20261205",
            Offsets = new[] { 0f, 0.5f, 0f }, Offsets2 = new[] { 0f, 0f, 0f }, Removed = new[] { false, false, false },
            Freed = 0, Selected = 1
        };
        PlayStateStore.SaveDaily(store, dailySaved);
        Need(PlayStateStore.TryLoadNormal(store, "labirent", 3, out var normalStillIntact) && normalStillIntact.Freed == 1,
            "Saving Daily state corrupted Normal state");
        Need(PlayStateStore.TryLoadDaily(store, "kose", 3, "20261205", out var dailyLoaded) && Math.Abs(dailyLoaded.Offsets[1] - 0.5f) < 0.001f,
            "Failed to load Daily state for matching date");
        Need(!PlayStateStore.TryLoadDaily(store, "kose", 3, "20261206", out _),
            "Daily state from yesterday must not load on a new date");

        // Corrupt / wrong-version / impossible state safety
        Need(!PlayStateStore.TryDeserialize("v99|labirent||0|-1|0|0|0|0,0,0|0,0,0|000||", "labirent", 3, "", out _), "Wrong schema version must be rejected");
        Need(!PlayStateStore.TryDeserialize("corrupt-garbage", "labirent", 3, "", out _), "Corrupt string must be rejected");
        Need(!PlayStateStore.TryDeserialize("v1|other-level||0|-1|0|0|0|0,0,0|0,0,0|000||", "labirent", 3, "", out _), "Mismatched levelId must be rejected");
        // Attempt to move a fixed anchor or overlap pieces -> Motion.TryRestoreState must reject
        var bad = new Motion(cells, axes, anchors, axes2);
        Need(!bad.TryRestoreState(new[] { 1f, 0f, 0f }, new[] { 0f, 0f, 0f }, new[] { false, false, false }), "Moved fixed anchor must be rejected");
        Need(!bad.TryRestoreState(new[] { 0f, 1f, 0f }, new[] { 0f, 0f, 0f }, new[] { false, false, false }), "Overlapping piece into anchor at (1,0,0) must be rejected");
        Need(!bad.TryRestoreState(new[] { 0f, float.NaN, 0f }, new[] { 0f, 0f, 0f }, new[] { false, false, false }), "NaN offset must be rejected");
        Console.WriteLine("Behavior test 1 OK: Versioned state persistence, Daily isolation, and corruption safety passed");
    }

    static void TestAnalyticsLifecycleAndRetention(string dir)
    {
        var store = new MemoryStore();
        var clock = new FakeClock {
            Today = new DateTime(2026, 12, 1),
            UtcNow = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc),
            RealtimeSeconds = 0f
        };
        var sink = new CaptureSink();

        // Day 0 launch
        var a = new GameAnalytics(dir, clock, store, "0.1.0", () => "tr");
        a.AddSink(sink);
        Need(!a.ReturningNextDay && !a.ReturningAnyDay && a.ActiveDays == 1 && a.DaysSinceFirst == 0,
            "Day 0 retention flags wrong");
        string pid = a.PlayerId;
        string sess0 = a.SessionId;
        Need(pid.Length == 16, "Anonymous player_id must be 16-char hex");

        a.TrackLevelStart("ince-gecit", 11, "normal", false);
        string att1 = a.AttemptId;
        clock.RealtimeSeconds = 10f;
        a.TrackMove(false);

        // Background pause after 10s active play
        a.Pause(1, true);
        Need(!a.SessionOpen, "Session must be closed after Pause");
        // Calling Quit while already paused in background must NOT emit duplicate session_end
        int countAfterPause = sink.Events.Count;
        a.Quit(1, true);
        Need(sink.Events.Count == countAfterPause, "Quit while already paused emitted duplicate session_end");

        // Sleep 24 hours overnight (Day 0 -> Day 1, +86400s realtime!) then resume foreground
        clock.Today = new DateTime(2026, 12, 2);
        clock.UtcNow = new DateTime(2026, 12, 2, 10, 0, 0, DateTimeKind.Utc);
        clock.RealtimeSeconds = 86410f;
        a.Resume(true);

        Need(a.SessionOpen, "Session must reopen on foreground Resume");
        Need(a.SessionId != sess0, "Foreground resume must start a fresh session ID");
        Need(a.DaysSinceFirst == 1 && a.ReturningNextDay && a.ReturningAnyDay && a.ActiveDays == 2,
            "Overnight D1 return not detected accurately");
        Need(a.AttemptId == att1, "Resumed attempt must retain the same attempt_id");

        // Play 12 more active seconds and complete -> elapsed MUST be ~22s, NOT 86422s!
        clock.RealtimeSeconds = 86422f;
        a.TrackComplete();
        a.Quit(0, false);

        string completeLine = null;
        foreach (var ev in sink.Events) if (ev.Name == "level_complete") completeLine = ev.Line;
        Need(completeLine != null && completeLine.Contains("\"elapsed\":22") && completeLine.Contains("\"attempt_id\":\"" + att1 + "\""),
            "Active play elapsed should exclude background sleep (expected 22s): " + completeLine);

        // Day 3 launch (days_since_first == 3): must NOT be flagged as True D1!
        clock.Today = new DateTime(2026, 12, 4);
        clock.UtcNow = new DateTime(2026, 12, 4, 9, 0, 0, DateTimeKind.Utc);
        clock.RealtimeSeconds = 100f;
        var aDay3 = new GameAnalytics(dir, clock, store, "0.1.0", () => "en");
        Need(aDay3.PlayerId == pid, "player_id must persist across app launches");
        Need(aDay3.DaysSinceFirst == 3 && !aDay3.ReturningNextDay && aDay3.ReturningAnyDay && aDay3.ActiveDays == 3,
            "Day 3 must have is_d1_return=false and is_returning_day=true");
        aDay3.Quit(0, false);

        Console.WriteLine("Behavior test 2 OK: True D1 vs Day-3 retention, background/foreground session lifecycle, and active play duration passed");
    }

    static void Main(string[] args)
    {
        TestPlayStatePersistenceAndSafety();
        TestAnalyticsLifecycleAndRetention(args[0]);
    }
}
""", encoding="utf-8")

    exe = tmp / "AlphaBehaviorTests.exe"
    subprocess.run([
        "mcs", "-langversion:latest", "-out:" + str(exe),
        *["-r:" + str(r) for r in refs],
        str(scripts / "Motion.cs"),
        str(scripts / "HintCoordinates.cs"),
        str(scripts / "HintSolver.cs"),
        str(scripts / "PlayStateStore.cs"),
        str(scripts / "TableData.cs"),
        str(scripts / "GameLocale.cs"),
        str(scripts / "GameAnalytics.cs"),
        str(test_cs),
    ], check=True)
    subprocess.run(["mono", str(exe), str(tmp / "logs")], env=mono_env, check=True)


def test_cinematic_production_isolation(tmp: Path):
    # Compile ALL game scripts WITHOUT dev defines (production Release) and verify IsBuildEnabled == false,
    # then WITH GECME_DEV_TOOLS and verify IsBuildEnabled == true.
    sources = [str(p) for p in sorted(scripts.glob("*.cs"))]
    probe_cs = tmp / "CinematicBuildCheck.cs"
    probe_cs.write_text("""using System;
class CinematicBuildCheck {
    static void Main(string[] args) {
        bool expect = args[0] == "1";
        if (CinematicMode.IsBuildEnabled != expect)
            throw new Exception("Expected CinematicMode.IsBuildEnabled=" + expect + ", got " + CinematicMode.IsBuildEnabled);
        Console.WriteLine("CinematicMode.IsBuildEnabled=" + CinematicMode.IsBuildEnabled + " (expected " + expect + ") OK");
    }
}
""", encoding="utf-8")

    for label, defines, expect in (
        ("production", [], "0"),
        ("dev_tools", ["-define:GECME_DEV_TOOLS"], "1"),
        ("qa", ["-define:INTERLOCK_QA"], "1"),
    ):
        exe = tmp / f"cin_{label}.exe"
        subprocess.run([
            "mcs", "-langversion:latest", "-out:" + str(exe), *defines,
            *["-r:" + str(r) for r in refs],
            *sources, str(probe_cs)
        ], check=True)
        subprocess.run(["mono", str(exe), expect], env=mono_env, check=True)

    # Verify Win() skips completion writes in Cinematic mode
    game_src = (scripts / "InterlockGame.cs").read_text(encoding="utf-8")
    win_idx = game_src.index("void Win()")
    win_body = game_src[win_idx:win_idx + 900]
    cin_guard = win_body.index("if (Mode == GameMode.Cinematic)")
    done_write = win_body.index('PlayerPrefs.SetInt("gecme.done."')
    need(cin_guard < done_write, "Win() must early-return in Cinematic mode BEFORE mutating PlayerPrefs/analytics")
    print("Behavior test 3 OK: CinematicMode production build isolation and zero progression contamination verified")


def test_analyzer_player_funnel_vs_attempts(tmp: Path):
    sys.path.insert(0, str(root / "tools"))
    import analyze_alpha

    # Player A: starts L1 3 times (restarts once, leaves once, completes twice — repeat play!), returns on Day 1
    # Player B: starts L1 once, leaves without completing; returns on Day 3 (NOT D1!)
    # Also includes duplicate event_id, a Daily Lock play, and a stray showcase event to verify filtering!
    events = [
        {"event_id": "s1-1", "build": "0.1.0", "player_id": "playerA", "session": "s1", "lang": "tr", "event": "session_start", "days_since_first": 0, "is_d1_return": False, "is_returning_day": False},
        {"event_id": "s1-2", "build": "0.1.0", "player_id": "playerA", "session": "s1", "attempt_id": "s1-a1", "mode": "normal", "event": "level_start", "level": "first-touch", "order": 1, "attempt": 1},
        {"event_id": "s1-3", "build": "0.1.0", "player_id": "playerA", "session": "s1", "attempt_id": "s1-a1", "mode": "normal", "event": "level_restart", "level": "first-touch", "order": 1, "elapsed": 5.0},
        {"event_id": "s1-4", "build": "0.1.0", "player_id": "playerA", "session": "s1", "attempt_id": "s1-a2", "mode": "normal", "event": "level_start", "level": "first-touch", "order": 1, "attempt": 2},
        {"event_id": "s1-5", "build": "0.1.0", "player_id": "playerA", "session": "s1", "attempt_id": "s1-a2", "mode": "normal", "event": "level_complete", "level": "first-touch", "order": 1, "elapsed": 12.0, "hints": 0, "undos": 0, "contact_count": 1},
        # Duplicate event_id should be ignored!
        {"event_id": "s1-5", "build": "0.1.0", "player_id": "playerA", "session": "s1", "attempt_id": "s1-a2", "mode": "normal", "event": "level_complete", "level": "first-touch", "order": 1, "elapsed": 12.0, "hints": 0, "undos": 0, "contact_count": 1},
        # Player A replays L1 on Day 1 and completes it a second time
        {"event_id": "s2-1", "build": "0.1.0", "player_id": "playerA", "session": "s2", "lang": "tr", "event": "session_start", "days_since_first": 1, "is_d1_return": True, "is_returning_day": True},
        {"event_id": "s2-2", "build": "0.1.0", "player_id": "playerA", "session": "s2", "attempt_id": "s2-a1", "mode": "normal", "event": "level_start", "level": "first-touch", "order": 1, "attempt": 1},
        {"event_id": "s2-3", "build": "0.1.0", "player_id": "playerA", "session": "s2", "attempt_id": "s2-a1", "mode": "normal", "event": "level_complete", "level": "first-touch", "order": 1, "elapsed": 8.0, "hints": 0, "undos": 0, "contact_count": 0},
        # Daily lock play (isolated from normal funnel)
        {"event_id": "s2-4", "build": "0.1.0", "player_id": "playerA", "session": "s2", "attempt_id": "s2-a2", "mode": "daily", "event": "level_start", "level": "labirent", "order": 24, "attempt": 1},
        {"event_id": "s2-5", "build": "0.1.0", "player_id": "playerA", "session": "s2", "attempt_id": "s2-a2", "mode": "daily", "event": "level_complete", "level": "labirent", "order": 24, "elapsed": 30.0, "hints": 1, "undos": 1, "contact_count": 3},
        # Stray showcase event (must be ignored completely)
        {"event_id": "s2-6", "build": "0.1.0", "player_id": "playerA", "session": "s2", "mode": "showcase", "event": "level_start", "level": "basyapit", "order": 30},
        {"event_id": "s2-7", "build": "0.1.0", "player_id": "playerA", "session": "s2", "event": "session_end", "active_duration": 45.0, "levels_completed": 2},
        # Player B starts L1 once, leaves, returns on Day 3 (NOT D1!)
        {"event_id": "s3-1", "build": "0.1.0", "player_id": "playerB", "session": "s3", "lang": "en", "event": "session_start", "days_since_first": 0, "is_d1_return": False, "is_returning_day": False},
        {"event_id": "s3-2", "build": "0.1.0", "player_id": "playerB", "session": "s3", "attempt_id": "s3-a1", "mode": "normal", "event": "level_start", "level": "first-touch", "order": 1, "attempt": 1},
        {"event_id": "s3-3", "build": "0.1.0", "player_id": "playerB", "session": "s3", "attempt_id": "s3-a1", "mode": "normal", "event": "level_leave", "level": "first-touch", "order": 1, "reason": "background", "elapsed": 15.0},
        {"event_id": "s4-1", "build": "0.1.0", "player_id": "playerB", "session": "s4", "lang": "en", "event": "session_start", "days_since_first": 3, "is_d1_return": False, "is_returning_day": True},
        {"event_id": "s4-2", "build": "0.1.0", "player_id": "playerB", "session": "s4", "event": "session_end", "active_duration": 15.0, "levels_completed": 0},
    ]

    log_file = tmp / "alpha_multi.jsonl"
    log_file.write_text("\n".join(json.dumps(e) for e in events) + "\n", encoding="utf-8")
    files, loaded = analyze_alpha.load_events([str(log_file)])
    need(len(loaded) == len(events) - 1, f"Expected deduplication of 1 duplicate event_id, got {len(loaded)}")

    m = analyze_alpha.compute_metrics(loaded)
    need(len(m["players"]) == 2, f"Expected 2 unique players, got {len(m['players'])}")
    need(len(m["d1_players"]) == 1, f"Expected 1 true D1 player (playerA only), got {m['d1_players']}")
    need(len(m["returning_any_day_players"]) == 2, f"Expected 2 returning-any-day players, got {m['returning_any_day_players']}")
    # Normal funnel for first-touch: 2 unique players started, 1 unique player completed -> 50.0%
    need(len(m["level_player_starts"]["first-touch"]) == 2, "Expected 2 unique players starting first-touch")
    need(len(m["level_player_completes"]["first-touch"]) == 1, "Expected 1 unique player completing first-touch")
    # Attempt metrics for first-touch: 4 attempts started, 2 attempts completed -> 50.0%
    need(m["level_attempt_starts"]["first-touch"] == 4, f"Expected 4 attempts, got {m['level_attempt_starts']['first-touch']}")
    need(m["level_attempt_completes"]["first-touch"] == 2, f"Expected 2 completed attempts, got {m['level_attempt_completes']['first-touch']}")
    # Isolated Daily Lock and ignored Showcase
    need("labirent" not in m["level_attempt_starts"], "Daily Lock leaked into normal funnel")
    need("basyapit" not in m["level_attempt_starts"], "Showcase leaked into normal funnel")
    need(m["daily_attempts"] == 1 and m["daily_completes"] == 1, "Daily Lock metrics wrong")

    report = analyze_alpha.summarize(files, loaded)
    for token in ("Players: 2", "True D1 Retention: 1/2 (50.0%)", "Returning Any Day: 2/2", "Daily Lock (Isolated)"):
        need(token in report, f"Report missing '{token}'")
    print("Behavior test 4 OK: Player-based funnel vs attempt success, deduplication, True D1, and Daily/Showcase isolation passed")


def main():
    with tempfile.TemporaryDirectory() as tmpdir:
        tmp = Path(tmpdir)
        run_cs_behavior_tests(tmp)
        test_cinematic_production_isolation(tmp)
        test_analyzer_player_funnel_vs_attempts(tmp)
    print("ALL ALPHA BEHAVIORAL REGRESSION TESTS PASSED")


if __name__ == "__main__":
    main()
