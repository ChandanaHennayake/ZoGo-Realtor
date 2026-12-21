namespace zogo.Application.Interfaces.Services;

/// <summary>Registers phones for push notifications.</summary>
public interface IDeviceTokenService
{
    Task RegisterAsync(Guid userId, string token, string platform, CancellationToken cancellationToken = default);
    Task UnregisterAsync(Guid userId, string token, CancellationToken cancellationToken = default);
}
