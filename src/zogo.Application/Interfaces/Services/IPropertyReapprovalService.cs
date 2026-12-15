using zogo.Domain.Entities.Master;

namespace zogo.Application.Interfaces.Services;

public interface IPropertyReapprovalService
{
    Task HandlePublishedPropertyEditAsync(
        Property property,
        Guid userId,
        string updatedPart,
        CancellationToken cancellationToken = default);
}
