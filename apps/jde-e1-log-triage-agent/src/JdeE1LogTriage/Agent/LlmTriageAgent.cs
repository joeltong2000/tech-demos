using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using JdeE1LogTriage.Diagnostics;
using JdeE1LogTriage.Models;

namespace JdeE1LogTriage.Agent;

public sealed class LlmTriageAgent
{
    private readonly LlmSettings _settings;
    private readonly HttpClient _http;

    public LlmTriageAgent(LlmSettings settings, HttpClient? http = null)
    {
        _settings = settings;
        _http = http ?? new HttpClient { Timeout = TimeSpan.FromSeconds(60) };
    }

    public async Task<IReadOnlyList<Diagnosis>> DiagnoseAsync(
        IReadOnlyList<DiscoveredLog> logs,
        IReadOnlyList<LogEvent> events,
        IReadOnlyList<Incident> incidents,
        CancellationToken cancellationToken)
    {
        var tools = new AgentTools(logs, events, incidents);
        var diagnoses = new List<Diagnosis>();
        foreach (var incident in incidents)
        {
            diagnoses.Add(await DiagnoseOneAsync(tools, incident, cancellationToken));
        }

        return diagnoses;
    }

    private async Task<Diagnosis> DiagnoseOneAsync(AgentTools tools, Incident incident, CancellationToken cancellationToken)
    {
        var messages = new JsonArray
        {
            new JsonObject
            {
                ["role"] = "system",
                ["content"] = "You are a JDE EnterpriseOne 9.2.9 CNC log triage agent. Use tools to inspect correlated incidents. Reply with JSON only: {\"rootCause\":\"...\",\"causalChain\":\"...\",\"severity\":\"...\",\"evidence\":[{\"citation\":\"file:line\",\"excerpt\":\"...\"}],\"remediation\":[\"...\"]}. Cite file:line evidence. Hosts are demo.local synthetic systems."
            },
            new JsonObject
            {
                ["role"] = "user",
                ["content"] = $"Diagnose incident {incident.Id}: {incident.Title}. Call get_incident, search_events, and lookup_runbook before answering."
            }
        };

        for (var round = 0; round < 8; round++)
        {
            var response = await ChatAsync(messages, cancellationToken);
            var choice = response["choices"]?[0]?["message"] as JsonObject
                ?? throw new InvalidOperationException("LLM response missing message.");
            messages.Add(choice.DeepClone());

            var toolCalls = choice["tool_calls"] as JsonArray;
            if (toolCalls is null || toolCalls.Count == 0)
            {
                var content = choice["content"]?.GetValue<string>() ?? "";
                return ParseDiagnosis(incident.Id, content) ?? Runbook.Diagnose(incident);
            }

            foreach (var call in toolCalls.OfType<JsonObject>())
            {
                var id = call["id"]?.GetValue<string>() ?? Guid.NewGuid().ToString("N");
                var name = call["function"]?["name"]?.GetValue<string>() ?? "";
                var args = call["function"]?["arguments"]?.GetValue<string>() ?? "{}";
                var result = tools.Invoke(name, args);
                messages.Add(new JsonObject
                {
                    ["role"] = "tool",
                    ["tool_call_id"] = id,
                    ["content"] = result
                });
            }
        }

        return Runbook.Diagnose(incident);
    }

    private async Task<JsonObject> ChatAsync(JsonArray messages, CancellationToken cancellationToken)
    {
        var payload = new JsonObject
        {
            ["model"] = _settings.Model,
            ["messages"] = messages.DeepClone(),
            ["tools"] = AgentTools.ToolSchemas(),
            ["tool_choice"] = "auto",
            ["temperature"] = 0
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, $"{_settings.BaseUrl}/chat/completions");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _settings.ApiKey);
        request.Content = new StringContent(payload.ToJsonString(), Encoding.UTF8, "application/json");
        using var response = await _http.SendAsync(request, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"LLM HTTP {(int)response.StatusCode}: {body}");
        }

        return JsonNode.Parse(body) as JsonObject
            ?? throw new InvalidOperationException("LLM returned non-object JSON.");
    }

    private static Diagnosis? ParseDiagnosis(string incidentId, string content)
    {
        var json = ExtractJson(content);
        if (json is null)
        {
            return null;
        }

        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            var evidence = new List<EvidenceCitation>();
            if (root.TryGetProperty("evidence", out var evidenceEl) && evidenceEl.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in evidenceEl.EnumerateArray())
                {
                    evidence.Add(new EvidenceCitation
                    {
                        Citation = item.GetProperty("citation").GetString() ?? "",
                        Excerpt = item.GetProperty("excerpt").GetString() ?? ""
                    });
                }
            }

            var remediation = new List<string>();
            if (root.TryGetProperty("remediation", out var remEl) && remEl.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in remEl.EnumerateArray())
                {
                    remediation.Add(item.GetString() ?? "");
                }
            }

            return new Diagnosis
            {
                IncidentId = incidentId,
                RootCause = root.GetProperty("rootCause").GetString() ?? "",
                CausalChain = root.GetProperty("causalChain").GetString() ?? "",
                Severity = root.GetProperty("severity").GetString() ?? "Severe",
                Evidence = evidence,
                Remediation = remediation
            };
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static string? ExtractJson(string content)
    {
        var start = content.IndexOf('{');
        var end = content.LastIndexOf('}');
        if (start < 0 || end <= start)
        {
            return null;
        }

        return content[start..(end + 1)];
    }
}

internal sealed class AgentTools
{
    private readonly IReadOnlyList<DiscoveredLog> _logs;
    private readonly IReadOnlyList<LogEvent> _events;
    private readonly IReadOnlyList<Incident> _incidents;

    public AgentTools(
        IReadOnlyList<DiscoveredLog> logs,
        IReadOnlyList<LogEvent> events,
        IReadOnlyList<Incident> incidents)
    {
        _logs = logs;
        _events = events;
        _incidents = incidents;
    }

    public static JsonArray ToolSchemas() =>
    [
        Tool("list_logs", "List discovered log files and identified types.", new JsonObject()),
        Tool("list_incidents", "List correlated incident summaries.", new JsonObject()),
        Tool("get_incident", "Get one incident timeline with evidence lines.", new JsonObject
        {
            ["incidentId"] = new JsonObject { ["type"] = "string" }
        }, "incidentId"),
        Tool("search_events", "Search parsed events by free text, error code, user, or PID.", new JsonObject
        {
            ["query"] = new JsonObject { ["type"] = "string" }
        }, "query"),
        Tool("lookup_runbook", "Look up a JDE / WebLogic error code in the CNC runbook.", new JsonObject
        {
            ["errorCode"] = new JsonObject { ["type"] = "string" }
        }, "errorCode")
    ];

    public string Invoke(string name, string argsJson)
    {
        using var args = JsonDocument.Parse(string.IsNullOrWhiteSpace(argsJson) ? "{}" : argsJson);
        return name switch
        {
            "list_logs" => JsonSerializer.Serialize(_logs.Select(l => new { l.RelativePath, kind = l.Kind.ToString(), l.LineCount })),
            "list_incidents" => JsonSerializer.Serialize(_incidents.Select(i => new { i.Id, i.Title, i.User, i.Pid, i.Bsfn, severity = i.Severity.ToString() })),
            "get_incident" => GetIncident(args.RootElement.GetProperty("incidentId").GetString() ?? ""),
            "search_events" => Search(args.RootElement.GetProperty("query").GetString() ?? ""),
            "lookup_runbook" => Runbook.Lookup(args.RootElement.GetProperty("errorCode").GetString() ?? ""),
            _ => $"Unknown tool {name}"
        };
    }

    private string GetIncident(string id)
    {
        var incident = _incidents.FirstOrDefault(i => i.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
        if (incident is null)
        {
            return $"Incident {id} not found.";
        }

        return JsonSerializer.Serialize(new
        {
            incident.Id,
            incident.Title,
            incident.CorrelationKeys,
            events = incident.Events.Select(e => new
            {
                e.Citation,
                ts = e.Timestamp,
                severity = e.Severity.ToString(),
                e.Pid,
                e.User,
                e.Bsfn,
                e.ErrorCode,
                e.Message
            })
        });
    }

    private string Search(string query)
    {
        var hits = _events
            .Where(e => (e.Raw + " " + e.Message + " " + (e.ErrorCode ?? "")).Contains(query, StringComparison.OrdinalIgnoreCase))
            .Take(25)
            .Select(e => new { e.Citation, e.ErrorCode, e.User, e.Pid, e.Message });
        return JsonSerializer.Serialize(hits);
    }

    private static JsonObject Tool(string name, string description, JsonObject properties, params string[] required) =>
        new()
        {
            ["type"] = "function",
            ["function"] = new JsonObject
            {
                ["name"] = name,
                ["description"] = description,
                ["parameters"] = new JsonObject
                {
                    ["type"] = "object",
                    ["properties"] = properties,
                    ["required"] = new JsonArray(required.Select(r => JsonValue.Create(r)).ToArray())
                }
            }
        };
}
