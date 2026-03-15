namespace VitacoreRunBot.Data.Entities;

/// <summary>
/// Event lifecycle state.
/// </summary>
public enum EventStatus
{
    /// <summary>
    /// Event created and waiting for publication.
    /// </summary>
    Created = 0,

    /// <summary>
    /// Event published and currently active.
    /// </summary>
    Published = 1,

    /// <summary>
    /// Event completed or canceled.
    /// </summary>
    Completed = 2
}
