"""Dispatch one trusted task to local OpenCode and independently check its files."""
import argparse
import fcntl
import json
import os
from pathlib import Path
import re
import subprocess
import sys
import tempfile
import uuid

from worker_protocol import decode_files, select_model, worker_text, LOCAL_ENDPOINTS

ROOT = Path(__file__).resolve().parents[1]
MAX_REPAIRS = 5


def git(*args):
    return subprocess.check_output(["git", *args], cwd=ROOT, text=True).strip()


def lock_repo():
    lock = (Path(git("rev-parse", "--path-format=absolute", "--git-common-dir"))
            / "puzzle-agent.lock").open("a")
    try:
        fcntl.flock(lock, fcntl.LOCK_EX | fcntl.LOCK_NB)
    except BlockingIOError:
        lock.close()
        raise ValueError("Another agent run holds the repository lock") from None
    return lock


def file_list(task, field):
    paths = task[field]
    if not isinstance(paths, list):
        raise ValueError(f"Expected a list for {field}")
    for p in paths:
        if (not isinstance(p, str) or not p.strip() or "\x00" in p or "\\" in p
                or any(part in ("", ".", "..") for part in p.split("/"))):
            raise ValueError(f"Unsafe {field} path: {p!r}")
    if len(set(paths)) != len(paths):
        raise ValueError(f"Duplicate {field} paths")
    return paths


def load_task(path):
    task = json.loads(path.read_text())
    if not re.fullmatch(r"[\w-]+", task["id"]) or not task["instructions"].strip():
        raise ValueError("Invalid task id or instructions")
    if not file_list(task, "outputs"):
        raise ValueError("Missing outputs")
    for label in ("tests", "verify"):
        argv = task[label]
        if not isinstance(argv, list) or not argv or not all(isinstance(a, str) and a for a in argv):
            raise ValueError(f"Expected command arguments for {label}")
    context = {}
    for rel in file_list(task, "context"):
        source = (ROOT / rel).resolve()
        if not source.is_relative_to(ROOT):
            raise ValueError(f"Context outside repository: {rel}")
        context[rel] = source.read_text()
    return task, context


def dispatch(model, definition, title, prompt, attempt_dir):
    provider_name, model_id = model.split("/", 1)
    provider = {
        "npm": "@ai-sdk/openai-compatible",
        "options": {"baseURL": LOCAL_ENDPOINTS[provider_name]},
        "models": {model_id: definition}
    }
    config = {"provider": {provider_name: provider}, "enabled_providers": [provider_name],
              "permission": {"*": "deny"}, "share": "disabled", "autoupdate": False,
              "agent": {"writer": {"mode": "primary", "description": "Generate task files",
                                   "prompt": "You have no tools. Return the requested JSON object only."}}}
    with tempfile.TemporaryDirectory(prefix="puzzle-worker-") as tmp:
        cfg = Path(tmp) / "opencode.json"
        cfg.write_text(json.dumps(config))
        env = {k: v for k, v in os.environ.items() if not k.startswith("OPENCODE_")}
        env.update(PWD=tmp, OPENCODE_CONFIG=str(cfg), XDG_CONFIG_HOME=str(Path(tmp) / "config"),
                   OPENCODE_DISABLE_MODELS_FETCH="1", OPENCODE_DISABLE_AUTOUPDATE="1")
        cmd = ["opencode", "--pure", "run", "--dir", tmp, "--title", title, "--agent", "writer",
               "--model", model, "--format", "json", prompt]
        stdout, stderr = attempt_dir / "worker.jsonl", attempt_dir / "worker.stderr"
        with stdout.open("w") as out, stderr.open("w") as err:
            proc = subprocess.run(cmd, cwd=tmp, env=env, stdout=out, stderr=err, timeout=600)
        raw = worker_text(stdout.read_text())
        if proc.returncode:
            raise RuntimeError(f"OpenCode exited {proc.returncode}: {stderr.read_text()[-2000:]}")
        return raw


def run_check(argv, candidate):
    cmd = [a.replace("{root}", str(ROOT)).replace("{python}", sys.executable) for a in argv]
    try:
        proc = subprocess.run(cmd, cwd=candidate, capture_output=True, text=True,
                              errors="replace", timeout=60)
        return dict(argv=cmd, returncode=proc.returncode, stdout=proc.stdout, stderr=proc.stderr)
    except subprocess.TimeoutExpired:
        return dict(argv=cmd, returncode=124, stdout="", stderr="Check exceeded 60 seconds")


def supervise(task, context, model, definition):
    run = ROOT / ".agent-runs" / str(uuid.uuid4())
    run.mkdir(parents=True)
    report_path = run / "report.json"
    report = dict(task=task, git_head=git("rev-parse", "HEAD"), model=model,
                  status="running", attempts=[])
    def record():
        tmp = report_path.with_suffix(".tmp")
        tmp.write_text(json.dumps(report, indent=2, ensure_ascii=False) + "\n")
        tmp.replace(report_path)

    base = (task["instructions"] + "\nReturn exactly one JSON object mapping these paths to "
            "complete UTF-8 file contents. No prose or tools.\n" + json.dumps(task["outputs"]))
    if context:
        base += "\nContext files:\n" + json.dumps(context, ensure_ascii=False)
    feedback = ""
    record()
    try:
        for number in range(1, MAX_REPAIRS + 2):
            attempt = run / f"attempt-{number}"
            candidate = attempt / "candidate"
            candidate.mkdir(parents=True)
            entry = dict(number=number, candidate=str(candidate), checks=[])
            report["attempts"].append(entry)
            record()
            raw = dispatch(model, definition, task["id"], base + feedback, attempt)
            try:
                files = decode_files(raw, task["outputs"])
                for name, contents in files.items():
                    dest = candidate / name
                    dest.parent.mkdir(parents=True, exist_ok=True)
                    dest.write_text(contents, encoding="utf-8")
                for label in ("tests", "verify"):
                    result = run_check(task[label], candidate)
                    entry["checks"].append(dict(label=label, **result))
                    if result["returncode"]:
                        raise ValueError(f"{label} exited {result['returncode']}\n"
                                         f"{result['stdout'][-2000:]}\n{result['stderr'][-2000:]}")
            except ValueError as exc:
                entry["reason"] = str(exc)
                feedback = f"\nPrevious answer:\n{raw}\nRepair this failure:\n{exc}"
                record()
                continue
            report.update(status="verified", accepted=str(candidate))
            return 0
        report.update(status="failed", reason=entry["reason"])
    except (RuntimeError, OSError, subprocess.SubprocessError) as exc:
        report.update(status="failed", reason=str(exc))
    finally:
        record()
        print(report_path, flush=True)
    return 1


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("task", type=Path)
    parser.add_argument("--model", default=os.environ.get("PUZZLE_MODEL"))
    args = parser.parse_args()
    try:
        with lock_repo():
            task, context = load_task(args.task)
            provider_name = args.model.split("/", 1)[0] if args.model is not None else "ollama"
            if provider_name not in LOCAL_ENDPOINTS:
                raise ValueError("Unsupported provider")
            provider = json.loads((ROOT / "opencode.json").read_text())["provider"][provider_name]
            model, definition = select_model(provider, args.model, provider_name)
            return supervise(task, context, model, definition)
    except (ValueError, KeyError, TypeError, OSError, subprocess.SubprocessError) as exc:
        print(exc, file=sys.stderr)
        return 1


if __name__ == "__main__":
    sys.exit(main())
