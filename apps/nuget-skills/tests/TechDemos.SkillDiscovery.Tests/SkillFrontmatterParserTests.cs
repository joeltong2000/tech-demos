using TechDemos.SkillDiscovery;

namespace TechDemos.SkillDiscovery.Tests;

public class SkillFrontmatterParserTests
{
    [Fact]
    public void Parses_scalar_fields()
    {
        const string md = """
            ---
            name: demo-skill
            version: 1.0.0
            description: A short description.
            ---

            # Body
            """;

        Assert.True(SkillFrontmatterParser.TryParse(md, out var name, out var version, out var description));
        Assert.Equal("demo-skill", name);
        Assert.Equal("1.0.0", version);
        Assert.Equal("A short description.", description);
    }

    [Fact]
    public void Parses_folded_description()
    {
        const string md = """
            ---
            name: techdemos-jdehelpers
            version: 1.1.0
            description: >-
              Use when calling TechDemos.JdeHelpers APIs — Julian dates
              and document keys.
            ---

            # Body
            """;

        Assert.True(SkillFrontmatterParser.TryParse(md, out var name, out var version, out var description));
        Assert.Equal("techdemos-jdehelpers", name);
        Assert.Equal("1.1.0", version);
        Assert.Contains("Julian dates", description, StringComparison.Ordinal);
        Assert.Contains("document keys", description, StringComparison.Ordinal);
    }

    [Fact]
    public void Rejects_missing_frontmatter()
    {
        Assert.False(SkillFrontmatterParser.TryParse("# just markdown", out _, out _, out _));
    }
}
