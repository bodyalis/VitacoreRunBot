namespace VitacoreRunBot.Services;

/// <summary>
/// Provides authorization checks and administrator management operations.
/// </summary>
public interface IAdminAccessService
{
    /// <summary>
    /// Checks whether a user is configured as Super Admin.
    /// </summary>
    /// <param name="telegramId">Telegram user id.</param>
    /// <param name="username">Optional Telegram username.</param>
    /// <returns><c>true</c> if the user is Super Admin; otherwise <c>false</c>.</returns>
    bool IsSuperAdmin(long telegramId, string? username = null);

    /// <summary>
    /// Checks whether a user is allowed to use bot management commands.
    /// </summary>
    /// <param name="telegramId">Telegram user id.</param>
    /// <param name="username">Optional Telegram username.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns><c>true</c> if the user is authorized; otherwise <c>false</c>.</returns>
    Task<bool> IsAuthorizedAsync(long telegramId, string? username, CancellationToken cancellationToken);

    /// <summary>
    /// Adds an administrator using either username or Telegram id.
    /// </summary>
    /// <param name="adminReference">Reference in format <c>@username</c> or numeric id.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Result of the add operation with message and resolved identity.</returns>
    Task<AdminOperationResult> AddAdminByReferenceAsync(string adminReference, CancellationToken cancellationToken);

    /// <summary>
    /// Removes an administrator using either username or Telegram id.
    /// </summary>
    /// <param name="adminReference">Reference in format <c>@username</c> or numeric id.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Result of the remove operation with message and resolved identity.</returns>
    Task<AdminOperationResult> RemoveAdminByReferenceAsync(string adminReference, CancellationToken cancellationToken);

    /// <summary>
    /// Adds an administrator by resolved Telegram identity.
    /// </summary>
    /// <param name="telegramId">Telegram user id.</param>
    /// <param name="username">Optional username snapshot to persist with the admin record.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns><c>true</c> if admin was added; otherwise <c>false</c>.</returns>
    Task<bool> AddAdminAsync(long telegramId, string? username, CancellationToken cancellationToken);

    /// <summary>
    /// Removes an administrator by resolved Telegram identity.
    /// </summary>
    /// <param name="telegramId">Telegram user id.</param>
    /// <param name="username">Optional username used for Super Admin guard checks.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns><c>true</c> if admin was removed; otherwise <c>false</c>.</returns>
    Task<bool> RemoveAdminAsync(long telegramId, string? username, CancellationToken cancellationToken);

    /// <summary>
    /// Returns the current administrator list including role and username details.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>List of administrators.</returns>
    Task<IReadOnlyList<AdminListItem>> ListAdminsAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Returns recipients for final reports based on administrators and optional fallback user.
    /// </summary>
    /// <param name="additionalRecipientId">Optional additional recipient to include.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Unique list of Telegram ids.</returns>
    Task<IReadOnlyList<long>> GetReportRecipientIdsAsync(long? additionalRecipientId, CancellationToken cancellationToken);
}
