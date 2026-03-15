namespace VitacoreRunBot.Data.Entities;

/// <summary>
/// Snapshot of single user vote for specific event option.
/// </summary>
public sealed class PollVote
{
    /// <summary>
    /// Vote record id.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Parent event id.
    /// </summary>
    public Guid EventId { get; set; }

    /// <summary>
    /// Telegram poll id.
    /// </summary>
    public string PollId { get; set; } = string.Empty;

    /// <summary>
    /// Selected option index.
    /// </summary>
    public int OptionIndex { get; set; }

    /// <summary>
    /// Voter Telegram id.
    /// </summary>
    public long VoterTelegramId { get; set; }

    /// <summary>
    /// Voter username snapshot.
    /// </summary>
    public string? VoterUsername { get; set; }

    /// <summary>
    /// Human-readable voter name for reports.
    /// </summary>
    public string VoterDisplayName { get; set; } = string.Empty;

    /// <summary>
    /// UTC timestamp when vote was recorded.
    /// </summary>
    public DateTime RecordedAt { get; set; }
}
