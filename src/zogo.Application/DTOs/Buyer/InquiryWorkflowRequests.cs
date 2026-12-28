namespace zogo.Application.DTOs.Buyer;

public sealed class RejectInquiryRequest
{
    public Guid? BuyerId { get; set; }
    public string Reason { get; set; } = string.Empty;
}

public sealed class MarkSoldRequest
{
    public Guid? BuyerId { get; set; }
    /// <summary>Needed only when no offer was made for this buyer: it is recorded as the accepted offer.</summary>
    public decimal? SalePrice { get; set; }
}

public sealed class CancelInquiryRequest
{
    public Guid? BuyerId { get; set; }
    public string? Reason { get; set; }
}
