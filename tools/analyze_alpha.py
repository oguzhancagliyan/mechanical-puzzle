#!/usr/bin/env python3
"""Offline Alpha telemetry summarizer for Gecme local JSONL logs (zero external dependencies).

Separates participant-level retention & funnel from attempt-level success metrics,
deduplicates by event_id, and isolates Daily Lock from the 30-level Normal funnel.

Usage:
    python3 tools/analyze_alpha.py path/to/events.jsonl [more_logs_or_dirs...]
"""
from collections import defaultdict
import json
from pathlib import Path
import statistics
import sys


def load_events(inputs):
    events = []
    files = []
    seen_ids = set()
    for raw in inputs:
        p = Path(raw)
        if p.is_dir():
            files.extend(sorted(p.rglob("*.jsonl")))
        elif p.is_file():
            files.append(p)
    for f in files:
        for line in f.read_text(encoding="utf-8", errors="replace").splitlines():
            line = line.strip()
            if not line or not line.startswith("{"):
                continue
            try:
                ev = json.loads(line)
            except json.JSONDecodeError:
                continue
            eid = ev.get("event_id")
            if eid:
                if eid in seen_ids:
                    continue
                seen_ids.add(eid)
            ev["_source"] = f.name
            events.append(ev)
    return files, events


def median_str(values, unit=""):
    if not values:
        return "-"
    return f"{statistics.median(values):.1f}{unit}"


def avg_str(values):
    if not values:
        return "-"
    return f"{sum(values) / len(values):.1f}"


def compute_metrics(events):
    builds = sorted({e.get("build", "unknown") for e in events})
    langs = defaultdict(int)
    players = set()
    sessions = set()
    session_active_durations = []

    d1_players = set()
    returning_any_day_players = set()
    player_max_days = defaultdict(int)

    tutorials_players = defaultdict(set)
    tutorials_times = defaultdict(list)

    # Normal campaign funnel: player-based vs attempt-based
    level_player_starts = defaultdict(set)
    level_player_completes = defaultdict(set)
    level_attempt_starts = defaultdict(int)
    level_attempt_completes = defaultdict(int)
    level_leaves = defaultdict(int)
    level_resumes = defaultdict(int)
    level_restarts = defaultdict(int)
    level_times = defaultdict(list)
    level_first_moves = defaultdict(list)
    level_hints = defaultdict(list)
    level_undos = defaultdict(list)
    level_contacts = defaultdict(list)
    level_orders = {}

    # Daily lock separate metrics
    daily_player_starts = set()
    daily_player_completes = set()
    daily_attempts = 0
    daily_completes = 0

    for e in events:
        ev = e.get("event")
        pid = e.get("player_id") or e.get("_source") or "anonymous"
        players.add(pid)
        sess = e.get("session")
        if sess:
            sessions.add(sess)

        if ev == "session_start":
            langs[e.get("lang", "?")] += 1
            dsf = e.get("days_since_first")
            if isinstance(dsf, int):
                if dsf > player_max_days[pid]:
                    player_max_days[pid] = dsf
            is_d1 = e.get("is_d1_return")
            if is_d1 is None:
                is_d1 = (dsf == 1) if isinstance(dsf, int) else bool(e.get("returning_next_day"))
            if is_d1:
                d1_players.add(pid)
            is_ret_any = e.get("is_returning_day")
            if is_ret_any is None:
                is_ret_any = bool(e.get("returning_next_day")) or (isinstance(dsf, int) and dsf >= 1)
            if is_ret_any:
                returning_any_day_players.add(pid)
            continue

        if ev == "session_end":
            dur = e.get("active_duration", e.get("duration"))
            if isinstance(dur, (int, float)):
                session_active_durations.append(float(dur))
            continue

        mode = e.get("mode", "normal")
        if mode in ("showcase", "cinematic"):
            continue

        if ev == "tutorial_complete":
            tname = e.get("tutorial", "?")
            tutorials_players[tname].add(pid)
            tutorials_times[tname].append(float(e.get("seconds", 0.0)))
            continue

        lid = e.get("level")
        if not lid:
            continue

        if mode == "daily":
            if ev == "level_start":
                daily_attempts += 1
                daily_player_starts.add(pid)
            elif ev == "level_complete":
                daily_completes += 1
                daily_player_completes.add(pid)
            continue

        if e.get("order"):
            level_orders[lid] = int(e["order"])
        if ev == "level_start":
            level_player_starts[lid].add(pid)
            level_attempt_starts[lid] += 1
        elif ev == "level_complete":
            level_player_completes[lid].add(pid)
            level_attempt_completes[lid] += 1
            level_times[lid].append(float(e.get("elapsed", 0.0)))
            level_hints[lid].append(int(e.get("hints", 0)))
            level_undos[lid].append(int(e.get("undos", 0)))
            level_contacts[lid].append(int(e.get("contact_count", 0)))
        elif ev == "level_leave":
            level_leaves[lid] += 1
        elif ev == "level_resume":
            level_resumes[lid] += 1
        elif ev == "level_restart":
            level_restarts[lid] += 1
        elif ev == "first_move_time":
            level_first_moves[lid].append(float(e.get("seconds", 0.0)))

    return {
        "builds": builds,
        "langs": dict(langs),
        "players": players,
        "sessions": sessions,
        "session_active_durations": session_active_durations,
        "d1_players": d1_players,
        "returning_any_day_players": returning_any_day_players,
        "tutorials_players": tutorials_players,
        "tutorials_times": tutorials_times,
        "level_player_starts": level_player_starts,
        "level_player_completes": level_player_completes,
        "level_attempt_starts": level_attempt_starts,
        "level_attempt_completes": level_attempt_completes,
        "level_leaves": level_leaves,
        "level_resumes": level_resumes,
        "level_restarts": level_restarts,
        "level_times": level_times,
        "level_first_moves": level_first_moves,
        "level_hints": level_hints,
        "level_undos": level_undos,
        "level_contacts": level_contacts,
        "level_orders": level_orders,
        "daily_player_starts": daily_player_starts,
        "daily_player_completes": daily_player_completes,
        "daily_attempts": daily_attempts,
        "daily_completes": daily_completes,
    }


def summarize(files, events):
    m = compute_metrics(events)
    n_players = len(m["players"])
    d1_count = len(m["d1_players"])
    ret_any = len(m["returning_any_day_players"])
    d1_pct = (100.0 * d1_count / n_players) if n_players > 0 else 0.0

    lines = []
    lines.append("=== GECME ALPHA TELEMETRY REPORT ===")
    lines.append(
        f"Files: {len(files)} | Events: {len(events)} | Players: {n_players} | "
        f"Sessions: {len(m['sessions'])} | Builds: {', '.join(m['builds']) or '-'}"
    )
    lines.append(
        f"Languages: {m['langs']} | True D1 Retention: {d1_count}/{n_players} ({d1_pct:.1f}%) | "
        f"Returning Any Day: {ret_any}/{n_players} | Median Active Session: {median_str(m['session_active_durations'], 's')}"
    )

    lines.append("\n--- Mechanic Tutorials (Unique Players) ---")
    if m["tutorials_times"]:
        for tname in sorted(m["tutorials_times"]):
            vals = m["tutorials_times"][tname]
            p_cnt = len(m["tutorials_players"][tname])
            lines.append(f"  {tname:<16} players={p_cnt:<3} completions={len(vals):<3} median_time={median_str(vals, 's')}")
    else:
        lines.append("  (none recorded)")

    lines.append("\n--- Per-Level Funnel (Player Funnel vs Attempt Success) ---")
    lines.append(
        f"{'Ord':>3} {'Level':<16} {'PlySt':>5} {'PlyDn':>5} {'Ply%':>6} "
        f"{'AttSt':>5} {'AttDn':>5} {'Att%':>6} {'MedT':>6} {'1stM':>6} {'Hint':>5} {'Undo':>5} {'Leav':>4} {'Res':>4} {'Rst':>4}"
    )
    all_levels = sorted(
        set(m["level_attempt_starts"]) | set(m["level_attempt_completes"]) | set(m["level_leaves"]),
        key=lambda k: (m["level_orders"].get(k, 999), k),
    )
    hotspots = []
    for lid in all_levels:
        pst = len(m["level_player_starts"][lid])
        pdn = len(m["level_player_completes"][lid])
        prate = (100.0 * pdn / pst) if pst > 0 else 0.0
        ast = m["level_attempt_starts"][lid]
        adn = m["level_attempt_completes"][lid]
        arate = (100.0 * adn / ast) if ast > 0 else 0.0
        ord_num = m["level_orders"].get(lid, 0)
        lines.append(
            f"{ord_num:>3} {lid:<16} {pst:>5} {pdn:>5} {prate:>5.1f}% "
            f"{ast:>5} {adn:>5} {arate:>5.1f}% "
            f"{median_str(m['level_times'][lid], 's'):>6} {median_str(m['level_first_moves'][lid], 's'):>6} "
            f"{avg_str(m['level_hints'][lid]):>5} {avg_str(m['level_undos'][lid]):>5} "
            f"{m['level_leaves'][lid]:>4} {m['level_resumes'][lid]:>4} {m['level_restarts'][lid]:>4}"
        )
        friction = m["level_leaves"][lid] * 2 + m["level_restarts"][lid] + sum(m["level_hints"][lid])
        if friction > 0:
            hotspots.append((friction, ord_num, lid, m["level_leaves"][lid], m["level_restarts"][lid], avg_str(m["level_hints"][lid])))

    if m["daily_attempts"] > 0 or m["daily_completes"] > 0:
        lines.append("\n--- Daily Lock (Isolated) ---")
        d_rate = (100.0 * m["daily_completes"] / m["daily_attempts"]) if m["daily_attempts"] > 0 else 0.0
        lines.append(
            f"  players={len(m['daily_player_starts'])} cleared={len(m['daily_player_completes'])} "
            f"attempts={m['daily_attempts']} completes={m['daily_completes']} ({d_rate:.1f}%)"
        )

    if hotspots:
        lines.append("\n--- Top Friction Hotspots ---")
        for _, ord_num, lid, lv, rst, havg in sorted(hotspots, reverse=True)[:5]:
            lines.append(f"  L{ord_num:02d} {lid:<16} leaves={lv} restarts={rst} avg_hints={havg}")

    return "\n".join(lines)


def main():
    if len(sys.argv) < 2:
        print(__doc__.strip())
        raise SystemExit(2)
    files, events = load_events(sys.argv[1:])
    if not files:
        raise SystemExit("No .jsonl files found in given paths")
    print(summarize(files, events))


if __name__ == "__main__":
    main()
