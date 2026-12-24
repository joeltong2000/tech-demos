namespace JdeE1LogTriage.Models;

public sealed class DiscoveredLog
{
    public required string FullPath { get; init; }
    public required string RelativePath { get; init; }
    public required string FileName { get; init; }
    public required LogKind Kind { get; init; }
    public required int LineCount { get; init; }
}
