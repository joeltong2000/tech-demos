using System.Net;
using System.Text;
using JdeE1LogTriage.Models;

namespace JdeE1LogTriage.Reporting;

public static class HtmlReporter
{
    public static string Render(TriageReport report)
    {
        var sb = new StringBuilder();
        sb.AppendLine("<!DOCTYPE html>");
        sb.AppendLine("<html lang=\"en\"><head><meta charset=\"utf-8\"/>");
        sb.AppendLine("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\"/>");
        sb.AppendLine("<title>JDE E1 Log Triage Report</title>");
        sb.AppendLine("<style>");
        sb.AppendLine("html,body{margin:0;padding:0;background:#0f1720;color:#e8eef5;font:15px/1.45 Segoe UI,Helvetica,Arial,sans-serif;}");
        sb.AppendLine("*{user-select:text;-webkit-user-select:text;}");
        sb.AppendLine("main{max-width:1280px;margin:0 auto;padding:28px 22px 60px;}");
        sb.AppendLine("h1{font-size:26px;margin:0 0 6px;} h2{font-size:20px;margin:28px 0 8px;color:#f3c969;}");
        sb.AppendLine(".meta{color:#9fb0c3;margin-bottom:18px;}");
        sb.AppendLine(".card{background:#182433;border:1px solid #2b3d52;border-radius:10px;padding:16px 18px;margin:16px 0;}");
        sb.AppendLine(".sev{display:inline-block;padding:2px 8px;border-radius:999px;background:#7a2e2e;color:#ffd7d7;font-size:12px;}");
        sb.AppendLine("table{width:100%;border-collapse:collapse;font-size:13px;}");
        sb.AppendLine("th,td{border-bottom:1px solid #2b3d52;padding:6px 8px;text-align:left;vertical-align:top;}");
        sb.AppendLine("table.logs td:first-child,table.logs td:nth-child(2){white-space:nowrap;}");
        sb.AppendLine("table.timeline{table-layout:fixed;}");
        sb.AppendLine("table.timeline th.time,table.timeline td.time{width:92px;white-space:nowrap;}");
        sb.AppendLine("table.timeline th.cite,table.timeline td.cite{width:240px;white-space:nowrap;}");
        sb.AppendLine("table.timeline th.code,table.timeline td.code{width:170px;}");
        sb.AppendLine("table.timeline th.msg,table.timeline td.msg{overflow-wrap:break-word;}");
        sb.AppendLine(".card{overflow:hidden;}");
        sb.AppendLine("code,pre{font-family:Consolas,Menlo,monospace;background:#101820;padding:1px 4px;border-radius:4px;}");
        sb.AppendLine("ol,ul{padding-left:20px;} .step{color:#b7c6d6;}");
        sb.AppendLine("</style></head><body><main>");
        sb.AppendLine("<h1>JDE E1 Log Triage Report</h1>");
        sb.AppendLine($"<div class=\"meta\">Tools 9.2.9 &nbsp;|&nbsp; Enterprise E1ENT01.demo.local &nbsp;|&nbsp; JAS E1JAS01.demo.local &nbsp;|&nbsp; Mode <code>{Enc(report.Mode)}</code> &nbsp;|&nbsp; {report.Logs.Count} logs, {report.EventCount} events, {report.Incidents.Count} incidents</div>");

        sb.AppendLine("<div class=\"card\"><strong>Agent trace</strong><ol>");
        foreach (var step in report.AgentTrace)
        {
            sb.AppendLine($"<li class=\"step\"><code>{Enc(step.Name)}</code> — {Enc(step.Detail)}</li>");
        }

        sb.AppendLine("</ol></div>");

        sb.AppendLine("<div class=\"card\"><strong>Discovered logs</strong><table class=\"logs\"><thead><tr><th>File</th><th>Type</th><th>Lines</th></tr></thead><tbody>");
        foreach (var log in report.Logs)
        {
            sb.AppendLine($"<tr><td><code>{Enc(log.RelativePath)}</code></td><td>{Enc(log.Kind.ToString())}</td><td>{log.LineCount}</td></tr>");
        }

        sb.AppendLine("</tbody></table></div>");

        foreach (var incident in report.Incidents)
        {
            var diagnosis = report.Diagnoses.First(d => d.IncidentId == incident.Id);
            sb.AppendLine("<div class=\"card\">");
            sb.AppendLine($"<h2>{Enc(incident.Id)} — {Enc(incident.Title)}</h2>");
            sb.AppendLine($"<div><span class=\"sev\">{Enc(diagnosis.Severity)}</span> &nbsp; {incident.Start:yyyy-MM-dd HH:mm:ss} → {incident.End:HH:mm:ss} EST</div>");
            sb.AppendLine($"<p><strong>Keys:</strong> {Enc(string.Join(", ", incident.CorrelationKeys))}</p>");
            sb.AppendLine($"<p><strong>Root cause.</strong> {Enc(diagnosis.RootCause)}</p>");
            sb.AppendLine($"<p><strong>Causal chain.</strong> {Enc(diagnosis.CausalChain)}</p>");
            sb.AppendLine("<p><strong>Correlated timeline</strong></p><table class=\"timeline\"><thead><tr><th class=\"time\">Time</th><th class=\"cite\">Citation</th><th class=\"code\">Code</th><th class=\"msg\">Message</th></tr></thead><tbody>");
            foreach (var ev in incident.Events.Where(e => e.IsProblem || e.Kind == LogKind.JdeDebug).Take(24))
            {
                sb.AppendLine($"<tr><td class=\"time\">{ev.Timestamp:HH:mm:ss.fff}</td><td class=\"cite\"><code>{Enc(ev.Citation)}</code></td><td class=\"code\">{Enc(ev.ErrorCode ?? ev.Severity.ToString())}</td><td class=\"msg\">{Enc(ev.Message)}</td></tr>");
            }

            sb.AppendLine("</tbody></table>");
            sb.AppendLine("<p><strong>Evidence</strong></p><ul>");
            foreach (var evidence in diagnosis.Evidence)
            {
                sb.AppendLine($"<li><code>{Enc(evidence.Citation)}</code> — {Enc(evidence.Excerpt)}</li>");
            }

            sb.AppendLine("</ul><p><strong>Recommended CNC fixes</strong></p><ol>");
            foreach (var fix in diagnosis.Remediation)
            {
                sb.AppendLine($"<li>{Enc(fix)}</li>");
            }

            sb.AppendLine("</ol></div>");
        }

        sb.AppendLine("</main></body></html>");
        return sb.ToString();
    }

    public static void Write(TriageReport report, string path) =>
        File.WriteAllText(path, Render(report));

    private static string Enc(string value) => WebUtility.HtmlEncode(value);
}
