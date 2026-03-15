namespace VitacoreRunBot.Services;

/// <summary>
/// Parses and formats date/time values according to configured input timezone.
/// </summary>
public interface IDateTimeInputParser
{
    /// <summary>
    /// Gets the timezone id used for parsing user input.
    /// </summary>
    string TimeZoneId { get; }

    /// <summary>
    /// Tries to parse user input into UTC date/time.
    /// </summary>
    /// <param name="input">Text in expected input format.</param>
    /// <param name="utcDateTime">Parsed UTC value when successful.</param>
    /// <returns><c>true</c> when parsing succeeded; otherwise <c>false</c>.</returns>
    bool TryParseToUtc(string input, out DateTime utcDateTime);

    /// <summary>
    /// Formats UTC date/time into user-facing text in configured timezone.
    /// </summary>
    /// <param name="utcDateTime">UTC date/time.</param>
    /// <returns>Formatted date/time string.</returns>
    string FormatFromUtc(DateTime utcDateTime);
}
