namespace JdeE1LogTriage.Models;

public sealed class LogEvent
{
    public required string FileName { get; init; }
    public required string RelativePath { get; init; }
    public required int LineNumber { get; init; }
    public required LogKind Kind { get; init; }
    public required DateTimeOffset Timestamp { get; init; }
    public required Severity Severity { get; init; }
    public string? Pid { get; init; }
    public string? Tid { get; init; }
    public string? ThreadName { get; init; }
    public string? User { get; init; }
    public string? Environment { get; init; }
    public string? Host { get; init; }
    public string? Server { get; init; }
    public string? SessionId { get; init; }
    public string? Bsfn { get; init; }
    public string? ObjectName { get; init; }
    public string? Table { get; init; }
    public string? ErrorCode { get; init; }
    public required string Message { get; init; }
    public string? StackTrace { get; init; }
    public required string Raw { get; init; }

    public string Citation => $"{RelativePath}:{LineNumber}";

    public bool IsProblem =>
        Severity is Severity.Warn or Severity.Error or Severity.Severe or Severity.Fatal
        || !string.IsNullOrWhiteSpace(ErrorCode);
}
