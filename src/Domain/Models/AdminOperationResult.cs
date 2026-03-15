namespace VitacoreRunBot.Services;

/// <summary>
/// Result payload for admin add/remove operations.
/// </summary>
/// <param name="Success">Operation success flag.</param>
/// <param name="Message">Human-readable operation message.</param>
/// <param name="TelegramId">Resolved Telegram id when available.</param>
/// <param name="Username">Resolved username when available.</param>
public sealed record AdminOperationResult(
    bool Success,
    string Message,
    long? TelegramId = null,
    string? Username = null);
