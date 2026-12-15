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

        var trimmed = updatedPart.Trim();
        var sectionPrefix = trimmed.Split('(')[0].Trim();

        if (property.Status == 2)
        {
            // Published -> move back to Pending Approval (4) for Admin re-approval
            property.ChangeStatus(4, userId);

            var notification = UserNotification.Create(
                property.OwnerUserId,
                NotificationType,
                "Published Listing Updated — Re-approval Required",
                trimmed,
                property.Id.ToString(),
                "Property");

            await _notificationRepository.AddAsync(notification, cancellationToken);

            var adminIds = await _notificationRepository.GetAdminUserIdsAsync(cancellationToken);
            foreach (var adminId in adminIds)
            {
                if (adminId == property.OwnerUserId)
                    continue;

                var adminAlert = UserNotification.Create(
                    adminId,
                    "ADMIN_REAPPROVAL_REQUIRED",
                    "Re-approval Needed for Updated Listing",
                    $"Published property '{property.Title}' (Ref: {property.ReferenceNo}) was updated ({trimmed}) and requires admin re-approval.",
                    property.Id.ToString(),
                    "Property");
                await _notificationRepository.AddAsync(adminAlert, cancellationToken);
            }

            return;
        }

        // If already in Pending Approval (4) or Under Review (3) from an active published-property edit cycle,
        // accumulate updated parts so Admin sees every section modified in this cycle.
        if (property.Status == 4 || property.Status == 3)
        {
            var activeNotes = await _notificationRepository.GetLatestReapprovalNotesForReferencesAsync(
                [property.Id.ToString()],
                cancellationToken);

            if (activeNotes.TryGetValue(property.Id.ToString(), out var existingMessage))
            {
                if (property.Status == 3)
                {
                    property.ChangeStatus(4, userId);
                }

                var parts = SplitTopLevelParts(existingMessage);
                var existingIndex = parts.FindIndex(p =>
                    p.Split('(')[0].Trim().Equals(sectionPrefix, StringComparison.OrdinalIgnoreCase));

                if (existingIndex >= 0)
                {
                    parts[existingIndex] = MergeSectionPart(parts[existingIndex], trimmed, sectionPrefix);
                }
                else
                {
                    parts.Add(trimmed);
                }

                var combined = string.Join(", ", parts);
                if (!string.Equals(combined, existingMessage, StringComparison.Ordinal))
                {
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

    private static List<string> SplitTopLevelParts(string message)
    {
        var result = new List<string>();
        if (string.IsNullOrWhiteSpace(message))
            return result;

        var depth = 0;
        var start = 0;
        for (var i = 0; i < message.Length; i++)
        {
            var ch = message[i];
            if (ch == '(') depth++;
            else if (ch == ')' && depth > 0) depth--;
            else if (ch == ',' && depth == 0)
            {
                var segment = message[start..i].Trim();
                if (segment.Length > 0) result.Add(segment);
                start = i + 1;
            }
        }

        var tail = message[start..].Trim();
        if (tail.Length > 0) result.Add(tail);
        return result;
    }

    private static string MergeSectionPart(string existing, string incoming, string sectionPrefix)
    {
        static List<string> ExtractSubFields(string part)
        {
            var open = part.IndexOf('(');
            var close = part.LastIndexOf(')');
            if (open < 0 || close <= open) return [];
            return part[(open + 1)..close]
                .Split([',', '&'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToList();
        }

        var subFields = ExtractSubFields(existing);
        foreach (var item in ExtractSubFields(incoming))
        {
            if (!subFields.Contains(item, StringComparer.OrdinalIgnoreCase))
                subFields.Add(item);
        }

        return subFields.Count > 0
            ? $"{sectionPrefix} ({string.Join(", ", subFields)})"
            : sectionPrefix;
    }
}
