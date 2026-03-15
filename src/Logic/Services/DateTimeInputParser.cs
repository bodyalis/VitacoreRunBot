using System.Globalization;
using Microsoft.Extensions.Options;
using VitacoreRunBot.Configuration;

namespace VitacoreRunBot.Services;

/// <summary>
/// Converts between user-facing local date/time strings and UTC values.
/// </summary>
public sealed class DateTimeInputParser : IDateTimeInputParser
{
    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("ru-RU");
    private const string InputFormat = "dd.MM.yyyy HH:mm";

    private readonly TimeZoneInfo _timeZoneInfo;

    /// <summary>
    /// Initializes parser with configured input time zone.
    /// </summary>
    /// <param name="botOptions">Bot options containing preferred input time zone id.</param>
    /// <param name="logger">Logger used for fallback diagnostics.</param>
    public DateTimeInputParser(IOptions<BotOptions> botOptions, ILogger<DateTimeInputParser> logger)
    {
        _timeZoneInfo = ResolveTimeZone(botOptions.Value.InputTimeZoneId, logger);
    }

    /// <inheritdoc />
    public string TimeZoneId => _timeZoneInfo.Id;

    /// <inheritdoc />
    public bool TryParseToUtc(string input, out DateTime utcDateTime)
    {
        utcDateTime = default;
        if (!DateTime.TryParseExact(input.Trim(), InputFormat, Culture, DateTimeStyles.None, out var localDateTime))
        {
            return false;
        }

        var unspecifiedDateTime = DateTime.SpecifyKind(localDateTime, DateTimeKind.Unspecified);
        utcDateTime = TimeZoneInfo.ConvertTimeToUtc(unspecifiedDateTime, _timeZoneInfo);

        return true;
    }

    /// <inheritdoc />
    public string FormatFromUtc(DateTime utcDateTime)
    {
        var localDateTime = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utcDateTime, DateTimeKind.Utc), _timeZoneInfo);
        return localDateTime.ToString(InputFormat, Culture);
    }

    private static TimeZoneInfo ResolveTimeZone(string configuredTimeZoneId, ILogger logger)
    {
        if (!string.IsNullOrWhiteSpace(configuredTimeZoneId))
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(configuredTimeZoneId);
            }
            catch (TimeZoneNotFoundException)
            {
                logger.LogWarning("Configured time zone '{TimeZoneId}' was not found. UTC will be used", configuredTimeZoneId);
            }
            catch (InvalidTimeZoneException)
            {
                logger.LogWarning("Configured time zone '{TimeZoneId}' is invalid. UTC will be used", configuredTimeZoneId);
            }
        }

        return TimeZoneInfo.Utc;
    }
}
