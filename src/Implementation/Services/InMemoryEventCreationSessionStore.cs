using System.Collections.Concurrent;

namespace VitacoreRunBot.Services;

/// <summary>
/// In-memory implementation of event creation session store.
/// </summary>
public sealed class InMemoryEventCreationSessionStore : IEventCreationSessionStore
{
    private readonly ConcurrentDictionary<long, EventCreationSession> _sessions = new();

    /// <inheritdoc />
    public EventCreationSession GetOrCreate(long userId)
    {
        return _sessions.GetOrAdd(userId, id => new EventCreationSession
        {
            UserId = id,
            Step = EventCreationStep.None
        });
    }

    /// <inheritdoc />
    public bool TryGet(long userId, out EventCreationSession? session)
    {
        var found = _sessions.TryGetValue(userId, out var existingSession);
        session = existingSession;

        return found;
    }

    /// <inheritdoc />
    public void Clear(long userId)
    {
        _sessions.TryRemove(userId, out _);
    }
}
