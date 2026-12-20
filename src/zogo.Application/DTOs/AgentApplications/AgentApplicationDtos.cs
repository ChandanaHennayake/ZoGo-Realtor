namespace zogo.Application.DTOs.AgentApplications;

public sealed class SubmitAgentApplicationRequest
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string? NicNumber { get; set; }
    public int? CityId { get; set; }
    public List<short> DistrictIds { get; set; } = new();
    public int? ExperienceYears { get; set; }
    public string? Message { get; set; }
    public string Password { get; set; } = string.Empty;
    public bool AcceptTerms { get; set; }
}

public sealed class SubmitAgentApplicationResponse
{
    public Guid ApplicationId { get; set; }
    public string Status { get; set; } = string.Empty;
    public bool HasExistingAccount { get; set; }
}

public sealed class AgentApplicationResponse
{
    public Guid Id { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string FullName => $"{FirstName} {LastName}".Trim();
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string? NicNumber { get; set; }
    public int? CityId { get; set; }
    public string? CityName { get; set; }
    public List<short> DistrictIds { get; set; } = new();
    public List<string> DistrictNames { get; set; } = new();
    public int? ExperienceYears { get; set; }
    public string? Message { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? ReviewNotes { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public Guid? CreatedAgentId { get; set; }
    public bool HasExistingAccount { get; set; }
    public DateTime CreatedAt { get; set; }
}

public sealed class ApproveAgentApplicationRequest
{
    /// <summary>Office city; defaults to the applicant's city.</summary>
    public int? CityId { get; set; }

    /// <summary>Coverage districts; defaults to the applicant's preferred districts.</summary>
    public List<short>? DistrictIds { get; set; }

    public string? Notes { get; set; }
}

public sealed class RejectAgentApplicationRequest
{
    public string Reason { get; set; } = string.Empty;
}
