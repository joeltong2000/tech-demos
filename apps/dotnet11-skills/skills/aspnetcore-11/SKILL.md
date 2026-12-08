---
name: aspnetcore-11
description: >-
  ASP.NET Core 11 guidance: AsyncValidationAttribute and IAsyncValidatableObject,
  OpenAPI 3.2 by default, native OpenTelemetry HTTP server tracing without the
  AspNetCore instrumentation package, Zstandard response compression, and C#
  union JSON bodies. Use for Minimal APIs, MVC validation, OpenAPI, and tracing
  updates on .NET 11 web apps.
---

# ASP.NET Core 11 for coding agents

Prefer these .NET 11 framework APIs over .NET 10-era workarounds when the project
targets ASP.NET Core 11.

## Asynchronous DataAnnotations validation

Derive from `AsyncValidationAttribute` and implement `IsValidAsync` for rules
that hit a database or remote service. The synchronous `IsValid` remains abstract —
throw from it when the attribute is async-only. For object-level rules, implement
`IAsyncValidatableObject` (and throw from sync `Validate` when validation is
async-only).

```csharp
public sealed class UniqueEmailAttribute : AsyncValidationAttribute
{
    protected override Task<ValidationResult?> IsValidAsync(
        object? value,
        ValidationContext validationContext,
        CancellationToken cancellationToken)
    {
        // await a uniqueness check...
        return Task.FromResult<ValidationResult?>(ValidationResult.Success);
    }

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
        => throw new NotSupportedException("Use IsValidAsync.");
}
```

## OpenAPI 3.2

Generated OpenAPI documents default to OpenAPI 3.2. Set the document version
explicitly only when a client generator still requires an older schema. OpenAPI
3.2 can describe SSE `itemSchema` payloads and the HTTP QUERY operation.

## Native OpenTelemetry tracing

Subscribe to the `Microsoft.AspNetCore` activity source. Do **not** add
`OpenTelemetry.Instrumentation.AspNetCore` just to get HTTP server semantic
conventions — ASP.NET Core 11 populates them natively.

```csharp
builder.Services.AddOpenTelemetry()
    .WithTracing(t => t.AddSource("Microsoft.AspNetCore"));
```

## Zstandard compression

Zstandard (zstd) is supported for response compression and request decompression
and is enabled by default alongside existing providers. Configure
`ZstandardCompressionProviderOptions` only when you need non-default levels.

## C# union JSON bodies

Minimal APIs and MVC accept/return C# 15 unions through `System.Text.Json`.
OpenAPI describes union responses with `anyOf`. Route/query/header/form binding
does not use unions — JSON bodies only. When case shapes collide, add a
`[JsonUnion]` classifier.

## Guards

- Do not recommend the old AspNetCore OTEL instrumentation package as required
  for basic HTTP server spans on .NET 11.
- Blazor AI components (`Microsoft.AspNetCore.Components.AI`) are experimental;
  call that out if you suggest them.
