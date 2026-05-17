using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace TelegramBotAi.App.Ai;

public sealed class OpenCompatibleAiClient : IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly HttpClient _httpClient;
    private readonly AiProviderSettings _settings;

    public OpenCompatibleAiClient(AiProviderSettings settings)
    {
        _settings = settings;
        _httpClient = new HttpClient
        {
            BaseAddress = new Uri(settings.ApiBaseUrl.TrimEnd('/') + "/"),
            Timeout = TimeSpan.FromSeconds(120)
        };

        _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", settings.ApiKey);
    }

    public async Task<string> GetResponseAsync(IReadOnlyList<ChatMessage> messages, CancellationToken cancellationToken)
    {
        var request = new ChatCompletionRequest(_settings.Model, messages, 0.7);
        using var content = new StringContent(JsonSerializer.Serialize(request, JsonOptions), Encoding.UTF8, "application/json");
        using var response = await _httpClient.PostAsync("chat/completions", content, cancellationToken);

        var responseText = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"AI API error ({(int)response.StatusCode}): {responseText}");
        }

        var completion = JsonSerializer.Deserialize<ChatCompletionResponse>(responseText, JsonOptions)
            ?? throw new InvalidOperationException("Empty AI response.");

        var message = completion.Choices.FirstOrDefault()?.Message?.Content;
        if (string.IsNullOrWhiteSpace(message))
        {
            throw new InvalidOperationException("AI returned an empty message.");
        }

        return message.Trim();
    }

    public void Dispose()
    {
        _httpClient.Dispose();
    }

    private sealed record ChatCompletionRequest(
        [property: JsonPropertyName("model")] string Model,
        [property: JsonPropertyName("messages")] IReadOnlyList<ChatMessage> Messages,
        [property: JsonPropertyName("temperature")] double Temperature);

    private sealed record ChatCompletionResponse(
        [property: JsonPropertyName("choices")] IReadOnlyList<ChatChoice> Choices);

    private sealed record ChatChoice(
        [property: JsonPropertyName("message")] ChatCompletionMessage Message);

    private sealed record ChatCompletionMessage(
        [property: JsonPropertyName("content")] string Content);
}
