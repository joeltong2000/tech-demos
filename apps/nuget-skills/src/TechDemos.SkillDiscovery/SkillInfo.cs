namespace TechDemos.SkillDiscovery;

/// <summary>
/// A discovered agent skill packaged under <c>skills/&lt;name&gt;/SKILL.md</c>.
/// </summary>
public sealed record SkillInfo(
    string Name,
    string? Version,
    string Description,
    string PackageId,
    string PackageVersion,
    string RelativePath,
    string FullPath);
