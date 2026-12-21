using Microsoft.EntityFrameworkCore;
using zogo.Application.Interfaces.Services;
using zogo.Domain.Entities.Identity;
using zogo.Infrastructure.Persistence;

namespace zogo.Infrastructure.Push;

public sealed class DeviceTokenService : IDeviceTokenService
{
    private readonly ApplicationDbContext _context;

    public DeviceTokenService(ApplicationDbContext context) => _context = context;

    public async Task RegisterAsync(Guid userId, string token, string platform, CancellationToken cancellationToken = default)
    {
        token = token.Trim();
        var kind = string.Equals(platform?.Trim(), "ios", StringComparison.OrdinalIgnoreCase)
            ? DevicePlatform.IOS
            : DevicePlatform.Android;

        var existing = await _context.DeviceTokens.FirstOrDefaultAsync(x => x.Token == token, cancellationToken);
        if (existing is null)
            await _context.DeviceTokens.AddAsync(DeviceToken.Create(userId, token, kind), cancellationToken);
        else
            existing.Refresh(userId, kind);

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UnregisterAsync(Guid userId, string token, CancellationToken cancellationToken = default)
    {
        await _context.DeviceTokens
            .Where(x => x.Token == token.Trim() && x.UserId == userId)
            .ExecuteDeleteAsync(cancellationToken);
    }
}
