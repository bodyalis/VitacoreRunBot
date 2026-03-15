using Telegram.Bot;

namespace VitacoreRunBot.Services;

/// <summary>
/// Caches and provides Telegram bot identity information.
/// </summary>
public sealed class BotIdentityService(ITelegramBotClient botClient)
{
    private readonly SemaphoreSlim _lock = new(1, 1);
    private long? _botId;

    /// <summary>
    /// Returns bot Telegram id, loading it from API once and caching in memory.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Telegram bot id.</returns>
    public async Task<long> GetBotIdAsync(CancellationToken cancellationToken)
    {
        if (_botId.HasValue)
        {
            return _botId.Value;
        }

        await _lock.WaitAsync(cancellationToken);
        try
        {
            if (_botId.HasValue)
            {
                return _botId.Value;
            }

            var me = await botClient.GetMe(cancellationToken);
            _botId = me.Id;

            return _botId.Value;
        }
        finally
        {
            _lock.Release();
        }
    }
}
