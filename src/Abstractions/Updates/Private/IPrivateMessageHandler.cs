using Telegram.Bot.Types;
using VitacoreRunBot.Services;

namespace VitacoreRunBot.Updates.Private;

/// <summary>
/// Handles private chat messages in the command/event creation pipeline.
/// </summary>
public interface IPrivateMessageHandler
{
    /// <summary>
    /// Determines whether handler can process message in current session state.
    /// </summary>
    /// <param name="message">Incoming private message.</param>
    /// <param name="session">Current event creation session if any.</param>
    /// <returns><c>true</c> when handler can process the message; otherwise <c>false</c>.</returns>
    bool CanHandle(Message message, EventCreationSession? session);

    /// <summary>
    /// Processes private message.
    /// </summary>
    /// <param name="message">Incoming private message.</param>
    /// <param name="session">Current event creation session if any.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task HandleAsync(Message message, EventCreationSession? session, CancellationToken cancellationToken);
}
