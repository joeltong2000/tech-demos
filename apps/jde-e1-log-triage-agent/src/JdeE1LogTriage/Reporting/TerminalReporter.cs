using JdeE1LogTriage.Models;

namespace JdeE1LogTriage.Reporting;

public static class TerminalReporter
{
    public static void Write(TriageReport report, TextWriter output)
    {
        output.WriteLine("JDE E1 Log Triage Agent  |  Tools 9.2.9  |  WebLogic JAS");
        output.WriteLine($"Mode: {report.Mode}    Logs: {report.Logs.Count}    Events: {report.EventCount}    Incidents: {report.Incidents.Count}");
        output.WriteLine($"Directory: {report.LogDirectory}");
        output.WriteLine(new string('=', 78));

        foreach (var step in report.AgentTrace)
        {
            output.WriteLine($"[{step.Order}/5] {step.Name,-10} {step.Detail}");
        }

        output.WriteLine(new string('=', 78));

        foreach (var incident in report.Incidents)
        {
            var diagnosis = report.Diagnoses.First(d => d.IncidentId == incident.Id);
            output.WriteLine();
            output.WriteLine($"{incident.Id}  {incident.Title}");
            output.WriteLine($"Severity: {diagnosis.Severity}    Window: {incident.Start:yyyy-MM-dd HH:mm:ss} -> {incident.End:HH:mm:ss} EST");
            output.WriteLine($"Keys: {string.Join(", ", incident.CorrelationKeys)}");
            output.WriteLine();
            output.WriteLine("Root cause");
            output.WriteLine(Wrap(diagnosis.RootCause));
            output.WriteLine();
            output.WriteLine("Causal chain");
            output.WriteLine(Wrap(diagnosis.CausalChain));
            output.WriteLine();
            output.WriteLine("Correlated timeline");
            foreach (var ev in incident.Events.Where(e => e.IsProblem || e.Kind == LogKind.JdeDebug).Take(18))
            {
                output.WriteLine($"  {ev.Timestamp:HH:mm:ss.fff}  {ev.Citation,-32}  {ev.ErrorCode ?? ev.Severity.ToString(),-22}  {Trim(ev.Message, 70)}");
            }

            output.WriteLine();
            output.WriteLine("Evidence");
            foreach (var evidence in diagnosis.Evidence)
            {
                output.WriteLine($"  {evidence.Citation}  {evidence.Excerpt}");
            }

            output.WriteLine();
            output.WriteLine("Recommended CNC fixes");
            var n = 1;
            foreach (var fix in diagnosis.Remediation)
            {
                output.WriteLine($"  {n}. {fix}");
                n++;
            }

            output.WriteLine(new string('-', 78));
        }
    }

    private static string Trim(string value, int max) =>
        value.Length <= max ? value : value[..(max - 1)] + "…";

    private static string Wrap(string value) => value;
}
