using zogo.Domain.Entities.Master;

namespace zogo.Application.Interfaces.Repositories;

public interface ISystemConfigurationRepository
{
    /// <summary>The code the next listing of this type would get, e.g. H-1001. Does not use up the number.</summary>
    Task<string> PeekNextPropertyReferenceNoAsync(short? propertyTypeId, CancellationToken cancellationToken = default);
    /// <summary>Takes the next number for a new listing, e.g. A-1002.</summary>
    Task<string> GenerateAndIncrementPropertyReferenceNoAsync(short? propertyTypeId, CancellationToken cancellationToken = default);
    Task<string> GetNextPropertyReferenceNoAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SystemConfiguration>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<SystemConfiguration?> GetByKeyAsync(string key, CancellationToken cancellationToken = default);
    Task<SystemConfiguration> UpsertAsync(string key, string value, string? description, CancellationToken cancellationToken = default);
    Task<bool> DeleteByKeyAsync(string key, CancellationToken cancellationToken = default);
    Task ResetTestDataAsync(CancellationToken cancellationToken = default);
}
