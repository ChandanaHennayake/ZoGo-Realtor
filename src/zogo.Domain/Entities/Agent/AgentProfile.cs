using zogo.Domain.Entities.Identity;
using zogo.Domain.Entities.Master;

namespace zogo.Domain.Entities.Agent;

public class AgentProfile
{
    private readonly List<AgentDistrict> _agentDistricts = new();

    private AgentProfile()
    {
    }

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public int CityId { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    /// <summary>Tier ("marking plan") assigned by an admin; null = lowest tier.</summary>
    public int? TierId { get; private set; }
    public int TotalPoints { get; private set; }
    public decimal RatingAverage { get; private set; }
    public int RatingCount { get; private set; }

    public AgentTier? Tier { get; private set; }

    public User User { get; private set; } = null!;
    public City City { get; private set; } = null!;
    public IReadOnlyCollection<AgentDistrict> AgentDistricts => _agentDistricts.AsReadOnly();

    public static AgentProfile Create(Guid userId, int cityId, bool isActive = true)
    {
        if (userId == Guid.Empty)
            throw new ArgumentException("User ID is required.", nameof(userId));

        if (cityId <= 0)
            throw new ArgumentException("City ID is required.", nameof(cityId));

        return new AgentProfile
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            CityId = cityId,
            IsActive = isActive,
            CreatedAt = DateTime.UtcNow
        };
    }

    public void Update(int cityId, bool? isActive = null)
    {
        if (cityId <= 0)
            throw new ArgumentException("City ID is required.", nameof(cityId));

        CityId = cityId;

        if (isActive.HasValue)
        {
            IsActive = isActive.Value;
        }

        UpdatedAt = DateTime.UtcNow;
    }

    public void Activate()
    {
        IsActive = true;
        UpdatedAt = DateTime.UtcNow;
    }

    public void SetTier(int? tierId)
    {
        TierId = tierId;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>Adds (or, for negative values, removes) loyalty points. Never goes below zero.</summary>
    public void AddPoints(int points)
    {
        TotalPoints = Math.Max(0, TotalPoints + points);
        UpdatedAt = DateTime.UtcNow;
    }

    public void SetRating(decimal average, int count)
    {
        RatingCount = Math.Max(0, count);
        RatingAverage = RatingCount == 0 ? 0 : Math.Round(Math.Clamp(average, 0, 5), 2);
        UpdatedAt = DateTime.UtcNow;
    }

    public void Deactivate()
    {
        IsActive = false;
        UpdatedAt = DateTime.UtcNow;
    }
}
