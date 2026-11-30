## 1. Goal

Show how a .NET class library NuGet package can ship agent `SKILL.md` files under the conventional `skills/<name>/` path described in [Delivering Skills in NuGet packages](https://devblogs.microsoft.com/dotnet/delivering-skills-in-nuget-packages/), then how a consumer restores the package from a local feed and a small discovery tool lists skill name/version/description. Happy path: `./scripts/demo.sh` packs → restores → discovers → bumps 1.0.0→1.1.0 → rediscovers.

## 2. Constraints

- Runtime: .NET 9 SDK (`dotnet`); not a JS/TS app, so Bun does not apply.
- No nuget.org publish, no API keys, fully offline local folder feed for the demo package.
- Out of scope: installing `dotnet-inspect` / `dotnet-package-skills`, agent runtime integration, paid services.

## 3. Steps

- [x] Write this plan and open a feature branch.
- [x] Scaffold `TechDemos.JdeHelpers` class library + `skills/techdemos-jdehelpers/SKILL.md` packed via `PackagePath`.
- [x] Add `scripts/pack.sh` → local `feed/` folder; `nuget.config` for the consumer.
- [x] Add consumer sample + `DiscoverSkills` tool that scans restored packages for `skills/*/SKILL.md`.
- [x] Add xUnit tests for helpers and skill-discovery parsing.
- [x] Script a 1.0.0 → 1.1.0 version bump that updates the skill (`scripts/demo.sh`).
- [x] Write README with blog mapping + exact run commands.
- [x] Run pack/restore/consumer/tests; capture PNG screenshot + MP4 walkthrough.
- [x] Track bookmark; commit; push; open PR.

## 4. Success criteria

- `./scripts/demo.sh` packs both versions, runs discovery, and prints skills for 1.0.0 then 1.1.0.
- `dotnet test` passes for helper + discovery tests (22 tests).
- Reviewer sees terminal output listing `techdemos-jdehelpers` with version/description; screenshot + video attached to the PR.
