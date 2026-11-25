namespace zogo.Application.DTOs.Seller;

public sealed class ActivateSellerRequest
{
    public bool AcceptSellerAgreement { get; set; }
    public Guid? AgreementId { get; set; }
}

