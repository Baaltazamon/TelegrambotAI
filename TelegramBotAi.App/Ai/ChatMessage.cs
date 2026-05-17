using System.Text.Json.Serialization;

namespace TelegramBotAi.App.Ai;

public sealed record ChatMessage(
    [property: JsonPropertyName("role")] string Role,
    [property: JsonPropertyName("content")] string Content);
