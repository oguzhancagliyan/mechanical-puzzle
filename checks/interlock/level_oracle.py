import json
import sys
from collections import deque, defaultdict
from functools import lru_cache
from pathlib import Path

def analyze(level, limit=100000):
    pieces = level["pieces"]
    n = len(pieces)
    xyz = lambda v: tuple(v[k] for k in "xyz")
    axes = [xyz(p["axis"]) for p in pieces]
    cells = [[xyz(c) for c in p["cells"]] for p in pieces]
    exit_at = 10

    @lru_cache(None)
    def clear(i, j, x, y):
        return not any(
            all(abs(2*(a[k]-b[k])+x*axes[i][k]-y*axes[j][k]) < 2
                for k in range(3))
            for a in cells[i] for b in cells[j]
        )

    def free(s, i, x):
        return all(j == i or s[j] == exit_at or
                   clear(i, j, x, s[j]) for j in range(n))

    def step(s, i, d):
        if s[i] == exit_at:
            return s
        x = max(0, min(exit_at, s[i]+d))
        if x == s[i] or not free(s, i, x):
            return s
        if d > 0 and x >= 2 and all(
                free(s, i, t) for t in range(x, exit_at+1)):
            x = exit_at
        return s[:i] + (x,) + s[i+1:]

    start = (0,) * n
    goal = (exit_at,) * n
    assert all(free(start, i, 0) for i in range(n))

    paths = {start: []}
    reverse = defaultdict(set)
    queue = deque([start])

    while queue:
        s = queue.popleft()
        for i in range(n):
            for d in (-1, 1):
                t = step(s, i, d)
                if t == s:
                    continue
                reverse[t].add(s)
                while t != s:
                    if t not in paths:
                        paths[t] = paths[s] + [(i, d, t[i])]
                        queue.append(t)
                        if len(paths) > limit:
                            raise RuntimeError("State limit exceeded")
                    u = step(t, i, d)
                    if u == t:
                        break
                    t = u

    finish = {goal} if goal in paths else set()
    queue = deque(finish)
    while queue:
        for s in reverse[queue.popleft()] - finish:
            finish.add(s)
            queue.append(s)

    return {
        "pieces": n,
        "solvable": goal in paths,
        "states": len(paths),
        "dead_ends": len(paths)-len(finish),
        "minimum_drags": len(paths[goal]) if goal in paths else None,
        "solution": paths.get(goal)
    }

if __name__ == "__main__":
    print(json.dumps(analyze(json.loads(
        Path(sys.argv[1]).read_text())), indent=2))
