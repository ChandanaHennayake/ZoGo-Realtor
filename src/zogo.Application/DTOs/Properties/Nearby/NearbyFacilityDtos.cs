namespace zogo.Application.DTOs.Properties.Nearby;

public sealed class NearbyFacilityItem
{
    public int FeatureId { get; set; }

    public string Name { get; set; } = string.Empty;

    /// <summary>1, 2 or 5.</summary>
    public short DistanceKm { get; set; }
}

public sealed class SaveNearbyFacilitiesRequest
{
    public List<NearbyFacilityItem> Items { get; set; } = new();
}
