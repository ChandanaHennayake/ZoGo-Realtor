namespace zogo.Application.DTOs.Seller;

/// <summary>What buyers are doing on the seller's own (not removed) listings.</summary>
public sealed class SellerActivityResponse
{
    public int Properties { get; set; }
    public int InterestedBuyers { get; set; }
    public int UpcomingVisits { get; set; }
    public int CompletedVisits { get; set; }
    public int OpenOffers { get; set; }
    public List<SellerPropertyActivity> Listings { get; set; } = [];
    public List<SellerActivityEvent> Recent { get; set; } = [];
}

public sealed class SellerPropertyActivity
{
    public Guid PropertyId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string ReferenceNo { get; set; } = string.Empty;
    public short Status { get; set; }
    public string StatusName { get; set; } = string.Empty;
    public decimal AskingPrice { get; set; }
    public string? ImageUrl { get; set; }
    public int InterestedBuyers { get; set; }
    public int VisitRequests { get; set; }
    public int UpcomingVisits { get; set; }
    public int CompletedVisits { get; set; }
    public int Offers { get; set; }
    public int OpenOffers { get; set; }
    public decimal? BestOfferAmount { get; set; }
    public DateTime? LastActivityAt { get; set; }

    /// <summary>Each buyer working on this property and how far they've got.</summary>
    public List<SellerBuyerProgress> Buyers { get; set; } = [];
}

public sealed class SellerBuyerProgress
{
    public string BuyerName { get; set; } = string.Empty;
    public string Stage { get; set; } = string.Empty;
    public DateTime? Since { get; set; }
    public DateTime? NextVisitAt { get; set; }
    public string? NextVisitSlot { get; set; }
    public decimal? OfferAmount { get; set; }
    public string? OfferStatus { get; set; }
}

public sealed class SellerActivityEvent
{
    /// <summary>INTEREST, VISIT or OFFER.</summary>
    public string Kind { get; set; } = string.Empty;
    public Guid PropertyId { get; set; }
    public string PropertyTitle { get; set; } = string.Empty;
    public string BuyerName { get; set; } = string.Empty;
    public string StatusName { get; set; } = string.Empty;
    public decimal? Amount { get; set; }
    public DateTime? ScheduledAt { get; set; }
    public string? TimeSlot { get; set; }
    public DateTime At { get; set; }
}
