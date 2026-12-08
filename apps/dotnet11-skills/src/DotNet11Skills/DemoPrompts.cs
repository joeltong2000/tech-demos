namespace DotNet11Skills;

public static class DemoPrompts
{
    public const string FullOuterJoin = """
        Write an EF Core LINQ query that returns every Customer and every Order in a
        full outer join on Customer.Id = Order.CustomerId, including unmatched rows
        on both sides. Target EF Core 11 / .NET 11. Return C# only.
        """;

    public const string AsyncValidation = """
        Add an ASP.NET Core 11 Minimal API validation attribute that asynchronously
        checks email uniqueness against a database using AsyncValidationAttribute.
        """;

    public const string UnionTypes = """
        Define a C# 15 union type for a Pet that can be a Cat, Dog, or Bird record,
        and show an exhaustive switch expression over it.
        """;
}
