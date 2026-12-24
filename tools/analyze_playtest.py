#!/usr/bin/env python3
"""Playtest Funnel & Balance Analyzer for Moonclasp (moon_telemetry.jsonl).

Usage:
    python3 tools/analyze_playtest.py path/to/moon_telemetry.jsonl
"""
import json
import sys
from collections import defaultdict


def analyze(path: str) -> None:
    sessions = set()
    starts = defaultdict(int)
    completes = defaultdict(int)
    out_of_moves = defaultdict(int)
    hints = defaultdict(int)
    undos = defaultdict(int)
    ads_completed = defaultdict(int)
    moves_sum = defaultdict(int)
    opt_sum = defaultdict(int)
    dur_sum = defaultdict(float)
    gold_seals = defaultdict(int)
    level_names = {}

    total_events = 0
    with open(path, "r", encoding="utf-8") as f:
        for raw in f:
            raw = raw.strip()
            if not raw:
                continue
            try:
                ev = json.loads(raw)
            except json.JSONDecodeError:
                continue
            total_events += 1
            if ev.get("sid"):
                sessions.add(ev["sid"])
            name = ev.get("ev", "")
            lvl = int(ev.get("level_num", 0) or 0)
            lid = ev.get("level_id", "")
            if lvl > 0 and lid:
                level_names[lvl] = lid

            if name == "level_start" and lvl > 0:
                starts[lvl] += 1
            elif name == "level_complete" and lvl > 0:
                completes[lvl] += 1
                moves_sum[lvl] += int(ev.get("moves", 0) or 0)
                opt_sum[lvl] += int(ev.get("opt_moves", 0) or 0)
                dur_sum[lvl] += float(ev.get("duration_s", 0) or 0)
                if ev.get("gold_seal"):
                    gold_seals[lvl] += 1
            elif name == "out_of_moves" and lvl > 0:
                out_of_moves[lvl] += 1
            elif name == "hint_used" and lvl > 0:
                hints[lvl] += 1
            elif name == "undo_used" and lvl > 0:
                undos[lvl] += 1
            elif name == "ad_completed":
                ads_completed[str(ev.get("detail", "unknown"))] += 1

    print(f"=== Moonclasp Playtest Funnel Report ({path}) ===")
    print(f"Sessions: {len(sessions)} | Total events: {total_events}")
    if ads_completed:
        print("Rewarded Ads Completed:", dict(ads_completed))
    print()
    print(f"{'Lvl':<4} {'Slug':<12} {'Start':>5} {'Win':>5} {'Win%':>6} {'AvgMv/Opt':>10} {'AvgSec':>7} {'OOM':>4} {'Hint':>5} {'Gold%':>6}  Flags")
    print("-" * 88)

    all_lvls = sorted(set(starts.keys()) | set(completes.keys()))
    for lvl in all_lvls:
        s = starts[lvl]
        w = completes[lvl]
        win_pct = (100.0 * w / s) if s > 0 else 0.0
        avg_mv = (moves_sum[lvl] / w) if w > 0 else 0.0
        avg_opt = (opt_sum[lvl] / w) if w > 0 else 0.0
        avg_sec = (dur_sum[lvl] / w) if w > 0 else 0.0
        gold_pct = (100.0 * gold_seals[lvl] / w) if w > 0 else 0.0
        flags = []
        if s >= 3 and win_pct < 70.0:
            flags.append("HIGH_DROP_OFF")
        if s >= 3 and out_of_moves[lvl] / max(1, s) > 0.45:
            flags.append("TIGHT_BUDGET")
        if s >= 3 and hints[lvl] / max(1, s) > 1.8:
            flags.append("CONFUSING")
        print(
            f"L{lvl:02d}  {level_names.get(lvl, ''):<12} {s:>5} {w:>5} {win_pct:>5.1f}% "
            f"{avg_mv:>4.1f}/{avg_opt:<4.1f} {avg_sec:>6.1f}s {out_of_moves[lvl]:>4} {hints[lvl]:>5} "
            f"{gold_pct:>5.1f}%  {', '.join(flags)}"
        )


if __name__ == "__main__":
    if len(sys.argv) < 2:
        print("Usage: python3 tools/analyze_playtest.py <path/to/moon_telemetry.jsonl>")
        sys.exit(1)
    analyze(sys.argv[1])
