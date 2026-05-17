using TelegramBotAi.App.Ai;

namespace TelegramBotAi.App.Configuration;

public sealed record AppConfig(
    string TelegramBotToken,
    AiProviderSettings Ai);
