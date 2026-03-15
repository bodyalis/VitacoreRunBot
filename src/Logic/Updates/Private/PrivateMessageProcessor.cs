using Telegram.Bot;
using Telegram.Bot.Types;
using VitacoreRunBot.Services;

namespace VitacoreRunBot.Updates.Private;

/// <summary>
/// Validates private message sender access and delegates processing to the first matching handler.
/// </summary>
public sealed class PrivateMessageProcessor(
    ITelegramBotClient botClient,
    IAdminAccessService adminAccessService,
    IUserDirectoryService userDirectoryService,
    IEventCreationSessionStore eventCreationSessionStore,
    IEnumerable<IPrivateMessageHandler> handlers,
    ILogger<PrivateMessageProcessor> logger)
{
    /// <summary>
    /// Processes one incoming private message through the command pipeline.
    /// </summary>
    /// <param name="message">Incoming Telegram message.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    public async Task ProcessAsync(Message message, CancellationToken cancellationToken)
    {
        if (message.From is null)
        {
            return;
        }

        await userDirectoryService.UpsertAsync(message.From, cancellationToken);

        var userId = message.From.Id;
        if (!await adminAccessService.IsAuthorizedAsync(userId, message.From.Username, cancellationToken))
        {
            await botClient.SendMessage(
                message.Chat.Id,
                "Извините, у вас нет доступа к этому боту. Обратитесь к супер-администратору.",
                cancellationToken: cancellationToken);

            return;
        }

        eventCreationSessionStore.TryGet(userId, out var session);

        foreach (var handler in handlers)
        {
            if (!handler.CanHandle(message, session))
            {
                continue;
            }

            await handler.HandleAsync(message, session, cancellationToken);
            return;
        }

        logger.LogWarning("No private message handler matched message from {UserId}", userId);
    }
}
