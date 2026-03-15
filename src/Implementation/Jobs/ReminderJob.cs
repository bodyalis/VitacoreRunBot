using Microsoft.EntityFrameworkCore;
using Quartz;
using Telegram.Bot;
using Telegram.Bot.Exceptions;
using Telegram.Bot.Types;
using VitacoreRunBot.Constants;
using VitacoreRunBot.Data;
using VitacoreRunBot.Data.Entities;
using VitacoreRunBot.Services;

namespace VitacoreRunBot.Jobs;

[DisallowConcurrentExecution]
/// <summary>
/// Sends scheduled reminders for active published events.
/// </summary>
public sealed class ReminderJob(
    IDbContextFactory<BotDbContext> dbContextFactory,
    ITelegramBotClient botClient,
    IChatMigrationService chatMigrationService,
    ILogger<ReminderJob> logger) : IJob
{
    /// <summary>
    /// Executes reminder cycle.
    /// </summary>
    /// <param name="context">Quartz execution context.</param>
    public async Task Execute(IJobExecutionContext context)
    {
        var cancellationToken = context.CancellationToken;
        var now = DateTime.UtcNow;

        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var publishedEvents = await dbContext.Events
            .Where(x => x.Status == EventStatus.Published)
            .ToListAsync(cancellationToken);

        if (publishedEvents.Count == 0)
        {
            return;
        }

        foreach (var eventEntity in publishedEvents)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                break;
            }

            try
            {
                if (!eventEntity.PublishedPollMessageId.HasValue)
                {
                    continue;
                }

                var pendingReminders = eventEntity.PendingReminders ?? [];
                var dueReminders = pendingReminders
                    .Where(reminder => reminder <= now)
                    .OrderBy(reminder => reminder)
                    .ToList();

                if (dueReminders.Count == 0)
                {
                    continue;
                }

                for (var attempt = 1; attempt <= 2; attempt++)
                {
                    try
                    {
                        await botClient.SendMessage(
                            chatId: eventEntity.TargetChatId,
                            text: BotMessages.ReminderText,
                            replyParameters: new ReplyParameters
                            {
                                MessageId = eventEntity.PublishedPollMessageId.Value
                            },
                            cancellationToken: cancellationToken);

                        eventEntity.PendingReminders = pendingReminders
                            .Where(reminder => reminder > now)
                            .OrderBy(reminder => reminder)
                            .ToList();

                        logger.LogInformation(
                            "Reminder sent for event {EventId}; consumed {ReminderCount} pending reminders",
                            eventEntity.Id,
                            dueReminders.Count);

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
                                "Retrying reminder for event {EventId} with migrated chat id {ChatId}",
                                eventEntity.Id,
                                newChatId.Value);
                            continue;
                        }

                        logger.LogError(exception, "Failed to send reminder for event {EventId}", eventEntity.Id);
                        break;
                    }
                    catch (Exception exception)
                    {
                        logger.LogError(exception, "Failed to send reminder for event {EventId}", eventEntity.Id);
                        break;
                    }
                }
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Unexpected failure while processing reminder for event {EventId}", eventEntity.Id);
            }
        }

        if (!dbContext.ChangeTracker.HasChanges())
        {
            return;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
