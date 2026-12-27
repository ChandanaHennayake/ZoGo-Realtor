using Microsoft.EntityFrameworkCore;
using zogo.Application.DTOs.Properties.Nearby;
using zogo.Application.Interfaces.Services;
using zogo.Domain.Entities.Property;
using zogo.Infrastructure.Persistence;

namespace zogo.Infrastructure.Properties;

public sealed class NearbyFacilityService : INearbyFacilityService
{
    private const string Category = "NearbyFacility";

    private readonly ApplicationDbContext _db;
    private readonly IPropertyReapprovalService _reapproval;

    public NearbyFacilityService(ApplicationDbContext db, IPropertyReapprovalService reapproval)
    {
        _db = db;
        _reapproval = reapproval;
    }

    public async Task<IReadOnlyList<NearbyFacilityItem>> GetAsync(Guid propertyId, CancellationToken cancellationToken = default)
    {
        return await (from n in _db.Set<PropertyNearbyFacility>().AsNoTracking()
                      join f in _db.Features.AsNoTracking() on n.FeatureId equals f.Id
                      where n.PropertyId == propertyId
                      orderby f.DisplayOrder
                      select new NearbyFacilityItem { FeatureId = n.FeatureId, Name = f.Name, DistanceKm = n.DistanceKm })
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<NearbyFacilityItem>> SaveAsync(
        Guid userId, Guid propertyId, IReadOnlyList<NearbyFacilityItem> items, CancellationToken cancellationToken = default)
    {
        var property = await _db.Properties.FirstOrDefaultAsync(p => p.Id == propertyId && p.DeletedAt == null, cancellationToken)
            ?? throw new KeyNotFoundException("Property not found.");
        if (property.OwnerUserId != userId)
            throw new UnauthorizedAccessException("You do not own this property.");
        if (property.Status == 5 || property.Status == 6)
            throw new InvalidOperationException("Sold or rented properties cannot be updated.");

        var wanted = (items ?? Array.Empty<NearbyFacilityItem>())
            .GroupBy(i => i.FeatureId)
            .Select(g => g.Last())
            .ToList();

        var validIds = await _db.Features.AsNoTracking()
            .Where(f => f.Category == Category && f.IsActive)
            .Select(f => f.Id)
            .ToListAsync(cancellationToken);
        var unknown = wanted.Where(i => !validIds.Contains(i.FeatureId)).Select(i => i.FeatureId).ToList();
        if (unknown.Count > 0)
            throw new ArgumentException("One or more nearby facilities are not in the list.");

        var current = await _db.Set<PropertyNearbyFacility>()
            .Where(n => n.PropertyId == propertyId)
            .ToListAsync(cancellationToken);

        var same = current.Count == wanted.Count &&
                   current.All(c => wanted.Any(w => w.FeatureId == c.FeatureId && w.DistanceKm == c.DistanceKm));
        if (!same)
        {
            _db.RemoveRange(current);
            foreach (var w in wanted)
                await _db.AddAsync(PropertyNearbyFacility.Create(propertyId, w.FeatureId, w.DistanceKm), cancellationToken);

            await _reapproval.HandlePublishedPropertyEditAsync(property, userId, "Nearby Facilities", cancellationToken);
            await _db.SaveChangesAsync(cancellationToken);
        }

        return await GetAsync(propertyId, cancellationToken);
    }

    public async Task SaveDescriptionAsync(Guid userId, Guid propertyId, string? description, CancellationToken cancellationToken = default)
    {
        var property = await _db.Properties.FirstOrDefaultAsync(p => p.Id == propertyId && p.DeletedAt == null, cancellationToken)
            ?? throw new KeyNotFoundException("Property not found.");
        if (property.OwnerUserId != userId)
            throw new UnauthorizedAccessException("You do not own this property.");
        if (property.Status == 5 || property.Status == 6)
            throw new InvalidOperationException("Sold or rented properties cannot be updated.");

        var normalized = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        if (string.Equals(property.Description, normalized, StringComparison.Ordinal))
            return;

        property.SetDescription(normalized, userId);
        await _reapproval.HandlePublishedPropertyEditAsync(property, userId, "Description", cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
    }
}
