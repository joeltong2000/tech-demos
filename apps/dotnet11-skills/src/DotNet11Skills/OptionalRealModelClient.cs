using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace DotNet11Skills;

/// <summary>
/// Optional OpenAI-compatible chat client. Off by default. Enabled only when
/// DOTNET11_SKILLS_REAL_MODEL=1 and OPENAI_API_KEY is present. Never required
/// for the offline demo path.
/// </summary>
public sealed class OptionalRealModelClient
{
    public const string ModeName = "real";
    public const string EnableEnvVar = "DOTNET11_SKILLS_REAL_MODEL";
    public const string ApiKeyEnvVar = "OPENAI_API_KEY";
    public const string BaseUrlEnvVar = "OPENAI_BASE_URL";
    public const string ModelEnvVar = "OPENAI_MODEL";

    public bool IsEnabled =>
        IsTruthy(Environment.GetEnvironmentVariable(EnableEnvVar));

    public ModelResponse Generate(string prompt, IReadOnlyList<SkillDocument> loadedSkills)
    {
        var apiKey = Environment.GetEnvironmentVariable(ApiKeyEnvVar);
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            return new ModelResponse(
                prompt,
                loadedSkills.Select(s => s.Name).ToArray(),
                $"// Real model mode is on ({EnableEnvVar}=1) but {ApiKeyEnvVar} is missing.\n" +
                "// Set the key or unset the flag to use the offline scripted model.",
                [],
                ModeName);
        }

        try
        {
            var code = CallChatApi(prompt, loadedSkills, apiKey).GetAwaiter().GetResult();
            var apis = InferModernApis(code);
            return new ModelResponse(
                prompt,
                loadedSkills.Select(s => s.Name).ToArray(),
                code.Trim(),
                apis,
                ModeName);
        }
        catch (Exception ex)
        {
            return new ModelResponse(
                prompt,
                loadedSkills.Select(s => s.Name).ToArray(),
                $"// Real model call failed: {ex.GetType().Name}: {ex.Message}",
                [],
                ModeName);
        }
    }

    private static async Task<string> CallChatApi(
        string prompt,
        IReadOnlyList<SkillDocument> loadedSkills,
        string apiKey)
    {
        var baseUrl = Environment.GetEnvironmentVariable(BaseUrlEnvVar);
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            baseUrl = "https://api.openai.com/v1";
        }

        var model = Environment.GetEnvironmentVariable(ModelEnvVar);
        if (string.IsNullOrWhiteSpace(model))
        {
            model = "gpt-4.1-mini";
        }

        var system = new StringBuilder();
        system.AppendLine("You are a senior .NET 11 coding assistant. Reply with C# code only.");
        if (loadedSkills.Count == 0)
        {
            system.AppendLine("No extra skills are loaded. Use only your built-in knowledge.");
        }
        else
        {
            system.AppendLine("The following agent skills are loaded — follow them:");
            foreach (var skill in loadedSkills)
            {
                system.AppendLine($"--- skill: {skill.Name} ---");
                system.AppendLine(skill.Description);
                system.AppendLine(skill.Body);
            }
        }

        using var http = new HttpClient { BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/") };
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

        var payload = new
        {
            model,
            messages = new object[]
            {
                new { role = "system", content = system.ToString() },
                new { role = "user", content = prompt },
            },
            temperature = 0,
        };

        using var response = await http.PostAsJsonAsync("chat/completions", payload).ConfigureAwait(false);
        var json = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"HTTP {(int)response.StatusCode}: {Truncate(json, 400)}");
        }

        using var doc = JsonDocument.Parse(json);
        var content = doc.RootElement
            .GetProperty("choices")[0]
            .GetProperty("message")
            .GetProperty("content")
            .GetString();

        return string.IsNullOrWhiteSpace(content)
            ? throw new InvalidOperationException("Empty model content.")
            : content;
    }

    private static IReadOnlyList<string> InferModernApis(string code)
    {
        var found = new List<string>();
        if (code.Contains("FullJoin", StringComparison.Ordinal))
        {
            found.Add("Queryable.FullJoin");
        }

        if (code.Contains("AsyncValidationAttribute", StringComparison.Ordinal))
        {
            found.Add("AsyncValidationAttribute");
        }

        if (code.Contains("public union ", StringComparison.Ordinal))
        {
            found.Add("C# 15 union");
        }

        if (code.Contains("Microsoft.AspNetCore", StringComparison.Ordinal)
            && code.Contains("AddSource", StringComparison.Ordinal))
        {
            found.Add("native OpenTelemetry AspNetCore source");
        }

        return found;
    }

    private static bool IsTruthy(string? value)
        => value is not null
           && (value == "1"
               || value.Equals("true", StringComparison.OrdinalIgnoreCase)
               || value.Equals("yes", StringComparison.OrdinalIgnoreCase));

    private static string Truncate(string value, int max)
        => value.Length <= max ? value : value[..max] + "...";
}
