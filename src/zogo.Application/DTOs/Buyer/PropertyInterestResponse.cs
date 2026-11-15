namespace zogo.Application.DTOs.Buyer;

public sealed class PropertyInterestResponse
{
    public Guid PropertyId { get; set; }
    public short Status { get; set; }
    public string StatusName { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public sealed class BuyerInterestedPropertyItemResponse
{
    public Guid PropertyId { get; set; }
    public string ReferenceNo { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public decimal AskingPrice { get; set; }
    public bool IsNegotiable { get; set; }
    public string? DistrictName { get; set; }
    public string? CityName { get; set; }
    public string? AddressLine1 { get; set; }
    public string? ImageUrl { get; set; }
    public short? Bedrooms { get; set; }
    public short? Bathrooms { get; set; }
    public decimal? PropertySize { get; set; }
    public string? SizeUnit { get; set; }
    public short InterestStatus { get; set; }
    public string InterestStatusName { get; set; } = string.Empty;
    public short? InteractionStatus { get; set; }
    public string? InteractionStatusName { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
