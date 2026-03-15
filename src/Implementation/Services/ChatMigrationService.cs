using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Telegram.Bot.Exceptions;
using VitacoreRunBot.Constants;
using VitacoreRunBot.Data;
using VitacoreRunBot.Data.Entities;

namespace VitacoreRunBot.Services;

/// <summary>
/// Detects Telegram chat migrations and updates affected records.
/// </summary>
public sealed class ChatMigrationService(ILogger<ChatMigrationService> logger) : IChatMigrationService
{
    /// <inheritdoc />
    public async Task<long?> TryUpdateChatIdAsync(
        BotDbContext dbContext,
        Event eventEntity,
        ApiRequestException exception,
        CancellationToken cancellationToken)
    {
        var migratedChatId = ExtractMigratedChatId(exception);
        if (!migratedChatId.HasValue)
        {
            migratedChatId = await GetTargetChatIdFromSettingsAsync(dbContext, cancellationToken);
        }

        if (!migratedChatId.HasValue || migratedChatId.Value == eventEntity.TargetChatId)
        {
            return null;
        }

        var oldChatId = eventEntity.TargetChatId;
        eventEntity.TargetChatId = migratedChatId.Value;

        var relatedEvents = await dbContext.Events
            .Where(x => x.Id != eventEntity.Id && x.TargetChatId == oldChatId && x.Status != EventStatus.Completed)
            .ToListAsync(cancellationToken);

        foreach (var relatedEvent in relatedEvents)
        {
            relatedEvent.TargetChatId = migratedChatId.Value;
        }

        var targetChatIdSetting = await dbContext.Settings.FindAsync([BotSettingKeys.TargetChatId], cancellationToken);
        if (targetChatIdSetting is not null)
        {
            targetChatIdSetting.Value = migratedChatId.Value.ToString();
            targetChatIdSetting.UpdatedAt = DateTime.UtcNow;
        }

        logger.LogWarning(
            "Chat migration detected for event {EventId}: {OldChatId} -> {NewChatId}. Updated {RelatedCount} related events",
            eventEntity.Id,
            oldChatId,
            migratedChatId.Value,
            relatedEvents.Count);

        return migratedChatId.Value;
    }

    private static long? ExtractMigratedChatId(ApiRequestException exception)
    {
        if (exception.Parameters?.MigrateToChatId is long migrateToChatId && migrateToChatId != 0)
        {
            return migrateToChatId;
        }

        var match = Regex.Match(
            exception.Message,
            @"migrate_to_chat_id\s*[:=]\s*(-?\d+)",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        if (match.Success && long.TryParse(match.Groups[1].Value, out var parsedChatId))
        {
            return parsedChatId;
        }

        return null;
    }

    private static async Task<long?> GetTargetChatIdFromSettingsAsync(BotDbContext dbContext, CancellationToken cancellationToken)
    {
        var setting = await dbContext.Settings.FindAsync([BotSettingKeys.TargetChatId], cancellationToken);
        if (setting is null)
        {
            return null;
        }

        return long.TryParse(setting.Value, out var chatId)
            ? chatId
            : null;
    }
}
