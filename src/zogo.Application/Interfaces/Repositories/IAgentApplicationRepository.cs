using zogo.Domain.Entities.Agent;

namespace zogo.Application.Interfaces.Repositories;

public interface IAgentApplicationRepository
{
    Task AddAsync(AgentApplication application, CancellationToken cancellationToken = default);
    Task<AgentApplication?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AgentApplication>> GetAllAsync(string? status, CancellationToken cancellationToken = default);
    Task<bool> HasPendingForEmailAsync(string email, CancellationToken cancellationToken = default);
    Task<int> CountPendingAsync(CancellationToken cancellationToken = default);
    Task<bool> IsActiveAgentEmailAsync(string email, CancellationToken cancellationToken = default);
    Task<IReadOnlyDictionary<short, string>> GetDistrictNamesAsync(IEnumerable<short> ids, CancellationToken cancellationToken = default);
    Task<IReadOnlyDictionary<int, string>> GetCityNamesAsync(IEnumerable<int> ids, CancellationToken cancellationToken = default);
    Task<int> CountActiveDistrictsAsync(IEnumerable<short> ids, CancellationToken cancellationToken = default);
    Task<bool> CityBelongsToDistrictsAsync(int cityId, IEnumerable<short> districtIds, CancellationToken cancellationToken = default);
    Task<IReadOnlySet<string>> GetExistingUserEmailsAsync(IEnumerable<string> emails, CancellationToken cancellationToken = default);
}
