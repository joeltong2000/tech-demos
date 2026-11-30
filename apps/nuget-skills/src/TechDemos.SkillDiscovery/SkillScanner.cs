namespace TechDemos.SkillDiscovery;

/// <summary>
/// Discovers <c>skills/*/SKILL.md</c> files in restored NuGet package folders,
/// matching the layout shown in the .NET Blog NuGet-skills post.
/// </summary>
public static class SkillScanner
{
    /// <summary>
    /// Scans a NuGet global-packages style root (id/version/…) for skills.
    /// </summary>
    public static IReadOnlyList<SkillInfo> ScanPackagesRoot(string packagesRoot)
    {
        if (string.IsNullOrWhiteSpace(packagesRoot) || !Directory.Exists(packagesRoot))
        {
            return [];
        }

        var results = new List<SkillInfo>();
        foreach (var packageDir in Directory.EnumerateDirectories(packagesRoot))
        {
            var packageId = Path.GetFileName(packageDir);
            foreach (var versionDir in Directory.EnumerateDirectories(packageDir))
            {
                var packageVersion = Path.GetFileName(versionDir);
                results.AddRange(ScanPackageFolder(versionDir, packageId, packageVersion));
            }
        }

        return results
            .OrderBy(s => s.PackageId, StringComparer.OrdinalIgnoreCase)
            .ThenBy(s => s.PackageVersion, StringComparer.OrdinalIgnoreCase)
            .ThenBy(s => s.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    /// <summary>
    /// Scans a single extracted package folder (the version directory).
    /// </summary>
    public static IReadOnlyList<SkillInfo> ScanPackageFolder(
        string packageFolder,
        string? packageId = null,
        string? packageVersion = null)
    {
        if (string.IsNullOrWhiteSpace(packageFolder) || !Directory.Exists(packageFolder))
        {
            return [];
        }

        packageId ??= Path.GetFileName(Path.GetDirectoryName(packageFolder)!) ?? "unknown";
        packageVersion ??= Path.GetFileName(packageFolder);

        var skillsRoot = Path.Combine(packageFolder, "skills");
        if (!Directory.Exists(skillsRoot))
        {
            return [];
        }

        var results = new List<SkillInfo>();
        foreach (var skillDir in Directory.EnumerateDirectories(skillsRoot))
        {
            var skillFile = Path.Combine(skillDir, "SKILL.md");
            if (!File.Exists(skillFile))
            {
                continue;
            }

            var markdown = File.ReadAllText(skillFile);
            if (!SkillFrontmatterParser.TryParse(markdown, out var name, out var version, out var description))
            {
                continue;
            }

            var folderName = Path.GetFileName(skillDir);
            var resolvedName = string.IsNullOrWhiteSpace(name) ? folderName : name!;
            var relative = Path.Combine("skills", folderName, "SKILL.md").Replace('\\', '/');

            results.Add(new SkillInfo(
                Name: resolvedName,
                Version: version,
                Description: description ?? string.Empty,
                PackageId: packageId,
                PackageVersion: packageVersion,
                RelativePath: relative,
                FullPath: skillFile));
        }

        return results;
    }

    /// <summary>
    /// Finds skills for packages listed in a <c>project.assets.json</c> file by
    /// resolving each library against <paramref name="packagesRoot"/>.
    /// </summary>
    public static IReadOnlyList<SkillInfo> ScanFromProjectAssets(string projectAssetsPath, string packagesRoot)
    {
        if (!File.Exists(projectAssetsPath) || !Directory.Exists(packagesRoot))
        {
            return [];
        }

        var json = File.ReadAllText(projectAssetsPath);
        var results = new List<SkillInfo>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // Libraries are keyed as "PackageId/Version"
        const string marker = "\"libraries\"";
        var librariesIndex = json.IndexOf(marker, StringComparison.Ordinal);
        if (librariesIndex < 0)
        {
            return [];
        }

        foreach (var match in EnumerateLibraryKeys(json, librariesIndex))
        {
            var slash = match.IndexOf('/');
            if (slash <= 0)
            {
                continue;
            }

            var id = match[..slash];
            var version = match[(slash + 1)..];
            var key = $"{id}/{version}";
            if (!seen.Add(key))
            {
                continue;
            }

            var folder = Path.Combine(packagesRoot, id.ToLowerInvariant(), version);
            results.AddRange(ScanPackageFolder(folder, id, version));
        }

        return results
            .OrderBy(s => s.PackageId, StringComparer.OrdinalIgnoreCase)
            .ThenBy(s => s.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static IEnumerable<string> EnumerateLibraryKeys(string json, int fromIndex)
    {
        // Lightweight scan for "PackageId/Version": { inside the libraries object.
        var i = fromIndex;
        while (i < json.Length)
        {
            var quote = json.IndexOf('"', i);
            if (quote < 0)
            {
                yield break;
            }

            var end = json.IndexOf('"', quote + 1);
            if (end < 0)
            {
                yield break;
            }

            var key = json[(quote + 1)..end];
            i = end + 1;

            if (key.Contains('/') && !key.Contains('\\') && LookAheadIsObject(json, i))
            {
                yield return key;
            }
        }
    }

    private static bool LookAheadIsObject(string json, int index)
    {
        while (index < json.Length && char.IsWhiteSpace(json[index]))
        {
            index++;
        }

        if (index >= json.Length || json[index] != ':')
        {
            return false;
        }

        index++;
        while (index < json.Length && char.IsWhiteSpace(json[index]))
        {
            index++;
        }

        return index < json.Length && json[index] == '{';
    }
}
