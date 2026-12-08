using System.Text;

namespace DotNet11Skills;

public static class ComparisonFormatter
{
    public static string Format(ComparisonResult result)
    {
        var sb = new StringBuilder();
        sb.AppendLine("╔══════════════════════════════════════════════════════════════════╗");
        sb.AppendLine("║     .NET 11 agent skills — with vs without comparison            ║");
        sb.AppendLine("╚══════════════════════════════════════════════════════════════════╝");
        sb.AppendLine();
        sb.AppendLine("PROMPT");
        sb.AppendLine(Wrap(result.WithSkills.Prompt.Trim(), 70));
        sb.AppendLine();
        sb.AppendLine(HorizontalRule());
        sb.AppendLine();
        AppendRun(sb, "WITHOUT SKILLS", result.WithoutSkills);
        sb.AppendLine();
        sb.AppendLine(HorizontalRule());
        sb.AppendLine();
        AppendRun(sb, "WITH SKILLS", result.WithSkills);
        sb.AppendLine();
        sb.AppendLine(HorizontalRule());
        sb.AppendLine();
        sb.AppendLine("DIFF CHECKLIST");
        AppendChecklist(sb, result);
        if (result.CompileCheck is { } check)
        {
            sb.AppendLine();
            sb.AppendLine("EF CORE 11 COMPILE-CHECK");
            sb.AppendLine($"  status : {(check.Succeeded ? "PASS" : "FAIL")}");
            sb.AppendLine($"  detail : {check.Summary}");
            if (!string.IsNullOrWhiteSpace(check.SqlPreview))
            {
                sb.AppendLine("  SQL    :");
                foreach (var line in check.SqlPreview.Split('\n'))
                {
                    sb.AppendLine($"    {line.TrimEnd()}");
                }
            }
        }

        sb.AppendLine();
        sb.AppendLine($"model mode: {result.WithSkills.Mode} (set {OptionalRealModelClient.EnableEnvVar}=1 for optional real model)");
        return sb.ToString();
    }

    private static void AppendRun(StringBuilder sb, string title, ModelResponse response)
    {
        sb.AppendLine(title);
        sb.AppendLine($"  mode          : {response.Mode}");
        sb.AppendLine($"  skills loaded : {(response.SkillsLoaded.Count == 0 ? "(none)" : string.Join(", ", response.SkillsLoaded))}");
        sb.AppendLine("  modern APIs   : " + (response.ModernApisUsed.Count == 0
            ? "(none flagged)"
            : string.Join(", ", response.ModernApisUsed)));
        sb.AppendLine("  generated code:");
        sb.AppendLine();
        foreach (var line in response.GeneratedCode.Replace("\r\n", "\n").Split('\n'))
        {
            sb.AppendLine($"    {line}");
        }
    }

    private static void AppendChecklist(StringBuilder sb, ComparisonResult result)
    {
        var without = result.WithoutSkills.GeneratedCode;
        var with = result.WithSkills.GeneratedCode;

        AppendItem(
            sb,
            "Uses Queryable.FullJoin",
            UsesApi(result.WithSkills, "FullJoin"),
            UsesApi(result.WithoutSkills, "FullJoin"));
        AppendItem(
            sb,
            "Avoids LeftJoin/GroupJoin+Concat workaround",
            !ContainsWorkaround(with),
            !ContainsWorkaround(without));
        AppendItem(
            sb,
            "Loads efcore-11 skill for the join prompt",
            result.WithSkills.SkillsLoaded.Contains("efcore-11", StringComparer.OrdinalIgnoreCase),
            result.WithoutSkills.SkillsLoaded.Contains("efcore-11", StringComparer.OrdinalIgnoreCase));
    }

    private static bool UsesApi(ModelResponse response, string apiFragment)
        => response.ModernApisUsed.Any(a => a.Contains(apiFragment, StringComparison.OrdinalIgnoreCase))
           || CodeWithoutComments(response.GeneratedCode).Contains(apiFragment, StringComparison.Ordinal);

    private static string CodeWithoutComments(string code)
    {
        var lines = code.Replace("\r\n", "\n").Split('\n')
            .Where(line => !line.TrimStart().StartsWith("//", StringComparison.Ordinal));
        return string.Join('\n', lines);
    }

    private static bool ContainsWorkaround(string code)
    {
        var body = CodeWithoutComments(code);
        return body.Contains("Concat", StringComparison.Ordinal)
               || body.Contains("GroupJoin", StringComparison.Ordinal)
               || body.Contains("DefaultIfEmpty", StringComparison.Ordinal);
    }

    private static void AppendItem(StringBuilder sb, string label, bool withSkills, bool withoutSkills)
    {
        sb.AppendLine($"  [{Mark(withoutSkills)}] without   [{Mark(withSkills)}] with   {label}");
    }

    private static string Mark(bool value) => value ? "x" : " ";

    private static string HorizontalRule() => new string('─', 68);

    private static string Wrap(string text, int width)
    {
        var words = text.Split([' ', '\n', '\r', '\t'], StringSplitOptions.RemoveEmptyEntries);
        var sb = new StringBuilder();
        var line = new StringBuilder();
        foreach (var word in words)
        {
            if (line.Length + word.Length + 1 > width && line.Length > 0)
            {
                sb.AppendLine(line.ToString());
                line.Clear();
            }

            if (line.Length > 0)
            {
                line.Append(' ');
            }

            line.Append(word);
        }

        if (line.Length > 0)
        {
            sb.Append(line);
        }

        return sb.ToString();
    }
}
