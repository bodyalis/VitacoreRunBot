using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VitacoreRunBot.Configuration;
using VitacoreRunBot.Data;
using VitacoreRunBot.Data.Entities;

namespace VitacoreRunBot.Services;

/// <summary>
/// Database-backed implementation of admin authorization and management.
/// </summary>
public sealed class AdminAccessService(
    IDbContextFactory<BotDbContext> dbContextFactory,
    IUserDirectoryService userDirectoryService,
    IOptions<BotOptions> botOptions,
    ILogger<AdminAccessService> logger) : IAdminAccessService
{
    /// <inheritdoc />
    public bool IsSuperAdmin(long telegramId, string? username = null)
    {
        var configuredId = botOptions.Value.SuperAdminTelegramId;
        if (configuredId > 0 && telegramId == configuredId)
        {
            return true;
        }

        var configuredUsername = TelegramUsername.Normalize(botOptions.Value.SuperAdminUsername);
        if (string.IsNullOrWhiteSpace(configuredUsername))
        {
            return false;
        }

        return string.Equals(configuredUsername, TelegramUsername.Normalize(username), StringComparison.OrdinalIgnoreCase);
    }

    /// <inheritdoc />
    public async Task<bool> IsAuthorizedAsync(long telegramId, string? username, CancellationToken cancellationToken)
    {
        if (IsSuperAdmin(telegramId, username))
        {
            return true;
        }

        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var admin = await dbContext.Admins.FirstOrDefaultAsync(x => x.TelegramId == telegramId, cancellationToken);
        if (admin is null)
        {
            return false;
        }

        if (TryApplyAdminUsername(admin, username))
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return true;
    }

    /// <inheritdoc />
    public async Task<AdminOperationResult> AddAdminByReferenceAsync(string adminReference, CancellationToken cancellationToken)
    {
        var resolution = await ResolveTelegramIdAsync(adminReference, cancellationToken);
        if (!resolution.Success || !resolution.TelegramId.HasValue)
        {
            return resolution;
        }

        var added = await AddAdminAsync(resolution.TelegramId.Value, resolution.Username, cancellationToken);
        if (!added)
        {
            return new AdminOperationResult(
                false,
                "Не удалось добавить админа (возможно, он уже есть или это Super Admin).",
                resolution.TelegramId.Value,
                resolution.Username);
        }

        return new AdminOperationResult(
            true,
            $"Пользователь {(resolution.Username is null ? resolution.TelegramId.Value.ToString() : "@" + resolution.Username)} добавлен в список админов.",
            resolution.TelegramId.Value,
            resolution.Username);
    }

    /// <inheritdoc />
    public async Task<AdminOperationResult> RemoveAdminByReferenceAsync(string adminReference, CancellationToken cancellationToken)
    {
        var resolution = await ResolveTelegramIdAsync(adminReference, cancellationToken);
        if (!resolution.Success || !resolution.TelegramId.HasValue)
        {
            return resolution;
        }

        var removed = await RemoveAdminAsync(resolution.TelegramId.Value, resolution.Username, cancellationToken);
        if (!removed)
        {
            return new AdminOperationResult(
                false,
                "Не удалось удалить админа (возможно, его нет в списке или это Super Admin).",
                resolution.TelegramId.Value,
                resolution.Username);
        }

        return new AdminOperationResult(
            true,
            $"Пользователь {(resolution.Username is null ? resolution.TelegramId.Value.ToString() : "@" + resolution.Username)} удален из списка админов.",
            resolution.TelegramId.Value,
            resolution.Username);
    }

    /// <inheritdoc />
    public async Task<bool> AddAdminAsync(long telegramId, string? username, CancellationToken cancellationToken)
    {
        if (IsSuperAdmin(telegramId, username))
        {
            return false;
        }

        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var existing = await dbContext.Admins.FindAsync([telegramId], cancellationToken);
        if (existing is not null)
        {
            if (TryApplyAdminUsername(existing, username))
            {
                await dbContext.SaveChangesAsync(cancellationToken);
            }

            return false;
        }

        var cleanedUsername = TelegramUsername.Clean(username);

        dbContext.Admins.Add(new Admin
        {
            TelegramId = telegramId,
            Username = cleanedUsername,
            UsernameNormalized = TelegramUsername.Normalize(cleanedUsername),
            AddedAt = DateTime.UtcNow
        });

        await dbContext.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Admin {TelegramId} ({Username}) added", telegramId, cleanedUsername ?? "<null>");

        return true;
    }

    /// <inheritdoc />
    public async Task<bool> RemoveAdminAsync(long telegramId, string? username, CancellationToken cancellationToken)
    {
        if (IsSuperAdmin(telegramId, username))
        {
            return false;
        }

        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var existing = await dbContext.Admins.FindAsync([telegramId], cancellationToken);
        if (existing is null)
        {
            return false;
        }

        dbContext.Admins.Remove(existing);
        await dbContext.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Admin {TelegramId} removed", telegramId);

        return true;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AdminListItem>> ListAdminsAsync(CancellationToken cancellationToken)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var admins = await dbContext.Admins
            .OrderBy(x => x.TelegramId)
            .ToListAsync(cancellationToken);

        var hasUpdates = false;
        foreach (var admin in admins)
        {
            if (!string.IsNullOrWhiteSpace(admin.Username))
            {
                continue;
            }

            var usernameFromDirectory = await userDirectoryService.GetUsernameByTelegramIdAsync(admin.TelegramId, cancellationToken);
            if (TryApplyAdminUsername(admin, usernameFromDirectory))
            {
                hasUpdates = true;
            }
        }

        if (hasUpdates)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        var result = admins
            .Select(x => new AdminListItem(x.TelegramId, x.Username, false))
            .ToList();

        var configuredSuperAdminId = botOptions.Value.SuperAdminTelegramId > 0
            ? botOptions.Value.SuperAdminTelegramId
            : (long?)null;
        var configuredSuperAdminUsername = TelegramUsername.Clean(botOptions.Value.SuperAdminUsername);

        if (configuredSuperAdminId.HasValue)
        {
            var index = result.FindIndex(x => x.TelegramId == configuredSuperAdminId.Value);
            var username = configuredSuperAdminUsername;
            if (string.IsNullOrWhiteSpace(username))
            {
                username = await userDirectoryService.GetUsernameByTelegramIdAsync(configuredSuperAdminId.Value, cancellationToken);
                username = TelegramUsername.Clean(username);
            }

            if (index >= 0)
            {
                var existing = result[index];
                result[index] = new AdminListItem(existing.TelegramId, existing.Username ?? username, true);
            }
            else
            {
                result.Insert(0, new AdminListItem(configuredSuperAdminId.Value, username, true));
            }
        }
        else if (!string.IsNullOrWhiteSpace(configuredSuperAdminUsername))
        {
            var resolvedId = await userDirectoryService.ResolveTelegramIdByUsernameAsync(configuredSuperAdminUsername, cancellationToken);
            if (resolvedId.HasValue)
            {
                var index = result.FindIndex(x => x.TelegramId == resolvedId.Value);
                if (index >= 0)
                {
                    result[index] = new AdminListItem(resolvedId.Value, configuredSuperAdminUsername, true);
                }
                else
                {
                    result.Insert(0, new AdminListItem(resolvedId.Value, configuredSuperAdminUsername, true));
                }
            }
            else
            {
                result.Insert(0, new AdminListItem(null, configuredSuperAdminUsername, true));
            }
        }

        return result
            .OrderByDescending(x => x.IsSuperAdmin)
            .ThenBy(x => x.TelegramId ?? long.MaxValue)
            .ToList();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<long>> GetReportRecipientIdsAsync(long? additionalRecipientId, CancellationToken cancellationToken)
    {
        var admins = await ListAdminsAsync(cancellationToken);
        var recipients = admins
            .Where(x => x.TelegramId.HasValue)
            .Select(x => x.TelegramId!.Value)
            .ToHashSet();

        if (additionalRecipientId.HasValue)
        {
            recipients.Add(additionalRecipientId.Value);
        }

        return recipients.OrderBy(x => x).ToList();
    }

    private static bool TryApplyAdminUsername(Admin admin, string? username)
    {
        var cleaned = TelegramUsername.Clean(username);
        var normalized = TelegramUsername.Normalize(cleaned);

        if (string.Equals(admin.UsernameNormalized, normalized, StringComparison.OrdinalIgnoreCase)
            && string.Equals(admin.Username, cleaned, StringComparison.Ordinal))
        {
            return false;
        }

        admin.Username = cleaned;
        admin.UsernameNormalized = normalized;
        return true;
    }

    private async Task<AdminOperationResult> ResolveTelegramIdAsync(string adminReference, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(adminReference))
        {
            return new AdminOperationResult(false, "Укажите username (например: @nickname) или Telegram ID.");
        }

        var reference = adminReference.Trim();
        if (long.TryParse(reference, out var parsedTelegramId))
        {
            var username = await userDirectoryService.GetUsernameByTelegramIdAsync(parsedTelegramId, cancellationToken);
            return new AdminOperationResult(true, string.Empty, parsedTelegramId, TelegramUsername.Normalize(username));
        }

        var normalizedUsername = TelegramUsername.Normalize(reference);
        if (string.IsNullOrWhiteSpace(normalizedUsername))
        {
            return new AdminOperationResult(false, "Неверный username. Используйте формат @nickname.");
        }

        var telegramId = await userDirectoryService.ResolveTelegramIdByUsernameAsync(normalizedUsername, cancellationToken);
        if (!telegramId.HasValue)
        {
            return new AdminOperationResult(
                false,
                $"Не удалось найти пользователя @{normalizedUsername}. Попросите его сначала написать боту в личку (/start или /help).",
                null,
                normalizedUsername);
        }

        return new AdminOperationResult(true, string.Empty, telegramId.Value, normalizedUsername);
    }
}
