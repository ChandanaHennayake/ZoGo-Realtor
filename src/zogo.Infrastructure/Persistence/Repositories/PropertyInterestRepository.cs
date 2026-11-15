using Microsoft.EntityFrameworkCore;
using zogo.Application.DTOs.Buyer;
using zogo.Application.Interfaces.Repositories;
using zogo.Domain.Entities.Buyer;
using zogo.Domain.Enums;

namespace zogo.Infrastructure.Persistence.Repositories;

public sealed class PropertyInterestRepository : IPropertyInterestRepository
{
    private readonly ApplicationDbContext _context;

    public PropertyInterestRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(PropertyInterest propertyInterest, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(propertyInterest);
        await _context.PropertyInterests.AddAsync(propertyInterest, cancellationToken);
    }

    public async Task<PropertyInterest?> GetAsync(Guid buyerId, Guid propertyId, CancellationToken cancellationToken = default)
    {
        return await _context.PropertyInterests
            .FirstOrDefaultAsync(x => x.BuyerId == buyerId && x.PropertyId == propertyId, cancellationToken);
    }

    public async Task<bool> ExistsAsync(Guid buyerId, Guid propertyId, CancellationToken cancellationToken = default)
    {
        return await _context.PropertyInterests
            .AnyAsync(x => x.BuyerId == buyerId && x.PropertyId == propertyId, cancellationToken);
    }

    public async Task<IReadOnlyList<BuyerInterestedPropertyItemResponse>> GetBuyerInterestsAsync(Guid buyerId, CancellationToken cancellationToken = default)
    {
        var rawInterests = await (
            from pi in _context.PropertyInterests.AsNoTracking()
            join p in _context.Properties.AsNoTracking() on pi.PropertyId equals p.Id
            join d in _context.Districts.AsNoTracking() on p.DistrictId equals d.Id into distGroup
            from district in distGroup.DefaultIfEmpty()
            join c in _context.Cities.AsNoTracking() on p.CityId equals c.Id into cityGroup
            from city in cityGroup.DefaultIfEmpty()
            join bi in _context.BuyerPropertyInteractions.AsNoTracking()
                on new { pi.PropertyId, pi.BuyerId } equals new { bi.PropertyId, bi.BuyerId } into interGroup
            from interaction in interGroup.DefaultIfEmpty()
            where pi.BuyerId == buyerId && p.DeletedAt == null
            orderby pi.UpdatedAt ?? pi.CreatedAt descending
            select new
            {
                Property = p,
                Interest = pi,
                DistrictName = district != null ? district.Name : null,
                CityName = city != null ? city.Name : null,
                InteractionStatus = interaction != null ? (short?)interaction.CurrentStatus : null
            }
        ).ToListAsync(cancellationToken);

        if (rawInterests.Count == 0) return Array.Empty<BuyerInterestedPropertyItemResponse>();

        var propertyIds = rawInterests.Select(x => x.Property.Id).Distinct().ToList();

        var mediaList = await _context.PropertyMedia
            .AsNoTracking()
            .Where(m => propertyIds.Contains(m.PropertyId))
            .OrderBy(m => m.DisplayOrder)
            .ToListAsync(cancellationToken);

        var apartmentDetails = await _context.ApartmentDetails
            .AsNoTracking()
            .Where(a => propertyIds.Contains(a.PropertyId))
            .ToDictionaryAsync(a => a.PropertyId, cancellationToken);

        var list = new List<BuyerInterestedPropertyItemResponse>();
        foreach (var item in rawInterests)
        {
            var p = item.Property;
            var pMedia = mediaList.Where(m => m.PropertyId == p.Id).ToList();
            var cover = pMedia.FirstOrDefault(m => m.IsCover) ?? pMedia.FirstOrDefault();
            var imageUrl = cover != null ? $"/api/v1/properties/{p.Id}/media/{cover.Id}/download" : null;

            apartmentDetails.TryGetValue(p.Id, out var apt);
            var propertySize = apt != null ? (decimal?)apt.FloorAreaSqFt : null;

            var interestStatusName = item.Interest.Status switch
            {
                (short)PropertyInterestStatus.Interested => "INTERESTED",
                (short)PropertyInterestStatus.Considering => "CONSIDERING",
                (short)PropertyInterestStatus.NotInterested => "NOT_INTERESTED",
                _ => $"STATUS_{item.Interest.Status}"
            };

            string? interactionStatusName = item.InteractionStatus switch
            {
                (short)BuyerPropertyInteractionStatus.Interested => "INTERESTED",
                (short)BuyerPropertyInteractionStatus.VisitRequested => "VISIT_REQUESTED",
                (short)BuyerPropertyInteractionStatus.Visited => "VISITED",
                (short)BuyerPropertyInteractionStatus.DocumentsRequested => "DOCUMENTS_REQUESTED",
                (short)BuyerPropertyInteractionStatus.Negotiating => "NEGOTIATING",
                (short)BuyerPropertyInteractionStatus.OfferSubmitted => "OFFER_SUBMITTED",
                (short)BuyerPropertyInteractionStatus.OfferAccepted => "OFFER_ACCEPTED",
                (short)BuyerPropertyInteractionStatus.OfferRejected => "OFFER_REJECTED",
                (short)BuyerPropertyInteractionStatus.Sold => "SOLD",
                (short)BuyerPropertyInteractionStatus.Cancelled => "CANCELLED",
                (short)BuyerPropertyInteractionStatus.Rejected => "REJECTED",
                _ => null
            };

            list.Add(new BuyerInterestedPropertyItemResponse
            {
                PropertyId = p.Id,
                ReferenceNo = p.ReferenceNo,
                Title = p.Title,
                AskingPrice = p.AskingPrice,
                IsNegotiable = p.IsNegotiable,
                DistrictName = item.DistrictName,
                CityName = item.CityName,
                AddressLine1 = p.AddressLine1,
                ImageUrl = imageUrl,
                Bedrooms = apt?.Bedrooms,
                Bathrooms = apt?.Bathrooms,
                PropertySize = propertySize,
                SizeUnit = apt != null ? "sq.ft" : null,
                InterestStatus = item.Interest.Status,
                InterestStatusName = interestStatusName,
                InteractionStatus = item.InteractionStatus,
                InteractionStatusName = interactionStatusName,
                CreatedAt = item.Interest.CreatedAt,
                UpdatedAt = item.Interest.UpdatedAt
            });
        }

        return list;
    }
}
