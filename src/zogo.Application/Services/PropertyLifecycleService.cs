using zogo.Domain.Entities.Buyer;
using zogo.Application.Exceptions;
using zogo.Application.Interfaces.Repositories;
using zogo.Application.Interfaces.Services;
using zogo.Domain.Entities.Master;
using zogo.Domain.Entities.Notification;
using zogo.Domain.Enums;

namespace zogo.Application.Services;

/// <summary>Agent "Mark as Sold" and seller "Remove property" (soft delete), with audit log.</summary>
public sealed class PropertyLifecycleService : IPropertyLifecycleService
{
    private const short StatusPublished = 2;
    private const short StatusSold = 5;

    private readonly IPropertyRepository _properties;
    private readonly IAgentRepository _agents;
    private readonly IBuyerPropertyInteractionRepository _interactions;
    private readonly IPropertyAuditLogRepository _audit;
    private readonly IUserNotificationRepository _notifications;
    private readonly IPropertyOfferRepository _offers;
    private readonly IUnitOfWork _unitOfWork;

    public PropertyLifecycleService(
        IPropertyRepository properties,
        IAgentRepository agents,
        IBuyerPropertyInteractionRepository interactions,
        IPropertyAuditLogRepository audit,
        IUserNotificationRepository notifications,
        IPropertyOfferRepository offers,
        IUnitOfWork unitOfWork)
    {
        _offers = offers;
        _properties = properties;
        _agents = agents;
        _interactions = interactions;
        _audit = audit;
        _notifications = notifications;
        _unitOfWork = unitOfWork;
    }

    public async Task<PropertyLifecycleResult> MarkSoldByAgentAsync(
        Guid agentUserId, Guid propertyId, Guid? buyerId, decimal? salePrice = null, CancellationToken cancellationToken = default)
    {
        var property = await LoadLiveAsync(propertyId, cancellationToken); // 404 if missing or removed

        if (property.OwnerUserId == agentUserId)
            throw new UnauthorizedAccessException("The seller can't mark their own property as sold. The assigned agent does this.");

        // "Assigned" = an active agent covering the property's district.
        var agent = await _agents.GetByUserIdAsync(agentUserId, cancellationToken);
        if (agent is null || !agent.IsActive || agent.AgentDistricts.All(d => d.DistrictId != property.DistrictId))
            throw new UnauthorizedAccessException("Only the agent assigned to this property's district can mark it as sold.");

        if (property.Status == StatusSold)
            throw new InvalidOperationException("This property is already marked as sold.");
        if (property.Status != StatusPublished)
            throw new InvalidOperationException("Only a published property can be marked as sold.");

        // The sale always belongs to a buyer and an offer the seller accepted.
        if (buyerId is not Guid buyer || buyer == Guid.Empty)
            throw new InvalidOperationException("Choose the buyer who bought this property.");

        var interaction = await _interactions.GetAsync(buyer, property.Id, cancellationToken)
            ?? throw new InvalidOperationException("This buyer hasn't shown interest in the property yet.");

        var offer = await _offers.GetLatestForBuyerAsync(property.Id, buyer, cancellationToken);
        if (offer is { Status: 1 or 2 })
            throw new InvalidOperationException("The seller hasn't accepted this buyer's offer yet. You can mark it sold once they accept it.");

        if (offer is not { Status: 3 })
        {
            if (salePrice is not > 0)
                throw new InvalidOperationException("No offer was made for this buyer. Enter the sale price to record the offer.");
            offer = PropertyOffer.Create(property.Id, buyer, salePrice.Value, "Sale price recorded by the agent.", null);
            offer.Accept("Recorded by the agent when marking the property sold.");
            await _offers.AddAsync(offer, cancellationToken);
        }

        property.MarkSold(agentUserId);
        interaction.UpdateCurrentStatus((short)BuyerPropertyInteractionStatus.Sold);

        // Other buyers' open offers are closed.
        foreach (var other in await _offers.GetActiveOffersByPropertyIdAsync(property.Id, cancellationToken) ?? [])
        {
            if (other.Id == offer.Id) continue;
            other.Reject("The property was sold to another buyer.");
            await _offers.UpdateAsync(other, cancellationToken);
            var otherInteraction = await _interactions.GetAsync(other.BuyerId, property.Id, cancellationToken);
            otherInteraction?.UpdateCurrentStatus((short)BuyerPropertyInteractionStatus.OfferRejected);
        }

        await _notifications.AddAsync(UserNotification.Create(
            buyer,
            "PROPERTY_SOLD",
            "Congratulations on your new property 🎉",
            $"'{property.Title}' is now yours at LKR {offer.OfferAmount:N0}. Your agent will guide you through the final paperwork.",
            property.Id.ToString(),
            "Property"), cancellationToken);

        await _audit.AddAsync(PropertyAuditLog.Create(
            property.Id, PropertyAuditLog.MarkedSold, agentUserId, "AGT",
            $"Sold to buyer {buyer} for {offer.OfferAmount:N0}"), cancellationToken);

        await _notifications.AddAsync(UserNotification.Create(
            property.OwnerUserId,
            "PROPERTY_SOLD",
            "Your property is marked as sold 🎉",
            $"'{property.Title}' (Ref: {property.ReferenceNo}) was marked as sold by your agent. It no longer appears in public listings.",
            property.Id.ToString(),
            "Property"), cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result(property);
    }

    public async Task<PropertyLifecycleResult> RemoveBySellerAsync(
        Guid sellerUserId, Guid propertyId, CancellationToken cancellationToken = default)
    {
        var property = await LoadLiveAsync(propertyId, cancellationToken); // 404 if missing or already removed

        if (property.OwnerUserId != sellerUserId)
            throw new UnauthorizedAccessException("Only the seller who owns this property can remove it.");

        var wasSold = property.Status == StatusSold;
        property.SoftDelete(sellerUserId); // related records are kept; queries hide them

        await _audit.AddAsync(PropertyAuditLog.Create(
            property.Id, PropertyAuditLog.Removed, sellerUserId, "SEL",
            wasSold ? "Removed after being sold" : $"Removed while status {property.Status}"), cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result(property);
    }

    private async Task<Property> LoadLiveAsync(Guid propertyId, CancellationToken cancellationToken)
    {
        var property = await _properties.GetByIdAsync(propertyId, cancellationToken);
        if (property is null || property.DeletedAt.HasValue)
            throw new NotFoundException("Property", propertyId);
        return property;
    }

    private static PropertyLifecycleResult Result(Property p) =>
        new(p.Id, p.Status, p.Status == StatusSold ? "Sold" : p.DeletedAt.HasValue ? "Removed" : "Published", p.SoldAt, p.DeletedAt);
}
