namespace VitacoreRunBot.Services;

/// <summary>
/// Steps of private event creation wizard.
/// </summary>
public enum EventCreationStep
{
    /// <summary>
    /// No active wizard.
    /// </summary>
    None = 0,

    /// <summary>
    /// Waiting for poll message from user.
    /// </summary>
    AwaitingPoll = 1,

    /// <summary>
    /// Waiting for poll start date.
    /// </summary>
    AwaitingStartDate = 2,

    /// <summary>
    /// Waiting for poll end date or duration.
    /// </summary>
    AwaitingEndDate = 3
}
