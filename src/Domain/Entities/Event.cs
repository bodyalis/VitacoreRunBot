namespace VitacoreRunBot.Data.Entities;

/// <summary>
/// Poll event lifecycle entity from creation to completion.
/// </summary>
public sealed class Event
{
    /// <summary>
    /// Event identifier.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Telegram id of event creator.
    /// </summary>
    public long CreatorTelegramId { get; set; }

    /// <summary>
    /// Target group chat id where poll is published.
    /// </summary>
    public long TargetChatId { get; set; }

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
    /// Stored anonymity flag. Runtime publication forces non-anonymous mode.
    /// </summary>
    public bool IsAnonymous { get; set; }

    /// <summary>
    /// Poll type string compatible with Telegram API.
    /// </summary>
    public string PollType { get; set; } = "Regular";

    /// <summary>
    /// Scheduled poll start in UTC.
    /// </summary>
    public DateTime PollStartDate { get; set; }

    /// <summary>
    /// Scheduled poll end in UTC.
    /// </summary>
    public DateTime PollEndDate { get; set; }

    /// <summary>
    /// Pending reminder timestamps in UTC.
    /// </summary>
    public List<DateTime> PendingReminders { get; set; } = [];

    /// <summary>
    /// Current event lifecycle status.
    /// </summary>
    public EventStatus Status { get; set; }

    /// <summary>
    /// Telegram message id of published poll.
    /// </summary>
    public int? PublishedPollMessageId { get; set; }

    /// <summary>
    /// Telegram poll id of published poll.
    /// </summary>
    public string? PublishedPollId { get; set; }
}
