using zogo.Application.DTOs.Admin;

namespace zogo.Application.Interfaces.Services;

public interface IAdminConfigurationService
{
    Task<IReadOnlyList<SystemConfigResponse>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<SystemConfigResponse> GetByKeyAsync(string key, CancellationToken cancellationToken = default);
    Task<SystemConfigResponse> UpsertAsync(string key, UpsertSystemConfigRequest request, CancellationToken cancellationToken = default);
    Task DeleteByKeyAsync(string key, CancellationToken cancellationToken = default);
    Task ResetTestDataAsync(CancellationToken cancellationToken = default);
}
