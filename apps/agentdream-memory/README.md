# agentdream sleep-time memory

Offline demo of [agentdream](https://github.com/mvplab-ai/agentdream) (PyPI `agentdream==0.1.3`, MIT): sleep-time memory consolidation that merges duplicate notes, replaces stale values, corrects wrong notes with transcript `file:line` citations, and surfaces insights — without touching the input store until you accept.

This demo uses the **real agentdream package** with the **deterministic** backend (no model, no network at dream time). It is not a reimplementation.

## What it shows

An ops/admin assistant's messy notes about JDE batch hosts, PowerShell wrappers, and the AIS orchestrator:

| Defect in the BEFORE store | Dream operation |
|---|---|
| Two near-duplicate `Get-JdeJobStatus -Job R00PURGE` notes | **merge** |
| Stale `jde-batch-01` vs newer `jde-batch-03` | **replace** |
| Wrong AIS location ("north") contradicted by sessions | **correct** (with citations) |
| "Don't use PowerShell 7…" reversed in a later transcript | **contradiction** (stance reversal) |

The runner prints **BEFORE → dream report → AFTER (staged) → selective accept (merge+correct) → restore/undo**.

## Run it

Requires Python ≥ 3.10 and `python3-venv` (for the local `.venv`). No API keys.

```bash
cd apps/agentdream-memory
./scripts/demo.sh
```

That creates a local `.venv`, installs `agentdream==0.1.3`, copies `sample/` into `.demo-work/`, runs a dry-run dream, writes `artifacts/before-after.html`, accepts only merge+correct, then restores the backup.

Tests:

```bash
cd apps/agentdream-memory
./scripts/demo.sh   # ensures the venv exists
source .venv/bin/activate
pytest -q
```

## Layout

- `sample/memory/` — messy BEFORE store (`MEMORY.md` + `notes/infra.md`)
- `sample/sessions/` — five JSONL transcripts (failure → discovery, stance flips)
- `src/agentdream_memory_demo/` — demo runner + HTML report
- `scripts/demo.sh` — one-command happy path
- `tests/` — merge, replace, citation-backed correct, dry-run immutability until accept

## Limitations

- Deterministic heuristics only — no LLM backend, so paraphrases / soft semantics the rules miss stay untouched.
- Sample data is synthetic and tuned so the deterministic backend fires merge / replace / correct clearly.
- `./scripts/demo.sh` needs network **once** to `pip install` from PyPI; the dream itself is offline.
- Selective accept in the demo keeps replace/insights staged on purpose so you can see a partial apply, then `restore` undoes it.
