using Telegram.Bot.Exceptions;
using VitacoreRunBot.Data;
using VitacoreRunBot.Data.Entities;

namespace VitacoreRunBot.Services;

/// <summary>
/// Resolves Telegram group to supergroup migration and updates persisted chat ids.
/// </summary>
public interface IChatMigrationService
{
    /// <summary>
    /// Tries to detect migration from API exception details and updates event/settings chat id values.
    /// </summary>
    /// <param name="dbContext">Database context used to persist updates.</param>
    /// <param name="eventEntity">Event associated with failed API call.</param>
    /// <param name="exception">Telegram API exception that may contain migrate_to_chat_id.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>New chat id when migration was detected and applied; otherwise <c>null</c>.</returns>
    Task<long?> TryUpdateChatIdAsync(
        BotDbContext dbContext,
        Event eventEntity,
        ApiRequestException exception,
        CancellationToken cancellationToken);
}
