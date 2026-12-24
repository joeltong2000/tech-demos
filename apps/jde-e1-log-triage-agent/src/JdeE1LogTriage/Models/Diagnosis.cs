namespace JdeE1LogTriage.Models;

public sealed class EvidenceCitation
{
    public required string Citation { get; init; }
    public required string Excerpt { get; init; }
}

public sealed class Diagnosis
{
    public required string IncidentId { get; init; }
    public required string RootCause { get; init; }
    public required string CausalChain { get; init; }
    public required string Severity { get; init; }
    public required IReadOnlyList<EvidenceCitation> Evidence { get; init; }
    public required IReadOnlyList<string> Remediation { get; init; }
}

public sealed class AgentStep
{
    public required int Order { get; init; }
    public required string Name { get; init; }
    public required string Detail { get; init; }
}

public sealed class TriageReport
{
    public required string Mode { get; init; }
    public required DateTimeOffset GeneratedAt { get; init; }
    public required string LogDirectory { get; init; }
    public required IReadOnlyList<DiscoveredLog> Logs { get; init; }
    public required int EventCount { get; init; }
    public required IReadOnlyList<Incident> Incidents { get; init; }
    public required IReadOnlyList<Diagnosis> Diagnoses { get; init; }
    public required IReadOnlyList<AgentStep> AgentTrace { get; init; }
}
