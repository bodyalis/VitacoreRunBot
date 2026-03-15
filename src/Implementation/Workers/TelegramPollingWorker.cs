using Telegram.Bot;
using Telegram.Bot.Types;
using VitacoreRunBot.Updates;

namespace VitacoreRunBot.Workers;

/// <summary>
/// Long-running worker that polls Telegram updates and routes them for handling.
/// </summary>
public sealed class TelegramPollingWorker(
    ITelegramBotClient botClient,
    UpdateRouter updateRouter,
    ILogger<TelegramPollingWorker> logger) : BackgroundService
{
    /// <summary>
    /// Executes polling loop until shutdown.
    /// </summary>
    /// <param name="stoppingToken">Cancellation token.</param>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await botClient.DeleteWebhook(dropPendingUpdates: false, cancellationToken: stoppingToken);

        var bot = await botClient.GetMe(stoppingToken);
        logger.LogInformation("Telegram polling started for bot @{Username} ({BotId})", bot.Username, bot.Id);

        var offset = 0;

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var updates = await botClient.GetUpdates(
                    offset: offset,
                    timeout: 30,
                    allowedUpdates: [],
                    cancellationToken: stoppingToken);

                foreach (var update in updates)
                {
                    if (stoppingToken.IsCancellationRequested)
                    {
                        break;
                    }

                    offset = update.Id + 1;
                    await updateRouter.HandleUpdateAsync(botClient, update, stoppingToken);
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Error while receiving Telegram updates");
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }

        logger.LogInformation("Telegram polling stopped");
    }
}
