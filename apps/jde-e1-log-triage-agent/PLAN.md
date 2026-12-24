# Plan: JDE E1 Log Triage Agent

Written per `skills/project-planning/SKILL.md`.

## 1. Goal

Show a **multi-step AI agent that reads JD Edwards EnterpriseOne 9.2.9 logs** (Enterprise Server `jde_*.log` / `jdedebug_*.log` plus JAS / WebLogic HTML Server logs) and produces a correlated incident report. The happy path: a reviewer runs one command against the bundled synthetic log pack for `E1ENT01.demo.local` / `E1JAS01.demo.local` and gets a terminal triage report plus a self-contained HTML report that cites evidence by file and line.

## 2. Constraints

- **C# / .NET 9** (Joe's preference for Windows / JDE E1 admin tools). Not a JS/TS app, so Bun does not apply. Zero paid dependencies; BCL + xUnit only.
- **Offline by default.** No API keys required. Optional live LLM tool-calling when `OPENAI_API_KEY` (or `OPENAI_BASE_URL` for a local OpenAI-compatible endpoint) is set; missing keys or a failed LLM call fall back to the deterministic runbook agent.
- **Synthetic data only.** Hosts `E1ENT01.demo.local`, `E1JAS01.demo.local`; env `PD920_DEMO`; users `JSMITH`, `MJONES`, `AKHAN`. No real company names, hostnames, emails, or secrets.
- Out of scope: connecting to a live JDE / WebLogic instance, Server Manager APIs, log shipping, authentication, and a long-running web server.

## 3. Steps

1. Commit this `PLAN.md`.
2. Add a realistic synthetic log bundle under `sample-logs/` with at least three correlated multi-file incident chains (F4211 deadlock / CallObject timeout, CallObject kernel crash / zombie, UBE + JDBj pool exhaustion).
3. Implement discovery, parsers for each log family, structured event extraction (timestamps, PID/TID, user, BSFN, error codes, stack traces).
4. Implement cross-file correlation (time window, PID, user/session, BSFN/table/error signature) into incident timelines.
5. Implement the offline JDE 9.2.9 + WebLogic CNC runbook agent and the optional OpenAI-compatible tool-calling agent.
6. Write terminal, JSON, and HTML reports (all text selectable).
7. Add unit/integration tests for parsing, correlation, offline triage, and CLI end-to-end.
8. Run `dotnet test` and the happy-path command; capture a screenshot and a short video of the real run for the PR.

## 4. Success criteria

- `cd apps/jde-e1-log-triage-agent && dotnet run --project src/JdeE1LogTriage -- --logs sample-logs --out out` completes with no `.env` and prints at least three correlated incidents with root cause, evidence `file:line` citations, and CNC remediation.
- `out/triage-report.html` opens as a self-contained page; `out/triage-report.json` is machine-readable.
- `dotnet test` passes (parsers for every log format, correlation, offline triage, CLI).
- PR includes at least one screenshot and one short video of the running demo.
