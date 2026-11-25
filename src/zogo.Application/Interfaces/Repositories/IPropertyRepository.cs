using zogo.Application.DTOs.Offers;
using zogo.Application.DTOs.Properties;
using zogo.Domain.Entities.Master;

namespace zogo.Application.Interfaces.Repositories;

public interface IPropertyRepository
{
    Task AddAsync(
        Property property,
        CancellationToken cancellationToken = default);

    Task<Property?> GetByIdAsync(
        Guid propertyId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Property>> GetByOwnerUserIdAsync(
        Guid ownerUserId,
        CancellationToken cancellationToken = default);

    Task<Dictionary<Guid, List<PropertyDocumentRequestBuyerDto>>> GetDocumentRequestsByOwnerUserIdAsync(
        Guid ownerUserId,
        CancellationToken cancellationToken = default);

    Task<List<PropertyDocumentRequestBuyerDto>> GetDocumentRequestsByPropertyIdAsync(
        Guid propertyId,
        CancellationToken cancellationToken = default);

    Task<Dictionary<Guid, List<OfferResponse>>> GetFinalOffersByOwnerUserIdAsync(
        Guid ownerUserId,
        CancellationToken cancellationToken = default);

    Task<List<OfferResponse>> GetFinalOffersByPropertyIdAsync(
        Guid propertyId,
        CancellationToken cancellationToken = default);
}