"""Run deterministic Random / Greedy / Solver player simulation on any Level.json directory."""
import json
from pathlib import Path
import subprocess
import sys
import tempfile

ROOT = Path(__file__).resolve().parents[2]


def run_sim(level_dirs, trials=100, budget_mult=3, out_json=None):
    levels = []
    for d in level_dirs:
        p = Path(d)
        if p.is_file():
            levels.append(json.loads(p.read_text(encoding="utf-8")))
        else:
            for lp in sorted(p.glob("*/Level.json")):
                levels.append(json.loads(lp.read_text(encoding="utf-8")))
    levels.sort(key=lambda x: x["order"])

    with tempfile.TemporaryDirectory() as tmp:
        tmp_p = Path(tmp)
        manifest = tmp_p / "levels.txt"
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

        exe = str(tmp_p / "PlayerSim.exe")
        subprocess.run([
            "mcs", "-langversion:latest", "-optimize+", "-out:" + exe,
            str(ROOT / "Game/Assets/Scripts/Motion.cs"),
            str(ROOT / "Game/Assets/Scripts/HintCoordinates.cs"),
            str(ROOT / "Game/Assets/Scripts/HintSolver.cs"),
            str(ROOT / "ConceptExperiment/tools/PlayerSim.cs"),
        ], check=True)
        res = subprocess.run(["mono", exe, str(manifest), str(trials), str(budget_mult)], check=True, capture_output=True, text=True)
        data = json.loads(res.stdout)

    if out_json:
        Path(out_json).parent.mkdir(parents=True, exist_ok=True)
        Path(out_json).write_text(json.dumps(data, indent=2), encoding="utf-8")

    print(f"{'Ord':>3} {'ID':<15} {'Bdg':>3} | {'Solv':>4} {'Prp':>3} {'Pst':>3} | {'Rnd%':>5} {'RndM':>5} {'R/S':>5} | {'Grd%':>5} {'GrdM':>5} {'G/S':>5} {'GDir':>5}")
    print("-" * 92)
    for r in data:
        rm = f"{r['random_avg_moves']:5.1f}" if r["random_avg_moves"] > 0 else "    -"
        gm = f"{r['greedy_avg_moves']:5.1f}" if r["greedy_avg_moves"] > 0 else "    -"
        print(
            f"{r['order']:3d} {r['id']:<15} {r['budget']:3d} | "
            f"{r['solver_moves']:4d} {r['solver_prep']:3d} {r['solver_post_prep']:3d} | "
            f"{r['random_win_rate']*100:4.0f}% {rm} {r['random_vs_solver_cost']:5.1f}x | "
            f"{r['greedy_win_rate']*100:4.0f}% {gm} {r['greedy_vs_solver_cost']:5.1f}x {r['greedy_direct_exit_ratio']*100:4.0f}%"
        )
    return data


if __name__ == "__main__":
    args = sys.argv[1:]
    out = None
    dirs = []
    i = 0
    while i < len(args):
        if args[i] == "--json" and i + 1 < len(args):
            out = args[i + 1]
            i += 2
        else:
            dirs.append(args[i])
            i += 1
    if not dirs:
        dirs = [str(ROOT / "Game/Assets/Resources/Demo")]
    run_sim(dirs, trials=100, budget_mult=3, out_json=out)
