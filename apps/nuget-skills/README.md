# NuGet skills demo

Demonstrates **delivering agent skills inside a NuGet package**, following the convention in Microsoft’s [.NET Blog post *Delivering Skills in NuGet packages*](https://devblogs.microsoft.com/dotnet/delivering-skills-in-nuget-packages/).

## What it is

| Piece | Role |
| --- | --- |
| `TechDemos.JdeHelpers` | Tiny .NET 9 class library (JDE Julian dates, document keys, batch numbers) packed as a `.nupkg` |
| `skills/techdemos-jdehelpers/SKILL.md` | Versioned Agent Skill (`name` / `description` / `version` frontmatter) shipped **inside** the package |
| `feed/` | Local folder feed (no nuget.org publish, no keys) |
| `samples/Consumer` | Console app that references the package from `feed/` |
| `tools/DiscoverSkills` | Lists skills found in restored packages (name / version / description) |
| Version bump | Packs **1.0.0** then **1.1.0** with an updated skill (batch-number guidance added) |

## How it maps to the blog post

| Blog convention | This demo |
| --- | --- |
| Skills are `SKILL.md` with YAML frontmatter (`name`, `description`; blog examples also include `version`) | `skills/techdemos-jdehelpers/SKILL.md` |
| Live under `skills/<skill-name>/` at the **package root** (not a bare `skills/SKILL.md`) | Packed via `PackagePath="skills/%(RecursiveDir)%(Filename)%(Extension)"` |
| Appear in the NuGet cache after `dotnet restore` and show up in `project.assets.json` | Consumer restore + `DiscoverSkills --project` |
| Co-locate skill updates with package versions | `SKILL.v1.0.0.md` → `SKILL.v1.1.0.md` when packing |

> **Caveat:** The blog shows the on-disk layout and discovery UX (`dotnet-inspect`, `dotnet-package-skills`) but does not publish an official MSBuild “skills” property. Packaging here uses the standard NuGet `None` + `Pack` + `PackagePath` pattern used by community write-ups of the same convention. Layout was verified by inspecting the `.nupkg` (`skills/techdemos-jdehelpers/SKILL.md`).

## Prerequisites

- [.NET 9 SDK](https://dotnet.microsoft.com/download)
- `bash`, `python3` (for the demo version bump), `unzip` (optional, to list package contents)

No API keys. No paid services. The helper package never leaves `feed/`.

## Exact run commands

From this directory (`apps/nuget-skills`):

```bash
# Full happy path: pack 1.0.0 → consume → discover → bump 1.1.0 → rediscover → test
./scripts/demo.sh
```

Or step by step:

```bash
./scripts/pack.sh 1.0.0
dotnet restore samples/Consumer/Consumer.csproj
dotnet run --project samples/Consumer/Consumer.csproj
./scripts/discover.sh

./scripts/pack.sh 1.1.0
# then point Consumer at 1.1.0 (demo.sh does this) and rediscover

dotnet test NuGetSkills.sln -c Release
```

Individual pack:

```bash
./scripts/pack.sh 1.0.0   # → feed/TechDemos.JdeHelpers.1.0.0.nupkg
./scripts/pack.sh 1.1.0   # → feed/TechDemos.JdeHelpers.1.1.0.nupkg
```

## Layout

```
apps/nuget-skills/
  src/TechDemos.JdeHelpers/          # packable library + skills/
  src/TechDemos.SkillDiscovery/      # shared scanner/parser
  tools/DiscoverSkills/              # CLI for agents/reviewers
  samples/Consumer/                  # PackageReference → local feed
  tests/                             # xUnit
  scripts/pack.sh | discover.sh | demo.sh
  feed/                              # local nupkgs (gitignored)
```
