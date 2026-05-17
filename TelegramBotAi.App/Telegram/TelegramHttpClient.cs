using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace TelegramBotAi.App.Telegram;

public sealed class TelegramHttpClient : IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly HttpClient _httpClient;

    public TelegramHttpClient(string botToken)
    {
        _httpClient = new HttpClient
        {
            BaseAddress = new Uri($"https://api.telegram.org/bot{botToken}/"),
            Timeout = TimeSpan.FromSeconds(90)
        };
    }

    public async Task<IReadOnlyList<TelegramUpdate>> GetUpdatesAsync(long offset, int timeoutSeconds, CancellationToken cancellationToken)
    {
        var request = new
        {
            offset,
            timeout = timeoutSeconds,
            allowed_updates = new[] { "message" }
        };

        var response = await PostAsync<object, TelegramApiResponse<List<TelegramUpdate>>>("getUpdates", request, cancellationToken);
        return response.Result ?? [];
    }

    public Task SendMessageAsync(long chatId, string text, CancellationToken cancellationToken)
    {
        var request = new
        {
            chat_id = chatId,
            text
        };

        return PostWithoutResultAsync("sendMessage", request, cancellationToken);
    }

    public Task SendChatActionAsync(long chatId, string action, CancellationToken cancellationToken)
    {
        var request = new
        {
            chat_id = chatId,
            action
        };

        return PostWithoutResultAsync("sendChatAction", request, cancellationToken);
    }

    private async Task PostWithoutResultAsync<TRequest>(string method, TRequest request, CancellationToken cancellationToken)
    {
        _ = await PostAsync<TRequest, TelegramApiResponse<JsonElement>>(method, request, cancellationToken);
    }

    private async Task<TResponse> PostAsync<TRequest, TResponse>(string method, TRequest request, CancellationToken cancellationToken)
    {
        using var content = new StringContent(JsonSerializer.Serialize(request, JsonOptions), Encoding.UTF8, "application/json");
        using var response = await _httpClient.PostAsync(method, content, cancellationToken);
        var responseText = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"Telegram API error ({(int)response.StatusCode}): {responseText}");
        }

        var deserialized = JsonSerializer.Deserialize<TResponse>(responseText, JsonOptions);
        if (deserialized is null)
        {
            throw new InvalidOperationException("Telegram returned an empty response.");
        }

        if (deserialized is ITelegramEnvelope envelope && !envelope.Ok)
        {
            throw new InvalidOperationException($"Telegram API returned ok=false. Description: {envelope.Description}");
        }

        return deserialized;
    }

    public void Dispose()
    {
        _httpClient.Dispose();
    }
}
