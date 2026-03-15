using Telegram.Bot;
using Telegram.Bot.Types;
using VitacoreRunBot.Services;

namespace VitacoreRunBot.Updates.Private.Handlers;

/// <summary>
/// Sends help text with available private commands for admins and super admins.
/// </summary>
public sealed class HelpCommandHandler(
    ITelegramBotClient botClient,
    IAdminAccessService adminAccessService) : IPrivateMessageHandler
{
    /// <inheritdoc />
    public bool CanHandle(Message message, EventCreationSession? session)
    {
        var command = TelegramCommandParser.ExtractCommand(message.Text);
        return command is "/help" or "/start";
    }

    /// <inheritdoc />
    public async Task HandleAsync(Message message, EventCreationSession? session, CancellationToken cancellationToken)
    {
        if (message.From is null)
        {
            return;
        }

        var isSuperAdmin = adminAccessService.IsSuperAdmin(message.From.Id, message.From.Username);

        var lines = new List<string>
        {
            "Доступные команды:",
            "/create_event - создать событие из готового опроса",
            "/events - список актуальных событий",
            "/event_info <id> - подробности по событию",
            "/event_publish_now <id> - опубликовать событие сразу",
            "/event_remind_now <id> - отправить напоминание вручную",
            "/event_complete_now <id> - завершить событие и отправить отчет",
            "/event_cancel <id> - отменить событие",
            "/cancel - отменить текущий сценарий",
            "/help - показать эту справку",
            string.Empty,
            "Подсказка по датам:",
            "1) На шаге даты старта можно отправить /skip для немедленной публикации.",
            "2) На шаге окончания можно отправить дату (dd.MM.yyyy HH:mm) или количество дней (например: 3)."
        };

        if (isSuperAdmin)
        {
            lines.Add(string.Empty);
            lines.Add("Команды Super Admin:");
            lines.Add("/add_admin <@username|id>");
            lines.Add("/remove_admin <@username|id>");
            lines.Add("/list_admins");
        }

        await botClient.SendMessage(
            message.Chat.Id,
            string.Join("\n", lines),
            cancellationToken: cancellationToken);
    }
}
