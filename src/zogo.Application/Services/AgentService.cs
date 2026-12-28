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
    private readonly IAgentLoyaltyService _loyalty;

    public AgentService(
        IAgentRepository agentRepository,
        IUnitOfWork unitOfWork,
        IAgentLoyaltyService loyalty)
    {
        _loyalty = loyalty;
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
        var property = await GetAuthorizedDistrictPropertyAsync(userId, propertyId, cancellationToken);

        var interaction = await _agentRepository.GetInteractionAsync(property.Id, buyerId, cancellationToken);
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
            await _loyalty.AwardAsync(visit.AssignedAgentId ?? userId, zogo.Domain.Entities.Agent.AgentPointEntry.VisitCompleted, visit.Id.ToString(), cancellationToken: cancellationToken);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return MapInteractionResponse(interaction, "VISITED");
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

        var property = await GetAuthorizedDistrictPropertyAsync(userId, propertyId, cancellationToken);

        var interaction = await _agentRepository.GetInteractionAsync(property.Id, request.BuyerId, cancellationToken);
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

        return MapInteractionResponse(interaction, "VISIT_REQUESTED");
    }

    public async Task<BuyerPropertyInteractionResponse> MarkDocumentsRequestedAsync(
        Guid userId,
        Guid propertyId,
        MarkDocumentsRequestedRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.BuyerId == Guid.Empty)
            throw new ArgumentException("Buyer ID is required.", nameof(request.BuyerId));

        var property = await GetAuthorizedDistrictPropertyAsync(userId, propertyId, cancellationToken);

        var interaction = await _agentRepository.GetInteractionAsync(property.Id, request.BuyerId, cancellationToken);
        if (interaction is null)
            throw new KeyNotFoundException("No buyer interaction found for this property.");

        if (interaction.CurrentStatus != (short)BuyerPropertyInteractionStatus.Visited)
        {
            throw new InvalidOperationException(
                $"Cannot request documents. Current interaction status must be 3 (VISITED), but is {interaction.CurrentStatus}.");
        }

        interaction.UpdateCurrentStatus((short)BuyerPropertyInteractionStatus.DocumentsRequested);
        await _loyalty.AwardAsync(userId, zogo.Domain.Entities.Agent.AgentPointEntry.DocumentsRequested, $"{property.Id}:{request.BuyerId}", cancellationToken: cancellationToken);

        var notesTrimmed = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim();
        var noteSuffix = notesTrimmed != null ? $" Note: {notesTrimmed}" : string.Empty;

        var buyerNotif = zogo.Domain.Entities.Notification.UserNotification.Create(
            request.BuyerId,
            "DOCUMENTS_REQUESTED",
            "Documents Requested",
            notesTrimmed ?? $"Your Realtor Advisor has moved \"{property.Title}\" to the document verification stage.",
            property.Id.ToString(),
            "Property");
        await _agentRepository.AddNotificationAsync(buyerNotif, cancellationToken);

        var sellerNotif = zogo.Domain.Entities.Notification.UserNotification.Create(
            property.OwnerUserId,
            "DOCUMENTS_REQUESTED",
            "Document Requested by Advisor",
            $"Your Realtor Advisor requested closing documents for \"{property.Title}\" after the buyer-seller visit.{noteSuffix}",
            property.Id.ToString(),
            "Property");
        await _agentRepository.AddNotificationAsync(sellerNotif, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return MapInteractionResponse(interaction, "DOCUMENTS_REQUESTED");
    }

    public async Task<BuyerPropertyInteractionResponse> MarkFinalOfferAsync(
        Guid userId,
        Guid propertyId,
        MarkFinalOfferRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.BuyerId == Guid.Empty)
            throw new ArgumentException("Buyer ID is required.", nameof(request.BuyerId));

        if (request.OfferAmount <= 0)
            throw new ArgumentException("Final offer amount must be greater than zero.", nameof(request.OfferAmount));

        var property = await GetAuthorizedDistrictPropertyAsync(userId, propertyId, cancellationToken);

        var interaction = await _agentRepository.GetInteractionAsync(property.Id, request.BuyerId, cancellationToken);
        if (interaction is null)
            throw new KeyNotFoundException("No buyer interaction found for this property.");

        if (interaction.CurrentStatus != (short)BuyerPropertyInteractionStatus.DocumentsRequested &&
            interaction.CurrentStatus != (short)BuyerPropertyInteractionStatus.DocumentsVerified &&
            interaction.CurrentStatus != (short)BuyerPropertyInteractionStatus.DocumentsCompleted &&
            interaction.CurrentStatus != (short)BuyerPropertyInteractionStatus.Negotiating &&
            interaction.CurrentStatus != (short)BuyerPropertyInteractionStatus.OfferRejected)
        {
            throw new InvalidOperationException(
                "Request the documents from the buyer before sending an offer.");
        }

        var existingOffer = await _agentRepository.GetActiveOfferAsync(property.Id, request.BuyerId, cancellationToken);
        if (existingOffer is not null)
        {
            throw new InvalidOperationException("An active final offer already exists for this buyer and property.");
        }

        var notesTrimmed = string.IsNullOrWhiteSpace(request.Notes)
            ? "Final offer recorded by Realtor Advisor after document completion."
            : request.Notes.Trim();

        var offer = PropertyOffer.Create(
            property.Id,
            request.BuyerId,
            request.OfferAmount,
            notesTrimmed,
            null);

        await _agentRepository.AddOfferAsync(offer, cancellationToken);
        interaction.UpdateCurrentStatus((short)BuyerPropertyInteractionStatus.OfferSubmitted);
        await _loyalty.AwardAsync(userId, zogo.Domain.Entities.Agent.AgentPointEntry.OfferSubmitted, offer.Id.ToString(), cancellationToken: cancellationToken);

        var sellerNotif = zogo.Domain.Entities.Notification.UserNotification.Create(
            property.OwnerUserId,
            "FINAL_OFFER_SUBMITTED",
            "Final Offer Ready for Selection",
            $"Documents are completed for \"{property.Title}\" and a final offer of LKR {request.OfferAmount:N0} is ready for your selection in the Offers tab.",
            offer.Id.ToString(),
            "Offer");
        await _agentRepository.AddNotificationAsync(sellerNotif, cancellationToken);

        var buyerNotif = zogo.Domain.Entities.Notification.UserNotification.Create(
            request.BuyerId,
            "FINAL_OFFER_SUBMITTED",
            "Final Offer Recorded",
            $"Your Advisor recorded a final offer of LKR {request.OfferAmount:N0} for \"{property.Title}\" and sent it to the seller.",
            offer.Id.ToString(),
            "Offer");
        await _agentRepository.AddNotificationAsync(buyerNotif, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return MapInteractionResponse(interaction, "OFFER_SUBMITTED");
    }

    public async Task<IReadOnlyList<AgentDealResponse>> GetDealsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var agent = await GetActiveAgentOrThrowAsync(userId, cancellationToken);
        var districtIds = agent.AgentDistricts.Select(d => d.DistrictId).ToList();
        return await _agentRepository.GetDealsAsync(districtIds, null, cancellationToken);
    }

    public Task<IReadOnlyList<AgentDealResponse>> GetBuyerDealsAsync(Guid buyerId, CancellationToken cancellationToken = default) =>
        _agentRepository.GetDealsAsync(null, buyerId, cancellationToken);

    public Task<BuyerPropertyInteractionResponse> MarkDocumentsVerifiedAsync(
        Guid userId, Guid propertyId, MarkDocumentsStepRequest request, CancellationToken cancellationToken = default) =>
        MoveDocumentsStepAsync(userId, propertyId, request,
            BuyerPropertyInteractionStatus.DocumentsRequested,
            BuyerPropertyInteractionStatus.DocumentsVerified,
            "Request the documents before marking them verified.",
            "DOCUMENTS_VERIFIED", "Documents verified",
            "Your agent checked and verified the documents for \"{0}\".",
            cancellationToken);

    public Task<BuyerPropertyInteractionResponse> MarkDocumentsCompletedAsync(
        Guid userId, Guid propertyId, MarkDocumentsStepRequest request, CancellationToken cancellationToken = default) =>
        MoveDocumentsStepAsync(userId, propertyId, request,
            BuyerPropertyInteractionStatus.DocumentsVerified,
            BuyerPropertyInteractionStatus.DocumentsCompleted,
            "Verify the documents before marking them complete.",
            "DOCUMENTS_COMPLETED", "Documents complete",
            "All documents for \"{0}\" are complete. The next step is the offer.",
            cancellationToken);

    private async Task<BuyerPropertyInteractionResponse> MoveDocumentsStepAsync(
        Guid userId,
        Guid propertyId,
        MarkDocumentsStepRequest request,
        BuyerPropertyInteractionStatus from,
        BuyerPropertyInteractionStatus to,
        string wrongStepMessage,
        string notificationType,
        string notificationTitle,
        string notificationBody,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.BuyerId == Guid.Empty)
            throw new ArgumentException("Buyer ID is required.", nameof(request.BuyerId));

        var property = await GetAuthorizedDistrictPropertyAsync(userId, propertyId, cancellationToken);
        var interaction = await _agentRepository.GetInteractionAsync(property.Id, request.BuyerId, cancellationToken)
            ?? throw new KeyNotFoundException("No buyer interaction found for this property.");

        if (interaction.CurrentStatus == (short)to)
            return MapInteractionResponse(interaction, notificationType); // already done: nothing to change
        if (interaction.CurrentStatus != (short)from)
            throw new InvalidOperationException(wrongStepMessage);

        interaction.UpdateCurrentStatus((short)to);

        var note = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim();
        var body = string.Format(notificationBody, property.Title) + (note is null ? string.Empty : $" Note: {note}");
        await _agentRepository.AddNotificationAsync(zogo.Domain.Entities.Notification.UserNotification.Create(
            request.BuyerId, notificationType, notificationTitle, body, property.Id.ToString(), "Property"), cancellationToken);
        await _agentRepository.AddNotificationAsync(zogo.Domain.Entities.Notification.UserNotification.Create(
            property.OwnerUserId, notificationType, notificationTitle, body, property.Id.ToString(), "Property"), cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapInteractionResponse(interaction, notificationType);
    }

    private async Task<zogo.Domain.Entities.Master.Property> GetAuthorizedDistrictPropertyAsync(
        Guid userId,
        Guid propertyId,
        CancellationToken cancellationToken)
    {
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

        return property;
    }

    private static BuyerPropertyInteractionResponse MapInteractionResponse(
        BuyerPropertyInteraction interaction,
        string statusName) => new()
    {
        Id = interaction.Id,
        PropertyId = interaction.PropertyId,
        BuyerId = interaction.BuyerId,
        CurrentStatus = interaction.CurrentStatus,
        CurrentStatusName = statusName
    };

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
