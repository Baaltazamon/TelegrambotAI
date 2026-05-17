using System.Text;
using System.Text.Json;

namespace TelegramBotAi.App.Localization;

public sealed class LocalizationService
{
    private readonly IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> _resources;

    private LocalizationService(IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> resources)
    {
        _resources = resources;
    }

    public static LocalizationService Load()
    {
        var resources = new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.OrdinalIgnoreCase)
        {
            ["ru"] = LoadDictionary("Localization", "strings.ru.json"),
            ["en"] = LoadDictionary("Localization", "strings.en.json")
        };

        return new LocalizationService(resources);
    }

    public string Get(string language, string key)
    {
        var dictionary = _resources.TryGetValue(language, out var selected)
            ? selected
            : _resources["ru"];

        return dictionary.TryGetValue(key, out var value) ? value : key;
    }

    public string Format(string language, string key, params object[] args)
    {
        return string.Format(Get(language, key), args);
    }

    private static IReadOnlyDictionary<string, string> LoadDictionary(params string[] segments)
    {
        var path = ResolvePath(segments);
        var json = File.ReadAllText(path, Encoding.UTF8);
        return JsonSerializer.Deserialize<Dictionary<string, string>>(json)
            ?? throw new InvalidOperationException($"Failed to load localization file: {path}");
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

        throw new FileNotFoundException($"Could not resolve localization file: {Path.Combine(segments)}");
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
