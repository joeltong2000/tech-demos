namespace JdeE1LogTriage.Tests;

internal static class SamplePaths
{
    public static string LogsDirectory
    {
        get
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir is not null)
            {
                var candidate = Path.Combine(dir.FullName, "sample-logs");
                if (Directory.Exists(candidate))
                {
                    return candidate;
                }

                var nested = Path.Combine(dir.FullName, "apps", "jde-e1-log-triage-agent", "sample-logs");
                if (Directory.Exists(nested))
                {
                    return nested;
                }

                dir = dir.Parent;
            }

            throw new DirectoryNotFoundException("sample-logs directory not found.");
        }
    }

    public static string AppDirectory => Directory.GetParent(LogsDirectory)!.FullName;
}
