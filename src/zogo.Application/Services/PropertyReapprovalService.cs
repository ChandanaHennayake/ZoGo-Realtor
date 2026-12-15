using zogo.Application.Interfaces.Repositories;
using zogo.Application.Interfaces.Services;
using zogo.Domain.Entities.Master;
using zogo.Domain.Entities.Notification;

namespace zogo.Application.Services;

public sealed class PropertyReapprovalService : IPropertyReapprovalService
{
    public const string NotificationType = "PUBLISHED_PROPERTY_UPDATED";

    private readonly IUserNotificationRepository _notificationRepository;

    public PropertyReapprovalService(IUserNotificationRepository notificationRepository)
    {
        _notificationRepository = notificationRepository;
    }

    public async Task HandlePublishedPropertyEditAsync(
        Property property,
        Guid userId,
        string updatedPart,
        CancellationToken cancellationToken = default)
    {
        if (property is null || string.IsNullOrWhiteSpace(updatedPart))
            return;

        if (property.Status == 2)
        {
            // Published -> move back to Pending Approval (4) for Admin re-approval
            property.ChangeStatus(4, userId);

            var notification = UserNotification.Create(
                property.OwnerUserId,
                NotificationType,
                "Published Listing Updated — Re-approval Required",
                updatedPart.Trim(),
                property.Id.ToString(),
                "Property");

            await _notificationRepository.AddAsync(notification, cancellationToken);
            return;
        }

        // If already in Pending Approval (4) or Under Review (3) from a recent published edit,
        // accumulate updated parts so Admin sees every section modified in this cycle.
        if (property.Status == 4 || property.Status == 3)
        {
            var latest = await _notificationRepository.GetLatestByReferenceAsync(
                property.Id.ToString(),
                NotificationType,
                cancellationToken);

            if (latest is not null &&
                (!property.PublishedAt.HasValue || latest.CreatedAt >= property.PublishedAt.Value))
            {
                var parts = latest.Message
                    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .ToList();

                var trimmed = updatedPart.Trim();
                if (!parts.Contains(trimmed, StringComparer.OrdinalIgnoreCase))
                {
                    parts.Add(trimmed);
                    var combined = string.Join(", ", parts);
                    var notification = UserNotification.Create(
                        property.OwnerUserId,
                        NotificationType,
                        "Published Listing Updated — Re-approval Required",
                        combined,
                        property.Id.ToString(),
                        "Property");

                    await _notificationRepository.AddAsync(notification, cancellationToken);
                }
            }
        }
    }
}
