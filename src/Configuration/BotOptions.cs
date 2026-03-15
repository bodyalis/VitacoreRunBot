using System.ComponentModel.DataAnnotations;

namespace VitacoreRunBot.Configuration;

/// <summary>
/// Strongly typed bot configuration loaded from the <c>Bot</c> section.
/// </summary>
public sealed class BotOptions
{
    /// <summary>
    /// Configuration section name.
    /// </summary>
    public const string SectionName = "Bot";

    /// <summary>
    /// Telegram bot token.
    /// </summary>
    [Required]
    [MinLength(10)]
    public string Token { get; set; } = string.Empty;

    /// <summary>
    /// Super Admin Telegram user id.
    /// </summary>
    public long SuperAdminTelegramId { get; set; }

    /// <summary>
    /// Super Admin username fallback when id is not provided.
    /// </summary>
    public string? SuperAdminUsername { get; set; }

    /// <summary>
    /// Optional target chat id for poll publication.
    /// </summary>
    public long? TargetChatId { get; set; }

    /// <summary>
    /// Timezone id used to parse and format date inputs.
    /// </summary>
    [Required]
    public string InputTimeZoneId { get; set; } = "UTC";
}
