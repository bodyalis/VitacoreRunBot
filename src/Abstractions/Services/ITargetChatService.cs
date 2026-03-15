namespace VitacoreRunBot.Services;

/// <summary>
/// Provides access to configured target group chat for publishing polls.
/// </summary>
public interface ITargetChatService
{
    /// <summary>
    /// Returns current target chat id from configuration or storage.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Chat id when available; otherwise <c>null</c>.</returns>
    Task<long?> GetTargetChatIdAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Persists target chat id for future publishing.
    /// </summary>
    /// <param name="chatId">Telegram chat id.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task SaveTargetChatIdAsync(long chatId, CancellationToken cancellationToken);
}
