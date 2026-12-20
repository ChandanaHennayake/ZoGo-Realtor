using Microsoft.EntityFrameworkCore;
using zogo.Application.Constants;
using zogo.Application.DTOs.AdminUsers;
using zogo.Application.Exceptions;
using zogo.Application.Interfaces.Services;
using zogo.Domain.Entities.Notification;
using zogo.Domain.Enums;
using zogo.Infrastructure.Persistence;

namespace zogo.Infrastructure.Services;

/// <summary>Admin: list every user and activate / deactivate accounts.</summary>
public sealed class AdminUserService : IAdminUserService
{
    private readonly ApplicationDbContext _context;
    private readonly IUserAccessService _access;

    public AdminUserService(ApplicationDbContext context, IUserAccessService access)
    {
        _context = context;
        _access = access;
    }

    public async Task<AdminUserListResponse> GetUsersAsync(
        string? search, string? role, bool? active, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _context.Users.AsNoTracking().Where(u => u.DeletedAt == null);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = $"%{search.Trim()}%";
            query = query.Where(u =>
                EF.Functions.ILike(u.Email, s) ||
                EF.Functions.ILike(u.FirstName + " " + u.LastName, s) ||
                (u.PhoneNumber != null && EF.Functions.ILike(u.PhoneNumber, s)));
        }

        if (!string.IsNullOrWhiteSpace(role))
        {
            var r = role.Trim().ToUpperInvariant();
            query = query.Where(u => u.UserRoles.Any(ur => ur.Role.Code == r));
        }

        var activeCount = await query.CountAsync(u => u.Status == UserStatus.Active, cancellationToken);
        var inactiveCount = await query.CountAsync(u => u.Status != UserStatus.Active, cancellationToken);

        if (active is bool a)
            query = a ? query.Where(u => u.Status == UserStatus.Active) : query.Where(u => u.Status != UserStatus.Active);

        var total = await query.CountAsync(cancellationToken);
        var items = await Project(query.OrderByDescending(u => u.CreatedAt).Skip((page - 1) * pageSize).Take(pageSize))
            .ToListAsync(cancellationToken);

        return new AdminUserListResponse
        {
            Items = items,
            Total = total,
            Page = page,
            PageSize = pageSize,
            ActiveCount = activeCount,
            InactiveCount = inactiveCount
        };
    }

    public async Task<AdminUserResponse> SetStatusAsync(
        Guid userId, SetUserStatusRequest request, Guid adminUserId, CancellationToken cancellationToken = default)
    {
        var user = await _context.Users
            .Include(u => u.UserRoles).ThenInclude(r => r.Role)
            .FirstOrDefaultAsync(u => u.Id == userId && u.DeletedAt == null, cancellationToken)
            ?? throw new NotFoundException("User", userId);

        var isActive = user.Status == UserStatus.Active;
        if (request.Active == isActive)
            return await GetOneAsync(userId, cancellationToken);

        if (!request.Active)
        {
            if (userId == adminUserId)
                throw new InvalidOperationException("You can't deactivate your own account.");

            var isAdmin = user.UserRoles.Any(r => r.Role?.Code == RoleCodes.Admin);
            if (isAdmin)
            {
                var otherActiveAdmins = await _context.Users.CountAsync(u =>
                    u.Id != userId && u.DeletedAt == null && u.Status == UserStatus.Active &&
                    u.UserRoles.Any(r => r.Role.Code == RoleCodes.Admin), cancellationToken);
                if (otherActiveAdmins == 0)
                    throw new InvalidOperationException("You can't deactivate the last active admin.");
            }
        }

        user.ChangeStatus(request.Active ? UserStatus.Active : UserStatus.Inactive);

        if (request.Active)
        {
            await _context.UserNotifications.AddAsync(UserNotification.Create(
                user.Id,
                "ACCOUNT_REACTIVATED",
                "Your account is active again",
                "Welcome back! You can sign in and use ZoGo again.",
                user.Id.ToString(),
                "User"), cancellationToken);
        }

        await _context.SaveChangesAsync(cancellationToken);
        _access.Invalidate(userId);
        return await GetOneAsync(userId, cancellationToken);
    }

    private async Task<AdminUserResponse> GetOneAsync(Guid userId, CancellationToken cancellationToken) =>
        await Project(_context.Users.AsNoTracking().Where(u => u.Id == userId)).FirstAsync(cancellationToken);

    private IQueryable<AdminUserResponse> Project(IQueryable<Domain.Entities.Identity.User> users) =>
        from u in users
        join a in _context.AgentProfiles on u.Id equals a.UserId into agents
        from a in agents.DefaultIfEmpty()
        select new AdminUserResponse
        {
            Id = u.Id,
            FirstName = u.FirstName,
            LastName = u.LastName,
            Email = u.Email,
            PhoneNumber = u.PhoneNumber,
            Roles = u.UserRoles.Select(r => r.Role.Code).ToList(),
            IsActive = u.Status == UserStatus.Active,
            AgentActive = a == null ? null : a.IsActive,
            AgentId = a == null ? null : a.Id,
            CreatedAt = u.CreatedAt
        };
}
