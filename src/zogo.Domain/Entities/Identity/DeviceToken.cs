using zogo.Domain.Enums;

namespace zogo.Domain.Entities.Identity;

public class DeviceToken
{
    public Guid Id { get; private set; }

    public Guid UserId { get; private set; }

    public string Token { get; private set; } = null!;

    public DevicePlatform Platform { get; private set; }

    public bool IsActive { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? LastUsedAt { get; private set; }

    public User User { get; private set; } = null!;

    public static DeviceToken Create(Guid userId, string token, DevicePlatform platform) => new()
    {
        Id = Guid.NewGuid(),
        UserId = userId,
        Token = token,
        Platform = platform,
        IsActive = true,
        CreatedAt = DateTimeOffset.UtcNow,
        LastUsedAt = DateTimeOffset.UtcNow
    };

    /// <summary>Same phone seen again, possibly with a different user signed in.</summary>
    public void Refresh(Guid userId, DevicePlatform platform)
    {
        UserId = userId;
        Platform = platform;
        IsActive = true;
        LastUsedAt = DateTimeOffset.UtcNow;
    }
}

public enum DevicePlatform : short { Android = 1, IOS = 2 }