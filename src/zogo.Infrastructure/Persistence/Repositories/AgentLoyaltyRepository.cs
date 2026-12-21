using Microsoft.EntityFrameworkCore;
using zogo.Application.DTOs.AgentLoyalty;
using zogo.Application.Interfaces.Repositories;
using zogo.Domain.Entities.Agent;
using zogo.Domain.Entities.Buyer;

namespace zogo.Infrastructure.Persistence.Repositories;

public sealed class AgentLoyaltyRepository : IAgentLoyaltyRepository
{
    private const short VisitConfirmed = 2;
    private const short VisitCompleted = 3;
    private const short TransactionSettled = 4;

    private readonly ApplicationDbContext _context;

    public AgentLoyaltyRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public Task<AgentProfile?> GetProfileByUserIdAsync(Guid userId, CancellationToken cancellationToken = default) =>
        _context.AgentProfiles.Include(a => a.Tier).Include(a => a.User)
            .Include(a => a.AgentDistricts).ThenInclude(d => d.District)
            .FirstOrDefaultAsync(a => a.UserId == userId, cancellationToken);

    public Task<AgentProfile?> GetProfileByIdAsync(Guid agentId, CancellationToken cancellationToken = default) =>
        _context.AgentProfiles.Include(a => a.Tier).Include(a => a.User)
            .Include(a => a.AgentDistricts).ThenInclude(d => d.District)
            .FirstOrDefaultAsync(a => a.Id == agentId, cancellationToken);

    public async Task<IReadOnlyList<AgentTier>> GetTiersAsync(CancellationToken cancellationToken = default) =>
        await _context.AgentTiers.OrderBy(t => t.SortOrder).ThenBy(t => t.Id).ToListAsync(cancellationToken);

    public Task<AgentTier?> GetTierAsync(int id, CancellationToken cancellationToken = default) =>
        _context.AgentTiers.FirstOrDefaultAsync(t => t.Id == id, cancellationToken);

    public async Task<IReadOnlyDictionary<int, int>> CountAgentsByTierAsync(CancellationToken cancellationToken = default) =>
        await _context.AgentProfiles.AsNoTracking()
            .Where(a => a.TierId != null)
            .GroupBy(a => a.TierId!.Value)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count, cancellationToken);

    public Task<bool> PointEntryExistsAsync(Guid agentUserId, string reason, string referenceId, CancellationToken cancellationToken = default) =>
        _context.AgentPointEntries.AnyAsync(
            e => e.AgentUserId == agentUserId && e.Reason == reason && e.ReferenceId == referenceId, cancellationToken);

    public async Task AddPointEntryAsync(AgentPointEntry entry, CancellationToken cancellationToken = default) =>
        await _context.AgentPointEntries.AddAsync(entry, cancellationToken);

    public async Task<IReadOnlyList<AgentPointEntry>> GetPointEntriesAsync(Guid agentUserId, int take, CancellationToken cancellationToken = default) =>
        await _context.AgentPointEntries.AsNoTracking()
            .Where(e => e.AgentUserId == agentUserId)
            .OrderByDescending(e => e.CreatedAt)
            .Take(take)
            .ToListAsync(cancellationToken);

    public Task<bool> ReviewExistsAsync(Guid buyerId, Guid? visitId, Guid? transactionId, CancellationToken cancellationToken = default) =>
        _context.AgentReviews.AnyAsync(r => r.BuyerId == buyerId &&
            ((visitId != null && r.VisitId == visitId) || (transactionId != null && r.TransactionId == transactionId)),
            cancellationToken);

    public async Task AddReviewAsync(AgentReview review, CancellationToken cancellationToken = default) =>
        await _context.AgentReviews.AddAsync(review, cancellationToken);

    public Task<AgentReview?> GetReviewAsync(Guid id, CancellationToken cancellationToken = default) =>
        _context.AgentReviews.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    public async Task<IReadOnlyList<AgentReviewResponse>> GetReviewsAsync(Guid agentUserId, bool includeHidden, int take, CancellationToken cancellationToken = default) =>
        await (from r in _context.AgentReviews.AsNoTracking()
               where r.AgentUserId == agentUserId && (includeHidden || !r.IsHidden)
               join u in _context.Users on r.BuyerId equals u.Id into users
               from u in users.DefaultIfEmpty()
               join p in _context.Properties on r.PropertyId equals p.Id into props
               from p in props.DefaultIfEmpty()
               orderby r.CreatedAt descending
               select new AgentReviewResponse
               {
                   Id = r.Id,
                   Rating = r.Rating,
                   Comment = r.Comment,
                   // First name + initial only, to protect the buyer's privacy.
                   BuyerName = u == null ? "Buyer" : u.FirstName + (u.LastName.Length > 0 ? " " + u.LastName.Substring(0, 1) + "." : ""),
                   PropertyTitle = p == null ? null : p.Title,
                   IsHidden = r.IsHidden,
                   CreatedAt = r.CreatedAt
               }).Take(take).ToListAsync(cancellationToken);

    public async Task<(decimal Average, int Count)> GetRatingStatsAsync(Guid agentUserId, CancellationToken cancellationToken = default)
    {
        var stats = await _context.AgentReviews.AsNoTracking()
            .Where(r => r.AgentUserId == agentUserId && !r.IsHidden)
            .GroupBy(_ => 1)
            .Select(g => new { Avg = g.Average(r => (decimal)r.Rating), Count = g.Count() })
            .FirstOrDefaultAsync(cancellationToken);
        return stats is null ? (0m, 0) : (stats.Avg, stats.Count);
    }

    public Task<PropertyVisit?> GetVisitAsync(Guid visitId, CancellationToken cancellationToken = default) =>
        _context.PropertyVisits.AsNoTracking().FirstOrDefaultAsync(v => v.Id == visitId && v.DeletedAt == null, cancellationToken);

    public Task<PropertyTransaction?> GetTransactionAsync(Guid transactionId, CancellationToken cancellationToken = default) =>
        _context.PropertyTransactions.AsNoTracking().FirstOrDefaultAsync(t => t.Id == transactionId && t.DeletedAt == null, cancellationToken);

    public Task<Guid?> GetVisitAgentAsync(Guid propertyId, Guid buyerId, CancellationToken cancellationToken = default) =>
        _context.PropertyVisits.AsNoTracking()
            .Where(v => v.PropertyId == propertyId && v.BuyerId == buyerId && v.DeletedAt == null &&
                        v.AssignedAgentId != null && (v.Status == VisitConfirmed || v.Status == VisitCompleted))
            .OrderByDescending(v => v.Status).ThenByDescending(v => v.ScheduledAt)
            .Select(v => v.AssignedAgentId)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<PendingAgentReviewResponse>> GetPendingReviewsAsync(Guid buyerId, CancellationToken cancellationToken = default) =>
        await (from v in _context.PropertyVisits.AsNoTracking()
               where v.BuyerId == buyerId && v.Status == VisitCompleted && v.DeletedAt == null && v.AssignedAgentId != null
                     && !_context.AgentReviews.Any(r => r.BuyerId == buyerId && r.VisitId == v.Id)
               join p in _context.Properties on v.PropertyId equals p.Id
               where p.DeletedAt == null
               join u in _context.Users on v.AssignedAgentId equals u.Id
               orderby v.ScheduledAt descending
               select new PendingAgentReviewResponse
               {
                   VisitId = v.Id,
                   PropertyId = v.PropertyId,
                   PropertyTitle = p.Title,
                   AgentUserId = u.Id,
                   AgentName = (u.FirstName + " " + u.LastName).Trim(),
                   VisitedAt = v.ScheduledAt
               }).Take(20).ToListAsync(cancellationToken);

    public async Task<(int CompletedVisits, int SettledDeals)> GetActivityCountsAsync(Guid agentUserId, CancellationToken cancellationToken = default)
    {
        var visits = await _context.PropertyVisits.CountAsync(
            v => v.AssignedAgentId == agentUserId && v.Status == VisitCompleted && v.DeletedAt == null, cancellationToken);
        var deals = await _context.PropertyTransactions.CountAsync(
            t => t.AgentId == agentUserId && t.Status == TransactionSettled && t.DeletedAt == null, cancellationToken);
        return (visits, deals);
    }
}
