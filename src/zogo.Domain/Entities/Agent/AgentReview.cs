namespace zogo.Domain.Entities.Agent;

/// <summary>A buyer's 1–5 star rating of the agent who handled their visit or deal.</summary>
public class AgentReview
{
    private AgentReview()
    {
    }

    public Guid Id { get; private set; }
    public Guid AgentUserId { get; private set; }
    public Guid BuyerId { get; private set; }
    public Guid PropertyId { get; private set; }
    public Guid? VisitId { get; private set; }
    public Guid? TransactionId { get; private set; }
    public short Rating { get; private set; }
    public string? Comment { get; private set; }
    public bool IsHidden { get; private set; }
    public DateTime CreatedAt { get; private set; }

    public static AgentReview Create(Guid agentUserId, Guid buyerId, Guid propertyId, Guid? visitId, Guid? transactionId, int rating, string? comment)
    {
        if (rating is < 1 or > 5)
            throw new ArgumentOutOfRangeException(nameof(rating), "Rating must be between 1 and 5.");
        if (visitId is null && transactionId is null)
            throw new ArgumentException("A review must be for a visit or a deal.");

        return new AgentReview
        {
            Id = Guid.NewGuid(),
            AgentUserId = agentUserId,
            BuyerId = buyerId,
            PropertyId = propertyId,
            VisitId = visitId,
            TransactionId = transactionId,
            Rating = (short)rating,
            Comment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim(),
            CreatedAt = DateTime.UtcNow
        };
    }

    public void SetHidden(bool hidden) => IsHidden = hidden;
}
