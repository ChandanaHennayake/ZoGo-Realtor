namespace zogo.Application.DTOs.Authentication;

public sealed class RegisterRequest
{
    public string FirstName { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string? PhoneNumber { get; set; }

    public string Password { get; set; } = string.Empty;

    public bool AcceptBuyerAgreement { get; set; }

    public Guid? AgreementId { get; set; }
}