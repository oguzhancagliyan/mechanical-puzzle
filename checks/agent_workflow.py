"""Independent black-box regression checks; uses an isolated disposable Git repository."""
import time
import json
import os
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile

source = Path(__file__).resolve().parents[1]
with tempfile.TemporaryDirectory() as directory:
    root = Path(directory).resolve()
    shutil.copytree(source / "tools", root / "tools")
    shutil.copyfile(source / "opencode.json", root / "opencode.json")
    subprocess.run(["git", "init", "-q", str(root)], check=True)
    subprocess.run(["git", "-C", str(root), "-c", "user.name=QA", "-c", "user.email=qa@local",
                    "commit", "--allow-empty", "-qm", "fixture"], check=True)
    binary = root / "bin"
    binary.mkdir()
    worker = binary / "opencode"
    worker.write_text("""#!/usr/bin/env python3
import sys,json
from pathlib import Path
home=Path(__file__).resolve().parents[1]
counter=home/'count'
n=1+(int(counter.read_text()) if counter.exists() else 0)
counter.write_text(str(n))
mode=(home/'mode').read_text()
if mode=='hold':
    import time
    for _ in range(100):
        if (home/'release').exists(): break
        time.sleep(0.1)
    sys.exit(1)
if mode=='infra':
    print(json.dumps({'type':'error','error':{'name':'ProviderError','data':{'message':'offline'}}}))
    sys.exit(0)
if mode=='invalid-json':
    print(json.dumps({'type':'text','part':{'text':'invalid JSON'}})); sys.exit(0)
if mode=='escape':
    value={'../escape':'oops'}
else:
    value={'marker':'pass' if mode=='repair' and n==2 and 'EXPECTED_PASS' in ' '.join(sys.argv) else 'bad'}
print(json.dumps({'type':'text','part':{'text':json.dumps(value)}}))
""")
    worker.chmod(0o755)
    task = dict(id="audit", instructions="write marker", context=[], outputs=["marker"],
                tests=["{python}", "-c", "print('local tests')"],
                verify=["{python}", "-c", "from pathlib import Path; import sys; "
                        "sys.exit(0 if Path('marker').read_text()=='pass' else 'EXPECTED_PASS')"])
    spec = root / "task.json"
    spec.write_text(json.dumps(task))
    env = {**os.environ, "PATH": str(binary) + os.pathsep + os.environ["PATH"]}
    cmd = [sys.executable, str(root / "tools/agent.py"), str(spec)]
    def run(mode, expected_count, success):
        (root / "mode").write_text(mode)
        (root / "count").unlink(missing_ok=True)
        p = subprocess.run(cmd, cwd=root, env=env, text=True, capture_output=True, timeout=30)
        count = root / "count"
        actual = int(count.read_text()) if count.exists() else 0
        assert (p.returncode == 0, actual) == (success, expected_count), (mode, p, actual)
        print(mode, "OK", actual, "dispatch(es)")
    run("repair", 2, True)
    run("exhaust", 6, False)
    run("escape", 6, False)
    assert not list((root / ".agent-runs").rglob("escape"))
    run("invalid-json", 6, False)
    run("infra", 1, False)
    reports = [json.loads(p.read_text()) for p in (root / ".agent-runs").rglob("report.json")]
    assert len(reports) == 5, "Every dispatch, including infrastructure failure, needs a report"
    verified, = [r for r in reports if r["status"] == "verified"]
    assert Path(verified["accepted"]).resolve().is_relative_to(root / ".agent-runs")
    assert (Path(verified["accepted"]) / "marker").read_text() == "pass"
    assert len(verified["attempts"]) == 2
    assert all(r["status"] in {"failed", "verified"} for r in reports)
    assert not (root / "marker").exists()
    linked = root / "linked"
    subprocess.run(["git", "-C", str(root), "add", "tools", "opencode.json", "task.json"], check=True)
    subprocess.run(["git", "-C", str(root), "-c", "user.name=QA", "-c", "user.email=qa@local",
                    "commit", "-qm", "runner"], check=True)
    subprocess.run(["git", "-C", str(root), "worktree", "add", "--quiet", "--detach", str(linked)], check=True)
    (linked / "task.json").write_text(json.dumps({**task, "id": "different-task"}))
    (root / "mode").write_text("hold")
    (root / "count").unlink(missing_ok=True)
    owner = subprocess.Popen(cmd, cwd=root, env=env, stdout=subprocess.PIPE, stderr=subprocess.PIPE)
    try:
        for _ in range(100):
            if (root / "count").exists(): break
            time.sleep(.05)
        assert (root / "count").exists()
        second = subprocess.run([sys.executable, "tools/agent.py", "task.json"], cwd=linked, env=env,
                                capture_output=True, timeout=3)
        assert second.returncode != 0 and (root / "count").read_text() == "1", second
        print("linked worktree: second dispatch blocked")
    finally:
        (root / "release").touch()
        owner.communicate(timeout=5)
    task["outputs"] = ["../escape"]
    spec.write_text(json.dumps(task))
    run("unsafe-manifest", 0, False)
    spec.write_text(json.dumps(task | {"outputs": ["marker"]}))
    env["PUZZLE_MODEL"] = "openai/forbidden"
    run("external-provider", 0, False)
    env["PUZZLE_MODEL"] = "ollama/undeclared"
    run("undeclared-model", 0, False)
    env.pop("PUZZLE_MODEL")
    cfg = json.loads((root / "opencode.json").read_text())
    cfg["provider"]["ollama"]["options"]["baseURL"] = "https://example.invalid/v1"
    (root / "opencode.json").write_text(json.dumps(cfg))
    run("external-url", 0, False)
