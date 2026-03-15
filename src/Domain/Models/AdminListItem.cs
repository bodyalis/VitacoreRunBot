namespace VitacoreRunBot.Services;

/// <summary>
/// Administrator projection used for list output.
/// </summary>
/// <param name="TelegramId">Telegram user id when known.</param>
/// <param name="Username">Username without <c>@</c> when known.</param>
/// <param name="IsSuperAdmin">Indicates Super Admin role.</param>
public sealed record AdminListItem(
    long? TelegramId,
    string? Username,
    bool IsSuperAdmin);
