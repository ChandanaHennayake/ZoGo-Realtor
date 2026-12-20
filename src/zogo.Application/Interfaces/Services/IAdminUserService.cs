using zogo.Application.DTOs.AdminUsers;

namespace zogo.Application.Interfaces.Services;

public interface IAdminUserService
{
    Task<AdminUserListResponse> GetUsersAsync(string? search, string? role, bool? active, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<AdminUserResponse> SetStatusAsync(Guid userId, SetUserStatusRequest request, Guid adminUserId, CancellationToken cancellationToken = default);
}
