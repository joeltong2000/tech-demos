using System.Text;
using System.Text.RegularExpressions;

namespace DotNet11Skills;

public static partial class SkillLoader
{
    public static IReadOnlyList<SkillDocument> LoadFromDirectory(string skillsRoot)
    {
        if (!Directory.Exists(skillsRoot))
        {
            throw new DirectoryNotFoundException($"Skills directory not found: {skillsRoot}");
        }

        var results = new List<SkillDocument>();
        foreach (var path in Directory.EnumerateFiles(skillsRoot, "SKILL.md", SearchOption.AllDirectories)
                     .OrderBy(p => p, StringComparer.OrdinalIgnoreCase))
        {
            results.Add(Parse(File.ReadAllText(path), path));
        }

        return results;
    }

    public static SkillDocument Parse(string markdown, string sourcePath = "")
    {
        var trimmed = markdown.TrimStart();
        if (!trimmed.StartsWith("---", StringComparison.Ordinal))
        {
            throw new InvalidDataException($"Skill at '{sourcePath}' is missing YAML frontmatter.");
        }

        var end = trimmed.IndexOf("\n---", 3, StringComparison.Ordinal);
        if (end < 0)
        {
            throw new InvalidDataException($"Skill at '{sourcePath}' has unclosed YAML frontmatter.");
        }

        var frontmatter = trimmed[3..end].Trim();
        var body = trimmed[(end + 4)..].TrimStart('\r', '\n');
        var map = ParseFrontmatter(frontmatter);

        if (!map.TryGetValue("name", out var name) || string.IsNullOrWhiteSpace(name))
        {
            throw new InvalidDataException($"Skill at '{sourcePath}' is missing frontmatter 'name'.");
        }

        if (!map.TryGetValue("description", out var description) || string.IsNullOrWhiteSpace(description))
        {
            throw new InvalidDataException($"Skill at '{sourcePath}' is missing frontmatter 'description'.");
        }

        return new SkillDocument(name.Trim(), description.Trim(), body, sourcePath);
    }

    private static Dictionary<string, string> ParseFrontmatter(string frontmatter)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        string? currentKey = null;
        var folded = new StringBuilder();
        var folding = false;

        foreach (var rawLine in frontmatter.Split('\n'))
        {
            var line = rawLine.TrimEnd('\r');
            if (folding)
            {
                if (line.Length > 0 && (line[0] == ' ' || line[0] == '\t'))
                {
                    if (folded.Length > 0)
                    {
                        folded.Append(' ');
                    }

                    folded.Append(line.Trim());
                    continue;
                }

                map[currentKey!] = folded.ToString().Trim();
                folding = false;
                currentKey = null;
                folded.Clear();
            }

            if (string.IsNullOrWhiteSpace(line) || line.TrimStart().StartsWith('#'))
            {
                continue;
            }

            var match = FrontmatterLineRegex().Match(line);
            if (!match.Success)
            {
                continue;
            }

            var key = match.Groups["key"].Value.Trim();
            var value = match.Groups["value"].Value.Trim();
            if (value is ">" or "|")
            {
                currentKey = key;
                folding = true;
                folded.Clear();
                continue;
            }

            if ((value.StartsWith('"') && value.EndsWith('"')) ||
                (value.StartsWith('\'') && value.EndsWith('\'')))
            {
                value = value[1..^1];
            }

            map[key] = value;
        }

        if (folding && currentKey is not null)
        {
            map[currentKey] = folded.ToString().Trim();
        }

        return map;
    }

    [GeneratedRegex(@"^(?<key>[A-Za-z0-9_-]+)\s*:\s*(?<value>.*)$")]
    private static partial Regex FrontmatterLineRegex();
}
