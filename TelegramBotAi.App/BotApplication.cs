using System.Collections.Concurrent;
using TelegramBotAi.App.Ai;
using TelegramBotAi.App.Configuration;
using TelegramBotAi.App.Localization;
using TelegramBotAi.App.Telegram;

namespace TelegramBotAi.App;

public sealed class BotApplication
{
    private const int HistoryMessageLimit = 12;
    private const string SystemPrompt = "You are a helpful assistant inside a Telegram bot. Answer clearly, briefly, and in the user's language when possible.";
    private static readonly string[] GroupPrefixes = ["AI:", "AI "];

    private readonly TelegramHttpClient _telegramClient;
    private readonly OpenCompatibleAiClient _aiClient;
    private readonly LocalizationService _localization;
    private readonly AppConfig _config;
    private readonly ConcurrentDictionary<long, ChatState> _chatStates = new();

    public BotApplication(
        TelegramHttpClient telegramClient,
        OpenCompatibleAiClient aiClient,
        LocalizationService localization,
        AppConfig config)
    {
        _telegramClient = telegramClient;
        _aiClient = aiClient;
        _localization = localization;
        _config = config;
    }

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        long offset = 0;

        while (!cancellationToken.IsCancellationRequested)
        {
            IReadOnlyList<TelegramUpdate> updates;

            try
            {
                updates = await _telegramClient.GetUpdatesAsync(offset, timeoutSeconds: 30, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception exception)
            {
                Console.WriteLine($"Telegram polling error: {exception.Message}");
                await Task.Delay(TimeSpan.FromSeconds(3), cancellationToken);
                continue;
            }

            foreach (var update in updates)
            {
                offset = update.UpdateId + 1;
                await HandleUpdateAsync(update, cancellationToken);
            }
        }
    }

    private async Task HandleUpdateAsync(TelegramUpdate update, CancellationToken cancellationToken)
    {
        var message = update.Message;
        if (message?.Chat is null)
        {
            return;
        }

        var state = _chatStates.GetOrAdd(message.Chat.Id, _ => new ChatState(DetectLanguage(message.From?.LanguageCode)));
        var language = state.Language;
        var isGroupChat = IsGroupChat(message.Chat.Type);

        if (string.IsNullOrWhiteSpace(message.Text))
        {
            if (isGroupChat)
            {
                return;
            }

            await _telegramClient.SendMessageAsync(message.Chat.Id, _localization.Get(language, "empty"), cancellationToken);
            return;
        }

        var rawText = message.Text;
        var text = rawText.Trim();

        if (text.StartsWith('/'))
        {
            await HandleCommandAsync(message.Chat.Id, text, state, cancellationToken);
            return;
        }

        if (isGroupChat && !TryExtractAddressedGroupMessage(rawText, out text))
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(text))
        {
            await _telegramClient.SendMessageAsync(message.Chat.Id, _localization.Get(language, "empty"), cancellationToken);
            return;
        }

        try
        {
            await _telegramClient.SendChatActionAsync(message.Chat.Id, "typing", cancellationToken);

            var messages = BuildConversation(state, text);
            var answer = await _aiClient.GetResponseAsync(messages, cancellationToken);

            state.History.Add(new ChatMessage("user", text));
            state.History.Add(new ChatMessage("assistant", answer));
            TrimHistory(state.History);

            await _telegramClient.SendMessageAsync(message.Chat.Id, answer, cancellationToken);
        }
        catch (Exception exception)
        {
            Console.WriteLine($"AI processing error: {exception.Message}");
            await _telegramClient.SendMessageAsync(message.Chat.Id, _localization.Get(language, "error"), cancellationToken);
        }
    }

    private async Task HandleCommandAsync(long chatId, string commandText, ChatState state, CancellationToken cancellationToken)
    {
        var parts = commandText.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var command = parts[0].ToLowerInvariant();

        switch (command)
        {
            case "/start":
                await _telegramClient.SendMessageAsync(chatId, _localization.Get(state.Language, "start"), cancellationToken);
                break;

            case "/help":
                await _telegramClient.SendMessageAsync(chatId, _localization.Get(state.Language, "help"), cancellationToken);
                break;

            case "/provider":
                await _telegramClient.SendMessageAsync(
                    chatId,
                    _localization.Format(state.Language, "provider", _config.Ai.ProviderName, _config.Ai.Model),
                    cancellationToken);
                break;

            case "/clear":
                state.History.Clear();
                await _telegramClient.SendMessageAsync(chatId, _localization.Get(state.Language, "cleared"), cancellationToken);
                break;

            case "/lang":
                await HandleLanguageCommandAsync(chatId, parts, state, cancellationToken);
                break;

            default:
                await _telegramClient.SendMessageAsync(chatId, _localization.Get(state.Language, "help"), cancellationToken);
                break;
        }
    }

    private async Task HandleLanguageCommandAsync(long chatId, string[] parts, ChatState state, CancellationToken cancellationToken)
    {
        if (parts.Length < 2)
        {
            await _telegramClient.SendMessageAsync(chatId, _localization.Get(state.Language, "lang_unknown"), cancellationToken);
            return;
        }

        var language = parts[1].ToLowerInvariant();
        if (language is not ("ru" or "en"))
        {
            await _telegramClient.SendMessageAsync(chatId, _localization.Get(state.Language, "lang_unknown"), cancellationToken);
            return;
        }

        state.Language = language;
        var key = language == "ru" ? "lang_changed_ru" : "lang_changed_en";
        await _telegramClient.SendMessageAsync(chatId, _localization.Get(language, key), cancellationToken);
    }

    private static List<ChatMessage> BuildConversation(ChatState state, string userText)
    {
        var messages = new List<ChatMessage>(state.History.Count + 2)
        {
            new("system", SystemPrompt)
        };

        messages.AddRange(state.History);
        messages.Add(new ChatMessage("user", userText));
        return messages;
    }

    private static void TrimHistory(List<ChatMessage> history)
    {
        while (history.Count > HistoryMessageLimit)
        {
            history.RemoveAt(0);
        }
    }

    private static string DetectLanguage(string? telegramLanguageCode)
    {
        return telegramLanguageCode?.StartsWith("en", StringComparison.OrdinalIgnoreCase) == true ? "en" : "ru";
    }

    private static bool IsGroupChat(string chatType)
    {
        return chatType is "group" or "supergroup";
    }

    private static bool TryExtractAddressedGroupMessage(string text, out string prompt)
    {
        foreach (var prefix in GroupPrefixes)
        {
            if (!text.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            prompt = text[prefix.Length..].Trim();
            return true;
        }

        prompt = string.Empty;
        return false;
    }

    private sealed class ChatState
    {
        public ChatState(string language)
        {
            Language = language;
        }

        public string Language { get; set; }

        public List<ChatMessage> History { get; } = new();
    }
}
