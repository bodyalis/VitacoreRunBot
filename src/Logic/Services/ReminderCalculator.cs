namespace VitacoreRunBot.Services;

/// <summary>
/// Calculates reminder points across event duration.
/// </summary>
public sealed class ReminderCalculator : IReminderCalculator
{
    /// <inheritdoc />
    public IReadOnlyList<DateTime> Calculate(DateTime pollStartDateUtc, DateTime pollEndDateUtc)
    {
        if (pollEndDateUtc <= pollStartDateUtc)
        {
            return [];
        }

        var duration = pollEndDateUtc - pollStartDateUtc;
        if (duration <= TimeSpan.FromDays(1))
        {
            return [];
        }

        var lastReminder = pollEndDateUtc.AddDays(-1);
        if (duration <= TimeSpan.FromDays(2))
        {
            return [lastReminder];
        }

        var segment = lastReminder - pollStartDateUtc;
        var stepTicks = segment.Ticks / 3;
        var firstReminder = pollStartDateUtc.AddTicks(stepTicks);
        var secondReminder = pollStartDateUtc.AddTicks(stepTicks * 2);

        return new List<DateTime> { firstReminder, secondReminder, lastReminder }
            .Where(x => x > pollStartDateUtc && x < pollEndDateUtc)
            .Distinct()
            .OrderBy(x => x)
            .ToList();
    }
}
