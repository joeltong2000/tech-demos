# JDE batch-job dashboards (INFOCUS 2026 recreation)

Offline, free recreation of Lucart’s INFOCUS 2026 idea —
[Turn batch-job data into actionable dashboards](https://questoraclecommunity.org/learn/blogs/if26-turn-batch-job-data-into-actionable-dashboards/):
an AI-style planner designs operational dashboards from JD Edwards EnterpriseOne
batch-job (UBE) history, data is served through an Orchestrator-shaped AIS API,
and the result is a single HTML page suitable for an E1 Classic Page iframe.

No secrets, no paid services, no real JDE instance required.

## Mapping to the session

| Lucart / INFOCUS piece | This demo |
| --- | --- |
| Six months of batch extracts → Claude designs dashboards | Deterministic ~60-day F986110/F986114-style history → scripted mock planner (optional real model via `.env`) |
| JD Edwards Orchestrator + Connector/SQL | Mock AIS HTTP server: `POST /jderest/v2/orchestrator/ORCH_BatchJobHistory` |
| HTML loaded as Classic Page UDO + `e1pagehelper.js` | Static `output/dashboard.html` (iframe-friendly) + wiring note in-page and below |
| Insights: failures, long-runners, queues, server skew, schedules | Same KPI families computed in `src/kpis/` and selected by the planner |

## Run (happy path)

Requires [Bun](https://bun.sh).

```bash
cd apps/jde-batch-dashboards
bun install
bun run demo
```

This generates history, writes an AIS-shaped JSON snapshot, designs a dashboard
spec with the **mock planner**, and renders `output/dashboard.html`. Open that
file in a browser.

### Step by step

```bash
bun run generate          # output/job-history.json
bun run orch              # mock Orchestrator on :9410
# other terminal:
ORCH_URL=http://localhost:9410 bun run demo
# or:
bun run design && bun run render
```

### Tests

```bash
bun test
```

### Optional real model

Copy `.env.example` → `.env`, set a key, and run with
`DASHBOARD_USE_REAL_MODEL=1`. Without a key the mock planner is always used.
Never commit `.env`.

## How a real E1 setup differs

1. **Data** — Orchestrator Studio publishes an orchestration that queries live
   `F986110` / `F986114` (or a business view) via Connector + Groovy/SQL, not a
   seeded generator.
2. **Auth** — The Classic Page uses `e1pagehelper.js` to reuse the signed-in E1
   session; no API keys in the page. This demo’s mock server has no auth.
3. **AI boundary** — Lucart used Claude **offline** to design HTML, then imported
   the page into JDE so production never called an external model. Same pattern
   here: design once → static HTML; optional live model is only for demo insight
   refinement.
4. **Hosting** — Deploy the HTML as a Classic Page UDO inside EnterpriseOne; point
   its `fetch` at the published orchestration name on your AIS server
   (`/jderest/v2/orchestrator/<name>`).

## Layout

- `src/data/` — deterministic batch history generator
- `src/kpis/` — failure rate, long-runners, queue backlog, trends, server load
- `src/orchestrator/` — mock AIS Orchestrator HTTP server
- `src/designer/` — mock (default) + optional OpenAI-compatible planner
- `src/renderer/` — dashboard spec → single HTML document
- `src/cli.ts` — `generate` / `design` / `render` / `demo`
- `artifacts/` — committed screenshot for the PR
- `output/` — gitignored generated JSON/HTML
