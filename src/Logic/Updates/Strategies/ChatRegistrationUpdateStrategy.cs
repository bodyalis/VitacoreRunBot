using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using VitacoreRunBot.Services;

namespace VitacoreRunBot.Updates.Strategies;

/// <summary>
/// Captures chat registration and migration updates to keep target chat id in sync.
/// </summary>
public sealed class ChatRegistrationUpdateStrategy(
    BotIdentityService botIdentityService,
    ITargetChatService targetChatService,
    ILogger<ChatRegistrationUpdateStrategy> logger) : IUpdateStrategy
{
    /// <inheritdoc />
    public bool CanHandle(Update update)
    {
        if (update.MyChatMember is not null)
        {
            return true;
        }

        if (update.Message?.MigrateToChatId is not null)
        {
            return true;
        }

        return update.Message?.NewChatMembers is { Length: > 0 };
    }

    /// <inheritdoc />
    public async Task HandleAsync(Update update, CancellationToken cancellationToken)
    {
        if (update.MyChatMember is not null)
        {
            await HandleMyChatMemberAsync(update.MyChatMember, cancellationToken);
            return;
        }

        if (update.Message?.NewChatMembers is { Length: > 0 })
        {
            await HandleNewChatMembersMessageAsync(update.Message, cancellationToken);
            return;
        }

        if (update.Message?.MigrateToChatId is { } migrateToChatId)
        {
            await targetChatService.SaveTargetChatIdAsync(migrateToChatId, cancellationToken);
            logger.LogInformation(
                "Registered target chat via migration message: {OldChatId} -> {NewChatId}",
                update.Message.Chat.Id,
                migrateToChatId);
        }
    }

    private async Task HandleMyChatMemberAsync(ChatMemberUpdated chatMemberUpdated, CancellationToken cancellationToken)
    {
        if (chatMemberUpdated.Chat.Type is not (ChatType.Group or ChatType.Supergroup))
        {
            return;
        }

        var botId = await botIdentityService.GetBotIdAsync(cancellationToken);
        if (chatMemberUpdated.NewChatMember.User.Id != botId)
        {
            return;
        }

        var status = chatMemberUpdated.NewChatMember.Status;
        if (status is not (ChatMemberStatus.Member or ChatMemberStatus.Administrator))
        {
            return;
        }

        await targetChatService.SaveTargetChatIdAsync(chatMemberUpdated.Chat.Id, cancellationToken);
        logger.LogInformation("Registered target chat via my_chat_member update: {ChatId}", chatMemberUpdated.Chat.Id);
    }

    private async Task HandleNewChatMembersMessageAsync(Message message, CancellationToken cancellationToken)
    {
        if (message.Chat.Type is not (ChatType.Group or ChatType.Supergroup))
        {
            return;
        }

        var botId = await botIdentityService.GetBotIdAsync(cancellationToken);
        var botAdded = message.NewChatMembers!.Any(member => member.Id == botId);
        if (!botAdded)
        {
            return;
        }

        await targetChatService.SaveTargetChatIdAsync(message.Chat.Id, cancellationToken);
        logger.LogInformation("Registered target chat via new_chat_members message: {ChatId}", message.Chat.Id);
    }
}
