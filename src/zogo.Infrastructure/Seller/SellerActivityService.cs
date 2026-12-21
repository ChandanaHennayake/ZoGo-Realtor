using Microsoft.EntityFrameworkCore;
using zogo.Application.DTOs.Seller;
using zogo.Application.Interfaces.Services;
using zogo.Domain.Enums;
using zogo.Infrastructure.Persistence;

namespace zogo.Infrastructure.Seller;

/// <summary>Read-only summary of buyer interest, visits and offers on a seller's listings.</summary>
public sealed class SellerActivityService : ISellerActivityService
{
    private const short VisitRequested = 1, VisitConfirmed = 2, VisitCompleted = 3;
    private const short OfferSubmitted = 1, OfferCountered = 2;

    private readonly ApplicationDbContext _db;

    public SellerActivityService(ApplicationDbContext db) => _db = db;

    public async Task<SellerActivityResponse> GetAsync(Guid sellerUserId, CancellationToken ct = default)
    {
        var properties = await _db.Properties.AsNoTracking()
            .Where(p => p.OwnerUserId == sellerUserId && p.DeletedAt == null)
            .OrderByDescending(p => p.CreatedAt)
            .Select(p => new { p.Id, p.Title, p.ReferenceNo, p.Status, p.AskingPrice })
            .ToListAsync(ct);

        var result = new SellerActivityResponse { Properties = properties.Count };
        if (properties.Count == 0) return result;

        var ids = properties.Select(p => p.Id).ToList();

        var interests = await _db.PropertyInterests.AsNoTracking()
            .Where(i => ids.Contains(i.PropertyId) && i.Status == (short)PropertyInterestStatus.Interested)
            .Select(i => new { i.PropertyId, i.BuyerId, At = i.UpdatedAt ?? i.CreatedAt })
            .ToListAsync(ct);

        var interactions = await _db.BuyerPropertyInteractions.AsNoTracking()
            .Where(b => ids.Contains(b.PropertyId))
            .Select(b => new { b.PropertyId, b.BuyerId, b.CurrentStatus })
            .ToListAsync(ct);

        var visits = await _db.PropertyVisits.AsNoTracking()
            .Where(v => ids.Contains(v.PropertyId) && v.DeletedAt == null)
            .Select(v => new { v.PropertyId, v.BuyerId, v.Status, v.ScheduledAt, v.TimeSlot, v.CreatedAt })
            .ToListAsync(ct);

        var offers = await _db.PropertyOffers.AsNoTracking()
            .Where(o => ids.Contains(o.PropertyId) && o.DeletedAt == null)
            .Select(o => new { o.PropertyId, o.BuyerId, o.OfferAmount, o.Status, At = o.UpdatedAt ?? o.CreatedAt })
            .ToListAsync(ct);

        var covers = await _db.PropertyMedia.AsNoTracking()
            .Where(m => ids.Contains(m.PropertyId))
            .OrderByDescending(m => m.IsCover).ThenBy(m => m.DisplayOrder)
            .Select(m => new { m.PropertyId, m.Id })
            .ToListAsync(ct);

        var buyerIds = interests.Select(x => x.BuyerId)
            .Concat(interactions.Select(x => x.BuyerId))
            .Concat(visits.Select(x => x.BuyerId))
            .Concat(offers.Select(x => x.BuyerId))
            .Distinct().ToList();
        var names = await _db.Users.AsNoTracking()
            .Where(u => buyerIds.Contains(u.Id))
            .Select(u => new { u.Id, u.FirstName, u.LastName })
            .ToDictionaryAsync(u => u.Id, u => ShortName(u.FirstName, u.LastName), ct);
        string Name(Guid id) => names.TryGetValue(id, out var n) ? n : "A buyer";

        var now = DateTime.UtcNow;

        foreach (var p in properties)
        {
            var pInterests = interests.Where(x => x.PropertyId == p.Id).ToList();
            var pInteractions = interactions.Where(x => x.PropertyId == p.Id).ToList();
            var pVisits = visits.Where(x => x.PropertyId == p.Id).ToList();
            var pOffers = offers.Where(x => x.PropertyId == p.Id).ToList();
            var cover = covers.FirstOrDefault(c => c.PropertyId == p.Id);

            var item = new SellerPropertyActivity
            {
                PropertyId = p.Id,
                Title = p.Title,
                ReferenceNo = p.ReferenceNo,
                Status = p.Status,
                StatusName = PropertyStatusName(p.Status),
                AskingPrice = p.AskingPrice,
                ImageUrl = cover is null ? null : $"/api/v1/properties/{p.Id}/media/{cover.Id}/download",
                InterestedBuyers = pInterests.Select(x => x.BuyerId)
                    .Union(pInteractions.Where(x => IsActiveInteraction(x.CurrentStatus)).Select(x => x.BuyerId))
                    .Count(),
                VisitRequests = pVisits.Count(v => v.Status == VisitRequested),
                UpcomingVisits = pVisits.Count(v => (v.Status == VisitRequested || v.Status == VisitConfirmed) && v.ScheduledAt >= now.Date),
                CompletedVisits = pVisits.Count(v => v.Status == VisitCompleted),
                Offers = pOffers.Count,
                OpenOffers = pOffers.Count(o => o.Status == OfferSubmitted || o.Status == OfferCountered),
                BestOfferAmount = pOffers.Where(o => o.Status != 4 && o.Status != 5 && o.Status != 6)
                    .Select(o => (decimal?)o.OfferAmount).Max(),
                LastActivityAt = pInterests.Select(x => (DateTime?)x.At)
                    .Concat(pVisits.Select(x => (DateTime?)x.CreatedAt))
                    .Concat(pOffers.Select(x => (DateTime?)x.At))
                    .Max()
            };

            // One row per buyer, at the furthest stage they've reached.
            var buyers = pInterests.Select(x => x.BuyerId)
                .Concat(pInteractions.Select(x => x.BuyerId))
                .Concat(pVisits.Select(x => x.BuyerId))
                .Concat(pOffers.Select(x => x.BuyerId))
                .Distinct();
            foreach (var b in buyers)
            {
                var interaction = pInteractions.FirstOrDefault(x => x.BuyerId == b);
                var nextVisit = pVisits
                    .Where(v => v.BuyerId == b && (v.Status == VisitRequested || v.Status == VisitConfirmed))
                    .OrderBy(v => v.ScheduledAt).FirstOrDefault();
                var lastOffer = pOffers.Where(o => o.BuyerId == b).OrderByDescending(o => o.At).FirstOrDefault();
                var since = new[]
                {
                    pInterests.Where(x => x.BuyerId == b).Select(x => (DateTime?)x.At).Max(),
                    pVisits.Where(x => x.BuyerId == b).Select(x => (DateTime?)x.CreatedAt).Max(),
                    lastOffer?.At
                }.Max();

                item.Buyers.Add(new SellerBuyerProgress
                {
                    BuyerName = Name(b),
                    Stage = interaction is not null
                        ? InteractionStageName(interaction.CurrentStatus)
                        : lastOffer is not null ? "Offer made"
                        : nextVisit is not null ? "Visit requested"
                        : "Interested",
                    Since = since,
                    NextVisitAt = nextVisit?.ScheduledAt,
                    NextVisitSlot = nextVisit?.TimeSlot,
                    OfferAmount = lastOffer?.OfferAmount,
                    OfferStatus = lastOffer is null ? null : OfferStatusName(lastOffer.Status)
                });
            }
            item.Buyers = item.Buyers.OrderByDescending(x => x.Since).ToList();
            result.Listings.Add(item);
        }

        var titles = properties.ToDictionary(p => p.Id, p => p.Title);
        result.Recent = interests.Select(i => new SellerActivityEvent
            {
                Kind = "INTEREST", PropertyId = i.PropertyId, PropertyTitle = titles[i.PropertyId],
                BuyerName = Name(i.BuyerId), StatusName = "Interested", At = i.At
            })
            .Concat(visits.Select(v => new SellerActivityEvent
            {
                Kind = "VISIT", PropertyId = v.PropertyId, PropertyTitle = titles[v.PropertyId],
                BuyerName = Name(v.BuyerId), StatusName = VisitStatusName(v.Status),
                ScheduledAt = v.ScheduledAt, TimeSlot = v.TimeSlot, At = v.CreatedAt
            }))
            .Concat(offers.Select(o => new SellerActivityEvent
            {
                Kind = "OFFER", PropertyId = o.PropertyId, PropertyTitle = titles[o.PropertyId],
                BuyerName = Name(o.BuyerId), StatusName = OfferStatusName(o.Status), Amount = o.OfferAmount, At = o.At
            }))
            .OrderByDescending(e => e.At)
            .Take(30)
            .ToList();

        result.InterestedBuyers = result.Listings.Sum(l => l.InterestedBuyers);
        result.UpcomingVisits = result.Listings.Sum(l => l.UpcomingVisits);
        result.CompletedVisits = result.Listings.Sum(l => l.CompletedVisits);
        result.OpenOffers = result.Listings.Sum(l => l.OpenOffers);
        result.Listings = result.Listings
            .OrderByDescending(l => l.LastActivityAt ?? DateTime.MinValue)
            .ToList();
        return result;
    }

    private static string ShortName(string? first, string? last)
    {
        var f = (first ?? string.Empty).Trim();
        var l = (last ?? string.Empty).Trim();
        if (f.Length == 0) return "A buyer";
        return l.Length == 0 ? f : $"{f} {char.ToUpperInvariant(l[0])}.";
    }

    private static bool IsActiveInteraction(short s) =>
        s is not ((short)BuyerPropertyInteractionStatus.NotInterested
               or (short)BuyerPropertyInteractionStatus.Cancelled
               or (short)BuyerPropertyInteractionStatus.Rejected);

    private static string InteractionStageName(short s) => s switch
    {
        (short)BuyerPropertyInteractionStatus.Interested => "Interested",
        (short)BuyerPropertyInteractionStatus.VisitRequested => "Visit requested",
        (short)BuyerPropertyInteractionStatus.Visited => "Visited",
        (short)BuyerPropertyInteractionStatus.DocumentsRequested => "Documents requested",
        (short)BuyerPropertyInteractionStatus.Negotiating => "Negotiating",
        (short)BuyerPropertyInteractionStatus.OfferSubmitted => "Offer made",
        (short)BuyerPropertyInteractionStatus.OfferAccepted => "Offer accepted",
        (short)BuyerPropertyInteractionStatus.OfferRejected => "Offer rejected",
        (short)BuyerPropertyInteractionStatus.NotInterested => "No longer interested",
        (short)BuyerPropertyInteractionStatus.Sold => "Bought",
        (short)BuyerPropertyInteractionStatus.Cancelled => "Cancelled",
        (short)BuyerPropertyInteractionStatus.Rejected => "Closed",
        _ => "Interested"
    };

    private static string VisitStatusName(short s) => s switch
    {
        1 => "Visit requested", 2 => "Visit confirmed", 3 => "Visited", 4 => "Visit cancelled", 5 => "Visit declined",
        _ => "Visit"
    };

    private static string OfferStatusName(short s) => s switch
    {
        1 => "Submitted", 2 => "Countered", 3 => "Accepted", 4 => "Rejected", 5 => "Withdrawn", 6 => "Expired",
        _ => "Offer"
    };

    private static string PropertyStatusName(short s) => s switch
    {
        1 => "Draft", 2 => "Published", 3 => "Under review", 4 => "Pending approval", 5 => "Sold",
        9 => "Changes requested", 10 => "Rejected",
        _ => "In progress"
    };
}
