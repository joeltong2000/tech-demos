using JdeE1LogTriage.Correlation;
using JdeE1LogTriage.Diagnostics;
using JdeE1LogTriage.Models;
using JdeE1LogTriage.Parsing;

namespace JdeE1LogTriage.Agent;

public sealed class TriagePipeline
{
    public async Task<TriageReport> RunAsync(string logDirectory, CancellationToken cancellationToken = default)
    {
        var steps = new List<AgentStep>();
        var logs = LogDiscovery.Discover(logDirectory);
        steps.Add(new AgentStep
        {
            Order = 1,
            Name = "discover",
            Detail = $"Found {logs.Count} log files: {string.Join(", ", logs.Select(l => $"{l.RelativePath} ({l.Kind})"))}"
        });

        var events = LogParser.ParseAll(logs);
        steps.Add(new AgentStep
        {
            Order = 2,
            Name = "parse",
            Detail = $"Extracted {events.Count} structured events with timestamps, PID/TID, user, BSFN, and error codes."
        });

        var incidents = IncidentCorrelator.Correlate(events);
        steps.Add(new AgentStep
        {
            Order = 3,
            Name = "correlate",
            Detail = $"Built {incidents.Count} cross-file incident timelines using time window, PID, user/session, and BSFN/error signature."
        });

        var llm = LlmSettings.FromEnvironment();
        IReadOnlyList<Diagnosis> diagnoses;
        string mode;
        if (llm.Enabled)
        {
            try
            {
                diagnoses = await new LlmTriageAgent(llm).DiagnoseAsync(logs, events, incidents, cancellationToken);
                mode = $"llm:{llm.Model}";
                steps.Add(new AgentStep
                {
                    Order = 4,
                    Name = "diagnose",
                    Detail = $"Live tool-calling agent ({llm.Model}) synthesized root cause and CNC remediation."
                });
            }
            catch (Exception ex)
            {
                diagnoses = incidents.Select(Runbook.Diagnose).ToList();
                mode = "offline-fallback";
                steps.Add(new AgentStep
                {
                    Order = 4,
                    Name = "diagnose",
                    Detail = $"LLM agent failed ({ex.Message}); used the offline JDE 9.2.9 + WebLogic runbook."
                });
            }
        }
        else
        {
            diagnoses = incidents.Select(Runbook.Diagnose).ToList();
            mode = "offline";
            steps.Add(new AgentStep
            {
                Order = 4,
                Name = "diagnose",
                Detail = "Offline runbook agent explained root cause, causal chain, evidence citations, and CNC remediation."
            });
        }

        steps.Add(new AgentStep
        {
            Order = 5,
            Name = "recommend",
            Detail = $"Wrote diagnoses for {diagnoses.Count} incidents."
        });

        return new TriageReport
        {
            Mode = mode,
            GeneratedAt = DateTimeOffset.Now,
            LogDirectory = Path.GetFullPath(logDirectory),
            Logs = logs,
            EventCount = events.Count,
            Incidents = incidents,
            Diagnoses = diagnoses,
            AgentTrace = steps
        };
    }
}
