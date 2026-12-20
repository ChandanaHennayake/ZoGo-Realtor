using zogo.Application.DTOs.AgentLoyalty;
using zogo.Domain.Entities.Agent;
using zogo.Domain.Entities.Buyer;

namespace zogo.Application.Interfaces.Repositories;

public interface IAgentLoyaltyRepository
{
    Task<AgentProfile?> GetProfileByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<AgentProfile?> GetProfileByIdAsync(Guid agentId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AgentTier>> GetTiersAsync(CancellationToken cancellationToken = default);
    Task<AgentTier?> GetTierAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyDictionary<int, int>> CountAgentsByTierAsync(CancellationToken cancellationToken = default);

    Task<bool> PointEntryExistsAsync(Guid agentUserId, string reason, string referenceId, CancellationToken cancellationToken = default);
    Task AddPointEntryAsync(AgentPointEntry entry, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AgentPointEntry>> GetPointEntriesAsync(Guid agentUserId, int take, CancellationToken cancellationToken = default);

    Task<bool> ReviewExistsAsync(Guid buyerId, Guid? visitId, Guid? transactionId, CancellationToken cancellationToken = default);
    Task AddReviewAsync(AgentReview review, CancellationToken cancellationToken = default);
    Task<AgentReview?> GetReviewAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AgentReviewResponse>> GetReviewsAsync(Guid agentUserId, bool includeHidden, int take, CancellationToken cancellationToken = default);
    Task<(decimal Average, int Count)> GetRatingStatsAsync(Guid agentUserId, CancellationToken cancellationToken = default);

    Task<PropertyVisit?> GetVisitAsync(Guid visitId, CancellationToken cancellationToken = default);
    Task<PropertyTransaction?> GetTransactionAsync(Guid transactionId, CancellationToken cancellationToken = default);
    Task<Guid?> GetVisitAgentAsync(Guid propertyId, Guid buyerId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PendingAgentReviewResponse>> GetPendingReviewsAsync(Guid buyerId, CancellationToken cancellationToken = default);
    Task<(int CompletedVisits, int SettledDeals)> GetActivityCountsAsync(Guid agentUserId, CancellationToken cancellationToken = default);
}
