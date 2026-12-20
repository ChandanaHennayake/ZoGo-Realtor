namespace zogo.Domain.Entities.Agent;

/// <summary>
/// Agent tier / "marking plan" (e.g. Bronze, Silver, Gold, Platinum).
/// Admins assign tiers to agents; each tier adds a bonus % of the sale price
/// on top of the normal commission.
/// </summary>
public class AgentTier
{
    private AgentTier()
    {
    }

    public int Id { get; private set; }
    public string Code { get; private set; } = null!;
    public string Name { get; private set; } = null!;

    /// <summary>Extra commission as a percent of the selling amount (0.5 = 0.5%).</summary>
    public decimal BonusPercent { get; private set; }

    /// <summary>Suggested points level (shown to admins as guidance only).</summary>
    public int SuggestedPoints { get; private set; }

    public string Color { get; private set; } = "#94A3B8";
    public string? Benefits { get; private set; }
    public short SortOrder { get; private set; }
    public bool IsActive { get; private set; } = true;
    public DateTime UpdatedAt { get; private set; }

    public void Update(string name, decimal bonusPercent, int suggestedPoints, string color, string? benefits, short sortOrder, bool isActive)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Tier name is required.", nameof(name));
        if (bonusPercent < 0 || bonusPercent > 5)
            throw new ArgumentOutOfRangeException(nameof(bonusPercent), "Bonus must be between 0% and 5%.");

        Name = name.Trim();
        BonusPercent = Math.Round(bonusPercent, 3);
        SuggestedPoints = Math.Max(0, suggestedPoints);
        Color = color.Trim();
        Benefits = string.IsNullOrWhiteSpace(benefits) ? null : benefits.Trim();
        SortOrder = sortOrder;
        IsActive = isActive;
        UpdatedAt = DateTime.UtcNow;
    }

    public static AgentTier Create(string code, string name, decimal bonusPercent, int suggestedPoints, string color, short sortOrder, string? benefits = null)
    {
        var tier = new AgentTier { Code = code.Trim().ToUpperInvariant() };
        tier.Update(name, bonusPercent, suggestedPoints, color, benefits, sortOrder, true);
        return tier;
    }
}
