namespace JdeE1LogTriage.Agent;

public sealed class LlmSettings
{
    public required bool Enabled { get; init; }
    public required string ApiKey { get; init; }
    public required string BaseUrl { get; init; }
    public required string Model { get; init; }

    public static LlmSettings FromEnvironment()
    {
        var key = Environment.GetEnvironmentVariable("OPENAI_API_KEY") ?? "";
        var baseUrl = Environment.GetEnvironmentVariable("OPENAI_BASE_URL");
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            baseUrl = "https://api.openai.com/v1";
        }

        var model = Environment.GetEnvironmentVariable("OPENAI_CHAT_MODEL_ID");
        if (string.IsNullOrWhiteSpace(model))
        {
            model = "gpt-4o-mini";
        }

        return new LlmSettings
        {
            Enabled = !string.IsNullOrWhiteSpace(key),
            ApiKey = key,
            BaseUrl = baseUrl.TrimEnd('/'),
            Model = model
        };
    }
}
