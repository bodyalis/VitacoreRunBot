using Telegram.Bot;
using Telegram.Bot.Types;
using VitacoreRunBot.Services;

namespace VitacoreRunBot.Updates.Private.Handlers;

/// <summary>
/// Starts interactive event creation when admin sends the create command.
/// </summary>
public sealed class CreateEventCommandHandler(
    ITelegramBotClient botClient,
    IEventCreationSessionStore eventCreationSessionStore,
    IDateTimeInputParser dateTimeInputParser) : IPrivateMessageHandler
{
    /// <inheritdoc />
    public bool CanHandle(Message message, EventCreationSession? session)
    {
        return string.Equals(TelegramCommandParser.ExtractCommand(message.Text), "/create_event", StringComparison.OrdinalIgnoreCase);
    }

    /// <inheritdoc />
    public async Task HandleAsync(Message message, EventCreationSession? session, CancellationToken cancellationToken)
    {
        if (message.From is null)
        {
            return;
        }

        var userSession = eventCreationSessionStore.GetOrCreate(message.From.Id);
        userSession.Step = EventCreationStep.AwaitingPoll;
        userSession.Question = string.Empty;
        userSession.Options = [];
        userSession.AllowsMultipleAnswers = false;
        userSession.IsAnonymous = false;
        userSession.PollType = "Regular";
        userSession.PollStartDateUtc = null;

        await botClient.SendMessage(
            message.Chat.Id,
            $"Отправьте мне готовый опрос с вариантами ответов (через скрепку).\nЧасовой пояс ввода: {dateTimeInputParser.TimeZoneId}\nДля отмены используйте /cancel.",
            cancellationToken: cancellationToken);
    }
}
