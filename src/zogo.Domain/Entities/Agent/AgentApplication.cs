namespace zogo.Domain.Entities.Agent;

/// <summary>
/// A request from a member of the public to join ZoGo as an agent.
/// Reviewed by an admin; approval creates the agent account and profile.
/// </summary>
public class AgentApplication
{
    public const string StatusPending = "PENDING";
    public const string StatusApproved = "APPROVED";
    public const string StatusRejected = "REJECTED";

    private AgentApplication()
    {
    }

    public Guid Id { get; private set; }
    public string FirstName { get; private set; } = null!;
    public string LastName { get; private set; } = null!;
    public string Email { get; private set; } = null!;
    public string PhoneNumber { get; private set; } = null!;
    public string? NicNumber { get; private set; }
    public int? CityId { get; private set; }

    /// <summary>Comma separated district ids the applicant wants to cover.</summary>
    public string PreferredDistrictIds { get; private set; } = string.Empty;

    public int? ExperienceYears { get; private set; }
    public string? Message { get; private set; }

    /// <summary>Password chosen by the applicant (hashed); used if a new account is created on approval.</summary>
    public string? PasswordHash { get; private set; }

    public string Status { get; private set; } = StatusPending;
    public string? ReviewNotes { get; private set; }
    public Guid? ReviewedBy { get; private set; }
    public DateTime? ReviewedAt { get; private set; }
    public Guid? CreatedAgentId { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    public IReadOnlyList<short> DistrictIds =>
        PreferredDistrictIds
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(x => short.TryParse(x, out var v) ? v : (short)0)
            .Where(x => x > 0)
            .Distinct()
            .ToList();

    public static AgentApplication Create(
        string firstName,
        string lastName,
        string email,
        string phoneNumber,
        string? nicNumber,
        int? cityId,
        IEnumerable<short> districtIds,
        int? experienceYears,
        string? message,
        string? passwordHash)
    {
        var now = DateTime.UtcNow;
        return new AgentApplication
        {
            Id = Guid.NewGuid(),
            FirstName = firstName.Trim(),
            LastName = lastName.Trim(),
            Email = email.Trim().ToLowerInvariant(),
            PhoneNumber = phoneNumber.Trim(),
            NicNumber = string.IsNullOrWhiteSpace(nicNumber) ? null : nicNumber.Trim().ToUpperInvariant(),
            CityId = cityId,
            PreferredDistrictIds = string.Join(',', districtIds.Distinct()),
            ExperienceYears = experienceYears,
            Message = string.IsNullOrWhiteSpace(message) ? null : message.Trim(),
            PasswordHash = passwordHash,
            Status = StatusPending,
            CreatedAt = now,
            UpdatedAt = now
        };
    }

    public bool IsPending => Status == StatusPending;

    /// <summary>Marks the application approved. Call <see cref="LinkAgent"/> once the agent profile exists.</summary>
    public void Approve(Guid adminUserId, string? notes)
    {
        EnsurePending();
        Status = StatusApproved;
        ReviewedBy = adminUserId;
        ReviewedAt = DateTime.UtcNow;
        ReviewNotes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        PasswordHash = null; // no longer needed once the account exists
        UpdatedAt = DateTime.UtcNow;
    }

    public void LinkAgent(Guid agentProfileId)
    {
        CreatedAgentId = agentProfileId;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Reject(Guid adminUserId, string reason)
    {
        EnsurePending();
        Status = StatusRejected;
        ReviewedBy = adminUserId;
        ReviewedAt = DateTime.UtcNow;
        ReviewNotes = reason.Trim();
        PasswordHash = null;
        UpdatedAt = DateTime.UtcNow;
    }

    private void EnsurePending()
    {
        if (!IsPending)
            throw new InvalidOperationException("This application has already been reviewed.");
    }
}
