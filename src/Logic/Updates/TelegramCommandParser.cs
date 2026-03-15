namespace VitacoreRunBot.Updates;

internal static class TelegramCommandParser
{
    public static string ExtractCommand(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        return text.Split(' ', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)[0]
            .Split('@', StringSplitOptions.TrimEntries)[0]
            .ToLowerInvariant();
    }
}
