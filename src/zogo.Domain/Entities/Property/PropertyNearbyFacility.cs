namespace zogo.Domain.Entities.Property;

/// <summary>A place near the listing (school, hospital …) and how far it is: 1, 2 or 5 km.</summary>
public sealed class PropertyNearbyFacility
{
    public static readonly short[] AllowedDistances = { 1, 2, 5 };

    private PropertyNearbyFacility() { }

    public Guid PropertyId { get; private set; }

    /// <summary>A Features row in the "NearbyFacility" category.</summary>
    public int FeatureId { get; private set; }

    public short DistanceKm { get; private set; }

    public static PropertyNearbyFacility Create(Guid propertyId, int featureId, short distanceKm)
    {
        if (propertyId == Guid.Empty) throw new ArgumentException("Property ID is required.", nameof(propertyId));
        if (featureId <= 0) throw new ArgumentException("Facility is required.", nameof(featureId));
        if (Array.IndexOf(AllowedDistances, distanceKm) < 0)
            throw new ArgumentException("Distance must be 1, 2 or 5 km.", nameof(distanceKm));
        return new PropertyNearbyFacility { PropertyId = propertyId, FeatureId = featureId, DistanceKm = distanceKm };
    }
}
