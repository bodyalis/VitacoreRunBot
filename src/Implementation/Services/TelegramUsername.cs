namespace VitacoreRunBot.Services;

internal static class TelegramUsername
{
    public static string? Clean(string? username)
    {
        if (string.IsNullOrWhiteSpace(username))
        {
            return null;
        }

        return username.Trim().TrimStart('@');
    }

    public static string? Normalize(string? username)
    {
        var cleaned = Clean(username);
        return cleaned?.ToLowerInvariant();
    }
}
