namespace zogo.Application.DTOs.Common;

public sealed class FeatureMasterResponse
{
    public int Id { get; set; }
    public string Code { get; set; } = null!;
    public string Name { get; set; } = null!;
    public string? Category { get; set; }
    public int DisplayOrder { get; set; }

    /// <summary>Furnishing items: 1 semi, 2 fully, 4 luxury (bit mask). Null for other lists.</summary>
    public short? FurnishingLevels { get; set; }
}
