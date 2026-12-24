using JdeE1LogTriage.Agent;
using JdeE1LogTriage.Correlation;
using JdeE1LogTriage.Diagnostics;
using JdeE1LogTriage.Parsing;
using JdeE1LogTriage.Reporting;

namespace JdeE1LogTriage.Tests;

public class CorrelationAndTriageTests
{
    [Fact]
    public void Correlates_three_cross_file_incidents()
    {
        var logs = LogDiscovery.Discover(SamplePaths.LogsDirectory);
        var events = LogParser.ParseAll(logs);
        var incidents = IncidentCorrelator.Correlate(events);

        Assert.Equal(3, incidents.Count);

        var deadlock = Assert.Single(incidents, i => i.Title.Contains("deadlock", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(deadlock.Events, e => e.FileName == "jde_10482.log");
        Assert.Contains(deadlock.Events, e => e.FileName == "jdedebug_10482.log");
        Assert.Contains(deadlock.Events, e => e.FileName == "e1root_0.log" && e.ErrorCode == "COSE#1000");
        Assert.Contains(deadlock.Events, e => e.FileName == "JAS_MS1.log" && e.ErrorCode == "BEA-000337");

        var crash = Assert.Single(incidents, i => i.Title.Contains("zombie", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(crash.Events, e => e.FileName == "jde_10501.log" && e.ErrorCode == "COB0000001");
        Assert.Contains(crash.Events, e => e.FileName == "e1root_0.log" && e.ErrorCode == "COSE#1017");

        var ube = Assert.Single(incidents, i => i.Title.Contains("R42565", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(ube.Events, e => e.FileName == "jde_22018.log");
        Assert.Contains(ube.Events, e => e.FileName == "e1root_0.log" && e.ErrorCode == "JDBMaxPoolSizeException");
        Assert.Contains(ube.Events, e => e.FileName == "AdminServer.log");
    }

    [Fact]
    public void Offline_runbook_cites_evidence_and_cnc_fixes()
    {
        var logs = LogDiscovery.Discover(SamplePaths.LogsDirectory);
        var incidents = IncidentCorrelator.Correlate(LogParser.ParseAll(logs));
        var diagnoses = incidents.Select(Runbook.Diagnose).ToList();

        Assert.Equal(3, diagnoses.Count);
        Assert.All(diagnoses, d =>
        {
            Assert.False(string.IsNullOrWhiteSpace(d.RootCause));
            Assert.NotEmpty(d.Evidence);
            Assert.NotEmpty(d.Remediation);
            Assert.All(d.Evidence, e => Assert.Contains(':', e.Citation));
        });

        Assert.Contains(diagnoses, d => d.RootCause.Contains("ORA-00060", StringComparison.Ordinal));
        Assert.Contains(diagnoses, d => d.RootCause.Contains("COB0000001", StringComparison.Ordinal));
        Assert.Contains(diagnoses, d => d.RootCause.Contains("JDBMaxPoolSizeException", StringComparison.Ordinal));
        Assert.Contains(diagnoses.SelectMany(d => d.Remediation), r => r.Contains("Server Manager", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Pipeline_runs_offline_without_api_key()
    {
        var previous = Environment.GetEnvironmentVariable("OPENAI_API_KEY");
        Environment.SetEnvironmentVariable("OPENAI_API_KEY", null);
        try
        {
            var report = await new TriagePipeline().RunAsync(SamplePaths.LogsDirectory);
            Assert.Equal("offline", report.Mode);
            Assert.Equal(3, report.Incidents.Count);
            Assert.Equal(5, report.AgentTrace.Count);
            var html = HtmlReporter.Render(report);
            Assert.Contains("user-select:text", html, StringComparison.Ordinal);
            Assert.DoesNotContain("user-select: none", html, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("INC-001", html, StringComparison.Ordinal);
            var json = JsonReporter.Render(report);
            Assert.Contains("\"mode\": \"offline\"", json, StringComparison.Ordinal);
        }
        finally
        {
            Environment.SetEnvironmentVariable("OPENAI_API_KEY", previous);
        }
    }
}
