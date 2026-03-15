namespace VitacoreRunBot.Services;

/// <summary>
/// Stores per-user temporary state for interactive event creation flow.
/// </summary>
public interface IEventCreationSessionStore
{
    /// <summary>
    /// Returns existing session for a user or creates a new one.
    /// </summary>
    /// <param name="userId">Telegram user id.</param>
    /// <returns>Session instance.</returns>
    EventCreationSession GetOrCreate(long userId);

    /// <summary>
    /// Tries to get existing session for a user.
    /// </summary>
    /// <param name="userId">Telegram user id.</param>
    /// <param name="session">Existing session when found.</param>
    /// <returns><c>true</c> when session exists; otherwise <c>false</c>.</returns>
    bool TryGet(long userId, out EventCreationSession? session);

    /// <summary>
    /// Removes user session from the store.
    /// </summary>
    /// <param name="userId">Telegram user id.</param>
    void Clear(long userId);
}
