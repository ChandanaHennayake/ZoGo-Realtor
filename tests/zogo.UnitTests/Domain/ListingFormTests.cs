using zogo.Domain.Entities.Property;
using Xunit;

namespace zogo.UnitTests.Domain;

public class ListingFormTests
{
    private static ApartmentDetails Details(decimal floorArea = 1200) => ApartmentDetails.Create(
        Guid.NewGuid(), null, null, null, null, false, floorArea, 3, 1, 2, 1, 0, null, null,
        false, false, false, false, false, false);

    [Fact]
    public void Land_can_have_no_floor_area()
    {
        var d = Details(0);
        d.SetLandAndBuilding(20, 1, null, 12, 1, 0, null);
        Assert.Equal(0, d.FloorAreaSqFt);
        Assert.Equal(20, d.LandSize);
    }

    [Fact]
    public void Units_default_to_perches_and_feet_when_a_value_is_given()
    {
        var d = Details();
        d.SetLandAndBuilding(15, null, 2, 10, null, 2, null);
        Assert.Equal((short)1, d.LandSizeUnit);
        Assert.Equal((short)1, d.RoadWidthUnit);
        Assert.Equal((short)2, d.CarPorchSlots);
    }

    [Fact]
    public void Units_are_cleared_when_the_value_is_cleared()
    {
        var d = Details();
        d.SetLandAndBuilding(15, 2, null, 10, 2, 0, null);
        d.SetLandAndBuilding(null, 2, null, null, 2, 0, null);
        Assert.Null(d.LandSizeUnit);
        Assert.Null(d.RoadWidthUnit);
    }

    [Theory]
    [InlineData(-1, 1, 0)]  // negative land
    [InlineData(10, 3, 0)]  // unknown land unit
    [InlineData(10, 1, 11)] // car porch too big
    public void Bad_land_and_building_values_are_rejected(int land, short unit, short porch)
    {
        var d = Details();
        Assert.Throws<ArgumentException>(() => d.SetLandAndBuilding(land, unit, null, null, null, porch, null));
    }

    [Fact]
    public void Negative_floor_area_is_rejected()
        => Assert.Throws<ArgumentException>(() => Details(-5));

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(5)]
    public void Nearby_distance_accepts_1_2_and_5_km(short km)
        => Assert.Equal(km, PropertyNearbyFacility.Create(Guid.NewGuid(), 3, km).DistanceKm);

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    [InlineData(10)]
    public void Nearby_distance_rejects_other_values(short km)
        => Assert.Throws<ArgumentException>(() => PropertyNearbyFacility.Create(Guid.NewGuid(), 3, km));

    [Fact]
    public void Rental_terms_default_period_unit_to_months()
    {
        var f = PropertyFinancials.Create(Guid.NewGuid(), null, null, null, null, null, false, null, null);
        f.SetRentalTerms(100000, 6, null, new DateOnly(2027, 1, 1));
        Assert.Equal((short)2, f.MinRentalPeriodUnit);
        Assert.Equal(new DateOnly(2027, 1, 1), f.AvailableFrom);
    }

    [Theory]
    [InlineData(0, 2)]   // zero period
    [InlineData(6, 4)]   // unknown unit
    public void Rental_terms_reject_bad_periods(short period, short unit)
    {
        var f = PropertyFinancials.Create(Guid.NewGuid(), null, null, null, null, null, false, null, null);
        Assert.Throws<ArgumentException>(() => f.SetRentalTerms(null, period, unit, null));
    }
}
