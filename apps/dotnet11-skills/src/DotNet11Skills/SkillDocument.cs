namespace DotNet11Skills;

public sealed record SkillDocument(
    string Name,
    string Description,
    string Body,
    string SourcePath);