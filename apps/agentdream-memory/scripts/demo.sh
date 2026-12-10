#!/usr/bin/env bash
# One-command offline demo of agentdream sleep-time memory consolidation.
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$ROOT"

PYTHON="${PYTHON:-python3}"
if ! command -v "$PYTHON" >/dev/null 2>&1; then
  echo "error: python3 not found (need Python >= 3.10)" >&2
  exit 1
fi

VENV="$ROOT/.venv"
if [[ ! -d "$VENV" ]]; then
  if ! "$PYTHON" -m venv "$VENV"; then
    echo "error: could not create a venv. On Debian/Ubuntu: sudo apt install python3-venv" >&2
    exit 1
  fi
fi
# shellcheck disable=SC1091
source "$VENV/bin/activate"

python -m pip install --upgrade pip >/dev/null
python -m pip install -e ".[dev]" >/dev/null

echo "== agentdream-memory demo (deterministic, offline) =="
python -m agentdream_memory_demo.demo --keep-work "$@"
