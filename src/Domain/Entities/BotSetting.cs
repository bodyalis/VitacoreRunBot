namespace VitacoreRunBot.Data.Entities;

/// <summary>
/// Key-value storage for bot runtime settings.
/// </summary>
public sealed class BotSetting
{
    /// <summary>
    /// Setting key.
    /// </summary>
    public string Key { get; set; } = string.Empty;

    /// <summary>
    /// Setting value.
    /// </summary>
    public string Value { get; set; } = string.Empty;

    /// <summary>
    /// UTC timestamp of last update.
    /// </summary>
    public DateTime UpdatedAt { get; set; }
}
