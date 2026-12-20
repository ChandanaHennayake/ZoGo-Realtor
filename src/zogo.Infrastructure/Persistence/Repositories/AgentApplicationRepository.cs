using Microsoft.EntityFrameworkCore;
using zogo.Application.Interfaces.Repositories;
using zogo.Domain.Entities.Agent;

namespace zogo.Infrastructure.Persistence.Repositories;

public sealed class AgentApplicationRepository : IAgentApplicationRepository
{
    private readonly ApplicationDbContext _context;

    public AgentApplicationRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(AgentApplication application, CancellationToken cancellationToken = default) =>
        await _context.AgentApplications.AddAsync(application, cancellationToken);

    public Task<AgentApplication?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _context.AgentApplications.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<IReadOnlyList<AgentApplication>> GetAllAsync(string? status, CancellationToken cancellationToken = default)
    {
        var query = _context.AgentApplications.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(status))
        {
            var s = status.Trim().ToUpperInvariant();
            query = query.Where(x => x.Status == s);
        }
        return await query.OrderByDescending(x => x.CreatedAt).Take(500).ToListAsync(cancellationToken);
    }

    public Task<bool> HasPendingForEmailAsync(string email, CancellationToken cancellationToken = default) =>
        _context.AgentApplications.AnyAsync(
            x => x.Email == email && x.Status == AgentApplication.StatusPending, cancellationToken);

    public Task<int> CountPendingAsync(CancellationToken cancellationToken = default) =>
        _context.AgentApplications.CountAsync(x => x.Status == AgentApplication.StatusPending, cancellationToken);

    public Task<bool> IsActiveAgentEmailAsync(string email, CancellationToken cancellationToken = default) =>
        (from u in _context.Users
         join a in _context.AgentProfiles on u.Id equals a.UserId
         where u.Email == email
         select a.Id).AnyAsync(cancellationToken);

    public async Task<IReadOnlyDictionary<short, string>> GetDistrictNamesAsync(IEnumerable<short> ids, CancellationToken cancellationToken = default)
    {
        var list = ids.Distinct().ToList();
        if (list.Count == 0) return new Dictionary<short, string>();
        return await _context.Districts.AsNoTracking()
            .Where(d => list.Contains(d.Id))
            .ToDictionaryAsync(d => d.Id, d => d.Name, cancellationToken);
    }

    public async Task<IReadOnlyDictionary<int, string>> GetCityNamesAsync(IEnumerable<int> ids, CancellationToken cancellationToken = default)
    {
        var list = ids.Distinct().ToList();
        if (list.Count == 0) return new Dictionary<int, string>();
        return await _context.Cities.AsNoTracking()
            .Where(c => list.Contains(c.Id))
            .ToDictionaryAsync(c => c.Id, c => c.Name, cancellationToken);
    }

    public Task<int> CountActiveDistrictsAsync(IEnumerable<short> ids, CancellationToken cancellationToken = default)
    {
        var list = ids.Distinct().ToList();
        return _context.Districts.CountAsync(d => list.Contains(d.Id) && d.IsActive, cancellationToken);
    }

    public Task<bool> CityBelongsToDistrictsAsync(int cityId, IEnumerable<short> districtIds, CancellationToken cancellationToken = default)
    {
        var list = districtIds.Distinct().ToList();
        return _context.Cities.AnyAsync(c => c.Id == cityId && list.Contains(c.DistrictId), cancellationToken);
    }

    public async Task<IReadOnlySet<string>> GetExistingUserEmailsAsync(IEnumerable<string> emails, CancellationToken cancellationToken = default)
    {
        var list = emails.Distinct().ToList();
        if (list.Count == 0) return new HashSet<string>();
        var found = await _context.Users.AsNoTracking()
            .Where(u => list.Contains(u.Email))
            .Select(u => u.Email)
            .ToListAsync(cancellationToken);
        return found.ToHashSet(StringComparer.OrdinalIgnoreCase);
    }
}
