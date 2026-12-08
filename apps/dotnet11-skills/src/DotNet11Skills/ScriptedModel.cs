namespace DotNet11Skills;

/// <summary>
/// Deterministic offline stand-in for a coding model. Chooses canned answers
/// based on which skills were discovered for the prompt — not on network calls.
/// </summary>
public sealed class ScriptedModel
{
    public const string ModeName = "scripted";

    public ModelResponse Generate(string prompt, IReadOnlyList<SkillDocument> loadedSkills)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(prompt);
        ArgumentNullException.ThrowIfNull(loadedSkills);

        var names = loadedSkills.Select(s => s.Name).ToArray();
        var skillSet = names.ToHashSet(StringComparer.OrdinalIgnoreCase);

        if (IsFullJoinPrompt(prompt))
        {
            return skillSet.Contains("efcore-11")
                ? SkilledFullJoin(prompt, names)
                : UnskilledFullJoin(prompt, names);
        }

        if (IsAsyncValidationPrompt(prompt))
        {
            return skillSet.Contains("aspnetcore-11")
                ? SkilledAsyncValidation(prompt, names)
                : UnskilledAsyncValidation(prompt, names);
        }

        if (IsUnionPrompt(prompt))
        {
            return skillSet.Contains("c-sharp-15")
                ? SkilledUnion(prompt, names)
                : UnskilledUnion(prompt, names);
        }

        return new ModelResponse(
            prompt,
            names,
            "// No scripted sample for this prompt. Add a skill or extend ScriptedModel.",
            [],
            ModeName);
    }

    private static bool IsFullJoinPrompt(string prompt)
        => ContainsAny(prompt, "full outer join", "full join", "fulljoin", "outer join");

    private static bool IsAsyncValidationPrompt(string prompt)
        => ContainsAny(prompt, "asyncvalidation", "async validation", "unique email", "validatable");

    private static bool IsUnionPrompt(string prompt)
        => ContainsAny(prompt, "union type", "c# 15 union", "union pet", "csharp-15", "c-sharp-15");

    private static bool ContainsAny(string prompt, params string[] needles)
    {
        foreach (var needle in needles)
        {
            if (prompt.Contains(needle, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static ModelResponse UnskilledFullJoin(string prompt, IReadOnlyList<string> skills)
        => new(
            prompt,
            skills,
            """
            // Model without efcore-11 skill: assumes no first-class full-outer-join operator.
            // Workaround: left join + union unmatched right-side rows.
            var left = await context.Customers
                .GroupJoin(
                    context.Orders,
                    c => c.Id,
                    o => o.CustomerId,
                    (c, orders) => new { c, orders })
                .SelectMany(
                    x => x.orders.DefaultIfEmpty(),
                    (x, o) => new { Customer = (Customer?)x.c, Order = o });

            var rightOnly = await context.Orders
                .GroupJoin(
                    context.Customers,
                    o => o.CustomerId,
                    c => c.Id,
                    (o, customers) => new { o, customers })
                .SelectMany(
                    x => x.customers.DefaultIfEmpty(),
                    (x, c) => new { Customer = c, Order = (Order?)x.o })
                .Where(x => x.Customer == null);

            var results = await left.Concat(rightOnly).ToListAsync();
            """,
            ["GroupJoin", "DefaultIfEmpty", "Concat"],
            ModeName);

    private static ModelResponse SkilledFullJoin(string prompt, IReadOnlyList<string> skills)
        => new(
            prompt,
            skills,
            """
            // Model with efcore-11 skill: uses .NET 11 / EF Core 11 FullJoin.
            var results = await context.Customers
                .FullJoin(
                    context.Orders,
                    c => c.Id,
                    o => o.CustomerId,
                    (c, o) => new { Customer = c, Order = o })
                .ToListAsync();
            """,
            ["Queryable.FullJoin", "ToListAsync"],
            ModeName);

    private static ModelResponse UnskilledAsyncValidation(string prompt, IReadOnlyList<string> skills)
        => new(
            prompt,
            skills,
            """
            // Without aspnetcore-11: sync ValidationAttribute + blocking DB call.
            public sealed class UniqueEmailAttribute : ValidationAttribute
            {
                protected override ValidationResult? IsValid(object? value, ValidationContext ctx)
                {
                    var db = (AppDb)ctx.GetService(typeof(AppDb))!;
                    var email = value as string;
                    return db.Users.Any(u => u.Email == email)
                        ? new ValidationResult("Email taken")
                        : ValidationResult.Success;
                }
            }
            """,
            ["ValidationAttribute", "blocking Any()"],
            ModeName);

    private static ModelResponse SkilledAsyncValidation(string prompt, IReadOnlyList<string> skills)
        => new(
            prompt,
            skills,
            """
            // With aspnetcore-11: AsyncValidationAttribute + IsValidAsync.
            public sealed class UniqueEmailAttribute : AsyncValidationAttribute
            {
                protected override async Task<ValidationResult?> IsValidAsync(
                    object? value,
                    ValidationContext ctx,
                    CancellationToken cancellationToken)
                {
                    var db = (AppDb)ctx.GetService(typeof(AppDb))!;
                    var email = value as string;
                    var taken = await db.Users.AnyAsync(u => u.Email == email, cancellationToken);
                    return taken ? new ValidationResult("Email taken") : ValidationResult.Success;
                }

                protected override ValidationResult? IsValid(object? value, ValidationContext ctx)
                    => throw new NotSupportedException("Use IsValidAsync.");
            }
            """,
            ["AsyncValidationAttribute", "IsValidAsync", "AnyAsync"],
            ModeName);

    private static ModelResponse UnskilledUnion(string prompt, IReadOnlyList<string> skills)
        => new(
            prompt,
            skills,
            """
            // Without c-sharp-15: abstract hierarchy + manual default arm.
            public abstract record Pet(string Name);
            public sealed record Cat(string Name) : Pet(Name);
            public sealed record Dog(string Name) : Pet(Name);
            public sealed record Bird(string Name) : Pet(Name);

            string Describe(Pet pet) => pet switch
            {
                Cat c => c.Name,
                Dog d => d.Name,
                Bird b => b.Name,
                _ => throw new ArgumentOutOfRangeException(nameof(pet)),
            };
            """,
            ["abstract record hierarchy"],
            ModeName);

    private static ModelResponse SkilledUnion(string prompt, IReadOnlyList<string> skills)
        => new(
            prompt,
            skills,
            """
            // With c-sharp-15: language union + exhaustive switch (no default needed).
            public record class Cat(string Name);
            public record class Dog(string Name);
            public record class Bird(string Name);

            public union Pet(Cat, Dog, Bird);

            string Describe(Pet pet) => pet switch
            {
                Cat c => c.Name,
                Dog d => d.Name,
                Bird b => b.Name,
            };
            """,
            ["C# 15 union", "exhaustive switch"],
            ModeName);
}
