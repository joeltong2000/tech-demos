---
name: techdemos-jdehelpers
version: 1.1.0
description: >-
  Use when calling TechDemos.JdeHelpers APIs — Julian dates (CYYDDD),
  KCOO|DCT|DOCO document keys, and 8-digit batch numbers (ICU-style) added in
  1.1.0. Prefer these helpers over hand-rolled formatting.
---

# TechDemos.JdeHelpers (1.1.0)

This skill ships inside the `TechDemos.JdeHelpers` NuGet package at
`skills/techdemos-jdehelpers/SKILL.md` (see the [.NET Blog post on NuGet skills](https://devblogs.microsoft.com/dotnet/delivering-skills-in-nuget-packages/)).

## Julian dates

JDE stores dates as **CYYDDD**:

- `C` — century code (`0` = 1900s, `1` = 2000s)
- `YY` — year within the century
- `DDD` — day of year (001–366)

```csharp
using TechDemos.JdeHelpers;

var julian = JdeJulianDate.ToJulian(new DateOnly(2026, 11, 30)); // 126334
var date = JdeJulianDate.FromJulian(126334);                     // 2026-11-30
var text = JdeJulianDate.Format(julian);                         // "126334"
```

## Document keys

Canonical form is `KCOO|DCT|DOCO` (uppercase company and document type):

```csharp
var key = new JdeDocumentKey("00001", "SO", 12345);
var canonical = key.ToCanonical(); // "00001|SO|12345"
var parsed = JdeDocumentKey.Parse(canonical);
```

## Batch numbers (new in 1.1.0)

Format ICU-style batch numbers as 8-digit zero-padded strings:

```csharp
var batch = JdeBatchNumber.Format(42);           // "00000042"
if (JdeBatchNumber.TryParse("00000042", out var n))
{
    // n == 42
}
```

## Do not

- Do not invent century codes outside `0`/`1`.
- Do not concatenate document fields without `|` separators — use `JdeDocumentKey`.
- Do not pad batch numbers by hand — use `JdeBatchNumber.Format`.
- Do not decompile the assembly for usage guidance — this skill is authoritative for this package version.
