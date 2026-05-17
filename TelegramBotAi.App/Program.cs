using System.Text;
using TelegramBotAi.App;
using TelegramBotAi.App.Ai;
using TelegramBotAi.App.Configuration;
using TelegramBotAi.App.Localization;
using TelegramBotAi.App.Telegram;

Console.OutputEncoding = Encoding.UTF8;

try
{
    var config = TextConfigLoader.Load();
    var localization = LocalizationService.Load();

    using var telegramClient = new TelegramHttpClient(config.TelegramBotToken);
    using var aiClient = new OpenCompatibleAiClient(config.Ai);

    var app = new BotApplication(telegramClient, aiClient, localization, config);

    using var cancellationSource = new CancellationTokenSource();

    Console.CancelKeyPress += (_, eventArgs) =>
    {
        eventArgs.Cancel = true;
        cancellationSource.Cancel();
    };

    Console.WriteLine($"Telegram bot started with provider '{config.Ai.ProviderName}' and model '{config.Ai.Model}'.");
    await app.RunAsync(cancellationSource.Token);
}
catch (Exception exception)
{
    Console.Error.WriteLine(exception.Message);
    Environment.ExitCode = 1;
}
