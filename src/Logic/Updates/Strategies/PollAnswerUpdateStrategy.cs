using Telegram.Bot.Types;
using VitacoreRunBot.Services;

namespace VitacoreRunBot.Updates.Strategies;

/// <summary>
/// Routes poll answer updates to vote processing service.
/// </summary>
public sealed class PollAnswerUpdateStrategy(IPollVoteService pollVoteService) : IUpdateStrategy
{
    /// <inheritdoc />
    public bool CanHandle(Update update)
    {
        return update.PollAnswer is not null;
    }

    /// <inheritdoc />
    public async Task HandleAsync(Update update, CancellationToken cancellationToken)
    {
        if (update.PollAnswer is null)
        {
            return;
        }

        await pollVoteService.ProcessPollAnswerAsync(update.PollAnswer, cancellationToken);
    }
}
