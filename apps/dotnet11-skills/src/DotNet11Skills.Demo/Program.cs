using DotNet11Skills;

var appRoot = FindAppRoot(AppContext.BaseDirectory);
var skillsRoot = Path.Combine(appRoot, "skills");

var catalog = SkillLoader.LoadFromDirectory(skillsRoot);
var prompt = args.Length > 0
    ? string.Join(' ', args)
    : DemoPrompts.FullOuterJoin;

var runner = new ComparisonRunner();
var result = runner.Run(prompt, catalog, enableSkills: true, runCompileCheck: true);
Console.WriteLine(ComparisonFormatter.Format(result));

return result.CompileCheck is { Succeeded: false } ? 2 : 0;

static string FindAppRoot(string start)
{
    var dir = new DirectoryInfo(start);
    while (dir is not null)
    {
        var skills = Path.Combine(dir.FullName, "skills");
        var marker = Path.Combine(dir.FullName, "PLAN.md");
        if (Directory.Exists(skills) && File.Exists(marker))
        {
            return dir.FullName;
        }

        dir = dir.Parent;
    }

    // Fallback: apps/dotnet11-skills relative to the repo layout when running via `dotnet run`.
    var fromCwd = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory()));
    if (Directory.Exists(Path.Combine(fromCwd, "skills")))
    {
        return fromCwd;
    }

    throw new DirectoryNotFoundException(
        "Could not locate apps/dotnet11-skills (expected a skills/ folder next to PLAN.md).");
}
