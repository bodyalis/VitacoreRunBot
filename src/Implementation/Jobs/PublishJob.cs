using Microsoft.EntityFrameworkCore;
using Quartz;
using Telegram.Bot;
using Telegram.Bot.Exceptions;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using VitacoreRunBot.Data;
using VitacoreRunBot.Data.Entities;
using VitacoreRunBot.Services;

namespace VitacoreRunBot.Jobs;

[DisallowConcurrentExecution]
/// <summary>
/// Publishes scheduled events when start time is reached.
/// </summary>
public sealed class PublishJob(
    IDbContextFactory<BotDbContext> dbContextFactory,
    ITelegramBotClient botClient,
    IChatMigrationService chatMigrationService,
    ILogger<PublishJob> logger) : IJob
{
    /// <summary>
    /// Executes publication cycle.
    /// </summary>
    /// <param name="context">Quartz execution context.</param>
    public async Task Execute(IJobExecutionContext context)
    {
        var cancellationToken = context.CancellationToken;
        var now = DateTime.UtcNow;

        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var eventsToPublish = await dbContext.Events
            .Where(x => x.Status == EventStatus.Created && x.PollStartDate <= now)
            .OrderBy(x => x.PollStartDate)
            .ToListAsync(cancellationToken);

        if (eventsToPublish.Count == 0)
        {
            return;
        }

        foreach (var eventEntity in eventsToPublish)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                break;
            }

            try
            {
                var options = (eventEntity.Options ?? [])
                    .Where(option => !string.IsNullOrWhiteSpace(option))
                    .Select(option => new InputPollOption(option))
                    .ToList();

                if (string.IsNullOrWhiteSpace(eventEntity.Question) || options.Count < 2)
                {
                    logger.LogError(
                        "Event {EventId} contains invalid poll data (question/options). Publication skipped.",
                        eventEntity.Id);
                    continue;
                }

                for (var attempt = 1; attempt <= 2; attempt++)
                {
                    try
                    {
                        var pollMessage = await botClient.SendPoll(
                            chatId: eventEntity.TargetChatId,
                            question: eventEntity.Question,
                            options: options,
                            isAnonymous: false,
                            type: ResolvePollType(eventEntity.PollType),
                            allowsMultipleAnswers: eventEntity.AllowsMultipleAnswers,
                            cancellationToken: cancellationToken);

                        eventEntity.Status = EventStatus.Published;
                        eventEntity.IsAnonymous = false;
                        eventEntity.PublishedPollMessageId = pollMessage.MessageId;
                        eventEntity.PublishedPollId = pollMessage.Poll?.Id;

                        logger.LogInformation(
                            "Event {EventId} published to chat {ChatId}. MessageId={MessageId}. PollId={PollId}",
                            eventEntity.Id,
                            eventEntity.TargetChatId,
                            pollMessage.MessageId,
                            eventEntity.PublishedPollId ?? "<null>");

                        try
                        {
                            await botClient.PinChatMessage(
                                chatId: eventEntity.TargetChatId,
                                messageId: pollMessage.MessageId,
                                disableNotification: true,
                                cancellationToken: cancellationToken);

                            logger.LogInformation(
                                "Pinned poll message {MessageId} for event {EventId} in chat {ChatId}",
                                pollMessage.MessageId,
                                eventEntity.Id,
                                eventEntity.TargetChatId);
                        }
                        catch (ApiRequestException exception)
                        {
                            logger.LogWarning(
                                exception,
                                "Event {EventId} was published, but pinning message {MessageId} in chat {ChatId} failed",
                                eventEntity.Id,
                                pollMessage.MessageId,
                                eventEntity.TargetChatId);
                        }

                        break;
                    }
                    catch (ApiRequestException exception)
                    {
                        var newChatId = await chatMigrationService.TryUpdateChatIdAsync(
                            dbContext,
                            eventEntity,
                            exception,
                            cancellationToken);

                        if (newChatId.HasValue && attempt == 1)
                        {
                            logger.LogWarning(
                                "Retrying publish for event {EventId} with migrated chat id {ChatId}",
                                eventEntity.Id,
                                newChatId.Value);
                            continue;
                        }

                        logger.LogError(exception, "Failed to publish event {EventId}", eventEntity.Id);
                        break;
                    }
                    catch (Exception exception)
                    {
                        logger.LogError(exception, "Failed to publish event {EventId}", eventEntity.Id);
                        break;
                    }
                }
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Unexpected failure while processing publish for event {EventId}", eventEntity.Id);
            }
        }

        if (!dbContext.ChangeTracker.HasChanges())
        {
            return;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static PollType ResolvePollType(string pollType)
    {
        return Enum.TryParse<PollType>(pollType, true, out var parsed)
            ? parsed
            : PollType.Regular;
    }
}
