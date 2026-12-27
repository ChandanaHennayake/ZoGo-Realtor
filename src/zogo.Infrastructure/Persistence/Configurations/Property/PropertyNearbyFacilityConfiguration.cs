using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using zogo.Domain.Entities.Property;

namespace zogo.Infrastructure.Persistence.Configurations.Property;

public sealed class PropertyNearbyFacilityConfiguration : IEntityTypeConfiguration<PropertyNearbyFacility>
{
    public void Configure(EntityTypeBuilder<PropertyNearbyFacility> builder)
    {
        builder.ToTable("PropertyNearbyFacilities");
        builder.HasKey(x => new { x.PropertyId, x.FeatureId });
        builder.Property(x => x.PropertyId).HasColumnName("PropertyId");
        builder.Property(x => x.FeatureId).HasColumnName("FeatureId");
        builder.Property(x => x.DistanceKm).HasColumnName("DistanceKm");
    }
}
