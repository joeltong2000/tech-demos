# Plan: agentdream sleep-time memory demo

Written per `skills/project-planning/SKILL.md`.

## 1. Goal

Show [agentdream](https://github.com/mvplab-ai/agentdream) (PyPI `agentdream`) consolidating a messy ops/admin assistant memory store offline: duplicates merged, a stale JDE batch hostname replaced, an AIS location corrected with transcript `file:line` citations, and a PowerShell stance reversal. The happy path is one command (`scripts/demo.sh`) that prints BEFORE → dream report → AFTER (staged) → selective accept → restore.

## 2. Constraints

- Python ≥ 3.10 with **pip/venv** (subject is a Python-only package; Bun does not apply). Pin `agentdream` from PyPI; use the **deterministic** backend only — no API keys, no network at dream time.
- Fully offline after install. Never commit secrets; no `.env` required.
- Out of scope: LLM backends, MCP server, Claude Code hooks, scheduling, custom adapters.

## 3. Steps

1. Commit this plan; scaffold `apps/agentdream-memory/` with `pyproject.toml`, sample memory + sessions, demo runner, tests, `scripts/demo.sh`, README.
2. Author Joe-flavored sample notes (duplicate `Get-JdeJobStatus` notes, stale `jde-batch-01`→`jde-batch-03`, wrong AIS “north” corrected to “south”, PowerShell 5.1→7 stance flip) and five JSONL transcripts.
3. Implement a Python demo that copies sample → runs `dream(..., backend="deterministic")` → prints BEFORE / report ops with citations / AFTER staged store → `accept(..., only=...)` → `restore(...)`, asserting the input store is untouched until accept.
4. Add pytest coverage for merge, replace, citation-backed correct, and dry-run immutability.
5. Capture validation artifacts: PNG of before/after + short MP4 of the demo run; link from the PR.

## 4. Success criteria

- `cd apps/agentdream-memory && ./scripts/demo.sh` runs end-to-end with no API keys.
- Output shows merge, replace, and correct operations; correct cites `sessions/...jsonl:N`.
- After selective accept, only chosen ops land in the live store; `restore` returns the pre-accept backup.
- `pytest` passes (≥4 focused cases). PR includes screenshot + video artifacts.
