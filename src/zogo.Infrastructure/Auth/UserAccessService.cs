using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using zogo.Application.Constants;
using zogo.Application.Interfaces.Services;
using zogo.Domain.Enums;
using zogo.Infrastructure.Persistence;

namespace zogo.Infrastructure.Auth;

public sealed class UserAccessService : IUserAccessService
{
    public const string DeactivatedMessage =
        "Your account has been deactivated. Please contact ZoGo support if you think this is a mistake.";
    public const string AgentDeactivatedMessage =
        "Your agent account has been deactivated. Please contact ZoGo support if you think this is a mistake.";

    // Short cache: one DB lookup per user per 30 s at most, and admin changes
    // invalidate it immediately on this server.
    private static readonly TimeSpan CacheFor = TimeSpan.FromSeconds(30);

    private readonly ApplicationDbContext _context;
    private readonly IMemoryCache _cache;

    public UserAccessService(ApplicationDbContext context, IMemoryCache cache)
    {
        _context = context;
        _cache = cache;
    }

    private static string Key(Guid userId) => $"user-access:{userId}";

    public async Task<UserAccessResult> CheckAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        if (_cache.TryGetValue(Key(userId), out UserAccessResult? cached) && cached is not null)
            return cached;

        var user = await _context.Users.AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new
            {
                u.Status,
                u.DeletedAt,
                Roles = u.UserRoles.Where(r => r.Role != null).Select(r => r.Role.Code).ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);

        UserAccessResult result;
        if (user is null || user.DeletedAt is not null)
        {
            result = UserAccessResult.Denied("This account is no longer available.");
        }
        else if (user.Status != UserStatus.Active)
        {
            result = UserAccessResult.Denied(DeactivatedMessage);
        }
        else if (user.Roles.Contains(RoleCodes.Agent) &&
                 await _context.AgentProfiles.AnyAsync(a => a.UserId == userId && !a.IsActive, cancellationToken))
        {
            // Agent profile switched off: remove agent access. Users who are only
            // agents can't sign in at all; users with other roles keep those.
            var others = user.Roles.Where(r => r != RoleCodes.Agent).ToList();
            result = others.Count == 0
                ? UserAccessResult.Denied(AgentDeactivatedMessage)
                : new UserAccessResult(true, null, new HashSet<string> { RoleCodes.Agent });
        }
        else
        {
            result = UserAccessResult.Ok;
        }

        _cache.Set(Key(userId), result, CacheFor);
        return result;
    }

    public void Invalidate(Guid userId) => _cache.Remove(Key(userId));
}
