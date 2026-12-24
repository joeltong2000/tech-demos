using JdeE1LogTriage;
using JdeE1LogTriage.Agent;
using JdeE1LogTriage.Reporting;

EnvFile.LoadIfPresent(
    Path.Combine(Directory.GetCurrentDirectory(), ".env"),
    Path.Combine(AppContext.BaseDirectory, ".env"));

var logs = GetOption(args, "--logs") ?? FindDefaultLogs();
var outputDir = GetOption(args, "--out") ?? Path.Combine(Directory.GetCurrentDirectory(), "out");

if (args.Contains("-h") || args.Contains("--help"))
{
    Console.WriteLine("JDE E1 Log Triage Agent");
    Console.WriteLine("Usage: dotnet run --project src/JdeE1LogTriage -- --logs sample-logs --out out");
    return 0;
}

if (!Directory.Exists(logs))
{
    Console.Error.WriteLine($"Log directory not found: {logs}");
    return 1;
}

Directory.CreateDirectory(outputDir);
var pipeline = new TriagePipeline();
var report = await pipeline.RunAsync(logs);
TerminalReporter.Write(report, Console.Out);

var htmlPath = Path.Combine(outputDir, "triage-report.html");
var jsonPath = Path.Combine(outputDir, "triage-report.json");
HtmlReporter.Write(report, htmlPath);
JsonReporter.Write(report, jsonPath);
Console.WriteLine();
Console.WriteLine($"HTML report: {Path.GetFullPath(htmlPath)}");
Console.WriteLine($"JSON report: {Path.GetFullPath(jsonPath)}");
return report.Incidents.Count > 0 ? 0 : 2;

static string? GetOption(string[] args, string name)
{
    for (var i = 0; i < args.Length - 1; i++)
    {
        if (args[i] == name)
        {
            return args[i + 1];
        }
    }

    return null;
}

static string FindDefaultLogs()
{
    var cwd = Path.Combine(Directory.GetCurrentDirectory(), "sample-logs");
    if (Directory.Exists(cwd))
    {
        return cwd;
    }

    var dir = new DirectoryInfo(AppContext.BaseDirectory);
    while (dir is not null)
    {
        var candidate = Path.Combine(dir.FullName, "sample-logs");
        if (Directory.Exists(candidate))
        {
            return candidate;
        }

        dir = dir.Parent;
    }

    return cwd;
}
