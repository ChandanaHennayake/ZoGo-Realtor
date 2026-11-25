using Microsoft.EntityFrameworkCore;
using zogo.Application.DTOs.Agreements;
using zogo.Application.Interfaces.Repositories;
using zogo.Domain.Entities.Identity;

namespace zogo.Infrastructure.Persistence.Repositories.Identity;

public sealed class AgreementRepository : IAgreementRepository
{
    private readonly ApplicationDbContext _context;

    public AgreementRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Agreement?> GetActiveByTypeAsync(string type, CancellationToken cancellationToken = default)
    {
        var normalized = type.Trim().ToUpperInvariant();
        return await _context.Agreements
            .AsNoTracking()
            .Where(a => a.Type == normalized && a.IsActive)
            .OrderByDescending(a => a.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<Agreement?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Agreements
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == id && a.IsActive, cancellationToken);
    }

    public async Task<IReadOnlyList<AgreementResponse>> GetAllActiveAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Agreements
            .AsNoTracking()
            .Where(a => a.IsActive)
            .OrderBy(a => a.Type)
            .Select(a => new AgreementResponse
            {
                Id = a.Id,
                Type = a.Type,
                Title = a.Title,
                Version = a.Version,
                Content = a.Content,
                IsActive = a.IsActive,
                CreatedAt = a.CreatedAt
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<UserAgreementAcceptanceResponse>> GetAcceptancesByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _context.UserAgreementAcceptances
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.AcceptedAt)
            .Select(x => new UserAgreementAcceptanceResponse
            {
                Id = x.Id,
                AgreementId = x.AgreementId,
                AgreementType = x.AgreementType,
                AgreementVersion = x.AgreementVersion,
                AcceptedAt = x.AcceptedAt
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> HasAcceptedAsync(Guid userId, Guid agreementId, CancellationToken cancellationToken = default)
    {
        return await _context.UserAgreementAcceptances
            .AsNoTracking()
            .AnyAsync(x => x.UserId == userId && x.AgreementId == agreementId, cancellationToken);
    }

    public async Task AddAcceptanceAsync(UserAgreementAcceptance acceptance, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(acceptance);
        await _context.UserAgreementAcceptances.AddAsync(acceptance, cancellationToken);
    }
}

