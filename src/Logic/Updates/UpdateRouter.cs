using Telegram.Bot;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using VitacoreRunBot.Services;

namespace VitacoreRunBot.Updates;

/// <summary>
/// Routes incoming Telegram updates to the first matching update strategy.
/// </summary>
public sealed class UpdateRouter(
    IServiceScopeFactory serviceScopeFactory,
    ILogger<UpdateRouter> logger) : IUpdateHandler
{
    /// <summary>
    /// Handles single Telegram update.
    /// </summary>
    /// <param name="botClient">Telegram bot client.</param>
    /// <param name="update">Incoming update.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    public async Task HandleUpdateAsync(ITelegramBotClient botClient, Update update, CancellationToken cancellationToken)
    {
        await using var scope = serviceScopeFactory.CreateAsyncScope();
        var userDirectoryService = scope.ServiceProvider.GetRequiredService<IUserDirectoryService>();
        var strategies = scope.ServiceProvider.GetRequiredService<IEnumerable<IUpdateStrategy>>();

        foreach (var user in ExtractKnownUsers(update))
        {
            await userDirectoryService.UpsertAsync(user, cancellationToken);
        }

        foreach (var strategy in strategies)
        {
            if (!strategy.CanHandle(update))
            {
                continue;
            }

            await strategy.HandleAsync(update, cancellationToken);
            return;
        }

        logger.LogDebug("No strategy found for update type {UpdateType}", update.Type);
    }

    /// <summary>
    /// Handles polling errors emitted by Telegram.Bot.
    /// </summary>
    /// <param name="botClient">Telegram bot client.</param>
    /// <param name="exception">Error details.</param>
    /// <param name="source">Error source.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    public Task HandleErrorAsync(ITelegramBotClient botClient, Exception exception, HandleErrorSource source, CancellationToken cancellationToken)
    {
        logger.LogError(exception, "Telegram update handling error from {Source}", source);
        return Task.CompletedTask;
    }

    private static IEnumerable<User> ExtractKnownUsers(Update update)
    {
        var users = new List<User>();

        if (update.Message?.From is not null)
        {
            users.Add(update.Message.From);
        }

        if (update.Message?.NewChatMembers is { Length: > 0 })
        {
            users.AddRange(update.Message.NewChatMembers);
        }

        if (update.EditedMessage?.From is not null)
        {
            users.Add(update.EditedMessage.From);
        }

        if (update.CallbackQuery?.From is not null)
        {
            users.Add(update.CallbackQuery.From);
        }

        if (update.PollAnswer?.User is not null)
        {
            users.Add(update.PollAnswer.User);
        }

        if (update.MyChatMember?.From is not null)
        {
            users.Add(update.MyChatMember.From);
        }

        if (update.MyChatMember?.NewChatMember?.User is not null)
        {
            users.Add(update.MyChatMember.NewChatMember.User);
        }

        if (update.ChatMember?.From is not null)
        {
            users.Add(update.ChatMember.From);
        }

        if (update.ChatMember?.NewChatMember?.User is not null)
        {
            users.Add(update.ChatMember.NewChatMember.User);
        }

        return users
            .GroupBy(x => x.Id)
            .Select(group => group.First());
    }
}
