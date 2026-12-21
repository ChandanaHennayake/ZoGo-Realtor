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
    private readonly IUnitOfWork _unitOfWork;

    public PropertyLifecycleService(
        IPropertyRepository properties,
        IAgentRepository agents,
        IBuyerPropertyInteractionRepository interactions,
        IPropertyAuditLogRepository audit,
        IUserNotificationRepository notifications,
        IUnitOfWork unitOfWork)
    {
        _properties = properties;
        _agents = agents;
        _interactions = interactions;
        _audit = audit;
        _notifications = notifications;
        _unitOfWork = unitOfWork;
    }

    public async Task<PropertyLifecycleResult> MarkSoldByAgentAsync(
        Guid agentUserId, Guid propertyId, Guid? buyerId, CancellationToken cancellationToken = default)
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

        property.MarkSold(agentUserId);

        if (buyerId is Guid buyer && buyer != Guid.Empty)
        {
            var interaction = await _interactions.GetAsync(buyer, property.Id, cancellationToken);
            interaction?.UpdateCurrentStatus((short)BuyerPropertyInteractionStatus.Sold);
        }

        await _audit.AddAsync(PropertyAuditLog.Create(
            property.Id, PropertyAuditLog.MarkedSold, agentUserId, "AGT",
            buyerId is Guid b && b != Guid.Empty ? $"Sold to buyer {b}" : null), cancellationToken);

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
