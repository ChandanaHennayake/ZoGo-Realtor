using System.Text.Json;
using zogo.Application.DTOs.AgentLoyalty;
using zogo.Application.Exceptions;
using zogo.Application.Interfaces.Repositories;
using zogo.Application.Interfaces.Services;
using zogo.Domain.Entities.Agent;
using zogo.Domain.Entities.Buyer;
using zogo.Domain.Entities.Notification;

namespace zogo.Application.Services;

/// <summary>
/// Agent loyalty: points for activity, admin-assigned tiers ("marking plans")
/// and the tier bonus % of the selling amount paid on settled sales.
/// </summary>
public sealed class AgentLoyaltyService : IAgentLoyaltyService
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly IAgentLoyaltyRepository _repository;
    private readonly ISystemConfigurationRepository _configuration;
    private readonly IUserNotificationRepository _notifications;
    private readonly IUnitOfWork _unitOfWork;

    // Awards made in this request but not yet saved (dedupe inside one unit of work).
    private readonly HashSet<string> _pending = new();
    private AgentPointsRules? _rules;

    public AgentLoyaltyService(
        IAgentLoyaltyRepository repository,
        ISystemConfigurationRepository configuration,
        IUserNotificationRepository notifications,
        IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _configuration = configuration;
        _notifications = notifications;
        _unitOfWork = unitOfWork;
    }

    public async Task<int> AwardAsync(
        Guid? agentUserId,
        string reason,
        string referenceId,
        int? rating = null,
        CancellationToken cancellationToken = default)
    {
        if (agentUserId is not Guid agent || agent == Guid.Empty)
            return 0;

        var points = (await GetRulesAsync(cancellationToken)).For(reason, rating);
        if (points == 0)
            return 0;

        var key = $"{agent}|{reason}|{referenceId}";
        if (!_pending.Add(key) || await _repository.PointEntryExistsAsync(agent, reason, referenceId, cancellationToken))
            return 0;

        var profile = await _repository.GetProfileByUserIdAsync(agent, cancellationToken);
        if (profile is null)
            return 0; // not an agent (e.g. admin performed the action)

        await _repository.AddPointEntryAsync(AgentPointEntry.Create(agent, points, reason, referenceId, null), cancellationToken);
        profile.AddPoints(points);
        return points;
    }

    public async Task<string?> ApplySaleBonusAsync(PropertyTransaction transaction, CancellationToken cancellationToken = default)
    {
        if (transaction.AgentId is not Guid agentUserId)
            return null;

        var profile = await _repository.GetProfileByUserIdAsync(agentUserId, cancellationToken);
        if (profile is null)
            return null;

        var tier = profile.Tier is { IsActive: true } ? profile.Tier : await BaseTierAsync(cancellationToken);
        if (tier is null)
            return null;

        transaction.ApplyTierBonus(tier.Code, tier.BonusPercent);
        return tier.Name;
    }

    public async Task<AgentPointsRules> GetRulesAsync(CancellationToken cancellationToken = default)
    {
        if (_rules is not null)
            return _rules;

        var stored = await _configuration.GetByKeyAsync(AgentPointsRules.ConfigKey, cancellationToken);
        try
        {
            _rules = string.IsNullOrWhiteSpace(stored?.ConfigValue)
                ? new AgentPointsRules()
                : JsonSerializer.Deserialize<AgentPointsRules>(stored.ConfigValue, Json) ?? new AgentPointsRules();
        }
        catch (JsonException)
        {
            _rules = new AgentPointsRules(); // bad JSON never blocks the business flow
        }
        return _rules;
    }

    public async Task<AgentPointsRules> SaveRulesAsync(AgentPointsRules rules, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(rules);
        await _configuration.UpsertAsync(
            AgentPointsRules.ConfigKey,
            JsonSerializer.Serialize(rules, Json),
            "Agent loyalty points awarded per activity",
            cancellationToken);
        _rules = rules;
        return rules;
    }

    public async Task<AgentPerformanceResponse> GetPerformanceForUserAsync(Guid agentUserId, CancellationToken cancellationToken = default)
    {
        var profile = await _repository.GetProfileByUserIdAsync(agentUserId, cancellationToken)
            ?? throw new NotFoundException("Agent profile", agentUserId);
        return await BuildPerformanceAsync(profile, includeHiddenReviews: false, cancellationToken);
    }

    public async Task<AgentPerformanceResponse> GetPerformanceForAgentAsync(Guid agentId, CancellationToken cancellationToken = default)
    {
        var profile = await _repository.GetProfileByIdAsync(agentId, cancellationToken)
            ?? throw new NotFoundException("Agent", agentId);
        return await BuildPerformanceAsync(profile, includeHiddenReviews: true, cancellationToken);
    }

    public async Task<IReadOnlyList<AgentTierResponse>> GetTiersAsync(CancellationToken cancellationToken = default)
    {
        var tiers = await _repository.GetTiersAsync(cancellationToken);
        var counts = await _repository.CountAgentsByTierAsync(cancellationToken);
        return tiers.Select(t => Map(t, counts.TryGetValue(t.Id, out var c) ? c : 0)).ToList();
    }

    public async Task<AgentTierResponse> UpdateTierAsync(int tierId, UpdateAgentTierRequest request, CancellationToken cancellationToken = default)
    {
        var tier = await _repository.GetTierAsync(tierId, cancellationToken)
            ?? throw new NotFoundException("Agent tier", tierId);
        tier.Update(request.Name, request.BonusPercent, request.SuggestedPoints, request.Color, request.Benefits, request.SortOrder, request.IsActive);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Map(tier, 0);
    }

    public async Task<AgentPerformanceResponse> SetAgentTierAsync(Guid agentId, int? tierId, CancellationToken cancellationToken = default)
    {
        var profile = await _repository.GetProfileByIdAsync(agentId, cancellationToken)
            ?? throw new NotFoundException("Agent", agentId);

        AgentTier? tier = null;
        if (tierId is int id)
        {
            tier = await _repository.GetTierAsync(id, cancellationToken) ?? throw new NotFoundException("Agent tier", id);
            if (!tier.IsActive)
                throw new ArgumentException("This tier is switched off. Turn it on in Agent Tiers first.");
        }

        if (profile.TierId != tierId)
        {
            var wasHigher = profile.Tier is not null && tier is not null && profile.Tier.SortOrder > tier.SortOrder;
            profile.SetTier(tierId);
            var name = tier?.Name ?? (await BaseTierAsync(cancellationToken))?.Name ?? "Standard";
            var bonus = tier?.BonusPercent ?? 0;
            await _notifications.AddAsync(UserNotification.Create(
                profile.UserId,
                "AGENT_TIER_CHANGED",
                wasHigher ? $"Your agent tier is now {name}" : $"Congratulations – you're now {name}! 🎉",
                bonus > 0
                    ? $"You now earn an extra {bonus:0.###}% of the selling amount on every sale you close."
                    : "Keep completing visits and helping buyers to move up a tier.",
                profile.Id.ToString(),
                "AgentTier"), cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        var fresh = await _repository.GetProfileByIdAsync(agentId, cancellationToken);
        return await BuildPerformanceAsync(fresh!, includeHiddenReviews: true, cancellationToken);
    }

    public async Task<AgentPerformanceResponse> AdjustPointsAsync(
        Guid agentId,
        AdjustAgentPointsRequest request,
        Guid adminUserId,
        CancellationToken cancellationToken = default)
    {
        var profile = await _repository.GetProfileByIdAsync(agentId, cancellationToken)
            ?? throw new NotFoundException("Agent", agentId);

        await _repository.AddPointEntryAsync(AgentPointEntry.Create(
            profile.UserId,
            request.Points,
            AgentPointEntry.AdminAdjustment,
            Guid.NewGuid().ToString(), // every manual adjustment is its own entry
            request.Note), cancellationToken);
        profile.AddPoints(request.Points);

        await _notifications.AddAsync(UserNotification.Create(
            profile.UserId,
            "AGENT_POINTS_ADJUSTED",
            request.Points > 0 ? $"You received {request.Points} bonus points" : $"{-request.Points} points were removed",
            request.Note.Trim(),
            profile.Id.ToString(),
            "AgentPoints"), cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return await BuildPerformanceAsync(profile, includeHiddenReviews: true, cancellationToken);
    }

    private async Task<AgentTier?> BaseTierAsync(CancellationToken cancellationToken) =>
        (await _repository.GetTiersAsync(cancellationToken)).Where(t => t.IsActive).OrderBy(t => t.SortOrder).FirstOrDefault();

    private async Task<AgentPerformanceResponse> BuildPerformanceAsync(AgentProfile profile, bool includeHiddenReviews, CancellationToken cancellationToken)
    {
        var tiers = (await _repository.GetTiersAsync(cancellationToken)).Where(t => t.IsActive).OrderBy(t => t.SortOrder).ToList();
        var current = profile.Tier is { IsActive: true } ? profile.Tier : tiers.FirstOrDefault();
        var next = current is null ? null : tiers.FirstOrDefault(t => t.SortOrder > current.SortOrder);
        var (visits, deals) = await _repository.GetActivityCountsAsync(profile.UserId, cancellationToken);
        var points = await _repository.GetPointEntriesAsync(profile.UserId, 30, cancellationToken);
        var reviews = await _repository.GetReviewsAsync(profile.UserId, includeHiddenReviews, 20, cancellationToken);

        return new AgentPerformanceResponse
        {
            AgentId = profile.Id,
            UserId = profile.UserId,
            Name = profile.User is null ? string.Empty : $"{profile.User.FirstName} {profile.User.LastName}".Trim(),
            Districts = profile.AgentDistricts
                .Select(d => d.District?.Name ?? string.Empty)
                .Where(n => n.Length > 0)
                .OrderBy(n => n)
                .ToList(),
            Tier = current is null ? new AgentTierResponse { Name = "Standard", Code = "STANDARD", Color = "#94A3B8" } : Map(current, 0),
            NextTier = next is null ? null : Map(next, 0),
            TotalPoints = profile.TotalPoints,
            RatingAverage = profile.RatingAverage,
            RatingCount = profile.RatingCount,
            CompletedVisits = visits,
            SettledDeals = deals,
            RecentPoints = points.Select(p => new AgentPointEntryResponse
            {
                Id = p.Id,
                Points = p.Points,
                Reason = p.Reason,
                ReasonLabel = ReasonLabel(p.Reason),
                Note = p.Note,
                CreatedAt = p.CreatedAt
            }).ToList(),
            RecentReviews = reviews.ToList(),
            Rules = await GetRulesAsync(cancellationToken)
        };
    }

    public static string ReasonLabel(string reason) => reason switch
    {
        AgentPointEntry.VisitCompleted => "Visit completed",
        AgentPointEntry.DocumentsRequested => "Documents requested",
        AgentPointEntry.OfferSubmitted => "Offer submitted for buyer",
        AgentPointEntry.OfferAccepted => "Offer accepted",
        AgentPointEntry.SaleSettled => "Sale settled",
        AgentPointEntry.BuyerReview => "Buyer review",
        AgentPointEntry.AdminAdjustment => "Admin adjustment",
        _ => reason
    };

    internal static AgentTierResponse Map(AgentTier t, int agentCount) => new()
    {
        Id = t.Id,
        Code = t.Code,
        Name = t.Name,
        BonusPercent = t.BonusPercent,
        SuggestedPoints = t.SuggestedPoints,
        Color = t.Color,
        Benefits = t.Benefits,
        SortOrder = t.SortOrder,
        IsActive = t.IsActive,
        AgentCount = agentCount
    };
}

/// <summary>Buyers rate the agent who handled their completed visit or settled deal.</summary>
public sealed class AgentReviewService : IAgentReviewService
{
    private const short VisitCompleted = 3;
    private const short TransactionSettled = 4;

    private readonly IAgentLoyaltyRepository _repository;
    private readonly IAgentLoyaltyService _loyalty;
    private readonly IUserNotificationRepository _notifications;
    private readonly IUnitOfWork _unitOfWork;

    public AgentReviewService(
        IAgentLoyaltyRepository repository,
        IAgentLoyaltyService loyalty,
        IUserNotificationRepository notifications,
        IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _loyalty = loyalty;
        _notifications = notifications;
        _unitOfWork = unitOfWork;
    }

    public async Task<AgentReviewResponse> SubmitAsync(Guid buyerId, SubmitAgentReviewRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        Guid agentUserId;
        Guid propertyId;

        if (request.VisitId is Guid visitId)
        {
            var visit = await _repository.GetVisitAsync(visitId, cancellationToken)
                ?? throw new NotFoundException("Visit", visitId);
            if (visit.BuyerId != buyerId)
                throw new UnauthorizedAccessException("You can only rate agents for your own visits.");
            if (visit.Status != VisitCompleted)
                throw new InvalidOperationException("You can rate your agent once the visit is completed.");
            agentUserId = visit.AssignedAgentId
                ?? throw new InvalidOperationException("No agent was assigned to this visit.");
            propertyId = visit.PropertyId;
        }
        else
        {
            var txId = request.TransactionId!.Value;
            var tx = await _repository.GetTransactionAsync(txId, cancellationToken)
                ?? throw new NotFoundException("Deal", txId);
            if (tx.BuyerId != buyerId)
                throw new UnauthorizedAccessException("You can only rate agents for your own deals.");
            if (tx.Status != TransactionSettled)
                throw new InvalidOperationException("You can rate your agent once the deal is settled.");
            agentUserId = tx.AgentId ?? throw new InvalidOperationException("No agent handled this deal.");
            propertyId = tx.PropertyId;
        }

        if (await _repository.ReviewExistsAsync(buyerId, request.VisitId, request.TransactionId, cancellationToken))
            throw new InvalidOperationException("You've already rated your agent for this. Thank you!");

        var profile = await _repository.GetProfileByUserIdAsync(agentUserId, cancellationToken)
            ?? throw new InvalidOperationException("This agent is no longer available to rate.");

        var review = AgentReview.Create(agentUserId, buyerId, propertyId, request.VisitId, request.TransactionId, request.Rating, request.Comment);
        await _repository.AddReviewAsync(review, cancellationToken);

        // Running average including this review (saved stats exclude it until SaveChanges).
        var newCount = profile.RatingCount + 1;
        profile.SetRating(((profile.RatingAverage * profile.RatingCount) + request.Rating) / newCount, newCount);

        var points = await _loyalty.AwardAsync(agentUserId, AgentPointEntry.BuyerReview, review.Id.ToString(), request.Rating, cancellationToken);

        await _notifications.AddAsync(UserNotification.Create(
            agentUserId,
            "AGENT_REVIEW_RECEIVED",
            $"New {request.Rating}★ review from a buyer",
            (string.IsNullOrWhiteSpace(review.Comment) ? "A buyer rated your service." : $"\"{review.Comment}\"")
                + (points > 0 ? $" You earned {points} points." : string.Empty),
            review.Id.ToString(),
            "AgentReview"), cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new AgentReviewResponse
        {
            Id = review.Id,
            Rating = review.Rating,
            Comment = review.Comment,
            CreatedAt = review.CreatedAt
        };
    }

    public Task<IReadOnlyList<PendingAgentReviewResponse>> GetPendingAsync(Guid buyerId, CancellationToken cancellationToken = default) =>
        _repository.GetPendingReviewsAsync(buyerId, cancellationToken);

    public async Task SetHiddenAsync(Guid reviewId, bool hidden, CancellationToken cancellationToken = default)
    {
        var review = await _repository.GetReviewAsync(reviewId, cancellationToken)
            ?? throw new NotFoundException("Review", reviewId);
        if (review.IsHidden == hidden)
            return;

        review.SetHidden(hidden);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var profile = await _repository.GetProfileByUserIdAsync(review.AgentUserId, cancellationToken);
        if (profile is not null)
        {
            var (avg, count) = await _repository.GetRatingStatsAsync(review.AgentUserId, cancellationToken);
            profile.SetRating(avg, count);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }
}
