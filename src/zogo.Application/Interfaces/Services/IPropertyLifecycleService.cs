namespace zogo.Application.Interfaces.Services;

public sealed record PropertyLifecycleResult(Guid PropertyId, short Status, string StatusName, DateTime? SoldAt, DateTime? DeletedAt);

/// <summary>
/// Agent "Mark as Sold" and seller "Remove property".
/// Throws NotFoundException (404: missing or already removed),
/// UnauthorizedAccessException (403: not the assigned agent / not the owner)
/// and InvalidOperationException (409: e.g. already sold).
/// </summary>
public interface IPropertyLifecycleService
{
    Task<PropertyLifecycleResult> MarkSoldByAgentAsync(Guid agentUserId, Guid propertyId, Guid? buyerId, decimal? salePrice = null, CancellationToken cancellationToken = default);
    Task<PropertyLifecycleResult> RemoveBySellerAsync(Guid sellerUserId, Guid propertyId, CancellationToken cancellationToken = default);
}
