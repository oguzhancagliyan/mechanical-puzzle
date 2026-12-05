#!/usr/bin/env python3
"""Offline Alpha telemetry summarizer for Gecme local JSONL logs (zero external dependencies).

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
                ev["_source"] = f.name
                events.append(ev)
            except json.JSONDecodeError:
                continue
    return files, events


def median_str(values, unit=""):
    if not values:
        return "-"
    return f"{statistics.median(values):.1f}{unit}"


def avg_str(values):
    if not values:
        return "-"
    return f"{sum(values) / len(values):.1f}"


def summarize(files, events):
    builds = sorted({e.get("build", "unknown") for e in events})
    langs = defaultdict(int)
    sessions = set()
    session_durations = []
    returning_sessions = 0
    tutorials = defaultdict(list)

    level_starts = defaultdict(int)
    level_completes = defaultdict(int)
    level_leaves = defaultdict(int)
    level_resumes = defaultdict(int)
    level_restarts = defaultdict(int)
    level_times = defaultdict(list)
    level_first_moves = defaultdict(list)
    level_hints = defaultdict(list)
    level_undos = defaultdict(list)
    level_contacts = defaultdict(list)
    level_orders = {}

    for e in events:
        ev = e.get("event")
        sess = e.get("session")
        if sess:
            sessions.add(sess)
        if ev == "session_start":
            langs[e.get("lang", "?")] += 1
            if e.get("returning_next_day"):
                returning_sessions += 1
        elif ev == "session_end":
            if isinstance(e.get("duration"), (int, float)):
                session_durations.append(float(e["duration"]))
        elif ev == "tutorial_complete":
            tutorials[e.get("tutorial", "?")].append(float(e.get("seconds", 0.0)))
        else:
            lid = e.get("level")
            if not lid:
                continue
            if e.get("order"):
                level_orders[lid] = int(e["order"])
            if ev == "level_start":
                level_starts[lid] += 1
            elif ev == "level_complete":
                level_completes[lid] += 1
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

    lines = []
    lines.append("=== GECME ALPHA TELEMETRY REPORT ===")
    lines.append(f"Files: {len(files)} | Events: {len(events)} | Sessions: {len(sessions)} | Builds: {', '.join(builds) or '-'}")
    lines.append(f"Languages: {dict(langs)} | Returning next-day sessions: {returning_sessions} | Median session: {median_str(session_durations, 's')}")

    lines.append("\n--- Mechanic Tutorials ---")
    if tutorials:
        for tname in sorted(tutorials):
            vals = tutorials[tname]
            lines.append(f"  {tname:<16} completions={len(vals):<3} median_time={median_str(vals, 's')}")
    else:
        lines.append("  (none recorded)")

    lines.append("\n--- Per-Level Funnel ---")
    lines.append(f"{'Ord':>3} {'Level':<16} {'Start':>5} {'Done':>5} {'Rate%':>6} {'MedT':>6} {'1stM':>6} {'Hint':>5} {'Undo':>5} {'Cont':>5} {'Leav':>4} {'Res':>4} {'Rst':>4}")
    all_levels = sorted(set(level_starts) | set(level_completes) | set(level_leaves), key=lambda k: (level_orders.get(k, 999), k))
    hotspots = []
    for lid in all_levels:
        st = level_starts[lid]
        dn = level_completes[lid]
        rate = (100.0 * dn / st) if st > 0 else 0.0
        ord_num = level_orders.get(lid, 0)
        lines.append(
            f"{ord_num:>3} {lid:<16} {st:>5} {dn:>5} {rate:>5.1f}% "
            f"{median_str(level_times[lid], 's'):>6} {median_str(level_first_moves[lid], 's'):>6} "
            f"{avg_str(level_hints[lid]):>5} {avg_str(level_undos[lid]):>5} {avg_str(level_contacts[lid]):>5} "
            f"{level_leaves[lid]:>4} {level_resumes[lid]:>4} {level_restarts[lid]:>4}"
        )
        friction = level_leaves[lid] * 2 + level_restarts[lid] + sum(level_hints[lid])
        if friction > 0:
            hotspots.append((friction, ord_num, lid, level_leaves[lid], level_restarts[lid], avg_str(level_hints[lid])))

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
