using zogo.Domain.Entities.Master;

namespace zogo.Application.Interfaces.Repositories;

public interface ISystemConfigurationRepository
{
    Task<string> PeekNextPropertyReferenceNoAsync(CancellationToken cancellationToken = default);
    Task<string> GenerateAndIncrementPropertyReferenceNoAsync(CancellationToken cancellationToken = default);
    Task<string> GetNextPropertyReferenceNoAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SystemConfiguration>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<SystemConfiguration?> GetByKeyAsync(string key, CancellationToken cancellationToken = default);
    Task<SystemConfiguration> UpsertAsync(string key, string value, string? description, CancellationToken cancellationToken = default);
    Task<bool> DeleteByKeyAsync(string key, CancellationToken cancellationToken = default);
    Task ResetTestDataAsync(CancellationToken cancellationToken = default);
}
