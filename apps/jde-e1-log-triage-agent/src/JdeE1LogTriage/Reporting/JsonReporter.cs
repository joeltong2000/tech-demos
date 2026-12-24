using System.Text.Json;
using System.Text.Json.Serialization;
using JdeE1LogTriage.Models;

namespace JdeE1LogTriage.Reporting;

public static class JsonReporter
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() }
    };

    public static string Render(TriageReport report) => JsonSerializer.Serialize(report, Options);

    public static void Write(TriageReport report, string path) =>
        File.WriteAllText(path, Render(report));
}
