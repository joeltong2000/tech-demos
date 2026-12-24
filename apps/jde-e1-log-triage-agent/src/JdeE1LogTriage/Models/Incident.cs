namespace JdeE1LogTriage.Models;

public sealed class Incident
{
    public required string Id { get; init; }
    public required string Title { get; init; }
    public required Severity Severity { get; init; }
    public required DateTimeOffset Start { get; init; }
    public required DateTimeOffset End { get; init; }
    public string? User { get; init; }
    public string? Pid { get; init; }
    public string? Bsfn { get; init; }
    public required IReadOnlyList<string> CorrelationKeys { get; init; }
    public required IReadOnlyList<LogEvent> Events { get; init; }
}
