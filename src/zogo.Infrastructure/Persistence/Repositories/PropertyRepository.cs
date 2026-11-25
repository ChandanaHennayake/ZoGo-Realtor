using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using zogo.Application.DTOs.Offers;
using zogo.Application.DTOs.Properties;
using zogo.Application.Interfaces.Repositories;
using zogo.Domain.Entities.Buyer;
using zogo.Domain.Entities.Master;
using zogo.Domain.Enums;

namespace zogo.Infrastructure.Persistence.Repositories;

public sealed class PropertyRepository : IPropertyRepository
{
    private readonly ApplicationDbContext _context;

    public PropertyRepository(
        ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(
        Property property,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(property);

        await _context.Properties.AddAsync(
            property,
            cancellationToken);
    }

    public async Task<Property?> GetByIdAsync(
        Guid propertyId,
        CancellationToken cancellationToken = default)
    {
        return await _context.Properties
            .FirstOrDefaultAsync(
                x =>
                    x.Id == propertyId &&
                    x.DeletedAt == null,
                cancellationToken);
    }


    public async Task<IReadOnlyList<Property>> GetByOwnerUserIdAsync(
        Guid ownerUserId,
        CancellationToken cancellationToken = default)
    {
        return await _context.Properties
            .AsNoTracking()
            .Where(x =>
                x.OwnerUserId == ownerUserId &&
                x.DeletedAt == null)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public Task<Dictionary<Guid, List<PropertyDocumentRequestBuyerDto>>> GetDocumentRequestsByOwnerUserIdAsync(
        Guid ownerUserId,
        CancellationToken cancellationToken = default) =>
        GetDocumentRequestsAsync(p => p.OwnerUserId == ownerUserId && p.DeletedAt == null, cancellationToken);

    public async Task<List<PropertyDocumentRequestBuyerDto>> GetDocumentRequestsByPropertyIdAsync(
        Guid propertyId,
        CancellationToken cancellationToken = default)
    {
        var dict = await GetDocumentRequestsAsync(p => p.Id == propertyId && p.DeletedAt == null, cancellationToken);
        return dict.TryGetValue(propertyId, out var list) ? list : new List<PropertyDocumentRequestBuyerDto>();
    }

    public Task<Dictionary<Guid, List<OfferResponse>>> GetFinalOffersByOwnerUserIdAsync(
        Guid ownerUserId,
        CancellationToken cancellationToken = default) =>
        GetFinalOffersAsync(
            o => o.DeletedAt == null &&
                 o.Property != null &&
                 o.Property.DeletedAt == null &&
                 (o.Property.OwnerUserId == ownerUserId || o.Property.CreatedBy == ownerUserId),
            cancellationToken);

    public async Task<List<OfferResponse>> GetFinalOffersByPropertyIdAsync(
        Guid propertyId,
        CancellationToken cancellationToken = default)
    {
        var dict = await GetFinalOffersAsync(
            o => o.DeletedAt == null && o.PropertyId == propertyId,
            cancellationToken);
        return dict.TryGetValue(propertyId, out var list) ? list : new List<OfferResponse>();
    }

    private async Task<Dictionary<Guid, List<PropertyDocumentRequestBuyerDto>>> GetDocumentRequestsAsync(
        Expression<Func<Property, bool>> propertyFilter,
        CancellationToken cancellationToken)
    {
        var filteredProps = _context.Properties.AsNoTracking().Where(propertyFilter);

        var rawRequests = await (
            from bi in _context.BuyerPropertyInteractions.AsNoTracking()
            join p in filteredProps on bi.PropertyId equals p.Id
            join buyer in _context.Users.AsNoTracking() on bi.BuyerId equals buyer.Id
            where bi.CurrentStatus == (short)BuyerPropertyInteractionStatus.DocumentsRequested
            select new
            {
                InteractionId = bi.Id,
                PropertyId = p.Id,
                BuyerId = buyer.Id,
                BuyerName = (buyer.FirstName + " " + buyer.LastName).Trim(),
                BuyerPhone = buyer.PhoneNumber,
                BuyerEmail = buyer.Email
            }
        ).ToListAsync(cancellationToken);

        if (rawRequests.Count == 0)
            return new Dictionary<Guid, List<PropertyDocumentRequestBuyerDto>>();

        var propIdStrings = rawRequests.Select(r => r.PropertyId.ToString()).Distinct().ToList();
        var buyerIds = rawRequests.Select(r => r.BuyerId).Distinct().ToList();

        var notifications = await _context.UserNotifications
            .AsNoTracking()
            .Where(n => n.Type == "DOCUMENTS_REQUESTED" &&
                        n.ReferenceId != null &&
                        propIdStrings.Contains(n.ReferenceId) &&
                        buyerIds.Contains(n.UserId))
            .OrderByDescending(n => n.CreatedAt)
            .ToListAsync(cancellationToken);

        var latestNotifMap = notifications
            .GroupBy(n => (n.ReferenceId!, n.UserId))
            .ToDictionary(g => g.Key, g => g.First());

        var result = new Dictionary<Guid, List<PropertyDocumentRequestBuyerDto>>();
        foreach (var item in rawRequests)
        {
            latestNotifMap.TryGetValue((item.PropertyId.ToString(), item.BuyerId), out var notif);

            var dto = new PropertyDocumentRequestBuyerDto
            {
                InteractionId = item.InteractionId,
                PropertyId = item.PropertyId,
                BuyerId = item.BuyerId,
                BuyerName = string.IsNullOrWhiteSpace(item.BuyerName) ? "Interested Buyer" : item.BuyerName,
                BuyerPhone = item.BuyerPhone,
                BuyerEmail = item.BuyerEmail,
                RequestedAt = notif?.CreatedAt,
                Notes = notif?.Message,
                InteractionStatus = (short)BuyerPropertyInteractionStatus.DocumentsRequested,
                InteractionStatusName = "Document Requested"
            };

            if (!result.TryGetValue(item.PropertyId, out var list))
            {
                list = new List<PropertyDocumentRequestBuyerDto>();
                result[item.PropertyId] = list;
            }
            list.Add(dto);
        }

        return result;
    }

    private async Task<Dictionary<Guid, List<OfferResponse>>> GetFinalOffersAsync(
        Expression<Func<PropertyOffer, bool>> offerFilter,
        CancellationToken cancellationToken)
    {
        var offers = await _context.PropertyOffers
            .AsNoTracking()
            .Include(o => o.Property)
            .Include(o => o.Buyer)
            .Where(offerFilter)
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync(cancellationToken);

        if (offers.Count == 0)
            return new Dictionary<Guid, List<OfferResponse>>();

        var result = new Dictionary<Guid, List<OfferResponse>>();
        foreach (var o in offers)
        {
            var dto = new OfferResponse
            {
                OfferId = o.Id,
                PropertyId = o.PropertyId,
                PropertyTitle = o.Property?.Title ?? "Property Listing",
                PropertyReferenceNo = o.Property?.ReferenceNo ?? string.Empty,
                AskingPrice = o.Property?.AskingPrice ?? 0,
                BuyerId = o.BuyerId,
                BuyerName = o.Buyer != null ? $"{o.Buyer.FirstName} {o.Buyer.LastName}".Trim() : "Buyer",
                BuyerEmail = o.Buyer?.Email ?? string.Empty,
                BuyerPhone = o.Buyer?.PhoneNumber ?? string.Empty,
                SellerId = o.Property?.OwnerUserId ?? Guid.Empty,
                OfferAmount = o.OfferAmount,
                CounterAmount = o.CounterAmount,
                BuyerNotes = o.BuyerNotes,
                SellerNotes = o.SellerNotes,
                ExpiresAt = o.ExpiresAt,
                Status = o.Status,
                StatusName = o.Status switch
                {
                    1 => "Submitted",
                    2 => "Countered",
                    3 => "Accepted",
                    4 => "Rejected",
                    5 => "Withdrawn",
                    6 => "Expired",
                    _ => $"Status #{o.Status}"
                },
                CreatedAt = o.CreatedAt,
                UpdatedAt = o.UpdatedAt
            };

            if (!result.TryGetValue(o.PropertyId, out var list))
            {
                list = new List<OfferResponse>();
                result[o.PropertyId] = list;
            }
            list.Add(dto);
        }

        return result;
    }
}