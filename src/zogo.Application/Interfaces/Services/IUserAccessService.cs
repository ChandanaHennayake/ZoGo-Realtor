namespace zogo.Application.Interfaces.Services;

/// <summary>Result of checking whether a user may use the system right now.</summary>
public sealed record UserAccessResult(bool Allowed, string? Message, IReadOnlySet<string> RevokedRoles)
{
    public const string DeactivatedCode = "ACCOUNT_DEACTIVATED";

    public static readonly UserAccessResult Ok = new(true, null, new HashSet<string>());

    public static UserAccessResult Denied(string message) => new(false, message, new HashSet<string>());
}

/// <summary>
/// Central account-status gate: used at sign-in and on every authenticated
/// request so that deactivating a user (or an agent) takes effect immediately.
/// </summary>
public interface IUserAccessService
{
    Task<UserAccessResult> CheckAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Drop the cached status after an admin changes it.</summary>
    void Invalidate(Guid userId);
}
