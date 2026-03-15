using Telegram.Bot.Types;

namespace VitacoreRunBot.Services;

/// <summary>
/// Maintains mapping between Telegram ids and usernames observed by the bot.
/// </summary>
public interface IUserDirectoryService
{
    /// <summary>
    /// Inserts or updates user record in directory cache.
    /// </summary>
    /// <param name="user">Telegram user payload.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task UpsertAsync(User user, CancellationToken cancellationToken);

    /// <summary>
    /// Resolves Telegram id by username mention.
    /// </summary>
    /// <param name="usernameOrMention">Username with or without <c>@</c>.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Telegram id when found; otherwise <c>null</c>.</returns>
    Task<long?> ResolveTelegramIdByUsernameAsync(string usernameOrMention, CancellationToken cancellationToken);

    /// <summary>
    /// Returns last known username for Telegram id.
    /// </summary>
    /// <param name="telegramId">Telegram user id.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Username when known; otherwise <c>null</c>.</returns>
    Task<string?> GetUsernameByTelegramIdAsync(long telegramId, CancellationToken cancellationToken);
}
