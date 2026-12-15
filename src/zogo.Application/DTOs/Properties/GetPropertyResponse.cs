using zogo.Application.DTOs.Offers;

namespace zogo.Application.DTOs.Properties;

public sealed class GetPropertyResponse
{
    public Guid PropertyId { get; set; }
    public string ReferenceNo { get; set; } = null!;

    public Guid OwnerUserId { get; set; }

    public short PropertyTypeId { get; set; }
    public string? PropertyTypeName { get; set; }
    public short ListingTypeId { get; set; }
    public string? ListingTypeName { get; set; }

    public string Title { get; set; } = null!;
    public string? Description { get; set; }

    public short ProvinceId { get; set; }
    public string? Province { get; set; }
    public short DistrictId { get; set; }
    public string? District { get; set; }
    public int? DivisionalSecretariatId { get; set; }
    public string? DivisionalSecretariatName { get; set; }
    public int? GnDivisionId { get; set; }
    public string? GramaNiladhariName { get; set; }

    public int CityId { get; set; }
    public string? City { get; set; }

    public string AddressLine1 { get; set; } = null!;
    public string? AddressLine2 { get; set; }
    public string? PostalCode { get; set; }

    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }

    public decimal AskingPrice { get; set; }
    public bool IsNegotiable { get; set; }

    public short Status { get; set; }
    public string? StatusName { get; set; }
    public int ViewCount { get; set; }

    public int MediaCount { get; set; }
    public int FeatureCount { get; set; }
    public int AmenityCount { get; set; }
    public int DocumentCount { get; set; }
    public bool HasFinancials { get; set; }
    public bool HasLegalDetails { get; set; }
    public bool HasApartmentDetails { get; set; }
    public int FilledSectionsCount { get; set; }
    public int TotalSectionsCount { get; set; } = 7;

    public DateTime? PublishedAt { get; set; }
    public DateTime? SoldAt { get; set; }

    public Guid CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; }

    public Guid? UpdatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public string? AdminNotes { get; set; }
    public string? RejectionReason { get; set; }
    public string? UpdatedParts { get; set; }

    public IReadOnlyList<PropertyDocumentRequestBuyerDto> DocumentRequests { get; set; } = [];
    public IReadOnlyList<OfferResponse> FinalOffers { get; set; } = [];
}

public sealed class PropertyDocumentRequestBuyerDto
{
    public Guid InteractionId { get; set; }
    public Guid PropertyId { get; set; }
    public Guid BuyerId { get; set; }
    public string BuyerName { get; set; } = string.Empty;
    public string? BuyerPhone { get; set; }
    public string? BuyerEmail { get; set; }
    public DateTime? RequestedAt { get; set; }
    public string? Notes { get; set; }
    public short InteractionStatus { get; set; }
    public string InteractionStatusName { get; set; } = string.Empty;
}

