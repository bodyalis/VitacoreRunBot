using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VitacoreRunBot.Configuration;
using VitacoreRunBot.Constants;
using VitacoreRunBot.Data;
using VitacoreRunBot.Data.Entities;

namespace VitacoreRunBot.Services;

/// <summary>
/// Reads and stores target group chat id for event publication.
/// </summary>
public sealed class TargetChatService(
    IDbContextFactory<BotDbContext> dbContextFactory,
    IOptions<BotOptions> botOptions,
    ILogger<TargetChatService> logger) : ITargetChatService
{
    /// <inheritdoc />
    public async Task<long?> GetTargetChatIdAsync(CancellationToken cancellationToken)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var setting = await dbContext.Settings.FindAsync([BotSettingKeys.TargetChatId], cancellationToken);
        if (setting is not null && long.TryParse(setting.Value, out var chatId))
        {
            return chatId;
        }

        if (botOptions.Value.TargetChatId.HasValue && botOptions.Value.TargetChatId.Value != 0)
        {
            return botOptions.Value.TargetChatId.Value;
        }

        return null;
    }

    /// <inheritdoc />
    public async Task SaveTargetChatIdAsync(long chatId, CancellationToken cancellationToken)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var setting = await dbContext.Settings.FindAsync([BotSettingKeys.TargetChatId], cancellationToken);
        if (setting is null)
        {
            dbContext.Settings.Add(new BotSetting
            {
                Key = BotSettingKeys.TargetChatId,
                Value = chatId.ToString(),
                UpdatedAt = DateTime.UtcNow
            });
        }
        else
        {
            setting.Value = chatId.ToString();
            setting.UpdatedAt = DateTime.UtcNow;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Target chat id set to {ChatId}", chatId);
    }
}
