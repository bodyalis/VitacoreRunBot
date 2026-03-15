namespace VitacoreRunBot.Services;

/// <summary>
/// Calculates schedule points for reminder messages between poll start and end.
/// </summary>
public interface IReminderCalculator
{
    /// <summary>
    /// Builds a list of reminder timestamps in UTC.
    /// </summary>
    /// <param name="pollStartDateUtc">Poll start in UTC.</param>
    /// <param name="pollEndDateUtc">Poll end in UTC.</param>
    /// <returns>Ordered reminder timestamps in UTC.</returns>
    IReadOnlyList<DateTime> Calculate(DateTime pollStartDateUtc, DateTime pollEndDateUtc);
}
