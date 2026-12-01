# Plan: JDE batch-job dashboards (AI → Orchestrator → E1 Page)

Inspired by Lucart’s INFOCUS 2026 session
[Turn batch-job data into actionable dashboards](https://questoraclecommunity.org/learn/blogs/if26-turn-batch-job-data-into-actionable-dashboards/).

## 1. Goal

Show how an AI-style planner can design operational dashboards from JD Edwards
EnterpriseOne batch-job (UBE) history, with data served through a mock Orchestrator
(AIS-shaped JSON) and rendered as a static HTML page suitable for an E1 Classic Page
iframe. Happy path: `bun run demo` generates deterministic history, designs a
dashboard spec (mock model by default), and writes `output/dashboard.html`.

## 2. Constraints

- **Bun + TypeScript** (monorepo standard). No Python required.
- Fully offline by default: scripted/mock “AI” planner, no API key.
- Optional real model via `.env` (`OPENAI_API_KEY` or similar) — off by default; documented in `.env.example` only.
- No real JDE / AIS instance; mock Orchestrator returns F986110/F986114-style fields.
- Out of scope: real e1pagehelper.js auth, live AIS token flows, writing back to E1, paid analytics platforms.

## 3. Steps

1. Scaffold `apps/jde-batch-dashboards/` with Bun, commit this `PLAN.md`.
2. Deterministic ~60-day batch-job history generator (job #, UBE/version, user, queue, server, times, status D/E/W, runtime).
3. KPI helpers: failure rate by UBE, long-runners vs baseline, queue backlog, top error jobs, runtime trends.
4. Mock Orchestrator HTTP server returning AIS-shaped orchestration JSON for job history.
5. Dashboard designer: mock planner emits a dashboard spec JSON; optional real model when env is set.
6. Spec → single static HTML renderer (E1 Classic Page / iframe-friendly styling + wiring note).
7. Unit tests for generator, KPIs, and HTML rendering.
8. README + `.env.example` + `tracking/seen-bookmarks.json` entry.
9. Run `bun run demo` + tests end to end; capture screenshot PNG (commit under `artifacts/`) and short video for the PR.

## 4. Success criteria

- `cd apps/jde-batch-dashboards && bun install && bun run demo` produces `output/dashboard.html` with no `.env`.
- `bun run orch` serves `POST /jderest/v2/orchestrator/ORCH_BatchJobHistory` with AIS-shaped JSON.
- `bun test` passes (generator determinism, KPI math, renderer contains expected KPI/chart markup).
- PR titled “JDE batch-job dashboards demo (apps/jde-batch-dashboards)” includes screenshot + video; PNG also under `apps/jde-batch-dashboards/artifacts/`.
