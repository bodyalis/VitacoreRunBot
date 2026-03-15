using Telegram.Bot;
using Telegram.Bot.Types;

namespace VitacoreRunBot.Workers;

/// <summary>
/// Configures Telegram bot command list for private chats on startup.
/// </summary>
public sealed class TelegramCommandsHostedService(
    ITelegramBotClient botClient,
    ILogger<TelegramCommandsHostedService> logger) : IHostedService
{
    private static readonly BotCommand[] PrivateCommands =
    [
        new() { Command = "create_event", Description = "Создать событие с опросом" },
        new() { Command = "events", Description = "Показать актуальные события" },
        new() { Command = "event_info", Description = "Информация по событию" },
        new() { Command = "event_publish_now", Description = "Опубликовать событие сейчас" },
        new() { Command = "event_remind_now", Description = "Отправить напоминание" },
        new() { Command = "event_complete_now", Description = "Завершить событие сейчас" },
        new() { Command = "event_cancel", Description = "Отменить событие" },
        new() { Command = "cancel", Description = "Отменить текущее действие" },
        new() { Command = "help", Description = "Показать справку" },
        new() { Command = "add_admin", Description = "Добавить админа (Super Admin)" },
        new() { Command = "remove_admin", Description = "Удалить админа (Super Admin)" },
        new() { Command = "list_admins", Description = "Список админов (Super Admin)" }
    ];

    /// <summary>
    /// Applies command scopes and command list in Telegram.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        try
        {
            await botClient.DeleteMyCommands(new BotCommandScopeDefault(), cancellationToken: cancellationToken);
            await botClient.DeleteMyCommands(new BotCommandScopeAllPrivateChats(), cancellationToken: cancellationToken);
            await botClient.DeleteMyCommands(new BotCommandScopeAllGroupChats(), cancellationToken: cancellationToken);

            await botClient.SetMyCommands(
                commands: PrivateCommands,
                scope: new BotCommandScopeAllPrivateChats(),
                cancellationToken: cancellationToken);

            logger.LogInformation("Telegram bot commands configured successfully");
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Unable to configure Telegram bot commands");
        }
    }

    /// <summary>
    /// No-op stop method.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
