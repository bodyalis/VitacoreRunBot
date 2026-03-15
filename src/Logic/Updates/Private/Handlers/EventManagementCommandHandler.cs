using Microsoft.EntityFrameworkCore;
using Telegram.Bot;
using Telegram.Bot.Exceptions;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using VitacoreRunBot.Constants;
using VitacoreRunBot.Data;
using VitacoreRunBot.Data.Entities;
using VitacoreRunBot.Services;

namespace VitacoreRunBot.Updates.Private.Handlers;

/// <summary>
/// Provides private admin commands for listing, inspecting, publishing, reminding, completing, and cancelling events.
/// </summary>
public sealed class EventManagementCommandHandler(
    ITelegramBotClient botClient,
    IDbContextFactory<BotDbContext> dbContextFactory,
    IAdminAccessService adminAccessService,
    IDateTimeInputParser dateTimeInputParser,
    IChatMigrationService chatMigrationService,
    IEventReportFormatter reportFormatter,
    ILogger<EventManagementCommandHandler> logger) : IPrivateMessageHandler
{
    private static readonly HashSet<string> SupportedCommands =
    [
        "/events",
        "/event_info",
        "/event_publish_now",
        "/event_remind_now",
        "/event_complete_now",
        "/event_cancel"
    ];

    /// <inheritdoc />
    public bool CanHandle(Message message, EventCreationSession? session)
    {
        var command = TelegramCommandParser.ExtractCommand(message.Text);
        return SupportedCommands.Contains(command);
    }

    /// <inheritdoc />
    public async Task HandleAsync(Message message, EventCreationSession? session, CancellationToken cancellationToken)
    {
        if (message.From is null || string.IsNullOrWhiteSpace(message.Text))
        {
            return;
        }

        var tokens = message.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var command = TelegramCommandParser.ExtractCommand(tokens[0]);

        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);

        switch (command)
        {
            case "/events":
                await HandleListEventsAsync(message, tokens, dbContext, cancellationToken);
                return;
            case "/event_info":
                await HandleEventInfoAsync(message, tokens, dbContext, cancellationToken);
                return;
            case "/event_publish_now":
                await HandlePublishNowAsync(message, tokens, dbContext, cancellationToken);
                return;
            case "/event_remind_now":
                await HandleRemindNowAsync(message, tokens, dbContext, cancellationToken);
                return;
            case "/event_complete_now":
                await HandleCompleteNowAsync(message, tokens, dbContext, cancellationToken);
                return;
            case "/event_cancel":
                await HandleCancelEventAsync(message, tokens, dbContext, cancellationToken);
                return;
            default:
                await botClient.SendMessage(message.Chat.Id, "Неизвестная команда управления событиями.", cancellationToken: cancellationToken);
                return;
        }
    }

    private async Task HandleListEventsAsync(Message message, string[] tokens, BotDbContext dbContext, CancellationToken cancellationToken)
    {
        var includeCompleted = tokens.Length > 1 && string.Equals(tokens[1], "all", StringComparison.OrdinalIgnoreCase);

        var query = dbContext.Events.AsNoTracking();
        if (!includeCompleted)
        {
            query = query.Where(x => x.Status != EventStatus.Completed);
        }

        var events = await query
            .OrderBy(x => x.Status)
            .ThenBy(x => x.PollStartDate)
            .Take(20)
            .ToListAsync(cancellationToken);

        if (events.Count == 0)
        {
            await botClient.SendMessage(
                message.Chat.Id,
                includeCompleted
                    ? "Событий пока нет."
                    : "Актуальных событий нет. Для просмотра всех используйте /events all",
                cancellationToken: cancellationToken);
            return;
        }

        var lines = new List<string>
        {
            includeCompleted ? "Список событий (включая завершенные):" : "Актуальные события:",
            string.Empty
        };

        foreach (var eventEntity in events)
        {
            var nextReminder = eventEntity.PendingReminders
                .Where(x => x > DateTime.UtcNow)
                .OrderBy(x => x)
                .FirstOrDefault();

            var nextReminderText = nextReminder == default
                ? "-"
                : dateTimeInputParser.FormatFromUtc(nextReminder);

            lines.Add($"ID: {eventEntity.Id}");
            lines.Add($"Статус: {FormatStatus(eventEntity.Status)}");
            lines.Add($"Старт: {dateTimeInputParser.FormatFromUtc(eventEntity.PollStartDate)}");
            lines.Add($"Конец: {dateTimeInputParser.FormatFromUtc(eventEntity.PollEndDate)}");
            lines.Add($"Напоминания осталось: {eventEntity.PendingReminders.Count}; ближайшее: {nextReminderText}");
            lines.Add($"Опрос: мультивыбор={(eventEntity.AllowsMultipleAnswers ? "да" : "нет")}, анонимность=нет (принудительно), тип={eventEntity.PollType}");
            lines.Add(string.Empty);
        }

        lines.Add("Действия:");
        lines.Add("/event_info <id>");
        lines.Add("/event_publish_now <id>");
        lines.Add("/event_remind_now <id>");
        lines.Add("/event_complete_now <id>");
        lines.Add("/event_cancel <id>");

        await botClient.SendMessage(message.Chat.Id, string.Join("\n", lines), cancellationToken: cancellationToken);
    }

    private async Task HandleEventInfoAsync(Message message, string[] tokens, BotDbContext dbContext, CancellationToken cancellationToken)
    {
        if (!TryGetEventId(tokens, out var eventId))
        {
            await botClient.SendMessage(message.Chat.Id, "Формат: /event_info <id>", cancellationToken: cancellationToken);
            return;
        }

        var eventEntity = await dbContext.Events.AsNoTracking().FirstOrDefaultAsync(x => x.Id == eventId, cancellationToken);
        if (eventEntity is null)
        {
            await botClient.SendMessage(message.Chat.Id, "Событие не найдено.", cancellationToken: cancellationToken);
            return;
        }

        var reminderLines = eventEntity.PendingReminders.Count == 0
            ? ["- нет"]
            : eventEntity.PendingReminders
                .OrderBy(x => x)
                .Select((x, index) => $"{index + 1}. {dateTimeInputParser.FormatFromUtc(x)}")
                .ToList();

        var lines = new List<string>
        {
            $"Событие {eventEntity.Id}",
            $"Статус: {FormatStatus(eventEntity.Status)}",
            $"Вопрос: {eventEntity.Question}",
            $"Чат: {eventEntity.TargetChatId}",
            $"Создатель: {eventEntity.CreatorTelegramId}",
            $"Старт: {dateTimeInputParser.FormatFromUtc(eventEntity.PollStartDate)}",
            $"Конец: {dateTimeInputParser.FormatFromUtc(eventEntity.PollEndDate)}",
            $"Мультивыбор: {(eventEntity.AllowsMultipleAnswers ? "да" : "нет")}",
            "Анонимность: нет (принудительно)",
            $"Тип опроса: {eventEntity.PollType}",
            $"MessageId: {(eventEntity.PublishedPollMessageId?.ToString() ?? "-")}",
            $"PollId: {eventEntity.PublishedPollId ?? "-"}",
            "Напоминания:",
        };

        lines.AddRange(reminderLines);

        await botClient.SendMessage(message.Chat.Id, string.Join("\n", lines), cancellationToken: cancellationToken);
    }

    private async Task HandlePublishNowAsync(Message message, string[] tokens, BotDbContext dbContext, CancellationToken cancellationToken)
    {
        if (!TryGetEventId(tokens, out var eventId))
        {
            await botClient.SendMessage(message.Chat.Id, "Формат: /event_publish_now <id>", cancellationToken: cancellationToken);
            return;
        }

        var eventEntity = await dbContext.Events.FirstOrDefaultAsync(x => x.Id == eventId, cancellationToken);
        if (eventEntity is null)
        {
            await botClient.SendMessage(message.Chat.Id, "Событие не найдено.", cancellationToken: cancellationToken);
            return;
        }

        if (eventEntity.Status != EventStatus.Created)
        {
            await botClient.SendMessage(message.Chat.Id, "Форс-публикация доступна только для статуса Created.", cancellationToken: cancellationToken);
            return;
        }

        var options = (eventEntity.Options ?? [])
            .Where(option => !string.IsNullOrWhiteSpace(option))
            .Select(option => option.Trim())
            .Distinct(StringComparer.Ordinal)
            .Select(option => new InputPollOption(option))
            .ToList();

        if (string.IsNullOrWhiteSpace(eventEntity.Question) || options.Count < 2)
        {
            logger.LogWarning(
                "Publish-now rejected for event {EventId}: invalid poll data (question/options).",
                eventEntity.Id);
            await botClient.SendMessage(
                message.Chat.Id,
                "Нельзя опубликовать событие: у опроса должен быть непустой вопрос и минимум 2 непустых варианта ответа.",
                cancellationToken: cancellationToken);
            return;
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
                eventEntity.PollStartDate = DateTime.UtcNow;

                await dbContext.SaveChangesAsync(cancellationToken);

                await botClient.SendMessage(
                    message.Chat.Id,
                    $"Событие опубликовано. MessageId={pollMessage.MessageId}",
                    cancellationToken: cancellationToken);
                return;
            }
            catch (ApiRequestException apiException)
            {
                var newChatId = await chatMigrationService.TryUpdateChatIdAsync(dbContext, eventEntity, apiException, cancellationToken);
                if (newChatId.HasValue && attempt == 1)
                {
                    logger.LogWarning("Retry publish-now for event {EventId} after chat migration to {ChatId}", eventEntity.Id, newChatId.Value);
                    continue;
                }

                logger.LogError(apiException, "Publish-now failed for event {EventId}", eventEntity.Id);
                await botClient.SendMessage(message.Chat.Id, $"Ошибка публикации: {apiException.Message}", cancellationToken: cancellationToken);
                return;
            }
        }
    }

    private async Task HandleRemindNowAsync(Message message, string[] tokens, BotDbContext dbContext, CancellationToken cancellationToken)
    {
        if (!TryGetEventId(tokens, out var eventId))
        {
            await botClient.SendMessage(message.Chat.Id, "Формат: /event_remind_now <id>", cancellationToken: cancellationToken);
            return;
        }

        var eventEntity = await dbContext.Events.FirstOrDefaultAsync(x => x.Id == eventId, cancellationToken);
        if (eventEntity is null)
        {
            await botClient.SendMessage(message.Chat.Id, "Событие не найдено.", cancellationToken: cancellationToken);
            return;
        }

        if (eventEntity.Status != EventStatus.Published)
        {
            await botClient.SendMessage(message.Chat.Id, "Ручное напоминание доступно только для активного (Published) события.", cancellationToken: cancellationToken);
            return;
        }

        if (!eventEntity.PublishedPollMessageId.HasValue)
        {
            await botClient.SendMessage(message.Chat.Id, "Нельзя отправить напоминание: у события отсутствует MessageId опубликованного опроса.", cancellationToken: cancellationToken);
            return;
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

                await botClient.SendMessage(message.Chat.Id, "Ручное напоминание отправлено.", cancellationToken: cancellationToken);
                return;
            }
            catch (ApiRequestException apiException)
            {
                var newChatId = await chatMigrationService.TryUpdateChatIdAsync(dbContext, eventEntity, apiException, cancellationToken);
                if (newChatId.HasValue && attempt == 1)
                {
                    logger.LogWarning("Retry manual reminder for event {EventId} after chat migration to {ChatId}", eventEntity.Id, newChatId.Value);
                    continue;
                }

                logger.LogError(apiException, "Manual reminder failed for event {EventId}", eventEntity.Id);
                await botClient.SendMessage(message.Chat.Id, $"Ошибка отправки напоминания: {apiException.Message}", cancellationToken: cancellationToken);
                return;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Manual reminder failed for event {EventId}", eventEntity.Id);
                await botClient.SendMessage(message.Chat.Id, $"Ошибка отправки напоминания: {exception.Message}", cancellationToken: cancellationToken);
                return;
            }
        }
    }

    private async Task HandleCompleteNowAsync(Message message, string[] tokens, BotDbContext dbContext, CancellationToken cancellationToken)
    {
        if (!TryGetEventId(tokens, out var eventId))
        {
            await botClient.SendMessage(message.Chat.Id, "Формат: /event_complete_now <id>", cancellationToken: cancellationToken);
            return;
        }

        var eventEntity = await dbContext.Events.FirstOrDefaultAsync(x => x.Id == eventId, cancellationToken);
        if (eventEntity is null)
        {
            await botClient.SendMessage(message.Chat.Id, "Событие не найдено.", cancellationToken: cancellationToken);
            return;
        }

        if (eventEntity.Status == EventStatus.Completed)
        {
            await botClient.SendMessage(message.Chat.Id, "Событие уже завершено.", cancellationToken: cancellationToken);
            return;
        }

        if (eventEntity.Status == EventStatus.Created)
        {
            eventEntity.Status = EventStatus.Completed;
            await dbContext.SaveChangesAsync(cancellationToken);
            await botClient.SendMessage(message.Chat.Id, "Событие завершено без публикации.", cancellationToken: cancellationToken);
            return;
        }

        if (!eventEntity.PublishedPollMessageId.HasValue)
        {
            eventEntity.Status = EventStatus.Completed;
            await dbContext.SaveChangesAsync(cancellationToken);
            await botClient.SendMessage(message.Chat.Id, "Событие завершено. MessageId опубликованного опроса отсутствовал.", cancellationToken: cancellationToken);
            return;
        }

        try
        {
            var poll = await StopPollWithRetryAsync(eventEntity, dbContext, cancellationToken);
            var pollVotes = await dbContext.PollVotes
                .Where(x => x.EventId == eventEntity.Id)
                .ToListAsync(cancellationToken);

            var report = reportFormatter.Build(eventEntity, poll, pollVotes);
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
                    await botClient.SendMessage(recipientId, report, cancellationToken: cancellationToken);
                    deliveredCount++;
                    deliveredRecipientIds.Add(recipientId);
                }
                catch (Exception sendException)
                {
                    logger.LogWarning(
                        sendException,
                        "Failed to send force-complete report for event {EventId} to admin {AdminId}",
                        eventEntity.Id,
                        recipientId);
                }
            }

            eventEntity.Status = EventStatus.Completed;
            await dbContext.SaveChangesAsync(cancellationToken);

            var recipientListText = deliveredRecipientIds.Count == 0
                ? "никому"
                : string.Join(", ", deliveredRecipientIds.Select(id => adminNamesByTelegramId.GetValueOrDefault(id, id.ToString())));

            await SendCompletionNotificationToTargetChatAsync(
                eventEntity,
                dbContext,
                $"Голосование окончено, отчет с итогами отправлен: {recipientListText}.",
                cancellationToken);

            await botClient.SendMessage(
                message.Chat.Id,
                $"Событие принудительно завершено, отчет отправлен {deliveredCount}/{recipients.Count} получателям.",
                cancellationToken: cancellationToken);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Force-complete failed for event {EventId}", eventEntity.Id);
            await botClient.SendMessage(message.Chat.Id, $"Ошибка завершения: {exception.Message}", cancellationToken: cancellationToken);
        }
    }

    private async Task HandleCancelEventAsync(Message message, string[] tokens, BotDbContext dbContext, CancellationToken cancellationToken)
    {
        if (!TryGetEventId(tokens, out var eventId))
        {
            await botClient.SendMessage(message.Chat.Id, "Формат: /event_cancel <id>", cancellationToken: cancellationToken);
            return;
        }

        var eventEntity = await dbContext.Events.FirstOrDefaultAsync(x => x.Id == eventId, cancellationToken);
        if (eventEntity is null)
        {
            await botClient.SendMessage(message.Chat.Id, "Событие не найдено.", cancellationToken: cancellationToken);
            return;
        }

        if (eventEntity.Status == EventStatus.Completed)
        {
            await botClient.SendMessage(message.Chat.Id, "Событие уже завершено/отменено.", cancellationToken: cancellationToken);
            return;
        }

        if (eventEntity.Status == EventStatus.Published && eventEntity.PublishedPollMessageId.HasValue)
        {
            try
            {
                await StopPollWithRetryAsync(eventEntity, dbContext, cancellationToken);
            }
            catch (Exception exception)
            {
                logger.LogWarning(exception, "Unable to stop poll while cancelling event {EventId}", eventEntity.Id);
            }
        }

        eventEntity.Status = EventStatus.Completed;
        eventEntity.PendingReminders = [];

        await dbContext.SaveChangesAsync(cancellationToken);

        await botClient.SendMessage(message.Chat.Id, "Событие отменено.", cancellationToken: cancellationToken);

        if (message.From is null || eventEntity.CreatorTelegramId == message.From.Id)
        {
            return;
        }

        await botClient.SendMessage(
            eventEntity.CreatorTelegramId,
            $"Событие {eventEntity.Id} было отменено администратором @{message.From.Username ?? message.From.Id.ToString()}.",
            cancellationToken: cancellationToken);
    }

    private async Task<Poll> StopPollWithRetryAsync(Event eventEntity, BotDbContext dbContext, CancellationToken cancellationToken)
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
            catch (ApiRequestException apiException)
            {
                var newChatId = await chatMigrationService.TryUpdateChatIdAsync(dbContext, eventEntity, apiException, cancellationToken);
                if (newChatId.HasValue && attempt == 1)
                {
                    continue;
                }

                throw;
            }
        }

        throw new InvalidOperationException("Unable to stop poll after migration retry.");
    }

    private static bool TryGetEventId(string[] tokens, out Guid eventId)
    {
        eventId = default;
        if (tokens.Length < 2)
        {
            return false;
        }

        return Guid.TryParse(tokens[1], out eventId);
    }

    private static PollType ResolvePollType(string pollType)
    {
        return Enum.TryParse<PollType>(pollType, true, out var parsed)
            ? parsed
            : PollType.Regular;
    }

    private static string FormatStatus(EventStatus status)
    {
        return status switch
        {
            EventStatus.Created => "Created (ожидает публикации)",
            EventStatus.Published => "Published (активен)",
            EventStatus.Completed => "Completed (завершен)",
            _ => status.ToString()
        };
    }

    private async Task SendCompletionNotificationToTargetChatAsync(
        Event eventEntity,
        BotDbContext dbContext,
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
            catch (ApiRequestException apiException)
            {
                var newChatId = await chatMigrationService.TryUpdateChatIdAsync(dbContext, eventEntity, apiException, cancellationToken);
                if (newChatId.HasValue && attempt == 1)
                {
                    logger.LogWarning(
                        "Retry completion notification for event {EventId} after chat migration to {ChatId}",
                        eventEntity.Id,
                        newChatId.Value);
                    continue;
                }

                logger.LogWarning(
                    apiException,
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

}
