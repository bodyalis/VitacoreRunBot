using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace VitacoreRunBot.Data;

/// <summary>
/// Ensures database schema is up to date by applying EF Core migrations on startup.
/// </summary>
public sealed class DbInitializerHostedService(
    IDbContextFactory<BotDbContext> dbContextFactory,
    ILogger<DbInitializerHostedService> logger) : IHostedService
{
    /// <summary>
    /// Applies database migrations.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await using var strategyContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var executionStrategy = strategyContext.Database.CreateExecutionStrategy();

        await executionStrategy.ExecuteAsync(async () =>
        {
            await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);

            var pendingMigrations = (await dbContext.Database.GetPendingMigrationsAsync(cancellationToken)).ToArray();
            if (pendingMigrations.Length == 0)
            {
                return;
            }

            var appliedMigrations = (await dbContext.Database.GetAppliedMigrationsAsync(cancellationToken)).ToArray();
            if (appliedMigrations.Length == 0 && await HasLegacySchemaAsync(dbContext, cancellationToken))
            {
                logger.LogWarning(
                    "Legacy schema detected without EF migration history. Skipping automatic migration to avoid destructive bootstrap. Apply baseline migration history before enabling auto-migrate.");
                return;
            }

            await dbContext.Database.MigrateAsync(cancellationToken);
        });

        logger.LogInformation("Database migrations check completed");
    }

    /// <summary>
    /// No-op stop method.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private static async Task<bool> HasLegacySchemaAsync(BotDbContext dbContext, CancellationToken cancellationToken)
    {
        var probes = new Func<CancellationToken, Task<bool>>[]
        {
            ct => dbContext.Admins.AsNoTracking().AnyAsync(ct),
            ct => dbContext.Events.AsNoTracking().AnyAsync(ct),
            ct => dbContext.PollVotes.AsNoTracking().AnyAsync(ct),
            ct => dbContext.BotUsers.AsNoTracking().AnyAsync(ct),
            ct => dbContext.Settings.AsNoTracking().AnyAsync(ct)
        };

        foreach (var probe in probes)
        {
            if (await ProbeTableAsync(probe, cancellationToken))
            {
                return true;
            }
        }

        return false;
    }

    private static async Task<bool> ProbeTableAsync(
        Func<CancellationToken, Task<bool>> tableProbe,
        CancellationToken cancellationToken)
    {
        try
        {
            _ = await tableProbe(cancellationToken);
            return true;
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UndefinedTable)
        {
            return false;
        }
    }
}
