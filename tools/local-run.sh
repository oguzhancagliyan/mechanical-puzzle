#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."

MODEL="${PUZZLE_MODEL_FILE:-$HOME/.ollama/models/blobs/sha256-78fcedcf93c5d1bfe83e225513b71392bb52259be0eaa5f8899c856a2e5834ae}"
SERVER="${LLAMA_SERVER:-$HOME/Tools/llama-b12728/llama-b12728/llama-server}"
PID=""

cleanup() {
    if [ -n "$PID" ]; then
        kill "$PID" 2>/dev/null || true
        wait "$PID" 2>/dev/null || true
    fi
}

trap cleanup EXIT
trap 'exit 130' INT
trap 'exit 143' TERM

health() {
    curl --noproxy '*' -fsS --max-time 2 \
        http://127.0.0.1:8080/health >/dev/null 2>&1
}

APPLY=0
BUILD=0

while [ "$#" -gt 0 ]; do
    case "$1" in
        --apply) APPLY=1; shift ;;
        --build) BUILD=1; shift ;;
        *) break ;;
    esac
done

if [ "$#" -eq 0 ]; then
    echo "Usage: tools/local-run.sh tasks/task.json ..."
    exit 1
fi

if ! health; then
    "$SERVER" \
        -m "$MODEL" \
        --ctx-size 16384 \
        --n-gpu-layers 99 \
        --parallel 1 \
        --batch-size 256 \
        --ubatch-size 64 \
        --host 127.0.0.1 \
        --port 8080 \
        --jinja \
        --reasoning-budget 512 \
        >/tmp/inkling.log 2>&1 &

    PID=$!
    echo "Inkling starting..."

    for i in {1..120}; do
        health && break
        kill -0 "$PID" 2>/dev/null || exit 1
        sleep 1
    done
fi

health || exit 1

for task in "$@"; do
    echo "Running: $task"
    if [ "$APPLY" -eq 1 ]; then
        python3 tools/agent.py "$task" --model "llamacpp/$MODEL" --apply
    else
        python3 tools/agent.py "$task" --model "llamacpp/$MODEL"
    fi
done

echo "ALL TASKS VERIFIED"

if [ "$BUILD" -eq 1 ]; then
    cleanup
    PID=""
    echo "Building Unity game..."
    /Applications/Unity/Hub/Editor/6000.3.22f1/Unity.app/Contents/MacOS/Unity \
        -batchmode -quit \
        -projectPath "$PWD/Game" \
        -executeMethod PrototypeBuild.Mac \
        -logFile /tmp/gecme-build.log
    echo "BUILD SUCCESS"
fi
