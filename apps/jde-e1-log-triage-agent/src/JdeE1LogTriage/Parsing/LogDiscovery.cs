using System.Text.RegularExpressions;
using JdeE1LogTriage.Models;

namespace JdeE1LogTriage.Parsing;

public static partial class LogDiscovery
{
    public static IReadOnlyList<DiscoveredLog> Discover(string logDirectory)
    {
        if (!Directory.Exists(logDirectory))
        {
            throw new DirectoryNotFoundException($"Log directory not found: {logDirectory}");
        }

        var root = Path.GetFullPath(logDirectory);
        return Directory.EnumerateFiles(root, "*.log", SearchOption.AllDirectories)
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
            .Select(path =>
            {
                var relative = Path.GetRelativePath(root, path).Replace('\\', '/');
                var fileName = Path.GetFileName(path);
                return new DiscoveredLog
                {
                    FullPath = path,
                    RelativePath = relative,
                    FileName = fileName,
                    Kind = Identify(fileName),
                    LineCount = File.ReadLines(path).Count()
                };
            })
            .ToList();
    }

    public static LogKind Identify(string fileName)
    {
        if (JdeKernelName().IsMatch(fileName))
        {
            return LogKind.JdeKernel;
        }

        if (JdeDebugName().IsMatch(fileName))
        {
            return LogKind.JdeDebug;
        }

        if (fileName.StartsWith("e1root", StringComparison.OrdinalIgnoreCase))
        {
            return LogKind.JasRoot;
        }

        if (fileName.Equals("AdminServer.log", StringComparison.OrdinalIgnoreCase))
        {
            return LogKind.WebLogicAdmin;
        }

        if (fileName.StartsWith("JAS_", StringComparison.OrdinalIgnoreCase)
            || fileName.Contains("weblogic", StringComparison.OrdinalIgnoreCase))
        {
            return LogKind.WebLogicManaged;
        }

        return LogKind.Unknown;
    }

    [GeneratedRegex(@"^jde_\d+\.log$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex JdeKernelName();

    [GeneratedRegex(@"^jdedebug_\d+\.log$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex JdeDebugName();
}
