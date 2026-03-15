using System.ComponentModel.DataAnnotations;

namespace VitacoreRunBot.Configuration;

/// <summary>
/// Strongly typed database tuning options loaded from the <c>Database</c> section.
/// </summary>
public sealed class DatabaseOptions
{
    /// <summary>
    /// Configuration section name.
    /// </summary>
    public const string SectionName = "Database";

    /// <summary>
    /// Maximum SQL command execution time in seconds.
    /// </summary>
    [Range(1, int.MaxValue)]
    public int CommandTimeoutSeconds { get; set; } = 30;

    /// <summary>
    /// Maximum transient retry attempts for database operations.
    /// </summary>
    [Range(0, int.MaxValue)]
    public int MaxRetryCount { get; set; } = 5;

    /// <summary>
    /// Maximum delay between retry attempts in seconds.
    /// </summary>
    [Range(1, int.MaxValue)]
    public int MaxRetryDelaySeconds { get; set; } = 10;

    /// <summary>
    /// Maximum number of pooled PostgreSQL connections.
    /// </summary>
    [Range(1, int.MaxValue)]
    public int MaxPoolSize { get; set; } = 100;

    /// <summary>
    /// Connection open timeout in seconds.
    /// </summary>
    [Range(1, int.MaxValue)]
    public int ConnectionTimeoutSeconds { get; set; } = 15;

    /// <summary>
    /// Keepalive probe period in seconds.
    /// </summary>
    [Range(1, int.MaxValue)]
    public int KeepAliveSeconds { get; set; } = 30;

    /// <summary>
    /// Enables sensitive EF Core SQL parameter logging in development only.
    /// </summary>
    public bool EnableSensitiveDataLogging { get; set; }
}
