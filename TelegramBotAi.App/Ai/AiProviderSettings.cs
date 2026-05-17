namespace TelegramBotAi.App.Ai;

public sealed record AiProviderSettings(
    string ProviderName,
    string ApiBaseUrl,
    string ApiKey,
    string Model)
{
    public static AiProviderSettings FromName(string providerName, string apiKey)
    {
        var normalized = providerName.Trim().ToLowerInvariant();

        return normalized switch
        {
            "chatgpt" or "openai" => new AiProviderSettings("chatgpt", "https://api.openai.com/v1", apiKey, "gpt-4.1-mini"),
            "deepseek" => new AiProviderSettings("deepseek", "https://api.deepseek.com", apiKey, "deepseek-v4-pro"),
            "grok" or "xai" => new AiProviderSettings("grok", "https://api.x.ai/v1", apiKey, "grok-4.3"),
            _ => throw new InvalidOperationException("Unsupported AI provider. Use one of: chatgpt, deepseek, grok.")
        };
    }
}
