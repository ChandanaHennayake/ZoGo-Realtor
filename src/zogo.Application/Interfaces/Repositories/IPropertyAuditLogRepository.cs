using zogo.Domain.Entities.Master;

namespace zogo.Application.Interfaces.Repositories;

public interface IPropertyAuditLogRepository
{
    Task AddAsync(PropertyAuditLog entry, CancellationToken cancellationToken = default);
}
