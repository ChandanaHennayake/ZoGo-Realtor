namespace zogo.Domain.Entities.Agent;

/// <summary>One line in an agent's loyalty-points history.</summary>
public class AgentPointEntry
{
    public const string VisitCompleted = "VISIT_COMPLETED";
    public const string DocumentsRequested = "DOCUMENTS_REQUESTED";
    public const string OfferSubmitted = "OFFER_SUBMITTED";
    public const string OfferAccepted = "OFFER_ACCEPTED";
    public const string SaleSettled = "SALE_SETTLED";
    public const string BuyerReview = "BUYER_REVIEW";
    public const string AdminAdjustment = "ADMIN_ADJUSTMENT";

    private AgentPointEntry()
    {
    }

    public Guid Id { get; private set; }
    public Guid AgentUserId { get; private set; }
    public int Points { get; private set; }
    public string Reason { get; private set; } = null!;
    public string ReferenceId { get; private set; } = null!;
    public string? Note { get; private set; }
    public DateTime CreatedAt { get; private set; }

    public static AgentPointEntry Create(Guid agentUserId, int points, string reason, string referenceId, string? note)
    {
        if (agentUserId == Guid.Empty)
            throw new ArgumentException("Agent is required.", nameof(agentUserId));

        return new AgentPointEntry
        {
            Id = Guid.NewGuid(),
            AgentUserId = agentUserId,
            Points = points,
            Reason = reason,
            ReferenceId = referenceId,
            Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim(),
            CreatedAt = DateTime.UtcNow
        };
    }
}
