namespace DotNet11Skills;

public sealed record ModelResponse(
    string Prompt,
    IReadOnlyList<string> SkillsLoaded,
    string GeneratedCode,
    IReadOnlyList<string> ModernApisUsed,
    string Mode);

public sealed record ComparisonResult(
    ModelResponse WithoutSkills,
    ModelResponse WithSkills,
    CompileCheckResult? CompileCheck);
