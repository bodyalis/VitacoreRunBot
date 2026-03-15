using Telegram.Bot.Types;

namespace VitacoreRunBot.Updates;

/// <summary>
/// Strategy contract for handling a specific subset of Telegram updates.
/// </summary>
public interface IUpdateStrategy
{
    /// <summary>
    /// Returns <c>true</c> when strategy can process the provided update.
    /// </summary>
    /// <param name="update">Incoming Telegram update.</param>
    /// <returns><c>true</c> when update can be handled; otherwise <c>false</c>.</returns>
    bool CanHandle(Update update);

    /// <summary>
    /// Processes update using strategy-specific logic.
    /// </summary>
    /// <param name="update">Incoming Telegram update.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task HandleAsync(Update update, CancellationToken cancellationToken);
}
