using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using VitacoreRunBot.Updates.Private;

namespace VitacoreRunBot.Updates.Strategies;

/// <summary>
/// Routes private chat message updates to private message processor.
/// </summary>
public sealed class PrivateMessageUpdateStrategy(PrivateMessageProcessor privateMessageProcessor) : IUpdateStrategy
{
    /// <inheritdoc />
    public bool CanHandle(Update update)
    {
        return update.Message?.Chat.Type == ChatType.Private;
    }

    /// <inheritdoc />
    public async Task HandleAsync(Update update, CancellationToken cancellationToken)
    {
        if (update.Message is null)
        {
            return;
        }

        await privateMessageProcessor.ProcessAsync(update.Message, cancellationToken);
    }
}
