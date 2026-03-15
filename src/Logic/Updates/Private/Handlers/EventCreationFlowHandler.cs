using Microsoft.EntityFrameworkCore;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using VitacoreRunBot.Data;
using VitacoreRunBot.Data.Entities;
using VitacoreRunBot.Services;

namespace VitacoreRunBot.Updates.Private.Handlers;

/// <summary>
/// Handles multi-step private chat flow that collects poll settings and stores events.
/// </summary>
public sealed class EventCreationFlowHandler(
    ITelegramBotClient botClient,
    IDbContextFactory<BotDbContext> dbContextFactory,
    IEventCreationSessionStore eventCreationSessionStore,
    ITargetChatService targetChatService,
    IReminderCalculator reminderCalculator,
    IDateTimeInputParser dateTimeInputParser,
    ILogger<EventCreationFlowHandler> logger) : IPrivateMessageHandler
{
    /// <inheritdoc />
    public bool CanHandle(Message message, EventCreationSession? session)
    {
        if (session is null)
        {
            return false;
        }

        return session.Step != EventCreationStep.None || IsCancelCommand(message.Text);
    }

    /// <inheritdoc />
    public async Task HandleAsync(Message message, EventCreationSession? session, CancellationToken cancellationToken)
    {
        if (message.From is null || session is null)
        {
            return;
        }

        if (IsCancelCommand(message.Text))
        {
            eventCreationSessionStore.Clear(message.From.Id);
            await botClient.SendMessage(
                message.Chat.Id,
                "Создание события отменено.",
                cancellationToken: cancellationToken);
            return;
        }

        switch (session.Step)
        {
            case EventCreationStep.AwaitingPoll:
                await HandlePollStepAsync(message, session, cancellationToken);
                break;
            case EventCreationStep.AwaitingStartDate:
                await HandleStartDateStepAsync(message, session, cancellationToken);
                break;
            case EventCreationStep.AwaitingEndDate:
                await HandleEndDateStepAsync(message, session, cancellationToken);
                break;
            default:
                await botClient.SendMessage(
                    message.Chat.Id,
                    "Не удалось распознать состояние создания события. Начните заново командой /create_event.",
                    cancellationToken: cancellationToken);
                eventCreationSessionStore.Clear(message.From.Id);
                break;
        }
    }

    private async Task HandlePollStepAsync(Message message, EventCreationSession session, CancellationToken cancellationToken)
    {
        if (message.Poll is null)
        {
            await botClient.SendMessage(
                message.Chat.Id,
                "Ожидаю сообщение типа Poll. Перешлите или отправьте готовый опрос.",
                cancellationToken: cancellationToken);
            return;
        }

        var options = message.Poll.Options
            .Select(option => option.Text.Trim())
            .Where(option => !string.IsNullOrWhiteSpace(option))
            .Distinct(StringComparer.Ordinal)
            .ToList();


        session.Question = message.Poll.Question.Trim();
        session.Options = options;
        session.AllowsMultipleAnswers = message.Poll.AllowsMultipleAnswers;
        session.IsAnonymous = false;
        session.PollType = message.Poll.Type.ToString();
        session.Step = EventCreationStep.AwaitingStartDate;

        var anonymityNotice = message.Poll.IsAnonymous
            ? "\nАнонимные голосования отключены: опрос будет опубликован неанонимным для формирования отчета."
            : string.Empty;

        await botClient.SendMessage(
            message.Chat.Id,
            "Введите дату и время публикации опроса в чате (dd.MM.yyyy HH:mm) или отправьте /skip, чтобы опубликовать сразу." + anonymityNotice,
            cancellationToken: cancellationToken);
    }

    private async Task HandleStartDateStepAsync(Message message, EventCreationSession session, CancellationToken cancellationToken)
    {
        DateTime startDateUtc;
        if (IsSkipCommand(message.Text))
        {
            startDateUtc = DateTime.UtcNow;
        }
        else if (string.IsNullOrWhiteSpace(message.Text) || !dateTimeInputParser.TryParseToUtc(message.Text, out startDateUtc))
        {
            await botClient.SendMessage(
                message.Chat.Id,
                "Неверный формат даты. Используйте dd.MM.yyyy HH:mm или /skip.",
                cancellationToken: cancellationToken);
            return;
        }

        if (!IsSkipCommand(message.Text) && startDateUtc <= DateTime.UtcNow)
        {
            await botClient.SendMessage(
                message.Chat.Id,
                "Дата публикации должна быть в будущем.",
                cancellationToken: cancellationToken);
            return;
        }

        session.PollStartDateUtc = startDateUtc;
        session.Step = EventCreationStep.AwaitingEndDate;

        await botClient.SendMessage(
            message.Chat.Id,
            "Введите дату и время закрытия (dd.MM.yyyy HH:mm) или количество дней актуальности (например: 3).",
            cancellationToken: cancellationToken);
    }

    private async Task HandleEndDateStepAsync(Message message, EventCreationSession session, CancellationToken cancellationToken)
    {
        if (!session.PollStartDateUtc.HasValue)
        {
            await botClient.SendMessage(
                message.Chat.Id,
                "Дата старта не задана. Начните создание заново через /create_event.",
                cancellationToken: cancellationToken);
            eventCreationSessionStore.Clear(session.UserId);
            return;
        }

        if (!TryParseEndDateInput(message.Text, session.PollStartDateUtc.Value, out var endDateUtc))
        {
            await botClient.SendMessage(
                message.Chat.Id,
                "Неверный формат. Введите дату dd.MM.yyyy HH:mm или число дней (например: 3).",
                cancellationToken: cancellationToken);
            return;
        }

        if (endDateUtc <= session.PollStartDateUtc.Value)
        {
            await botClient.SendMessage(
                message.Chat.Id,
                "Дата закрытия должна быть позже даты публикации.",
                cancellationToken: cancellationToken);
            return;
        }

        var targetChatId = await targetChatService.GetTargetChatIdAsync(cancellationToken);
        if (!targetChatId.HasValue)
        {
            await botClient.SendMessage(
                message.Chat.Id,
                "Не удалось определить целевой чат. Добавьте бота в беговой чат и дайте ему доступ к сообщениям.",
                cancellationToken: cancellationToken);
            return;
        }

        var reminders = reminderCalculator.Calculate(session.PollStartDateUtc.Value, endDateUtc).ToList();

        var eventEntity = new Event
        {
            Id = Guid.NewGuid(),
            CreatorTelegramId = session.UserId,
            TargetChatId = targetChatId.Value,
            Question = session.Question,
            Options = session.Options,
            AllowsMultipleAnswers = session.AllowsMultipleAnswers,
            IsAnonymous = false,
            PollType = session.PollType,
            PollStartDate = session.PollStartDateUtc.Value,
            PollEndDate = endDateUtc,
            PendingReminders = reminders,
            Status = EventStatus.Created
        };

        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        dbContext.Events.Add(eventEntity);
        await dbContext.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Event {EventId} created by {CreatorId}. Start={StartDate:u} End={EndDate:u} Reminders={ReminderCount}",
            eventEntity.Id,
            eventEntity.CreatorTelegramId,
            eventEntity.PollStartDate,
            eventEntity.PollEndDate,
            eventEntity.PendingReminders.Count);

        eventCreationSessionStore.Clear(session.UserId);

        await botClient.SendMessage(
            message.Chat.Id,
            $"Событие создано.\nСтарт: {dateTimeInputParser.FormatFromUtc(eventEntity.PollStartDate)}\nЗавершение: {dateTimeInputParser.FormatFromUtc(eventEntity.PollEndDate)}\nМультивыбор: {(eventEntity.AllowsMultipleAnswers ? "да" : "нет")}\nАнонимность: нет (принудительно)\nТип: {FormatPollType(eventEntity.PollType)}\nНапоминаний: {eventEntity.PendingReminders.Count}",
            cancellationToken: cancellationToken);
    }

    private bool TryParseEndDateInput(string? text, DateTime pollStartDateUtc, out DateTime endDateUtc)
    {
        endDateUtc = default;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var normalized = text.Trim();

        if (int.TryParse(normalized, out var days))
        {
            if (days <= 0)
            {
                return false;
            }

            endDateUtc = pollStartDateUtc.AddDays(days);
            return true;
        }

        return dateTimeInputParser.TryParseToUtc(normalized, out endDateUtc);
    }

    private static bool IsSkipCommand(string? text)
    {
        return string.Equals(TelegramCommandParser.ExtractCommand(text), "/skip", StringComparison.OrdinalIgnoreCase);
    }

    private static string FormatPollType(string pollType)
    {
        return Enum.TryParse<PollType>(pollType, true, out var parsed)
            ? parsed switch
            {
                PollType.Regular => "обычный",
                PollType.Quiz => "викторина",
                _ => parsed.ToString()
            }
            : pollType;
    }

    private static bool IsCancelCommand(string? text)
    {
        return string.Equals(TelegramCommandParser.ExtractCommand(text), "/cancel", StringComparison.OrdinalIgnoreCase);
    }
}
