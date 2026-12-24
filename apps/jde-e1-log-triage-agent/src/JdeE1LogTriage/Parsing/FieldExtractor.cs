using System.Text.RegularExpressions;
using JdeE1LogTriage.Models;

namespace JdeE1LogTriage.Parsing;

internal static partial class FieldExtractor
{
    public static string? ErrorCode(string text)
    {
        var match = ErrorCodeRegex().Match(text);
        return match.Success ? match.Value : null;
    }

    public static string? User(string text)
    {
        var wrk = WrkUserRegex().Match(text);
        if (wrk.Success)
        {
            return wrk.Groups[1].Value;
        }

        var named = NamedUserRegex().Match(text);
        return named.Success ? named.Groups[1].Value : null;
    }

    public static string? Pid(string text)
    {
        var named = NamedPidRegex().Match(text);
        if (named.Success)
        {
            return named.Groups[1].Value;
        }

        var pair = PidTidRegex().Match(text);
        return pair.Success ? pair.Groups[1].Value : null;
    }

    public static string? Environment(string text)
    {
        var match = EnvRegex().Match(text);
        return match.Success ? match.Groups[1].Value : null;
    }

    public static string? Host(string text)
    {
        var match = HostRegex().Match(text);
        return match.Success ? match.Groups[1].Value : null;
    }

    public static string? SessionId(string text)
    {
        var match = SessionRegex().Match(text);
        return match.Success ? match.Groups[1].Value : null;
    }

    public static string? Bsfn(string text)
    {
        var match = BsfnRegex().Match(text);
        return match.Success ? match.Groups[1].Value : null;
    }

    public static string? Table(string text)
    {
        var match = TableRegex().Match(text);
        return match.Success ? match.Groups[1].Value : null;
    }

    public static string? ObjectName(string text)
    {
        var match = ObjectRegex().Match(text);
        return match.Success ? match.Groups[1].Value : null;
    }

    public static Severity SeverityFromText(string text, Severity fallback)
    {
        if (ContainsAny(text, "FATAL", "terminated unexpectedly", "Zombie process", "process exiting"))
        {
            return Severity.Fatal;
        }

        if (ContainsAny(text, "[SEVERE]", "<Error>", "COSE#", "JDB9900401", "ORA-00060", "COB0000001", "JDBMaxPoolSizeException", "BEA-000337"))
        {
            return Severity.Severe;
        }

        if (ContainsAny(text, "[WARN", "<Warning>", "STUCK", "hung"))
        {
            return Severity.Warn;
        }

        return fallback;
    }

    private static bool ContainsAny(string text, params string[] needles) =>
        needles.Any(n => text.Contains(n, StringComparison.OrdinalIgnoreCase));

    [GeneratedRegex(@"\b(?:JDB\d{7}|COB\d{7}|COSE#\d{4}|BEA-\d{6}|ORA-\d{5}|JDBMaxPoolSizeException)\b", RegexOptions.CultureInvariant)]
    private static partial Regex ErrorCodeRegex();

    [GeneratedRegex(@"WRK:([A-Z][A-Z0-9]+)_", RegexOptions.CultureInvariant)]
    private static partial Regex WrkUserRegex();

    [GeneratedRegex(@"\b(?:user:|user=|User |user )([A-Z][A-Z0-9]+)\b", RegexOptions.CultureInvariant)]
    private static partial Regex NamedUserRegex();

    [GeneratedRegex(@"\bPID[:\s]+(\d+)\b", RegexOptions.CultureInvariant)]
    private static partial Regex NamedPidRegex();

    [GeneratedRegex(@"\b(\d{4,6})/(\d+)\b", RegexOptions.CultureInvariant)]
    private static partial Regex PidTidRegex();

    [GeneratedRegex(@"\b(?:Env:|environment |Env )([A-Z0-9_]+)\b", RegexOptions.CultureInvariant)]
    private static partial Regex EnvRegex();

    [GeneratedRegex(@"\b((?:E1ENT01|E1JAS01)\.demo\.local)\b", RegexOptions.CultureInvariant)]
    private static partial Regex HostRegex();

    [GeneratedRegex(@"\b(?:session(?: ID)? |Session |E1UserSession )(\d+)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex SessionRegex();

    [GeneratedRegex(@"\b((?:F4211FS\w+|F4311(?:FS)?\w+|B4200310|B4302180|R42565(?:_DEMO0001)?))\b", RegexOptions.CultureInvariant)]
    private static partial Regex BsfnRegex();

    [GeneratedRegex(@"\b(F\d{4,5}[A-Z0-9]*)\b", RegexOptions.CultureInvariant)]
    private static partial Regex TableRegex();

    [GeneratedRegex(@"\b(P42101|P4310|R42565)\b", RegexOptions.CultureInvariant)]
    private static partial Regex ObjectRegex();
}
