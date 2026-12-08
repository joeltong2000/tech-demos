using DotNet11Skills;

namespace DotNet11Skills.Tests;

public class SkillDiscoveryTests
{
    private static IReadOnlyList<SkillDocument> LoadCatalog()
    {
        var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "skills"));
        return SkillLoader.LoadFromDirectory(root);
    }

    [Fact]
    public void Loads_three_skills_with_name_and_description()
    {
        var catalog = LoadCatalog();
        Assert.Equal(3, catalog.Count);
        Assert.Contains(catalog, s => s.Name == "efcore-11");
        Assert.Contains(catalog, s => s.Name == "aspnetcore-11");
        Assert.Contains(catalog, s => s.Name == "c-sharp-15");
        Assert.All(catalog, s => Assert.False(string.IsNullOrWhiteSpace(s.Description)));
    }

    [Fact]
    public void Full_outer_join_prompt_selects_efcore_11()
    {
        var matched = SkillDiscovery.Match(DemoPrompts.FullOuterJoin, LoadCatalog());
        Assert.Contains(matched, s => s.Name == "efcore-11");
    }

    [Fact]
    public void Async_validation_prompt_selects_aspnetcore_11()
    {
        var matched = SkillDiscovery.Match(DemoPrompts.AsyncValidation, LoadCatalog());
        Assert.Contains(matched, s => s.Name == "aspnetcore-11");
    }

    [Fact]
    public void Union_prompt_selects_c_sharp_15()
    {
        var matched = SkillDiscovery.Match(DemoPrompts.UnionTypes, LoadCatalog());
        Assert.Contains(matched, s => s.Name == "c-sharp-15");
    }

    [Fact]
    public void Unrelated_prompt_matches_nothing_useful()
    {
        var matched = SkillDiscovery.Match(
            "Summarize the plot of Pride and Prejudice in two sentences.",
            LoadCatalog(),
            minimumScore: 0.25);
        Assert.Empty(matched);
    }

    [Fact]
    public void Tokenize_builds_fulljoin_bigram()
    {
        var tokens = SkillDiscovery.Tokenize("full outer join for customers");
        Assert.Contains("fulljoin", tokens);
        Assert.Contains("fullouterjoin", tokens);
    }
}
