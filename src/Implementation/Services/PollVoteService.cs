using Microsoft.EntityFrameworkCore;
using Telegram.Bot.Types;
using VitacoreRunBot.Data;
using VitacoreRunBot.Data.Entities;

namespace VitacoreRunBot.Services;

/// <summary>
/// Persists poll answer updates for report generation.
/// </summary>
public sealed class PollVoteService(
    IDbContextFactory<BotDbContext> dbContextFactory,
    ILogger<PollVoteService> logger) : IPollVoteService
{
    /// <inheritdoc />
    public async Task ProcessPollAnswerAsync(PollAnswer pollAnswer, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(pollAnswer.PollId) || pollAnswer.User is null)
        {
            return;
        }

        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var eventEntity = await dbContext.Events
            .Where(x => x.Status == EventStatus.Published && x.PublishedPollId == pollAnswer.PollId)
            .FirstOrDefaultAsync(cancellationToken);

        if (eventEntity is null)
        {
            logger.LogDebug("Received poll answer for unknown poll id {PollId}", pollAnswer.PollId);
            return;
        }

        var voterTelegramId = pollAnswer.User.Id;
        var existingVotes = await dbContext.PollVotes
            .Where(x => x.EventId == eventEntity.Id && x.VoterTelegramId == voterTelegramId)
            .ToListAsync(cancellationToken);

        if (existingVotes.Count > 0)
        {
            dbContext.PollVotes.RemoveRange(existingVotes);
        }

        var optionIds = pollAnswer.OptionIds
            .Distinct()
            .OrderBy(x => x)
            .ToList();

        foreach (var optionId in optionIds)
        {
            dbContext.PollVotes.Add(new PollVote
            {
                Id = Guid.NewGuid(),
                EventId = eventEntity.Id,
                PollId = pollAnswer.PollId,
                OptionIndex = optionId,
                VoterTelegramId = voterTelegramId,
                VoterUsername = TelegramUsername.Normalize(pollAnswer.User.Username),
                VoterDisplayName = BuildDisplayName(pollAnswer.User),
                RecordedAt = DateTime.UtcNow
            });
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        logger.LogDebug(
            "Processed poll answer for event {EventId}; user {UserId}; options [{Options}]",
            eventEntity.Id,
            voterTelegramId,
            string.Join(",", optionIds));
    }

    private static string BuildDisplayName(User user)
    {
        var fullName = string.Join(
                " ",
                new[] { user.FirstName, user.LastName }
                    .Where(x => !string.IsNullOrWhiteSpace(x))
                    .Select(x => x!.Trim()))
            .Trim();

        if (!string.IsNullOrWhiteSpace(fullName))
        {
            return fullName;
        }

        return $"user_{user.Id}";
    }
}
