using zogo.Application.Interfaces.Repositories;
using zogo.Domain.Entities.Master;

namespace zogo.Infrastructure.Persistence.Repositories;

public sealed class PropertyAuditLogRepository : IPropertyAuditLogRepository
{
    private readonly ApplicationDbContext _context;

    public PropertyAuditLogRepository(ApplicationDbContext context) => _context = context;

    public async Task AddAsync(PropertyAuditLog entry, CancellationToken cancellationToken = default) =>
        await _context.PropertyAuditLogs.AddAsync(entry, cancellationToken);
}
