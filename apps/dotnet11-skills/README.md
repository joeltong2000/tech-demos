# .NET 11 agent skills demo

Offline demo inspired by [Anton Martyniuk's .NET 11 skills for coding agents](https://x.com/AntonMartyniuk/status/2124845478911094983): run the **same prompt** twice — once with no skills, once after skill discovery loads matching `SKILL.md` files — and print a side-by-side comparison.

Happy path shows an EF Core full-outer-join prompt. Without skills, the scripted model invents a `GroupJoin` + `Concat` workaround. With the discovered `efcore-11` skill, it emits `Queryable.FullJoin`, and the demo compile-checks that EF Core 11 translates it to SQL `FULL JOIN` on SQLite.

## What it shows

1. **Skill discovery** — prompt tokens are scored against each skill's YAML `name` + `description` (not the full body), similar to how agent hosts pick skills.
2. **Scripted model** — deterministic answers keyed off which skills loaded (no API keys).
3. **Modern API checklist** — which run used `FullJoin` vs the workaround.
4. **EF Core 11 compile-check** — in-process SQLite query using the skilled `FullJoin` shape; prints the generated SQL.

## Run

Requires the **.NET 11 SDK** (`dotnet --list-sdks` should show `11.0.x`).

```bash
cd apps/dotnet11-skills
./scripts/demo.sh
```

Or separately:

```bash
dotnet test
dotnet run --project src/DotNet11Skills.Demo
```

## Skills included

Under `skills/` (written for this demo; not a copy of Anton's pack):

| Folder | Covers (verified against public Microsoft docs) |
|--------|--------------------------------------------------|
| `c-sharp-15` | Union types, closed hierarchies, `with(...)` collection args, extension indexers, labeled break/continue |
| `aspnetcore-11` | `AsyncValidationAttribute` / `IAsyncValidatableObject`, OpenAPI 3.2 default, native OTEL HTTP tracing, Zstandard compression, union JSON bodies |
| `efcore-11` | `FullJoin`, `MaxBy`/`MinBy`, complex types on TPT/TPC, vector/full-text helpers, temporal period CLR properties |

## Optional real model

Offline scripted mode is the default. To try an OpenAI-compatible API instead:

```bash
export DOTNET11_SKILLS_REAL_MODEL=1
export OPENAI_API_KEY=sk-...
# optional: OPENAI_BASE_URL, OPENAI_MODEL
dotnet run --project src/DotNet11Skills.Demo
```

See `.env.example`. Never commit real keys.

## Layout

```
apps/dotnet11-skills/
  skills/*/SKILL.md
  src/DotNet11Skills/          # discovery, scripted model, compile-check
  src/DotNet11Skills.Demo/     # console comparison printer
  tests/DotNet11Skills.Tests/
  scripts/demo.sh
  artifacts/                   # screenshot + video for the PR
```

## Limitations

- The "model" is a **deterministic simulator** unless you opt into a real API. It demonstrates skill injection effects, not LLM quality.
- Skill matching is keyword/score based, not embedding-based.
- Scripted samples for ASP.NET / C# 15 are illustrative of the skill effect; only the EF `FullJoin` path is compile-checked in-process.
- Vector search APIs in the `efcore-11` skill follow Microsoft docs and may still be marked experimental on SQL Server — treat that section as evolving.

## Feature verification notes

Verified from Microsoft Learn / .NET blogs for this demo:

- `Queryable.FullJoin` + EF Core 11 → SQL `FULL JOIN`
- C# 15 unions, closed hierarchies, collection `with(...)`, extension indexers, labeled break/continue
- ASP.NET Core 11 async DataAnnotations, OpenAPI 3.2 default, native AspNetCore OTEL attributes, Zstandard compression

No unverified feature names are presented as facts in the skill bodies. Experimental vector APIs are labeled as such in `skills/efcore-11/SKILL.md`.

## Artifacts

- Screenshot: [`artifacts/comparison.png`](artifacts/comparison.png)
- Video: [`artifacts/demo.mp4`](artifacts/demo.mp4)
