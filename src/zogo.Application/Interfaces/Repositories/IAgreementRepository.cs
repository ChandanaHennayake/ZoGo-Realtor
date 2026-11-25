using zogo.Application.DTOs.Agreements;
using zogo.Domain.Entities.Identity;

namespace zogo.Application.Interfaces.Repositories;

public interface IAgreementRepository
{
    Task<Agreement?> GetActiveByTypeAsync(string type, CancellationToken cancellationToken = default);
    Task<Agreement?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AgreementResponse>> GetAllActiveAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<UserAgreementAcceptanceResponse>> GetAcceptancesByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<bool> HasAcceptedAsync(Guid userId, Guid agreementId, CancellationToken cancellationToken = default);
    Task AddAcceptanceAsync(UserAgreementAcceptance acceptance, CancellationToken cancellationToken = default);
}

