namespace zogo.Domain.Entities.Identity;

public class UserAgreementAcceptance
{
    private UserAgreementAcceptance()
    {
    }

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public Guid AgreementId { get; private set; }
    public string AgreementType { get; private set; } = null!;
    public string AgreementVersion { get; private set; } = null!;
    public DateTime AcceptedAt { get; private set; }

    public User User { get; private set; } = null!;
    public Agreement Agreement { get; private set; } = null!;

    public static UserAgreementAcceptance Create(
        Guid userId,
        Guid agreementId,
        string agreementType,
        string agreementVersion)
    {
        if (userId == Guid.Empty)
            throw new ArgumentException("User ID is required.", nameof(userId));
        if (agreementId == Guid.Empty)
            throw new ArgumentException("Agreement ID is required.", nameof(agreementId));

        return new UserAgreementAcceptance
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            AgreementId = agreementId,
            AgreementType = agreementType.Trim().ToUpperInvariant(),
            AgreementVersion = agreementVersion.Trim(),
            AcceptedAt = DateTime.UtcNow
        };
    }
}

