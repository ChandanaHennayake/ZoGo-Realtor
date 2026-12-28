namespace zogo.Application.DTOs.Agent;

public class CreateAgentRequest
{
    public string FirstName { get; set; } = null!;
    public string LastName { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string? PhoneNumber { get; set; }
    public int CityId { get; set; }
    public List<short> DistrictIds { get; set; } = new();
}

public class UpdateAgentRequest
{
    public string FirstName { get; set; } = null!;
    public string LastName { get; set; } = null!;
    public string? PhoneNumber { get; set; }
    public int CityId { get; set; }
    public bool? IsActive { get; set; }
}

public class AssignAgentDistrictsRequest
{
    public List<short> DistrictIds { get; set; } = new();
}

public class AgentCityDto
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;
}

public class AgentDistrictDto
{
    public short Id { get; set; }
    public string Name { get; set; } = null!;
}

public class AgentUserDto
{
    public Guid UserId { get; set; }
    public string Name { get; set; } = null!;
    public string? PhoneNumber { get; set; }
}

public class AgentResponse
{
    public Guid AgentId { get; set; }
    public Guid UserId { get; set; }
    public string Name { get; set; } = null!;
    public string FirstName { get; set; } = null!;
    public string LastName { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string? PhoneNumber { get; set; }
    public AgentCityDto City { get; set; } = null!;
    public List<AgentDistrictDto> Districts { get; set; } = new();
    public int? TierId { get; set; }
    public string? TierName { get; set; }
    public string? TierColor { get; set; }
    public decimal TierBonusPercent { get; set; }
    public int TotalPoints { get; set; }
    public decimal RatingAverage { get; set; }
    public int RatingCount { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class AgentDashboardResponse
{
    public int InterestedProperties { get; set; }
    public int PendingVisits { get; set; }
    public int PendingDocuments { get; set; }
}

public class AgentInterestedPropertyResponse
{
    public Guid PropertyId { get; set; }
    public string Title { get; set; } = null!;
    public decimal Price { get; set; }
    public AgentDistrictDto District { get; set; } = null!;
    public AgentUserDto Seller { get; set; } = null!;
    public AgentUserDto Buyer { get; set; } = null!;
    public short InterestStatus { get; set; }
    public short InteractionStatus { get; set; }
}

public class AgentPendingVisitResponse
{
    public Guid PropertyId { get; set; }
    public string Title { get; set; } = null!;
    public string ReferenceNo { get; set; } = null!;
    public decimal Price { get; set; }
    public string AddressLine1 { get; set; } = null!;
    public AgentDistrictDto District { get; set; } = null!;
    public AgentUserDto Seller { get; set; } = null!;
    public AgentUserDto Buyer { get; set; } = null!;
    public short InteractionStatus { get; set; }
}

public class AgentPendingDocumentResponse
{
    public Guid PropertyId { get; set; }
    public string Title { get; set; } = null!;
    public string ReferenceNo { get; set; } = null!;
    public decimal Price { get; set; }
    public string AddressLine1 { get; set; } = null!;
    public AgentDistrictDto District { get; set; } = null!;
    public AgentUserDto Seller { get; set; } = null!;
    public AgentUserDto Buyer { get; set; } = null!;
    public short InteractionStatus { get; set; }
}

public class MarkVisitedRequest
{
    public Guid? BuyerId { get; set; }
}

public class MarkVisitRequestedRequest
{
    public Guid BuyerId { get; set; }
    public DateTime? ScheduledAt { get; set; }
    public string? TimeSlot { get; set; }
    public string? Notes { get; set; }
}

public class MarkDocumentsRequestedRequest
{
    public Guid BuyerId { get; set; }
    public string? Notes { get; set; }
}

public class MarkFinalOfferRequest
{
    public Guid BuyerId { get; set; }
    public decimal OfferAmount { get; set; }
    public string? Notes { get; set; }
}

public class AgentTerritoryPropertyResponse
{
    public Guid PropertyId { get; set; }
    public string ReferenceNo { get; set; } = null!;
    public string Title { get; set; } = null!;
    public string? Description { get; set; }
    public decimal AskingPrice { get; set; }
    public bool IsNegotiable { get; set; }
    public short PropertyTypeId { get; set; }
    public string PropertyTypeName { get; set; } = string.Empty;
    public short ListingTypeId { get; set; }
    public string ListingTypeName { get; set; } = string.Empty;
    public short DistrictId { get; set; }
    public string DistrictName { get; set; } = string.Empty;
    public int CityId { get; set; }
    public string CityName { get; set; } = string.Empty;
    public string AddressLine1 { get; set; } = string.Empty;
    public string? PrimaryImageUrl { get; set; }
    public AgentUserDto Lister { get; set; } = null!;
    public DateTime? PublishedAt { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class AgentTerritoryPropertiesQuery
{
    public short? DistrictId { get; set; }
    public short? PropertyTypeId { get; set; }
    public short? ListingTypeId { get; set; }
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public string? SearchQuery { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

/// <summary>One buyer's deal on one property, with its latest visit and offer. Used by agent and buyer activity tabs.</summary>
public class AgentDealResponse
{
    public Guid PropertyId { get; set; }
    public string Title { get; set; } = null!;
    public string ReferenceNo { get; set; } = null!;
    public decimal Price { get; set; }
    public string? AddressLine1 { get; set; }
    public AgentDistrictDto District { get; set; } = null!;
    public AgentUserDto Seller { get; set; } = null!;
    public AgentUserDto Buyer { get; set; } = null!;
    public short InteractionStatus { get; set; }
    public short PropertyStatus { get; set; }
    public Guid? CoverMediaId { get; set; }
    public Guid? OfferId { get; set; }
    public decimal? OfferAmount { get; set; }
    public short? OfferStatus { get; set; }
    public Guid? VisitId { get; set; }
    public short? VisitStatus { get; set; }
    public DateTime? VisitScheduledAt { get; set; }
    public string? VisitTimeSlot { get; set; }
}

public class MarkDocumentsStepRequest
{
    public Guid BuyerId { get; set; }
    public string? Notes { get; set; }
}
