using zogo.Application.DTOs.AgentLoyalty;
using zogo.Domain.Entities.Buyer;

namespace zogo.Application.Interfaces.Services;

public interface IAgentLoyaltyService
{
    /// <summary>
    /// Awards points for an activity (adds to the change tracker; the caller saves).
    /// Duplicate (agent, reason, reference) awards are ignored. Returns the points awarded.
    /// </summary>
    Task<int> AwardAsync(Guid? agentUserId, string reason, string referenceId, int? rating = null, CancellationToken cancellationToken = default);

    /// <summary>Applies the agent's tier bonus to a settling transaction. Returns the tier name used.</summary>
    Task<string?> ApplySaleBonusAsync(PropertyTransaction transaction, CancellationToken cancellationToken = default);

    Task<AgentPointsRules> GetRulesAsync(CancellationToken cancellationToken = default);
    Task<AgentPointsRules> SaveRulesAsync(AgentPointsRules rules, CancellationToken cancellationToken = default);

    Task<AgentPerformanceResponse> GetPerformanceForUserAsync(Guid agentUserId, CancellationToken cancellationToken = default);
    Task<AgentPerformanceResponse> GetPerformanceForAgentAsync(Guid agentId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AgentTierResponse>> GetTiersAsync(CancellationToken cancellationToken = default);
    Task<AgentTierResponse> UpdateTierAsync(int tierId, UpdateAgentTierRequest request, CancellationToken cancellationToken = default);
    Task<AgentPerformanceResponse> SetAgentTierAsync(Guid agentId, int? tierId, CancellationToken cancellationToken = default);
    Task<AgentPerformanceResponse> AdjustPointsAsync(Guid agentId, AdjustAgentPointsRequest request, Guid adminUserId, CancellationToken cancellationToken = default);
}

public interface IAgentReviewService
{
    Task<AgentReviewResponse> SubmitAsync(Guid buyerId, SubmitAgentReviewRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PendingAgentReviewResponse>> GetPendingAsync(Guid buyerId, CancellationToken cancellationToken = default);
    Task SetHiddenAsync(Guid reviewId, bool hidden, CancellationToken cancellationToken = default);
}
