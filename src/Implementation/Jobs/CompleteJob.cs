using Microsoft.EntityFrameworkCore;
using Quartz;
using Telegram.Bot;
using Telegram.Bot.Exceptions;
using VitacoreRunBot.Data;
using VitacoreRunBot.Data.Entities;
using VitacoreRunBot.Services;

namespace VitacoreRunBot.Jobs;

[DisallowConcurrentExecution]
/// <summary>
/// Completes expired events, stops polls, and sends final reports.
/// </summary>
public sealed class CompleteJob(
    IDbContextFactory<BotDbContext> dbContextFactory,
    ITelegramBotClient botClient,
    IChatMigrationService chatMigrationService,
    IAdminAccessService adminAccessService,
    IEventReportFormatter reportFormatter,
    ILogger<CompleteJob> logger) : IJob
{
    /// <summary>
    /// Executes completion cycle.
    /// </summary>
    /// <param name="context">Quartz execution context.</param>
    public async Task Execute(IJobExecutionContext context)
    {
        var cancellationToken = context.CancellationToken;
        var now = DateTime.UtcNow;

        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var eventsToComplete = await dbContext.Events
            .Where(x => x.Status == EventStatus.Published && x.PollEndDate <= now)
            .OrderBy(x => x.PollEndDate)
            .ToListAsync(cancellationToken);

        if (eventsToComplete.Count == 0)
        {
            return;
        }

        foreach (var eventEntity in eventsToComplete)
        {
            try
            {
                string report;
                if (eventEntity.PublishedPollMessageId.HasValue)
                {
                    var poll = await StopPollWithMigrationRetryAsync(eventEntity, dbContext, cancellationToken);
                    var pollVotes = await dbContext.PollVotes
                        .Where(x => x.EventId == eventEntity.Id)
                        .ToListAsync(cancellationToken);

                    report = reportFormatter.Build(eventEntity, poll, pollVotes);
                }
                else
                {
                    report = "Опрос завершен, но сообщение опубликованного опроса не найдено. Проверьте логи.";
                }

                var recipients = await adminAccessService.GetReportRecipientIdsAsync(eventEntity.CreatorTelegramId, cancellationToken);
                var admins = await adminAccessService.ListAdminsAsync(cancellationToken);
                var adminNamesByTelegramId = admins
                    .Where(x => x.TelegramId.HasValue)
                    .ToDictionary(
                        x => x.TelegramId!.Value,
                        x => string.IsNullOrWhiteSpace(x.Username)
                            ? x.TelegramId!.Value.ToString()
                            : "@" + x.Username);

                var deliveredCount = 0;
                var deliveredRecipientIds = new List<long>();

                foreach (var recipientId in recipients)
                {
                    try
                    {
                        await botClient.SendMessage(
                            chatId: recipientId,
                            text: report,
                            cancellationToken: cancellationToken);
                        deliveredCount++;
                        deliveredRecipientIds.Add(recipientId);
                    }
                    catch (Exception sendException)
                    {
                        logger.LogWarning(
                            sendException,
                            "Failed to send completion report for event {EventId} to admin {AdminId}",
                            eventEntity.Id,
                            recipientId);
                    }
                }

                eventEntity.Status = EventStatus.Completed;

                var recipientListText = deliveredRecipientIds.Count == 0
                    ? "никому"
                    : string.Join(", ", deliveredRecipientIds.Select(id => adminNamesByTelegramId.GetValueOrDefault(id, id.ToString())));

                await SendCompletionNotificationToTargetChatAsync(
                    dbContext,
                    eventEntity,
                    $"Голосование окончено, отчет с итогами отправлен: {recipientListText}.",
                    cancellationToken);

                logger.LogInformation(
                    "Event {EventId} completed and report sent to {DeliveredCount}/{RecipientCount} recipients",
                    eventEntity.Id,
                    deliveredCount,
                    recipients.Count);
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Failed to complete event {EventId}", eventEntity.Id);
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task SendCompletionNotificationToTargetChatAsync(
        BotDbContext dbContext,
        Event eventEntity,
        string text,
        CancellationToken cancellationToken)
    {
        for (var attempt = 1; attempt <= 2; attempt++)
        {
            try
            {
                await botClient.SendMessage(
                    chatId: eventEntity.TargetChatId,
                    text: text,
                    cancellationToken: cancellationToken);
                return;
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
                        "Retrying completion notification for event {EventId} with migrated chat id {ChatId}",
                        eventEntity.Id,
                        newChatId.Value);
                    continue;
                }

                logger.LogWarning(
                    exception,
                    "Failed to send completion notification to target chat for event {EventId}",
                    eventEntity.Id);
                return;
            }
            catch (Exception exception)
            {
                logger.LogWarning(
                    exception,
                    "Failed to send completion notification to target chat for event {EventId}",
                    eventEntity.Id);
                return;
            }
        }
    }

    private async Task<Telegram.Bot.Types.Poll> StopPollWithMigrationRetryAsync(
        Event eventEntity,
        BotDbContext dbContext,
        CancellationToken cancellationToken)
    {
        for (var attempt = 1; attempt <= 2; attempt++)
        {
            try
            {
                return await botClient.StopPoll(
                    chatId: eventEntity.TargetChatId,
                    messageId: eventEntity.PublishedPollMessageId!.Value,
                    cancellationToken: cancellationToken);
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
                        "Retrying poll completion for event {EventId} with migrated chat id {ChatId}",
                        eventEntity.Id,
                        newChatId.Value);
                    continue;
                }

                throw;
            }
        }

        throw new InvalidOperationException($"Unable to complete event {eventEntity.Id} after migration retry");
    }
}
