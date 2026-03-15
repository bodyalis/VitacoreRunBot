using Microsoft.EntityFrameworkCore;
using Telegram.Bot.Types;
using VitacoreRunBot.Data;
using VitacoreRunBot.Data.Entities;

namespace VitacoreRunBot.Services;

/// <summary>
/// Database-backed user directory for Telegram id and username resolution.
/// </summary>
public sealed class UserDirectoryService(
    IDbContextFactory<BotDbContext> dbContextFactory,
    ILogger<UserDirectoryService> logger) : IUserDirectoryService
{
    /// <inheritdoc />
    public async Task UpsertAsync(User user, CancellationToken cancellationToken)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);

        var existing = await dbContext.BotUsers.FindAsync([user.Id], cancellationToken);
        var username = TelegramUsername.Clean(user.Username);
        var normalizedUsername = TelegramUsername.Normalize(username);

        if (existing is null)
        {
            dbContext.BotUsers.Add(new BotUser
            {
                TelegramId = user.Id,
                Username = username,
                UsernameNormalized = normalizedUsername,
                UpdatedAt = DateTime.UtcNow
            });
        }
        else
        {
            existing.Username = username;
            existing.UsernameNormalized = normalizedUsername;
            existing.UpdatedAt = DateTime.UtcNow;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        logger.LogDebug("User directory upsert for TelegramId={TelegramId}, Username={Username}", user.Id, username ?? "<null>");
    }

    /// <inheritdoc />
    public async Task<long?> ResolveTelegramIdByUsernameAsync(string usernameOrMention, CancellationToken cancellationToken)
    {
        var normalized = TelegramUsername.Normalize(usernameOrMention);
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return null;
        }

        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var user = await dbContext.BotUsers
            .Where(x => x.UsernameNormalized == normalized)
            .OrderByDescending(x => x.UpdatedAt)
            .FirstOrDefaultAsync(cancellationToken);

        return user?.TelegramId;
    }

    /// <inheritdoc />
    public async Task<string?> GetUsernameByTelegramIdAsync(long telegramId, CancellationToken cancellationToken)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var user = await dbContext.BotUsers.FindAsync([telegramId], cancellationToken);
        return user?.Username;
    }
}
