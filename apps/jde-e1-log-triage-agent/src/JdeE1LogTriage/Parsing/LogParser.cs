using System.Text;
using System.Text.RegularExpressions;
using JdeE1LogTriage.Models;

namespace JdeE1LogTriage.Parsing;

public static partial class LogParser
{
    public static IReadOnlyList<LogEvent> ParseAll(IReadOnlyList<DiscoveredLog> logs)
    {
        var events = new List<LogEvent>();
        foreach (var log in logs)
        {
            events.AddRange(ParseFile(log));
        }

        return events
            .OrderBy(e => e.Timestamp)
            .ThenBy(e => e.RelativePath, StringComparer.OrdinalIgnoreCase)
            .ThenBy(e => e.LineNumber)
            .ToList();
    }

    public static IReadOnlyList<LogEvent> ParseFile(DiscoveredLog log)
    {
        var lines = File.ReadAllLines(log.FullPath);
        return log.Kind switch
        {
            LogKind.JdeKernel => ParseJdeKernel(log, lines),
            LogKind.JdeDebug => ParseJdeDebug(log, lines),
            LogKind.JasRoot => ParseJas(log, lines),
            LogKind.WebLogicManaged => ParseWebLogic(log, lines),
            LogKind.WebLogicAdmin => ParseWebLogic(log, lines),
            LogKind.Unknown => ParseUnknown(log, lines),
            _ => throw new ArgumentOutOfRangeException(nameof(log), log.Kind, "Unhandled log kind")
        };
    }

    private static List<LogEvent> ParseJdeKernel(DiscoveredLog log, string[] lines)
    {
        var events = new List<LogEvent>();
        for (var i = 0; i < lines.Length; i++)
        {
            var raw = lines[i];
            if (string.IsNullOrWhiteSpace(raw))
            {
                continue;
            }

            var match = JdeKernelLine().Match(raw);
            if (!match.Success)
            {
                events.Add(Fallback(log, i + 1, raw, LogKind.JdeKernel));
                continue;
            }

            var message = match.Groups["msg"].Value.Trim();
            var thread = match.Groups["thread"].Value;
            events.Add(Build(
                log,
                i + 1,
                LogKind.JdeKernel,
                TimestampParser.ParseJdeKernel(match.Groups["ts"].Value),
                FieldExtractor.SeverityFromText(raw, Severity.Info),
                match.Groups["pid"].Value,
                match.Groups["tid"].Value,
                thread,
                FieldExtractor.User(raw) ?? FieldExtractor.User(thread),
                raw,
                message,
                stack: null));
        }

        return events;
    }

    private static List<LogEvent> ParseJdeDebug(DiscoveredLog log, string[] lines)
    {
        var events = new List<LogEvent>();
        for (var i = 0; i < lines.Length; i++)
        {
            var raw = lines[i];
            if (string.IsNullOrWhiteSpace(raw))
            {
                continue;
            }

            var match = JdeDebugLine().Match(raw);
            if (!match.Success)
            {
                events.Add(Fallback(log, i + 1, raw, LogKind.JdeDebug));
                continue;
            }

            var message = match.Groups["msg"].Value.Trim();
            events.Add(Build(
                log,
                i + 1,
                LogKind.JdeDebug,
                TimestampParser.ParseJdeDebug(match.Groups["ts"].Value),
                FieldExtractor.SeverityFromText(raw, Severity.Debug),
                match.Groups["pid"].Value,
                match.Groups["tid"].Value,
                threadName: null,
                FieldExtractor.User(raw),
                raw,
                message,
                stack: null));
        }

        return events;
    }

    private static List<LogEvent> ParseJas(DiscoveredLog log, string[] lines)
    {
        var events = new List<LogEvent>();
        LogEvent? current = null;
        var stack = new StringBuilder();

        void Flush()
        {
            if (current is null)
            {
                return;
            }

            events.Add(stack.Length == 0
                ? current
                : CloneWithStack(current, stack.ToString().TrimEnd()));
            current = null;
            stack.Clear();
        }

        for (var i = 0; i < lines.Length; i++)
        {
            var raw = lines[i];
            var match = JasLine().Match(raw);
            if (match.Success)
            {
                Flush();
                var message = match.Groups["msg"].Value.Trim();
                current = Build(
                    log,
                    i + 1,
                    LogKind.JasRoot,
                    TimestampParser.ParseJas(match.Groups["ts"].Value),
                    ParseJasSeverity(match.Groups["sev"].Value),
                    FieldExtractor.Pid(raw),
                    tid: null,
                    threadName: null,
                    FieldExtractor.User(raw),
                    raw,
                    message,
                    stack: null);
                continue;
            }

            if (current is not null)
            {
                stack.AppendLine(raw);
                continue;
            }

            Flush();
            if (!string.IsNullOrWhiteSpace(raw))
            {
                events.Add(Fallback(log, i + 1, raw, LogKind.JasRoot));
            }
        }

        Flush();
        return events;
    }

    private static List<LogEvent> ParseWebLogic(DiscoveredLog log, string[] lines)
    {
        var events = new List<LogEvent>();
        var i = 0;
        while (i < lines.Length)
        {
            var startLine = i + 1;
            var raw = lines[i];
            if (string.IsNullOrWhiteSpace(raw))
            {
                i++;
                continue;
            }

            var buffer = new StringBuilder(raw);
            while (!buffer.ToString().TrimEnd().EndsWith('>') && i + 1 < lines.Length)
            {
                i++;
                buffer.Append('\n').Append(lines[i]);
            }

            var combined = buffer.ToString();
            var normalized = combined.Replace('\n', ' ').Replace("<<WLS Kernel>>", "<WLS Kernel>", StringComparison.Ordinal);
            var match = WebLogicLine().Match(normalized);
            if (!match.Success)
            {
                events.Add(Fallback(log, startLine, combined, log.Kind));
                i++;
                continue;
            }

            var rawMessage = match.Groups["msg"].Value.Trim().TrimEnd('>');
            var stack = ExtractStack(combined);
            var message = stack is null
                ? rawMessage
                : rawMessage.Split("Stack trace:", 2, StringSplitOptions.None)[0].Trim();
            events.Add(Build(
                log,
                startLine,
                log.Kind,
                TimestampParser.ParseWebLogic(match.Groups["ts"].Value),
                ParseWebLogicSeverity(match.Groups["sev"].Value),
                FieldExtractor.Pid(combined),
                tid: null,
                match.Groups["thread"].Value,
                FieldExtractor.User(combined),
                combined,
                message,
                stack,
                host: match.Groups["host"].Value,
                server: match.Groups["server"].Value));
            i++;
        }

        return events;
    }

    private static List<LogEvent> ParseUnknown(DiscoveredLog log, string[] lines)
    {
        var events = new List<LogEvent>();
        for (var i = 0; i < lines.Length; i++)
        {
            if (!string.IsNullOrWhiteSpace(lines[i]))
            {
                events.Add(Fallback(log, i + 1, lines[i], LogKind.Unknown));
            }
        }

        return events;
    }

    private static LogEvent Build(
        DiscoveredLog log,
        int lineNumber,
        LogKind kind,
        DateTimeOffset timestamp,
        Severity severity,
        string? pid,
        string? tid,
        string? threadName,
        string? user,
        string raw,
        string message,
        string? stack,
        string? host = null,
        string? server = null)
    {
        var haystack = string.IsNullOrEmpty(stack) ? raw : raw + "\n" + stack;
        return new LogEvent
        {
            FileName = log.FileName,
            RelativePath = log.RelativePath,
            LineNumber = lineNumber,
            Kind = kind,
            Timestamp = timestamp,
            Severity = severity,
            Pid = pid ?? FieldExtractor.Pid(haystack),
            Tid = tid,
            ThreadName = threadName,
            User = user ?? FieldExtractor.User(haystack),
            Environment = FieldExtractor.Environment(haystack),
            Host = host ?? FieldExtractor.Host(haystack),
            Server = server,
            SessionId = FieldExtractor.SessionId(haystack),
            Bsfn = FieldExtractor.Bsfn(haystack),
            ObjectName = FieldExtractor.ObjectName(haystack),
            Table = FieldExtractor.Table(haystack),
            ErrorCode = FieldExtractor.ErrorCode(haystack),
            Message = message,
            StackTrace = stack,
            Raw = raw
        };
    }

    private static LogEvent Fallback(DiscoveredLog log, int lineNumber, string raw, LogKind kind) =>
        Build(
            log,
            lineNumber,
            kind,
            DateTimeOffset.MinValue,
            FieldExtractor.SeverityFromText(raw, Severity.Info),
            FieldExtractor.Pid(raw),
            tid: null,
            threadName: null,
            FieldExtractor.User(raw),
            raw,
            raw.Trim(),
            stack: null);

    private static LogEvent CloneWithStack(LogEvent source, string stack) =>
        new()
        {
            FileName = source.FileName,
            RelativePath = source.RelativePath,
            LineNumber = source.LineNumber,
            Kind = source.Kind,
            Timestamp = source.Timestamp,
            Severity = source.Severity,
            Pid = source.Pid,
            Tid = source.Tid,
            ThreadName = source.ThreadName,
            User = source.User,
            Environment = source.Environment,
            Host = source.Host,
            Server = source.Server,
            SessionId = source.SessionId,
            Bsfn = source.Bsfn,
            ObjectName = source.ObjectName,
            Table = source.Table,
            ErrorCode = source.ErrorCode,
            Message = source.Message,
            StackTrace = stack,
            Raw = source.Raw
        };

    private static Severity ParseJasSeverity(string value) =>
        value.Trim().ToUpperInvariant() switch
        {
            "SEVERE" => Severity.Severe,
            "WARN" => Severity.Warn,
            "INFO" => Severity.Info,
            "DEBUG" => Severity.Debug,
            _ => Severity.Info
        };

    private static Severity ParseWebLogicSeverity(string value) =>
        value.Trim() switch
        {
            "Emergency" or "Critical" => Severity.Fatal,
            "Error" => Severity.Error,
            "Warning" or "Alert" => Severity.Warn,
            "Notice" or "Info" => Severity.Info,
            "Debug" => Severity.Debug,
            _ => Severity.Info
        };

    private static string? ExtractStack(string combined)
    {
        var idx = combined.IndexOf("Stack trace:", StringComparison.OrdinalIgnoreCase);
        if (idx < 0)
        {
            return null;
        }

        return combined[(idx + "Stack trace:".Length)..].Trim().TrimEnd('>');
    }

    [GeneratedRegex(@"^(?<pid>\d+)/(?<tid>\d+)\s+(?<thread>\S+)\s+(?<ts>\w{3}\s+\w{3}\s+\d{1,2}\s+\d{2}:\d{2}:\d{2}\.\d+)\s+(?<src>\S+)\s+(?<msg>.*)$", RegexOptions.CultureInvariant)]
    private static partial Regex JdeKernelLine();

    [GeneratedRegex(@"^(?<ts>\w{3}\s+\d{1,2}\s+\d{2}:\d{2}:\d{2}\.\d+)\s+\*\*\s+(?<pid>\d+)/(?<tid>\d+)\s+(?<msg>.*)$", RegexOptions.CultureInvariant)]
    private static partial Regex JdeDebugLine();

    [GeneratedRegex(@"^(?<ts>\d{1,2}\s+\w{3}\s+\d{4}\s+\d{2}:\d{2}:\d{2},\d{3})\s+\[Line [^\]]+\]\s+\[(?<sev>\w+)\s*\]\s+-\s+\[(?<comp>[^\]]+)\]\s+(?<msg>.*)$", RegexOptions.CultureInvariant)]
    private static partial Regex JasLine();

    [GeneratedRegex(@"^####<(?<ts>[^>]+)>\s+<(?<sev>[^>]+)>\s+<(?<sub>[^>]+)>\s+<(?<host>[^>]+)>\s+<(?<server>[^>]+)>\s+<(?<thread>[^>]+)>\s+<(?<user>[^>]*)>\s+<(?<txn>[^>]*)>\s+<(?<msgid>[^>]+)>\s+<(?<msg>.*)>$", RegexOptions.CultureInvariant | RegexOptions.Singleline)]
    private static partial Regex WebLogicLine();
}
