namespace DotNet11Skills;

public sealed class ComparisonRunner
{
    private readonly ScriptedModel _scripted = new();
    private readonly OptionalRealModelClient _real = new();

    public ComparisonResult Run(
        string prompt,
        IReadOnlyList<SkillDocument> catalog,
        bool enableSkills,
        bool runCompileCheck = true)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(prompt);
        ArgumentNullException.ThrowIfNull(catalog);

        var without = Generate(prompt, catalog, loadSkills: false);
        var with = Generate(prompt, catalog, loadSkills: enableSkills);

        CompileCheckResult? check = null;
        if (runCompileCheck &&
            with.ModernApisUsed.Any(a => a.Contains("FullJoin", StringComparison.OrdinalIgnoreCase)))
        {
            check = FullJoinCompileCheck.Run();
        }

        return new ComparisonResult(without, with, check);
    }

    private ModelResponse Generate(
        string prompt,
        IReadOnlyList<SkillDocument> catalog,
        bool loadSkills)
    {
        IReadOnlyList<SkillDocument> loaded = loadSkills
            ? SkillDiscovery.Match(prompt, catalog)
            : [];

        if (_real.IsEnabled)
        {
            return _real.Generate(prompt, loaded);
        }

        return _scripted.Generate(prompt, loaded);
    }
}
