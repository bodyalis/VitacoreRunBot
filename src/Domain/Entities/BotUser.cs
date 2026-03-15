namespace VitacoreRunBot.Data.Entities;

/// <summary>
/// Directory entry with observed Telegram user metadata.
/// </summary>
public sealed class BotUser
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
    /// UTC timestamp of last user metadata update.
    /// </summary>
    public DateTime UpdatedAt { get; set; }
}
