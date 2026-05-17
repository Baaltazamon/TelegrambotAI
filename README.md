# Telegram Bot AI

Простой публичный C#-проект Telegram-бота на `.NET 8`, который умеет отправлять сообщения в один из трёх AI-провайдеров:

- `chatgpt`
- `deepseek`
- `grok`

Выбор провайдера и его `API key` задаются в отдельном `.txt`-файле в формате, который вы просили: с двуязычными подписями на русском и английском.

## Что внутри

- Telegram long polling без сторонних NuGet-пакетов
- Единый HTTP-клиент для OpenAI / DeepSeek / xAI
- Шаблоны `.txt` для ключей
- Локализация сообщений бота на `ru/en`
- Безопасная структура для публичного GitHub-репозитория

## Структура конфигов

Реальные секреты хранятся локально и не попадают в git:

- `Config/ai-provider.txt`
- `Config/telegram-token.txt`

В репозиторий коммитятся только шаблоны:

- `Config/ai-provider.example.txt`
- `Config/telegram-token.example.txt`

## Формат файла AI

Файл `Config/ai-provider.txt`:

```text
Название AI/Name AI
chatgpt

Твой ApiKey/Your Apikey
your_api_key_here
```

Допустимые значения второй строки:

- `chatgpt`
- `deepseek`
- `grok`

## Формат файла Telegram

Файл `Config/telegram-token.txt`:

```text
Токен Telegram бота/Telegram Bot Token
your_telegram_bot_token_here
```

## Запуск

```powershell
$env:DOTNET_CLI_HOME = (Get-Location).Path
dotnet build .\TelegramBotAi.App\TelegramBotAi.App.csproj
dotnet run --project .\TelegramBotAi.App\TelegramBotAi.App.csproj
```

## Команды бота

- `/start` - приветствие
- `/help` - помощь
- `/provider` - показать активный AI
- `/lang ru` - русский язык
- `/lang en` - English
- `/clear` - очистить историю диалога

## Работа в чатах

В личном чате бот отвечает на обычные сообщения.

В группе или супергруппе бот отвечает только если сообщение начинается строго с одного из префиксов:

- `AI:`
- `AI `

Примеры:

```text
AI: расскажи кратко, что такое RAG
AI переведи это на английский
```

## Модели по умолчанию

В проекте используются такие модели по умолчанию:

- `chatgpt` -> `gpt-4.1-mini`
- `deepseek` -> `deepseek-v4-pro`
- `grok` -> `grok-4.3`

Это значения, которые я сверял по официальной документации провайдеров на дату `2026-05-17`. При желании их легко поменять в коде в файле `TelegramBotAi.App/Ai/AiProviderSettings.cs`.
