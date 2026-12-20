using zogo.Application.DTOs.AgentApplications;

namespace zogo.Application.Interfaces.Services;

public interface IAgentApplicationService
{
    Task<SubmitAgentApplicationResponse> SubmitAsync(SubmitAgentApplicationRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AgentApplicationResponse>> GetAllAsync(string? status, CancellationToken cancellationToken = default);
    Task<AgentApplicationResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<int> CountPendingAsync(CancellationToken cancellationToken = default);
    Task<AgentApplicationResponse> ApproveAsync(Guid id, ApproveAgentApplicationRequest request, Guid adminUserId, CancellationToken cancellationToken = default);
    Task<AgentApplicationResponse> RejectAsync(Guid id, RejectAgentApplicationRequest request, Guid adminUserId, CancellationToken cancellationToken = default);
}
