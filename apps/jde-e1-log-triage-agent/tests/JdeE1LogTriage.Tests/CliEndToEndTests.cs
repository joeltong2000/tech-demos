using System.Diagnostics;

namespace JdeE1LogTriage.Tests;

public class CliEndToEndTests
{
    [Fact]
    public async Task Cli_writes_terminal_html_and_json_reports()
    {
        var outDir = Path.Combine(Path.GetTempPath(), "jde-e1-triage-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(outDir);
        try
        {
            var project = Path.Combine(SamplePaths.AppDirectory, "src", "JdeE1LogTriage", "JdeE1LogTriage.csproj");
            var start = new ProcessStartInfo
            {
                FileName = "dotnet",
                ArgumentList =
                {
                    "run",
                    "--project",
                    project,
                    "--",
                    "--logs",
                    SamplePaths.LogsDirectory,
                    "--out",
                    outDir
                },
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false
            };
            start.Environment["OPENAI_API_KEY"] = "";
            start.Environment["DOTNET_NOLOGO"] = "1";

            using var process = Process.Start(start) ?? throw new InvalidOperationException("Failed to start CLI.");
            var stdout = await process.StandardOutput.ReadToEndAsync();
            var stderr = await process.StandardError.ReadToEndAsync();
            await process.WaitForExitAsync();

            Assert.True(process.ExitCode == 0, $"CLI failed ({process.ExitCode}): {stderr}\n{stdout}");
            Assert.Contains("INC-001", stdout, StringComparison.Ordinal);
            Assert.Contains("Root cause", stdout, StringComparison.Ordinal);
            Assert.Contains("Recommended CNC fixes", stdout, StringComparison.Ordinal);
            Assert.True(File.Exists(Path.Combine(outDir, "triage-report.html")));
            Assert.True(File.Exists(Path.Combine(outDir, "triage-report.json")));
            var html = await File.ReadAllTextAsync(Path.Combine(outDir, "triage-report.html"));
            Assert.Contains("COSE#1000", html, StringComparison.Ordinal);
            Assert.Contains("BEA-000337", html, StringComparison.Ordinal);
        }
        finally
        {
            Directory.Delete(outDir, recursive: true);
        }
    }
}
