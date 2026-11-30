using TechDemos.SkillDiscovery;

namespace TechDemos.SkillDiscovery.Tests;

public class SkillScannerTests
{
    [Fact]
    public void ScanPackageFolder_finds_skill_under_skills_subdir()
    {
        var root = CreateTempPackage(
            """
            ---
            name: techdemos-jdehelpers
            version: 1.0.0
            description: >-
              Use when calling TechDemos.JdeHelpers.
            ---

            # Skill
            """);

        try
        {
            var skills = SkillScanner.ScanPackageFolder(root, "TechDemos.JdeHelpers", "1.0.0");
            var skill = Assert.Single(skills);
            Assert.Equal("techdemos-jdehelpers", skill.Name);
            Assert.Equal("1.0.0", skill.Version);
            Assert.Equal("TechDemos.JdeHelpers", skill.PackageId);
            Assert.Equal("skills/techdemos-jdehelpers/SKILL.md", skill.RelativePath);
            Assert.Contains("TechDemos.JdeHelpers", skill.Description, StringComparison.Ordinal);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void ScanPackageFolder_ignores_bare_skills_skill_md()
    {
        // Blog / tooling convention: each skill needs its own subfolder.
        var root = Directory.CreateTempSubdirectory("nuget-skills-bare-").FullName;
        try
        {
            var skillsDir = Path.Combine(root, "skills");
            Directory.CreateDirectory(skillsDir);
            File.WriteAllText(Path.Combine(skillsDir, "SKILL.md"), """
                ---
                name: bare
                description: Should not be discovered.
                ---
                """);

            Assert.Empty(SkillScanner.ScanPackageFolder(root, "Pkg", "1.0.0"));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void ScanFromProjectAssets_resolves_library_keys()
    {
        var packagesRoot = Directory.CreateTempSubdirectory("nuget-skills-pkgs-").FullName;
        var assetsDir = Directory.CreateTempSubdirectory("nuget-skills-assets-").FullName;
        try
        {
            var pkgFolder = Path.Combine(packagesRoot, "techdemos.jdehelpers", "1.0.0");
            Directory.CreateDirectory(Path.Combine(pkgFolder, "skills", "techdemos-jdehelpers"));
            File.WriteAllText(
                Path.Combine(pkgFolder, "skills", "techdemos-jdehelpers", "SKILL.md"),
                """
                ---
                name: techdemos-jdehelpers
                version: 1.0.0
                description: From assets.
                ---
                """);

            var assetsPath = Path.Combine(assetsDir, "project.assets.json");
            File.WriteAllText(assetsPath, """
                {
                  "libraries": {
                    "TechDemos.JdeHelpers/1.0.0": {
                      "type": "package",
                      "path": "techdemos.jdehelpers/1.0.0",
                      "files": [
                        "skills/techdemos-jdehelpers/SKILL.md"
                      ]
                    }
                  }
                }
                """);

            var skills = SkillScanner.ScanFromProjectAssets(assetsPath, packagesRoot);
            var skill = Assert.Single(skills);
            Assert.Equal("techdemos-jdehelpers", skill.Name);
            Assert.Equal("From assets.", skill.Description);
        }
        finally
        {
            Directory.Delete(packagesRoot, recursive: true);
            Directory.Delete(assetsDir, recursive: true);
        }
    }

    private static string CreateTempPackage(string skillMarkdown)
    {
        var root = Directory.CreateTempSubdirectory("nuget-skills-pkg-").FullName;
        var skillDir = Path.Combine(root, "skills", "techdemos-jdehelpers");
        Directory.CreateDirectory(skillDir);
        File.WriteAllText(Path.Combine(skillDir, "SKILL.md"), skillMarkdown);
        return root;
    }
}
