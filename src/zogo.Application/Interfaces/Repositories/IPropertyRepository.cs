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

    Task<Dictionary<Guid, PropertyFilledSummary>> GetFilledSummariesByOwnerUserIdAsync(
        Guid ownerUserId,
        CancellationToken cancellationToken = default);

    Task<Dictionary<int, string>> GetCityNamesByIdsAsync(
        IEnumerable<int> cityIds,
        CancellationToken cancellationToken = default);

    Task<Dictionary<Guid, PropertyFilledSummary>> GetFilledSummariesByPropertyIdsAsync(
        IEnumerable<Guid> propertyIds,
        CancellationToken cancellationToken = default);

    Task<PropertyLookupNames> GetLookupNamesAsync(
        IEnumerable<Property> properties,
        CancellationToken cancellationToken = default);
}

public sealed class PropertyLookupNames
{
    public Dictionary<short, string> PropertyTypes { get; init; } = [];
    public Dictionary<short, string> ListingTypes { get; init; } = [];
    public Dictionary<short, string> Provinces { get; init; } = [];
    public Dictionary<short, string> Districts { get; init; } = [];
    public Dictionary<int, string> Cities { get; init; } = [];
    public Dictionary<int, string> DivisionalSecretariats { get; init; } = [];
    public Dictionary<int, string> GramaNiladhariDivisions { get; init; } = [];
}

public sealed class PropertyFilledSummary
{
    public int MediaCount { get; set; }
    public int FeatureCount { get; set; }
    public int AmenityCount { get; set; }
    public int DocumentCount { get; set; }
    public bool HasFinancials { get; set; }
    public bool HasLegalDetails { get; set; }
    public bool HasApartmentDetails { get; set; }
}