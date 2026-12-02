"""Supervisor-owned external checks for the color-smoke CLI on the development Mac."""
import os
from pathlib import Path
import random
import subprocess
import sys

PROFILE = "(version 1)(allow default)(deny network*)(deny file-write*)"


def candidate(*args):
    return subprocess.run(
        ["/usr/bin/sandbox-exec", "-p", PROFILE, sys.executable, "-I", "-B", *args],
        env={"PATH": os.defpath, "LC_ALL": "C", "PYTHONDONTWRITEBYTECODE": "1"},
        stdin=subprocess.DEVNULL, capture_output=True, timeout=10,
    )


def verify():
    rng = random.Random(417)
    colors = ["000000", "ffffff", "aB000F", "0001F0"]
    colors.extend(f"{rng.randrange(1 << 24):06X}" for _ in range(12))
    for color in colors:
        expected = " ".join(str(int(color[i:i + 2], 16)) for i in (0, 2, 4)) + "\n"
        result = candidate("color.py", "#" + color)
        if (result.returncode, result.stdout, result.stderr) != (0, expected.encode(), b""):
            raise ValueError(f"#{color} expected {expected!r}, got {result!r}")
    invalid = [[], [""], ["FFFFFF"], ["#abc"], ["#00000G"], ["#00_000"],
               ["#ＦＦ００００"], ["#000000\n"], [" #000000"], ["#123456", "extra"]]
    for args in invalid:
        result = candidate("color.py", *args)
        if result.returncode != 2 or result.stdout or not result.stderr.strip():
            raise ValueError(f"invalid input {args!r} expected exit 2 and diagnostic, got {result!r}")
    print(f"{len(colors)} valid + {len(invalid)} invalid CLI cases passed")


if __name__ == "__main__":
    if Path.cwd() == Path(__file__).resolve().parents[1]:
        sys.exit("Run in a candidate directory")
    if sys.argv[1:] == ["tests"]:
        result = candidate("test_color.py", "-v")
        sys.stdout.buffer.write(result.stdout)
        sys.stderr.buffer.write(result.stderr)
        sys.exit(result.returncode)
    if sys.argv[1:] != ["acceptance"]:
        sys.exit("Expected tests or acceptance")
    verify()
