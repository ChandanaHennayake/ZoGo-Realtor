using zogo.Application.Common;
using zogo.Application.DTOs.Agent;
using zogo.Application.DTOs.Buyer;
using zogo.Application.Exceptions;
using zogo.Application.Interfaces.Repositories;
using zogo.Application.Interfaces.Services;
using zogo.Domain.Entities.Agent;
using zogo.Domain.Entities.Buyer;
using zogo.Domain.Enums;

namespace zogo.Application.Services;

public sealed class AgentService : IAgentService
{
    private readonly IAgentRepository _agentRepository;
    private readonly IUnitOfWork _unitOfWork;

    public AgentService(
        IAgentRepository agentRepository,
        IUnitOfWork unitOfWork)
    {
        _agentRepository = agentRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<AgentDashboardResponse> GetDashboardAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var agent = await GetActiveAgentOrThrowAsync(userId, cancellationToken);
        var districtIds = agent.AgentDistricts.Select(d => d.DistrictId).ToList();

        return await _agentRepository.GetDashboardAsync(districtIds, cancellationToken);
    }

    public async Task<IReadOnlyList<AgentInterestedPropertyResponse>> GetInterestedPropertiesAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var agent = await GetActiveAgentOrThrowAsync(userId, cancellationToken);
        var districtIds = agent.AgentDistricts.Select(d => d.DistrictId).ToList();

        return await _agentRepository.GetInterestedPropertiesAsync(districtIds, cancellationToken);
    }

    public async Task<IReadOnlyList<AgentPendingVisitResponse>> GetPendingVisitsAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var agent = await GetActiveAgentOrThrowAsync(userId, cancellationToken);
        var districtIds = agent.AgentDistricts.Select(d => d.DistrictId).ToList();

        return await _agentRepository.GetPendingVisitsAsync(districtIds, cancellationToken);
    }

    public async Task<BuyerPropertyInteractionResponse> MarkVisitedAsync(
        Guid userId,
        Guid propertyId,
        Guid? buyerId = null,
        CancellationToken cancellationToken = default)
    {
        var agent = await GetActiveAgentOrThrowAsync(userId, cancellationToken);
        var districtIds = agent.AgentDistricts.Select(d => d.DistrictId).ToList();

        var property = await _agentRepository.GetPropertyByIdAsync(propertyId, cancellationToken);
        if (property is null)
            throw new NotFoundException("Property", propertyId);

        // STEP 10 & 14: Verify property belongs to one of Agent's assigned districts
        if (!districtIds.Contains(property.DistrictId))
        {
            throw new UnauthorizedAccessException(
                "You are not authorized to manage properties outside your assigned operating districts.");
        }

        var interaction = await _agentRepository.GetInteractionAsync(propertyId, buyerId, cancellationToken);
        if (interaction is null)
            throw new KeyNotFoundException("No buyer interaction found for this property.");

        // STEP 10: Verify current status is 2 (VISIT_REQUESTED). Reject 1->3, 4->3, etc.
        if (interaction.CurrentStatus != (short)BuyerPropertyInteractionStatus.VisitRequested)
        {
            throw new InvalidOperationException(
                $"Cannot mark visited. Current interaction status must be 2 (VISIT_REQUESTED), but is {interaction.CurrentStatus}.");
        }

        interaction.UpdateCurrentStatus((short)BuyerPropertyInteractionStatus.Visited);

        // Complete the underlying PropertyVisit so agent calendar and buyer activities show Completed
        var visit = await _agentRepository.GetLatestVisitAsync(propertyId, buyerId, cancellationToken);
        if (visit != null && visit.Status != 3 && visit.Status != 4 && visit.Status != 5)
        {
            visit.Complete("Completed on site by agent");
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new BuyerPropertyInteractionResponse
        {
            Id = interaction.Id,
            PropertyId = interaction.PropertyId,
            BuyerId = interaction.BuyerId,
            CurrentStatus = interaction.CurrentStatus,
            CurrentStatusName = "VISITED"
        };
    }

    public async Task<BuyerPropertyInteractionResponse> MarkVisitRequestedAsync(
        Guid userId,
        Guid propertyId,
        MarkVisitRequestedRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.BuyerId == Guid.Empty)
            throw new ArgumentException("Buyer ID is required.", nameof(request.BuyerId));

        var agent = await GetActiveAgentOrThrowAsync(userId, cancellationToken);
        var districtIds = agent.AgentDistricts.Select(d => d.DistrictId).ToList();

        var property = await _agentRepository.GetPropertyByIdAsync(propertyId, cancellationToken);
        if (property is null)
            throw new NotFoundException("Property", propertyId);

        if (!districtIds.Contains(property.DistrictId))
        {
            throw new UnauthorizedAccessException(
                "You are not authorized to manage properties outside your assigned operating districts.");
        }

        var interaction = await _agentRepository.GetInteractionAsync(propertyId, request.BuyerId, cancellationToken);
        if (interaction is null)
        {
            interaction = BuyerPropertyInteraction.Create(
                propertyId,
                request.BuyerId,
                (short)BuyerPropertyInteractionStatus.VisitRequested);
            await _agentRepository.AddInteractionAsync(interaction, cancellationToken);
        }
        else
        {
            interaction.UpdateCurrentStatus((short)BuyerPropertyInteractionStatus.VisitRequested);
        }

        // Also schedule an official PropertyVisit record for the buyer
        var scheduledAtUtc = request.ScheduledAt.HasValue
            ? (request.ScheduledAt.Value.Kind == DateTimeKind.Unspecified
                ? DateTime.SpecifyKind(request.ScheduledAt.Value, DateTimeKind.Utc)
                : request.ScheduledAt.Value.ToUniversalTime())
            : DateTime.UtcNow.AddDays(1);

        if (scheduledAtUtc.Date < DateTime.UtcNow.Date)
        {
            scheduledAtUtc = DateTime.UtcNow.AddDays(1);
        }

        var visit = PropertyVisit.Create(
            propertyId,
            request.BuyerId,
            scheduledAtUtc,
            request.TimeSlot ?? "Morning (09:00 AM - 12:00 PM)",
            request.Notes ?? "Visit requested via Advisor",
            userId);

        await _agentRepository.AddVisitAsync(visit, cancellationToken);

        // Send formal In-App Notification to Buyer with the specific Date, Time Slot and Property Title
        var dateFormatted = scheduledAtUtc.ToString("dd MMM yyyy");
        var timeSlotText = request.TimeSlot ?? "Morning (09:00 AM - 12:00 PM)";
        var notification = zogo.Domain.Entities.Notification.UserNotification.Create(
            request.BuyerId,
            "VISIT_REQUESTED",
            "Property Visit Scheduled",
            $"Your Realtor Advisor has scheduled a property visit for \"{property.Title}\" on {dateFormatted} during {timeSlotText}.",
            visit.Id.ToString(),
            "VISIT");
        await _agentRepository.AddNotificationAsync(notification, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new BuyerPropertyInteractionResponse
        {
            Id = interaction.Id,
            PropertyId = interaction.PropertyId,
            BuyerId = interaction.BuyerId,
            CurrentStatus = interaction.CurrentStatus,
            CurrentStatusName = "VISIT_REQUESTED"
        };
    }

    public async Task<IReadOnlyList<AgentPendingDocumentResponse>> GetPendingDocumentsAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var agent = await GetActiveAgentOrThrowAsync(userId, cancellationToken);
        var districtIds = agent.AgentDistricts.Select(d => d.DistrictId).ToList();

        return await _agentRepository.GetPendingDocumentsAsync(districtIds, cancellationToken);
    }

    public async Task<PagedResult<AgentTerritoryPropertyResponse>> GetTerritoryPropertiesAsync(
        Guid userId,
        AgentTerritoryPropertiesQuery query,
        CancellationToken cancellationToken = default)
    {
        var agent = await GetActiveAgentOrThrowAsync(userId, cancellationToken);
        var districtIds = agent.AgentDistricts.Select(d => d.DistrictId).ToList();

        var (items, totalCount) = await _agentRepository.GetTerritoryPropertiesAsync(
            districtIds,
            query,
            cancellationToken);

        return new PagedResult<AgentTerritoryPropertyResponse>
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = query.PageNumber,
            PageSize = query.PageSize
        };
    }

    private async Task<AgentProfile> GetActiveAgentOrThrowAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        var agent = await _agentRepository.GetByUserIdAsync(userId, cancellationToken);
        if (agent is null)
            throw new UnauthorizedAccessException("Agent profile not found for this account.");

        if (!agent.IsActive)
            throw new UnauthorizedAccessException("Agent profile is inactive. Contact administrator.");

        return agent;
    }
}
