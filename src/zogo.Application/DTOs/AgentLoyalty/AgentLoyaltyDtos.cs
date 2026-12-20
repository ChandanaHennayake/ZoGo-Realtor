namespace zogo.Application.DTOs.AgentLoyalty;

/// <summary>Points awarded per activity. Stored as JSON in system configuration (AGENT_POINTS_RULES).</summary>
public sealed class AgentPointsRules
{
    public const string ConfigKey = "AGENT_POINTS_RULES";

    public int VisitCompleted { get; set; } = 10;
    public int DocumentsRequested { get; set; } = 5;
    public int OfferSubmitted { get; set; } = 15;
    public int OfferAccepted { get; set; } = 25;
    public int SaleSettled { get; set; } = 100;
    public int FiveStarReview { get; set; } = 20;
    public int FourStarReview { get; set; } = 10;
    public int ThreeStarReview { get; set; }
    public int LowReview { get; set; }

    public int For(string reason, int? rating = null) => reason switch
    {
        Domain.Entities.Agent.AgentPointEntry.VisitCompleted => VisitCompleted,
        Domain.Entities.Agent.AgentPointEntry.DocumentsRequested => DocumentsRequested,
        Domain.Entities.Agent.AgentPointEntry.OfferSubmitted => OfferSubmitted,
        Domain.Entities.Agent.AgentPointEntry.OfferAccepted => OfferAccepted,
        Domain.Entities.Agent.AgentPointEntry.SaleSettled => SaleSettled,
        Domain.Entities.Agent.AgentPointEntry.BuyerReview => rating switch
        {
            5 => FiveStarReview,
            4 => FourStarReview,
            3 => ThreeStarReview,
            _ => LowReview
        },
        _ => 0
    };
}

public sealed class AgentTierResponse
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public decimal BonusPercent { get; set; }
    public int SuggestedPoints { get; set; }
    public string Color { get; set; } = string.Empty;
    public string? Benefits { get; set; }
    public short SortOrder { get; set; }
    public bool IsActive { get; set; }
    public int AgentCount { get; set; }
}

public sealed class UpdateAgentTierRequest
{
    public string Name { get; set; } = string.Empty;
    public decimal BonusPercent { get; set; }
    public int SuggestedPoints { get; set; }
    public string Color { get; set; } = "#94A3B8";
    public string? Benefits { get; set; }
    public short SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class SetAgentTierRequest
{
    /// <summary>Tier id; null puts the agent back on the base tier.</summary>
    public int? TierId { get; set; }
}

public sealed class AdjustAgentPointsRequest
{
    public int Points { get; set; }
    public string Note { get; set; } = string.Empty;
}

public sealed class AgentPointEntryResponse
{
    public Guid Id { get; set; }
    public int Points { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string ReasonLabel { get; set; } = string.Empty;
    public string? Note { get; set; }
    public DateTime CreatedAt { get; set; }
}

public sealed class AgentReviewResponse
{
    public Guid Id { get; set; }
    public int Rating { get; set; }
    public string? Comment { get; set; }
    public string BuyerName { get; set; } = string.Empty;
    public string? PropertyTitle { get; set; }
    public bool IsHidden { get; set; }
    public DateTime CreatedAt { get; set; }
}

public sealed class AgentPerformanceResponse
{
    public Guid AgentId { get; set; }
    public Guid UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public List<string> Districts { get; set; } = new();
    public AgentTierResponse Tier { get; set; } = new();
    public int TotalPoints { get; set; }
    public decimal RatingAverage { get; set; }
    public int RatingCount { get; set; }
    public int CompletedVisits { get; set; }
    public int SettledDeals { get; set; }
    /// <summary>Next tier by suggested points (guidance only — tiers are assigned by admins).</summary>
    public AgentTierResponse? NextTier { get; set; }
    public List<AgentPointEntryResponse> RecentPoints { get; set; } = new();
    public List<AgentReviewResponse> RecentReviews { get; set; } = new();
    public AgentPointsRules Rules { get; set; } = new();
}

public sealed class SubmitAgentReviewRequest
{
    public Guid? VisitId { get; set; }
    public Guid? TransactionId { get; set; }
    public int Rating { get; set; }
    public string? Comment { get; set; }
}

public sealed class PendingAgentReviewResponse
{
    public Guid VisitId { get; set; }
    public Guid PropertyId { get; set; }
    public string PropertyTitle { get; set; } = string.Empty;
    public Guid AgentUserId { get; set; }
    public string AgentName { get; set; } = string.Empty;
    public DateTime VisitedAt { get; set; }
}

public sealed class AgentRatingSummary
{
    public decimal RatingAverage { get; set; }
    public int RatingCount { get; set; }
    public string? TierName { get; set; }
    public string? TierColor { get; set; }
}
