namespace DotNet11Skills;

public sealed record CompileCheckResult(
    bool Succeeded,
    string Summary,
    string? SqlPreview);
