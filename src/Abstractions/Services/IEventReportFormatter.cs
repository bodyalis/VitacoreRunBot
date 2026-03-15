using Telegram.Bot.Types;
using VitacoreRunBot.Data.Entities;

namespace VitacoreRunBot.Services;

/// <summary>
/// Builds final human-readable report for completed poll events.
/// </summary>
public interface IEventReportFormatter
{
    /// <summary>
    /// Creates report text from event metadata, poll snapshot and collected votes.
    /// </summary>
    /// <param name="eventEntity">Completed event.</param>
    /// <param name="poll">Poll returned by Telegram API after completion.</param>
    /// <param name="pollVotes">Persisted vote details.</param>
    /// <returns>Report message text.</returns>
    string Build(Event eventEntity, Poll poll, IReadOnlyCollection<PollVote> pollVotes);
}
