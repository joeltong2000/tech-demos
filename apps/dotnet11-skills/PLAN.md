# Plan: .NET 11 agent skills comparison demo

Written per `skills/project-planning/SKILL.md`. Inspired by [Anton Martyniuk's .NET 11 skills for coding agents](https://x.com/AntonMartyniuk/status/2124845478911094983).

## 1. Goal

Show that the same coding prompt produces different (and more modern) C# / EF Core output when agent skills are loaded. A reviewer runs one script and sees a side-by-side comparison: without skills the mock agent invents a left-join + union workaround; with the `efcore-11` skill discovered from the prompt it emits `FullJoin`. Happy path: `./scripts/demo.sh`.

## 2. Constraints

- Runtime: **.NET 11 SDK** (installed via `dotnet-install.sh` if missing). Not a JS/Bun app — the subject is .NET agent skills.
- Fully offline by default: deterministic scripted/mock model keyed off skill discovery. Optional real model only behind an env var (`DOTNET11_SKILLS_REAL_MODEL=1`), off by default; no secrets committed.
- Out of scope: hosting a real LLM, shipping Anton's skill pack verbatim, a web UI, multi-turn agent loops.

## 3. Steps

1. Commit this `PLAN.md` under `apps/dotnet11-skills/`.
2. Add `skills/{c-sharp-15,aspnetcore-11,efcore-11}/SKILL.md` with YAML frontmatter (`name`, `description`) written in our own words from public Microsoft docs.
3. Scaffold a .NET solution: console demo + xUnit tests; implement skill discovery (prompt ↔ description keyword match), scripted model, comparison printer, optional EF compile-check of the skilled snippet.
4. Add `scripts/demo.sh`, README, `.env.example`, and track the pick in `tracking/seen-bookmarks.json`.
5. Run demo + tests; capture screenshot (PNG) and short video (MP4) of the comparison.
6. Open a PR with artifacts referenced in the body.

## 4. Success criteria

- `cd apps/dotnet11-skills && ./scripts/demo.sh` prints the prompt, skills loaded (none vs matched), both code samples, and a modern-API checklist — with no API keys.
- Without skills: workaround join code; with skills: `FullJoin` (and related checklist items).
- `dotnet test` passes for discovery matching and with/without output differences.
- PR includes PNG + MP4 validation artifacts.
