using Microsoft.EntityFrameworkCore;
using VitacoreRunBot.Data.Entities;

namespace VitacoreRunBot.Data;

/// <summary>
/// EF Core database context for bot runtime data.
/// </summary>
public sealed class BotDbContext(DbContextOptions<BotDbContext> options) : DbContext(options)
{
    /// <summary>
    /// Administrators table.
    /// </summary>
    public DbSet<Admin> Admins => Set<Admin>();

    /// <summary>
    /// Known Telegram users table.
    /// </summary>
    public DbSet<BotUser> BotUsers => Set<BotUser>();

    /// <summary>
    /// Poll events table.
    /// </summary>
    public DbSet<Event> Events => Set<Event>();

    /// <summary>
    /// Poll vote snapshots table.
    /// </summary>
    public DbSet<PollVote> PollVotes => Set<PollVote>();

    /// <summary>
    /// Key-value bot settings table.
    /// </summary>
    public DbSet<BotSetting> Settings => Set<BotSetting>();

    /// <summary>
    /// Configures EF model mapping and indexes.
    /// </summary>
    /// <param name="modelBuilder">EF model builder.</param>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(BotDbContext).Assembly);
    }
}
