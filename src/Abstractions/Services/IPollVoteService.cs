using Telegram.Bot.Types;

namespace VitacoreRunBot.Services;

/// <summary>
/// Processes incoming Telegram poll answer updates and persists vote snapshots.
/// </summary>
public interface IPollVoteService
{
    /// <summary>
    /// Handles a poll answer update.
    /// </summary>
    /// <param name="pollAnswer">Poll answer payload from Telegram.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task ProcessPollAnswerAsync(PollAnswer pollAnswer, CancellationToken cancellationToken);
}
