namespace VitacoreRunBot.Services;

/// <summary>
/// Temporary state for interactive event creation dialog in private chat.
/// </summary>
public sealed class EventCreationSession
{
    /// <summary>
    /// Telegram user id owning the session.
    /// </summary>
    public long UserId { get; init; }

    /// <summary>
    /// Current creation step.
    /// </summary>
    public EventCreationStep Step { get; set; }

    /// <summary>
    /// Poll question.
    /// </summary>
    public string Question { get; set; } = string.Empty;

    /// <summary>
    /// Poll options.
    /// </summary>
    public List<string> Options { get; set; } = [];

    /// <summary>
    /// Indicates whether poll supports multiple answers.
    /// </summary>
    public bool AllowsMultipleAnswers { get; set; }

    /// <summary>
    /// User-provided anonymity preference.
    /// </summary>
    public bool IsAnonymous { get; set; }

    /// <summary>
    /// Poll type string compatible with Telegram API.
    /// </summary>
    public string PollType { get; set; } = "Regular";

    /// <summary>
    /// Parsed start date in UTC.
    /// </summary>
    public DateTime? PollStartDateUtc { get; set; }
}
