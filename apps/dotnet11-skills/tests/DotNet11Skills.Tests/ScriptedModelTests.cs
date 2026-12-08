using DotNet11Skills;

namespace DotNet11Skills.Tests;

public class ScriptedModelTests
{
    private readonly ScriptedModel _model = new();
    private readonly IReadOnlyList<SkillDocument> _catalog;

    public ScriptedModelTests()
    {
        var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "skills"));
        _catalog = SkillLoader.LoadFromDirectory(root);
    }

    [Fact]
    public void Without_skills_full_join_prompt_uses_workaround()
    {
        var response = _model.Generate(DemoPrompts.FullOuterJoin, []);
        Assert.Empty(response.SkillsLoaded);
        Assert.Contains("GroupJoin", response.GeneratedCode, StringComparison.Ordinal);
        Assert.Contains("Concat", response.GeneratedCode, StringComparison.Ordinal);
        Assert.DoesNotContain(
            ".FullJoin(",
            response.GeneratedCode.Replace("\r\n", "\n"),
            StringComparison.Ordinal);
    }

    [Fact]
    public void With_discovered_skills_full_join_prompt_uses_FullJoin()
    {
        var loaded = SkillDiscovery.Match(DemoPrompts.FullOuterJoin, _catalog);
        var response = _model.Generate(DemoPrompts.FullOuterJoin, loaded);

        Assert.Contains("efcore-11", response.SkillsLoaded);
        Assert.Contains("FullJoin", response.GeneratedCode, StringComparison.Ordinal);
        Assert.DoesNotContain("GroupJoin", response.GeneratedCode, StringComparison.Ordinal);
        Assert.Contains(response.ModernApisUsed, a => a.Contains("FullJoin", StringComparison.Ordinal));
    }

    [Fact]
    public void Comparison_runner_differs_with_and_without_skills()
    {
        var runner = new ComparisonRunner();
        var result = runner.Run(DemoPrompts.FullOuterJoin, _catalog, enableSkills: true);

        Assert.NotEqual(
            result.WithoutSkills.GeneratedCode.Trim(),
            result.WithSkills.GeneratedCode.Trim());
        Assert.Empty(result.WithoutSkills.SkillsLoaded);
        Assert.Equal(["efcore-11"], result.WithSkills.SkillsLoaded);
        Assert.NotNull(result.CompileCheck);
        Assert.True(result.CompileCheck!.Succeeded, result.CompileCheck.Summary);
        Assert.Contains("FULL JOIN", result.CompileCheck.SqlPreview!, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Aspnet_and_csharp_scripted_paths_flip_with_skills()
    {
        var asp = SkillDiscovery.Match(DemoPrompts.AsyncValidation, _catalog);
        var csharp = SkillDiscovery.Match(DemoPrompts.UnionTypes, _catalog);

        var aspWithout = _model.Generate(DemoPrompts.AsyncValidation, []);
        var aspWith = _model.Generate(DemoPrompts.AsyncValidation, asp);
        Assert.Contains("ValidationAttribute", aspWithout.GeneratedCode, StringComparison.Ordinal);
        Assert.Contains("AsyncValidationAttribute", aspWith.GeneratedCode, StringComparison.Ordinal);

        var csWithout = _model.Generate(DemoPrompts.UnionTypes, []);
        var csWith = _model.Generate(DemoPrompts.UnionTypes, csharp);
        Assert.Contains("abstract record", csWithout.GeneratedCode, StringComparison.Ordinal);
        Assert.Contains("public union Pet", csWith.GeneratedCode, StringComparison.Ordinal);
    }
}
