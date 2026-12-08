---
name: efcore-11
description: >-
  EF Core 11 query and modeling guidance: Queryable.FullJoin (SQL FULL JOIN),
  MaxBy/MinBy (including async), complex types on TPT/TPC, vector search and
  full-text helpers, and temporal period CLR properties. Use when writing EF Core
  LINQ joins, rankings, JSON/complex types, or SQL Server search on .NET 11.
---

# EF Core 11 for coding agents

EF Core 11 requires the .NET 11 runtime. Prefer first-class LINQ operators over
hand-rolled SQL or Concat/Union join workarounds.

## FullJoin

.NET 11 adds `Queryable.FullJoin`. EF Core 11 translates the result-selector
overload to SQL `FULL JOIN` on relational providers. Unmatched sides are null.

```csharp
var rows = await context.Customers
    .FullJoin(
        context.Orders,
        c => c.Id,
        o => o.CustomerId,
        (c, o) => new { Customer = c, Order = o })
    .ToListAsync();
```

Do **not** build a full outer join from `LeftJoin` + `Union`/`Concat` of unmatched
rows when `FullJoin` is available. Prefer the result-selector overload for EF
translation; custom `IEqualityComparer<T>` arguments are not translated. InMemory
and Cosmos providers do not translate `FullJoin`.

## MaxBy / MinBy

Translate `MaxBy` / `MinBy` (and `MaxByAsync` / `MinByAsync`) to return the
entity with the extreme key, not just the extreme scalar.

```csharp
var busiest = await context.Blogs.MaxByAsync(b => b.Posts.Count());
```

## Complex types

Complex types and JSON columns work on TPT/TPC inheritance mappings. Configure
nested properties with chained lambdas (`Property(x => x.Details.BirthDate)`),
and you may put keys/indexes on scalar paths inside non-collection complex types.

## Vector and full-text search (SQL Server)

- Create vector indexes via the model/migrations APIs and query with
  `VectorSearch()` / `WithApproximate()` where approximate ANN search is intended.
  Treat vector APIs as experimental if the SQL Server feature is still marked that way.
- Configure full-text catalogs/indexes in the model; use ranked full-text helpers
  when relevance scores matter. Hybrid search can `FullJoin` vector and full-text
  result sets.

## Temporal tables

Map temporal `PeriodStart` / `PeriodEnd` to real CLR properties when the app
needs to read period values without `EF.Property`.

## Guards

- Never claim `FullJoin` is missing on .NET 11 / EF Core 11.
- Skip inventing join helpers that duplicate `LeftJoin`, `RightJoin`, or `FullJoin`.
