using Telegram.Bot;
using Telegram.Bot.Types;
using VitacoreRunBot.Services;

namespace VitacoreRunBot.Updates.Private.Handlers;

/// <summary>
/// Processes super admin management commands for bot administrators.
/// </summary>
public sealed class SuperAdminCommandsHandler(
    ITelegramBotClient botClient,
    IAdminAccessService adminAccessService) : IPrivateMessageHandler
{
    private static readonly HashSet<string> SupportedCommands =
    [
        "/add_admin",
        "/remove_admin",
        "/list_admins"
    ];

    /// <inheritdoc />
    public bool CanHandle(Message message, EventCreationSession? session)
    {
        if (string.IsNullOrWhiteSpace(message.Text))
        {
            return false;
        }

        var command = TelegramCommandParser.ExtractCommand(message.Text);
        return SupportedCommands.Contains(command);
    }

    /// <inheritdoc />
    public async Task HandleAsync(Message message, EventCreationSession? session, CancellationToken cancellationToken)
    {
        if (message.From is null || string.IsNullOrWhiteSpace(message.Text))
        {
            return;
        }

        if (!adminAccessService.IsSuperAdmin(message.From.Id, message.From.Username))
        {
            await botClient.SendMessage(
                message.Chat.Id,
                "Эта команда доступна только Super Admin.",
                cancellationToken: cancellationToken);
            return;
        }

        var tokens = message.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var command = TelegramCommandParser.ExtractCommand(tokens[0]);

        if (command == "/list_admins")
        {
            var admins = await adminAccessService.ListAdminsAsync(cancellationToken);
            var lines = admins.Select((admin, index) =>
            {
                var role = admin.IsSuperAdmin ? "[Super Admin] " : string.Empty;
                var usernamePart = string.IsNullOrWhiteSpace(admin.Username)
                    ? ""
                    : $" (@{admin.Username})";
                var idPart = admin.TelegramId.HasValue
                    ? admin.TelegramId.Value.ToString()
                    : "id неизвестен";
                return $"{index + 1}. {role}{idPart}{usernamePart}";
            });
            await botClient.SendMessage(
                message.Chat.Id,
                "Список администраторов:\n" + string.Join("\n", lines),
                cancellationToken: cancellationToken);
            return;
        }

        if (tokens.Length < 2)
        {
            await botClient.SendMessage(
                message.Chat.Id,
                "Неверный формат. Используйте /add_admin <@username|id> или /remove_admin <@username|id>.",
                cancellationToken: cancellationToken);
            return;
        }

        var targetAdminReference = tokens[1];

        if (command == "/add_admin")
        {
            var result = await adminAccessService.AddAdminByReferenceAsync(targetAdminReference, cancellationToken);
            await botClient.SendMessage(
                message.Chat.Id,
                result.Message,
                cancellationToken: cancellationToken);
            return;
        }

        var removedResult = await adminAccessService.RemoveAdminByReferenceAsync(targetAdminReference, cancellationToken);
        await botClient.SendMessage(
            message.Chat.Id,
            removedResult.Message,
            cancellationToken: cancellationToken);
    }
}
