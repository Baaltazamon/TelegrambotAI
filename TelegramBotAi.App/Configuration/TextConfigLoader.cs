using System.Text;
using TelegramBotAi.App.Ai;

namespace TelegramBotAi.App.Configuration;

public static class TextConfigLoader
{
    public static AppConfig Load()
    {
        var aiConfigPath = ResolvePath("Config", "ai-provider.txt");
        var telegramConfigPath = ResolvePath("Config", "telegram-token.txt");

        EnsureTemplateLooksEdited(aiConfigPath, "your_api_key_here");
        EnsureTemplateLooksEdited(telegramConfigPath, "your_telegram_bot_token_here");

        var aiLines = File.ReadAllLines(aiConfigPath, Encoding.UTF8);
        var telegramLines = File.ReadAllLines(telegramConfigPath, Encoding.UTF8);

        var providerName = ReadValueBelowLabel(aiLines, "Название AI/Name AI");
        var aiApiKey = ReadValueBelowLabel(aiLines, "Твой ApiKey/Your Apikey");
        var telegramToken = ReadValueBelowLabel(telegramLines, "Токен Telegram бота/Telegram Bot Token");

        if (string.IsNullOrWhiteSpace(telegramToken))
        {
            throw new InvalidOperationException("Telegram token is empty.");
        }

        var ai = AiProviderSettings.FromName(providerName, aiApiKey);
        return new AppConfig(telegramToken, ai);
    }

    private static void EnsureTemplateLooksEdited(string filePath, string placeholder)
    {
        if (!File.Exists(filePath))
        {
            var examplePath = filePath.Replace(".txt", ".example.txt", StringComparison.OrdinalIgnoreCase);
            throw new FileNotFoundException($"Config file not found: {filePath}. Copy or edit template: {examplePath}");
        }

        var content = File.ReadAllText(filePath, Encoding.UTF8);
        if (content.Contains(placeholder, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException($"Please replace placeholder '{placeholder}' in file: {filePath}");
        }
    }

    private static string ReadValueBelowLabel(IReadOnlyList<string> lines, string label)
    {
        for (var index = 0; index < lines.Count; index++)
        {
            if (!string.Equals(lines[index].Trim(), label, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            for (var nextIndex = index + 1; nextIndex < lines.Count; nextIndex++)
            {
                var value = lines[nextIndex].Trim();
                if (!string.IsNullOrWhiteSpace(value))
                {
                    return value;
                }
            }
        }

        throw new InvalidOperationException($"Could not find value below label '{label}'.");
    }

    private static string ResolvePath(params string[] segments)
    {
        foreach (var root in EnumerateCandidateRoots())
        {
            var candidate = Path.Combine(root, Path.Combine(segments));
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        return Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), Path.Combine(segments)));
    }

    private static IEnumerable<string> EnumerateCandidateRoots()
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var start in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
        {
            var current = new DirectoryInfo(Path.GetFullPath(start));
            while (current is not null)
            {
                if (seen.Add(current.FullName))
                {
                    yield return current.FullName;
                }

                current = current.Parent;
            }
        }
    }
}
