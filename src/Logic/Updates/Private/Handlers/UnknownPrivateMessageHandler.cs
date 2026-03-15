using Telegram.Bot;
using Telegram.Bot.Types;
using VitacoreRunBot.Services;

namespace VitacoreRunBot.Updates.Private.Handlers;

/// <summary>
/// Fallback private message handler that responds to unsupported commands.
/// </summary>
public sealed class UnknownPrivateMessageHandler(
    ITelegramBotClient botClient) : IPrivateMessageHandler
{
    /// <inheritdoc />
    public bool CanHandle(Message message, EventCreationSession? session) => true;

    /// <inheritdoc />
    public async Task HandleAsync(Message message, EventCreationSession? session, CancellationToken cancellationToken)
    {
        if (message.From is null)
        {
            return;
        }

        const string response = "Неизвестная команда. Отправьте /help, чтобы увидеть список доступных команд.";

        await botClient.SendMessage(message.Chat.Id, response, cancellationToken: cancellationToken);
    }
}
