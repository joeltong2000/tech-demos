using System.Text;

namespace TechDemos.SkillDiscovery;

/// <summary>
/// Minimal YAML frontmatter reader for Agent Skills <c>SKILL.md</c> files.
/// Supports scalar and folded (<c>&gt;-</c> / <c>&gt;</c>) <c>description</c> blocks.
/// </summary>
public static class SkillFrontmatterParser
{
    public static bool TryParse(string markdown, out string? name, out string? version, out string? description)
    {
        name = null;
        version = null;
        description = null;

        if (string.IsNullOrWhiteSpace(markdown))
        {
            return false;
        }

        var normalized = markdown.Replace("\r\n", "\n", StringComparison.Ordinal);
        if (!normalized.StartsWith("---\n", StringComparison.Ordinal))
        {
            return false;
        }

        var end = normalized.IndexOf("\n---\n", 4, StringComparison.Ordinal);
        if (end < 0)
        {
            end = normalized.IndexOf("\n---", 4, StringComparison.Ordinal);
            if (end < 0 || end + 4 != normalized.Length)
            {
                return false;
            }
        }

        var yaml = normalized[4..end];
        var lines = yaml.Split('\n');

        string? parsedName = null;
        string? parsedVersion = null;
        string? parsedDescription = null;
        string? pendingKey = null;
        var pending = new StringBuilder();
        var folded = false;

        foreach (var rawLine in lines)
        {
            if (pendingKey is not null)
            {
                if (rawLine.StartsWith(' ') || rawLine.StartsWith('\t') || string.IsNullOrWhiteSpace(rawLine))
                {
                    var piece = rawLine.Trim();
                    if (piece.Length == 0)
                    {
                        continue;
                    }

                    if (pending.Length > 0)
                    {
                        pending.Append(folded ? ' ' : '\n');
                    }

                    pending.Append(piece);
                    continue;
                }

                Assign(pendingKey, pending.ToString().Trim(), ref parsedName, ref parsedVersion, ref parsedDescription);
                pendingKey = null;
                pending.Clear();
                folded = false;
            }

            var line = rawLine.TrimEnd();
            if (line.Length == 0 || line.StartsWith('#'))
            {
                continue;
            }

            var colon = line.IndexOf(':');
            if (colon <= 0)
            {
                continue;
            }

            var key = line[..colon].Trim();
            var rest = line[(colon + 1)..].Trim();

            if (rest is ">" or ">-" or "|" or "|-")
            {
                pendingKey = key;
                folded = rest.StartsWith('>');
                continue;
            }

            Assign(key, Unquote(rest), ref parsedName, ref parsedVersion, ref parsedDescription);
        }

        if (pendingKey is not null)
        {
            Assign(pendingKey, pending.ToString().Trim(), ref parsedName, ref parsedVersion, ref parsedDescription);
        }

        name = parsedName;
        version = parsedVersion;
        description = parsedDescription;
        return !string.IsNullOrWhiteSpace(name) && !string.IsNullOrWhiteSpace(description);
    }

    private static void Assign(
        string key,
        string value,
        ref string? name,
        ref string? version,
        ref string? description)
    {
        switch (key)
        {
            case "name":
                name = value;
                break;
            case "version":
                version = value;
                break;
            case "description":
                description = value;
                break;
            default:
                break;
        }
    }

    private static string Unquote(string value)
    {
        if (value.Length >= 2 &&
            ((value[0] == '"' && value[^1] == '"') || (value[0] == '\'' && value[^1] == '\'')))
        {
            return value[1..^1];
        }

        return value;
    }
}
