namespace VitacoreRunBot.Data.Entities;

/// <summary>
/// Administrator allowed to manage bot events.
/// </summary>
public sealed class Admin
{
    /// <summary>
    /// Telegram user id.
    /// </summary>
    public long TelegramId { get; set; }

    /// <summary>
    /// Last known username without leading <c>@</c>.
    /// </summary>
    public string? Username { get; set; }

    /// <summary>
    /// Lower-cased normalized username.
    /// </summary>
    public string? UsernameNormalized { get; set; }

    /// <summary>
    /// UTC timestamp when admin entry was added.
    /// </summary>
    public DateTime AddedAt { get; set; }
}
