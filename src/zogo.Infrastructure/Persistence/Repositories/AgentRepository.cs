using Microsoft.EntityFrameworkCore;
using zogo.Application.DTOs.Agent;
using zogo.Application.Interfaces.Repositories;
using zogo.Domain.Entities.Agent;
using zogo.Domain.Entities.Buyer;
using zogo.Domain.Entities.Master;
using zogo.Domain.Enums;

namespace zogo.Infrastructure.Persistence.Repositories;

public sealed class AgentRepository : IAgentRepository
{
    private readonly ApplicationDbContext _context;

    public AgentRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task AddProfileAsync(AgentProfile profile, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(profile);
        await _context.AgentProfiles.AddAsync(profile, cancellationToken);
    }

    public async Task AddDistrictsAsync(IEnumerable<AgentDistrict> districts, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(districts);
        await _context.AgentDistricts.AddRangeAsync(districts, cancellationToken);
    }

    public async Task RemoveDistrictsAsync(Guid agentProfileId, CancellationToken cancellationToken = default)
    {
        var existing = await _context.AgentDistricts
            .Where(x => x.AgentId == agentProfileId)
            .ToListAsync(cancellationToken);

        if (existing.Count > 0)
        {
            _context.AgentDistricts.RemoveRange(existing);
        }
    }

    public async Task<AgentProfile?> GetByIdAsync(Guid agentProfileId, CancellationToken cancellationToken = default)
    {
        return await _context.AgentProfiles
            .Include(x => x.User)
            .Include(x => x.City)
            .Include(x => x.Tier)
            .Include(x => x.AgentDistricts)
                .ThenInclude(x => x.District)
            .FirstOrDefaultAsync(x => x.Id == agentProfileId, cancellationToken);
    }

    public async Task<AgentProfile?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _context.AgentProfiles
            .Include(x => x.User)
            .Include(x => x.City)
            .Include(x => x.Tier)
            .Include(x => x.AgentDistricts)
                .ThenInclude(x => x.District)
            .FirstOrDefaultAsync(x => x.UserId == userId, cancellationToken);
    }

    public async Task<IReadOnlyList<AgentProfile>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _context.AgentProfiles
            .Include(x => x.User)
            .Include(x => x.City)
            .Include(x => x.Tier)
            .Include(x => x.AgentDistricts)
                .ThenInclude(x => x.District)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AgentProfile>> GetActiveAgentsByDistrictIdAsync(short districtId, CancellationToken cancellationToken = default)
    {
        return await _context.AgentProfiles
            .Include(x => x.User)
            .Include(x => x.AgentDistricts)
            .Where(x => x.IsActive && x.AgentDistricts.Any(d => d.DistrictId == districtId))
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> ExistsForUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _context.AgentProfiles.AnyAsync(x => x.UserId == userId, cancellationToken);
    }

    public async Task<bool> CityExistsAsync(int cityId, CancellationToken cancellationToken = default)
    {
        return await _context.Cities.AnyAsync(c => c.Id == cityId, cancellationToken);
    }

    public async Task<int> CountActiveDistrictsAsync(IEnumerable<short> districtIds, CancellationToken cancellationToken = default)
    {
        var idList = districtIds.Distinct().ToList();
        return await _context.Districts.CountAsync(d => idList.Contains(d.Id) && d.IsActive, cancellationToken);
    }

    public async Task<AgentDashboardResponse> GetDashboardAsync(
        IReadOnlyList<short> districtIds,
        CancellationToken cancellationToken = default)
    {
        if (districtIds.Count == 0)
        {
            return new AgentDashboardResponse
            {
                InterestedProperties = 0,
                PendingVisits = 0,
                PendingDocuments = 0
            };
        }

        var interestedCount = await (
            from pi in _context.PropertyInterests
            join p in _context.Properties on pi.PropertyId equals p.Id
            where p.Status == 2 && p.DeletedAt == null &&
                  districtIds.Contains(p.DistrictId) &&
                  pi.Status == (short)PropertyInterestStatus.Interested
            select pi.PropertyId
        ).Distinct().CountAsync(cancellationToken);

        var pendingVisitsCount = await (
            from bi in _context.BuyerPropertyInteractions
            join p in _context.Properties on bi.PropertyId equals p.Id
            where p.Status == 2 && p.DeletedAt == null &&
                  districtIds.Contains(p.DistrictId) &&
                  bi.CurrentStatus == (short)BuyerPropertyInteractionStatus.VisitRequested
            select bi.Id
        ).CountAsync(cancellationToken);

        var pendingDocsCount = await (
            from bi in _context.BuyerPropertyInteractions
            join p in _context.Properties on bi.PropertyId equals p.Id
            where p.Status == 2 && p.DeletedAt == null &&
                  districtIds.Contains(p.DistrictId) &&
                  bi.CurrentStatus == (short)BuyerPropertyInteractionStatus.DocumentsRequested
            select bi.Id
        ).CountAsync(cancellationToken);

        return new AgentDashboardResponse
        {
            InterestedProperties = interestedCount,
            PendingVisits = pendingVisitsCount,
            PendingDocuments = pendingDocsCount
        };
    }

    public async Task<IReadOnlyList<AgentInterestedPropertyResponse>> GetInterestedPropertiesAsync(
        IReadOnlyList<short> districtIds,
        CancellationToken cancellationToken = default)
    {
        if (districtIds.Count == 0)
            return [];

        var query =
            from pi in _context.PropertyInterests
            join p in _context.Properties on pi.PropertyId equals p.Id
            join buyer in _context.Users on pi.BuyerId equals buyer.Id
            join seller in _context.Users on p.OwnerUserId equals seller.Id
            join district in _context.Districts on p.DistrictId equals district.Id
            join interaction in _context.BuyerPropertyInteractions
                on new { pi.PropertyId, pi.BuyerId } equals new { interaction.PropertyId, interaction.BuyerId } into interGroup
            from subInteraction in interGroup.DefaultIfEmpty()
            where p.Status == 2 && p.DeletedAt == null &&
                  districtIds.Contains(p.DistrictId) &&
                  pi.Status == (short)PropertyInterestStatus.Interested
            orderby pi.CreatedAt descending
            select new AgentInterestedPropertyResponse
            {
                PropertyId = p.Id,
                Title = p.Title,
                Price = p.AskingPrice,
                District = new AgentDistrictDto
                {
                    Id = district.Id,
                    Name = district.Name
                },
                Seller = new AgentUserDto
                {
                    UserId = seller.Id,
                    Name = (seller.FirstName + " " + seller.LastName).Trim(),
                    PhoneNumber = seller.PhoneNumber
                },
                Buyer = new AgentUserDto
                {
                    UserId = buyer.Id,
                    Name = (buyer.FirstName + " " + buyer.LastName).Trim(),
                    PhoneNumber = buyer.PhoneNumber
                },
                InterestStatus = pi.Status,
                InteractionStatus = subInteraction != null
                    ? subInteraction.CurrentStatus
                    : (short)BuyerPropertyInteractionStatus.Interested
            };

        return await query.ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AgentPendingVisitResponse>> GetPendingVisitsAsync(
        IReadOnlyList<short> districtIds,
        CancellationToken cancellationToken = default)
    {
        if (districtIds.Count == 0)
            return [];

        var query =
            from bi in _context.BuyerPropertyInteractions
            join p in _context.Properties on bi.PropertyId equals p.Id
            join buyer in _context.Users on bi.BuyerId equals buyer.Id
            join seller in _context.Users on p.OwnerUserId equals seller.Id
            join district in _context.Districts on p.DistrictId equals district.Id
            where bi.CurrentStatus == (short)BuyerPropertyInteractionStatus.VisitRequested &&
                  p.Status == 2 && p.DeletedAt == null &&
                  districtIds.Contains(p.DistrictId)
            orderby p.CreatedAt descending
            select new AgentPendingVisitResponse
            {
                PropertyId = p.Id,
                Title = p.Title,
                ReferenceNo = p.ReferenceNo,
                Price = p.AskingPrice,
                AddressLine1 = p.AddressLine1,
                District = new AgentDistrictDto
                {
                    Id = district.Id,
                    Name = district.Name
                },
                Seller = new AgentUserDto
                {
                    UserId = seller.Id,
                    Name = (seller.FirstName + " " + seller.LastName).Trim(),
                    PhoneNumber = seller.PhoneNumber
                },
                Buyer = new AgentUserDto
                {
                    UserId = buyer.Id,
                    Name = (buyer.FirstName + " " + buyer.LastName).Trim(),
                    PhoneNumber = buyer.PhoneNumber
                },
                InteractionStatus = bi.CurrentStatus
            };

        return await query.ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AgentDealResponse>> GetDealsAsync(
        IReadOnlyList<short>? districtIds,
        Guid? buyerId,
        CancellationToken cancellationToken = default)
    {
        if (districtIds is { Count: 0 } && buyerId is null)
            return [];

        var hidden = new short[]
        {
            (short)BuyerPropertyInteractionStatus.NotInterested,
            (short)BuyerPropertyInteractionStatus.Cancelled,
            (short)BuyerPropertyInteractionStatus.Rejected
        };

        var interactions = _context.BuyerPropertyInteractions.Where(bi => !hidden.Contains(bi.CurrentStatus));
        if (buyerId is Guid onlyBuyer)
            interactions = interactions.Where(bi => bi.BuyerId == onlyBuyer);
        var properties = _context.Properties.Where(p => p.DeletedAt == null && (p.Status == 2 || p.Status == 5));
        if (districtIds is not null)
        {
            var ids = districtIds.ToList();
            properties = properties.Where(p => ids.Contains(p.DistrictId));
        }

        var query =
            from bi in interactions
            join p in properties on bi.PropertyId equals p.Id
            join buyer in _context.Users on bi.BuyerId equals buyer.Id
            join seller in _context.Users on p.OwnerUserId equals seller.Id
            join district in _context.Districts on p.DistrictId equals district.Id
            orderby p.CreatedAt descending
            select new AgentDealResponse
            {
                PropertyId = p.Id,
                Title = p.Title,
                ReferenceNo = p.ReferenceNo,
                Price = p.AskingPrice,
                AddressLine1 = p.AddressLine1,
                District = new AgentDistrictDto { Id = district.Id, Name = district.Name },
                Seller = new AgentUserDto
                {
                    UserId = seller.Id,
                    Name = (seller.FirstName + " " + seller.LastName).Trim(),
                    PhoneNumber = seller.PhoneNumber
                },
                Buyer = new AgentUserDto
                {
                    UserId = buyer.Id,
                    Name = (buyer.FirstName + " " + buyer.LastName).Trim(),
                    PhoneNumber = buyer.PhoneNumber
                },
                InteractionStatus = bi.CurrentStatus,
                PropertyStatus = p.Status,
                CoverMediaId = _context.PropertyMedia
                    .Where(m => m.PropertyId == p.Id && m.MediaType == 1)
                    .OrderByDescending(m => m.IsCover).ThenBy(m => m.DisplayOrder)
                    .Select(m => (Guid?)m.Id).FirstOrDefault(),
                OfferId = _context.PropertyOffers
                    .Where(o => o.PropertyId == p.Id && o.BuyerId == bi.BuyerId && o.DeletedAt == null)
                    .OrderByDescending(o => o.CreatedAt).Select(o => (Guid?)o.Id).FirstOrDefault(),
                OfferAmount = _context.PropertyOffers
                    .Where(o => o.PropertyId == p.Id && o.BuyerId == bi.BuyerId && o.DeletedAt == null)
                    .OrderByDescending(o => o.CreatedAt).Select(o => (decimal?)o.OfferAmount).FirstOrDefault(),
                OfferStatus = _context.PropertyOffers
                    .Where(o => o.PropertyId == p.Id && o.BuyerId == bi.BuyerId && o.DeletedAt == null)
                    .OrderByDescending(o => o.CreatedAt).Select(o => (short?)o.Status).FirstOrDefault(),
                VisitId = _context.PropertyVisits
                    .Where(v => v.PropertyId == p.Id && v.BuyerId == bi.BuyerId)
                    .OrderByDescending(v => v.CreatedAt).Select(v => (Guid?)v.Id).FirstOrDefault(),
                VisitStatus = _context.PropertyVisits
                    .Where(v => v.PropertyId == p.Id && v.BuyerId == bi.BuyerId)
                    .OrderByDescending(v => v.CreatedAt).Select(v => (short?)v.Status).FirstOrDefault(),
                VisitScheduledAt = _context.PropertyVisits
                    .Where(v => v.PropertyId == p.Id && v.BuyerId == bi.BuyerId)
                    .OrderByDescending(v => v.CreatedAt).Select(v => (DateTime?)v.ScheduledAt).FirstOrDefault(),
                VisitTimeSlot = _context.PropertyVisits
                    .Where(v => v.PropertyId == p.Id && v.BuyerId == bi.BuyerId)
                    .OrderByDescending(v => v.CreatedAt).Select(v => v.TimeSlot).FirstOrDefault()
            };

        return await query.ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AgentPendingDocumentResponse>> GetPendingDocumentsAsync(
        IReadOnlyList<short> districtIds,
        CancellationToken cancellationToken = default)
    {
        if (districtIds.Count == 0)
            return [];

        var query =
            from bi in _context.BuyerPropertyInteractions
            join p in _context.Properties on bi.PropertyId equals p.Id
            join buyer in _context.Users on bi.BuyerId equals buyer.Id
            join seller in _context.Users on p.OwnerUserId equals seller.Id
            join district in _context.Districts on p.DistrictId equals district.Id
            where bi.CurrentStatus == (short)BuyerPropertyInteractionStatus.DocumentsRequested &&
                  p.Status == 2 && p.DeletedAt == null &&
                  districtIds.Contains(p.DistrictId)
            orderby p.CreatedAt descending
            select new AgentPendingDocumentResponse
            {
                PropertyId = p.Id,
                Title = p.Title,
                ReferenceNo = p.ReferenceNo,
                Price = p.AskingPrice,
                AddressLine1 = p.AddressLine1,
                District = new AgentDistrictDto
                {
                    Id = district.Id,
                    Name = district.Name
                },
                Seller = new AgentUserDto
                {
                    UserId = seller.Id,
                    Name = (seller.FirstName + " " + seller.LastName).Trim(),
                    PhoneNumber = seller.PhoneNumber
                },
                Buyer = new AgentUserDto
                {
                    UserId = buyer.Id,
                    Name = (buyer.FirstName + " " + buyer.LastName).Trim(),
                    PhoneNumber = buyer.PhoneNumber
                },
                InteractionStatus = bi.CurrentStatus
            };

        return await query.ToListAsync(cancellationToken);
    }

    public async Task<Property?> GetPropertyByIdAsync(Guid propertyId, CancellationToken cancellationToken = default)
    {
        return await _context.Properties.FirstOrDefaultAsync(p => p.Id == propertyId && p.DeletedAt == null, cancellationToken);
    }

    public async Task<BuyerPropertyInteraction?> GetInteractionAsync(Guid propertyId, Guid? buyerId, CancellationToken cancellationToken = default)
    {
        if (buyerId.HasValue && buyerId.Value != Guid.Empty)
        {
            return await _context.BuyerPropertyInteractions
                .FirstOrDefaultAsync(bi => bi.PropertyId == propertyId && bi.BuyerId == buyerId.Value, cancellationToken);
        }

        var interaction = await _context.BuyerPropertyInteractions
            .FirstOrDefaultAsync(bi => bi.PropertyId == propertyId &&
                                       bi.CurrentStatus == (short)BuyerPropertyInteractionStatus.VisitRequested,
                                 cancellationToken);

        if (interaction is not null)
            return interaction;

        return await _context.BuyerPropertyInteractions
            .FirstOrDefaultAsync(bi => bi.PropertyId == propertyId, cancellationToken);
    }

    public async Task AddInteractionAsync(BuyerPropertyInteraction interaction, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(interaction);
        await _context.BuyerPropertyInteractions.AddAsync(interaction, cancellationToken);
    }

    public async Task AddVisitAsync(PropertyVisit visit, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(visit);
        await _context.PropertyVisits.AddAsync(visit, cancellationToken);
    }

    public async Task<PropertyOffer?> GetActiveOfferAsync(Guid propertyId, Guid buyerId, CancellationToken cancellationToken = default)
    {
        return await _context.PropertyOffers
            .FirstOrDefaultAsync(
                o => o.PropertyId == propertyId &&
                     o.BuyerId == buyerId &&
                     o.DeletedAt == null &&
                     (o.Status == 1 || o.Status == 2),
                cancellationToken);
    }

    public async Task AddOfferAsync(PropertyOffer offer, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(offer);
        await _context.PropertyOffers.AddAsync(offer, cancellationToken);
    }

    public async Task<PropertyVisit?> GetLatestVisitAsync(Guid propertyId, Guid? buyerId, CancellationToken cancellationToken = default)
    {
        var query = _context.PropertyVisits
            .Where(v => v.PropertyId == propertyId && v.DeletedAt == null);

        if (buyerId.HasValue && buyerId.Value != Guid.Empty)
        {
            query = query.Where(v => v.BuyerId == buyerId.Value);
        }

        return await query
            .OrderByDescending(v => v.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task AddNotificationAsync(zogo.Domain.Entities.Notification.UserNotification notification, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(notification);
        await _context.UserNotifications.AddAsync(notification, cancellationToken);
    }

    public async Task<(IReadOnlyList<AgentTerritoryPropertyResponse> Items, int TotalCount)> GetTerritoryPropertiesAsync(
        IReadOnlyList<short> districtIds,
        AgentTerritoryPropertiesQuery query,
        CancellationToken cancellationToken = default)
    {
        if (districtIds.Count == 0)
            return ([], 0);

        var queryable = _context.Properties
            .AsNoTracking()
            .Where(p => p.Status == 2 && p.DeletedAt == null && districtIds.Contains(p.DistrictId));

        if (query.DistrictId.HasValue && query.DistrictId.Value > 0)
        {
            if (districtIds.Contains(query.DistrictId.Value))
            {
                queryable = queryable.Where(p => p.DistrictId == query.DistrictId.Value);
            }
            else
            {
                return ([], 0);
            }
        }

        if (query.PropertyTypeId.HasValue && query.PropertyTypeId.Value > 0)
        {
            queryable = queryable.Where(p => p.PropertyTypeId == query.PropertyTypeId.Value);
        }

        if (query.ListingTypeId.HasValue && query.ListingTypeId.Value > 0)
        {
            queryable = queryable.Where(p => p.ListingTypeId == query.ListingTypeId.Value);
        }

        if (query.MinPrice.HasValue && query.MinPrice.Value >= 0)
        {
            queryable = queryable.Where(p => p.AskingPrice >= query.MinPrice.Value);
        }

        if (query.MaxPrice.HasValue && query.MaxPrice.Value > 0)
        {
            queryable = queryable.Where(p => p.AskingPrice <= query.MaxPrice.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.SearchQuery))
        {
            var search = query.SearchQuery.Trim().ToLower();
            queryable = queryable.Where(p =>
                p.Title.ToLower().Contains(search) ||
                p.ReferenceNo.ToLower().Contains(search) ||
                p.AddressLine1.ToLower().Contains(search));
        }

        var totalCount = await queryable.CountAsync(cancellationToken);
        if (totalCount == 0)
            return ([], 0);

        var pageNumber = query.PageNumber < 1 ? 1 : query.PageNumber;
        var pageSize = query.PageSize < 1 ? 20 : query.PageSize;

        var properties = await queryable
            .OrderByDescending(p => p.PublishedAt ?? p.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var propIds = properties.Select(p => p.Id).ToList();
        var ownerIds = properties.Select(p => p.OwnerUserId).Distinct().ToList();

        var listers = await _context.Users
            .AsNoTracking()
            .Where(u => ownerIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, cancellationToken);

        var districts = await _context.Districts
            .AsNoTracking()
            .ToDictionaryAsync(d => d.Id, d => d.Name, cancellationToken);

        var cities = await _context.Cities
            .AsNoTracking()
            .ToDictionaryAsync(c => c.Id, c => c.Name, cancellationToken);

        var propertyTypes = await _context.PropertyTypes
            .AsNoTracking()
            .ToDictionaryAsync(pt => pt.Id, pt => pt.Name, cancellationToken);

        var listingTypes = await _context.ListingTypes
            .AsNoTracking()
            .ToDictionaryAsync(lt => lt.Id, lt => lt.Name, cancellationToken);

        var mediaList = await _context.PropertyMedia
            .AsNoTracking()
            .Where(m => propIds.Contains(m.PropertyId))
            .OrderBy(m => m.DisplayOrder)
            .ToListAsync(cancellationToken);

        var coverMap = mediaList
            .GroupBy(m => m.PropertyId)
            .ToDictionary(
                g => g.Key,
                g => g.FirstOrDefault(m => m.IsCover)?.StorageKey ?? g.FirstOrDefault()?.StorageKey
            );

        var items = properties.Select(p =>
        {
            listers.TryGetValue(p.OwnerUserId, out var lister);
            districts.TryGetValue(p.DistrictId, out var districtName);
            cities.TryGetValue(p.CityId, out var cityName);
            propertyTypes.TryGetValue(p.PropertyTypeId, out var propTypeName);
            listingTypes.TryGetValue(p.ListingTypeId, out var listTypeName);
            coverMap.TryGetValue(p.Id, out var coverKey);

            return new AgentTerritoryPropertyResponse
            {
                PropertyId = p.Id,
                ReferenceNo = p.ReferenceNo,
                Title = p.Title,
                Description = p.Description,
                AskingPrice = p.AskingPrice,
                IsNegotiable = p.IsNegotiable,
                PropertyTypeId = p.PropertyTypeId,
                PropertyTypeName = propTypeName ?? "Unknown",
                ListingTypeId = p.ListingTypeId,
                ListingTypeName = listTypeName ?? "Unknown",
                DistrictId = p.DistrictId,
                DistrictName = districtName ?? "Unknown",
                CityId = p.CityId,
                CityName = cityName ?? "Unknown",
                AddressLine1 = p.AddressLine1,
                PrimaryImageUrl = coverKey,
                PublishedAt = p.PublishedAt,
                CreatedAt = p.CreatedAt,
                Lister = new AgentUserDto
                {
                    UserId = p.OwnerUserId,
                    Name = lister != null ? $"{lister.FirstName} {lister.LastName}".Trim() : "Seller",
                    PhoneNumber = lister?.PhoneNumber
                }
            };
        }).ToList();

        return (items, totalCount);
    }
}
