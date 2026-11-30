using TechDemos.SkillDiscovery;

static string PackagesRoot()
{
    var env = Environment.GetEnvironmentVariable("NUGET_PACKAGES");
    if (!string.IsNullOrWhiteSpace(env))
    {
        return env;
    }

    return Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        ".nuget",
        "packages");
}

if (args.Length == 0 || args is ["-h"] or ["--help"])
{
    Console.WriteLine("DiscoverSkills — list agent skills shipped in restored NuGet packages");
    Console.WriteLine();
    Console.WriteLine("Usage:");
    Console.WriteLine("  DiscoverSkills --project <path-to.csproj>");
    Console.WriteLine("  DiscoverSkills --packages-root <dir>");
    Console.WriteLine("  DiscoverSkills --package-folder <extracted-package-dir>");
    return args.Length == 0 ? 1 : 0;
}

IReadOnlyList<SkillInfo> skills;
var packagesRoot = PackagesRoot();

switch (args[0])
{
    case "--project" when args.Length >= 2:
    {
        var projectPath = Path.GetFullPath(args[1]);
        var projectDir = Path.GetDirectoryName(projectPath)!;
        var assets = Path.Combine(projectDir, "obj", "project.assets.json");
        if (!File.Exists(assets))
        {
            Console.Error.WriteLine($"project.assets.json not found at {assets}. Run 'dotnet restore' first.");
            return 2;
        }

        skills = SkillScanner.ScanFromProjectAssets(assets, packagesRoot);
        Console.WriteLine($"## Skills from {Path.GetFileName(projectPath)}");
        break;
    }
    case "--packages-root" when args.Length >= 2:
        skills = SkillScanner.ScanPackagesRoot(Path.GetFullPath(args[1]));
        Console.WriteLine($"## Skills under {args[1]}");
        break;
    case "--package-folder" when args.Length >= 2:
        skills = SkillScanner.ScanPackageFolder(Path.GetFullPath(args[1]));
        Console.WriteLine($"## Skills in {args[1]}");
        break;
    default:
        Console.Error.WriteLine($"Unknown arguments: {string.Join(' ', args)}");
        return 1;
}

Console.WriteLine();
if (skills.Count == 0)
{
    Console.WriteLine("No skills found.");
    return 0;
}

Console.WriteLine("| Package | Pkg Ver | Skill | Skill Ver | Description |");
Console.WriteLine("| ------- | ------- | ----- | --------- | ----------- |");
foreach (var skill in skills)
{
    var desc = skill.Description.Replace("|", "/", StringComparison.Ordinal).Replace("\n", " ", StringComparison.Ordinal);
    if (desc.Length > 120)
    {
        desc = desc[..117] + "...";
    }

    Console.WriteLine(
        $"| {skill.PackageId} | {skill.PackageVersion} | {skill.Name} | {skill.Version ?? "—"} | {desc} |");
}

Console.WriteLine();
Console.WriteLine($"Found {skills.Count} skill(s).");
return 0;
