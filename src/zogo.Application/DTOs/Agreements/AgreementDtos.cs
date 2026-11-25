namespace zogo.Application.DTOs.Agreements;

public sealed class AgreementResponse
{
    public Guid Id { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Version { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}

public sealed class UserAgreementAcceptanceResponse
{
    public Guid Id { get; set; }
    public Guid AgreementId { get; set; }
    public string AgreementType { get; set; } = string.Empty;
    public string AgreementVersion { get; set; } = string.Empty;
    public DateTime AcceptedAt { get; set; }
}

