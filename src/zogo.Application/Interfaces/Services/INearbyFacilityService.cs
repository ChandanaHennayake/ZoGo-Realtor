using zogo.Application.DTOs.Properties.Nearby;

namespace zogo.Application.Interfaces.Services;

public interface INearbyFacilityService
{
    Task<IReadOnlyList<NearbyFacilityItem>> GetAsync(Guid propertyId, CancellationToken cancellationToken = default);

    /// <summary>Replaces the listing's nearby facilities. Owner only.</summary>
    Task<IReadOnlyList<NearbyFacilityItem>> SaveAsync(Guid userId, Guid propertyId, IReadOnlyList<NearbyFacilityItem> items, CancellationToken cancellationToken = default);

    /// <summary>Saves the listing's description (the last field of the form). Owner only.</summary>
    Task SaveDescriptionAsync(Guid userId, Guid propertyId, string? description, CancellationToken cancellationToken = default);
}
