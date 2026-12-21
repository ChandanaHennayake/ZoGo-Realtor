namespace zogo.Domain.Entities.Master;

/// <summary>Who did what to a property (Mark as Sold, Remove). Never updated or deleted.</summary>
public class PropertyAuditLog
{
    public const string MarkedSold = "MARKED_SOLD";
    public const string Removed = "REMOVED";

    private PropertyAuditLog()
    {
    }

    public Guid Id { get; private set; }
    public Guid PropertyId { get; private set; }
    public string Action { get; private set; } = null!;
    public Guid UserId { get; private set; }
    public string? UserRole { get; private set; }
    public string? Details { get; private set; }
    public DateTime CreatedAt { get; private set; }

    public static PropertyAuditLog Create(Guid propertyId, string action, Guid userId, string? userRole, string? details) => new()
    {
        Id = Guid.NewGuid(),
        PropertyId = propertyId,
        Action = action,
        UserId = userId,
        UserRole = userRole,
        Details = details is { Length: > 500 } ? details[..500] : details,
        CreatedAt = DateTime.UtcNow
    };
}
