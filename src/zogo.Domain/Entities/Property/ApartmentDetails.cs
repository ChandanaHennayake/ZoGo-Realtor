namespace zogo.Domain.Entities.Property;

public class ApartmentDetails
{
    private ApartmentDetails()
    {
    }

    public Guid PropertyId { get; private set; }

    public Guid? CondominiumId { get; private set; }

    public short? ApartmentTypeId { get; private set; }

    public int? FloorNumber { get; private set; }

    public string? UnitNumber { get; private set; }

    public bool IsCornerUnit { get; private set; }

    public decimal FloorAreaSqFt { get; private set; }

    public short Bedrooms { get; private set; }

    public short MasterBedrooms { get; private set; }

    public short Bathrooms { get; private set; }

    public short AttachedBathrooms { get; private set; }

    public short Balconies { get; private set; }

    public short? FurnishingTypeId { get; private set; }

    public short? ViewTypeId { get; private set; }

    public bool HasMaidRoom { get; private set; }

    public bool HasMaidBathroom { get; private set; }

    public bool HasLaundryArea { get; private set; }

    public bool HasStorageRoom { get; private set; }

    public bool HasWalkInCloset { get; private set; }

    public bool HasDriversRoom { get; private set; }

    // ---- listing form v2: used by house, villa, bungalow, land and commercial listings ----

    /// <summary>Land extent. Unit: 1 = perches, 2 = acres.</summary>
    public decimal? LandSize { get; private set; }

    public short? LandSizeUnit { get; private set; }

    public short? NumberOfFloors { get; private set; }

    /// <summary>Access road width. Unit: 1 = feet, 2 = metres.</summary>
    public decimal? RoadWidth { get; private set; }

    public short? RoadWidthUnit { get; private set; }

    /// <summary>How many cars the porch takes (0 = none).</summary>
    public short CarPorchSlots { get; private set; }

    /// <summary>Seller's own "add more" items, JSON object of list name to item names.</summary>
    public string? ExtraItems { get; private set; }

    public void SetLandAndBuilding(
        decimal? landSize,
        short? landSizeUnit,
        short? numberOfFloors,
        decimal? roadWidth,
        short? roadWidthUnit,
        short carPorchSlots,
        string? extraItems)
    {
        if (landSize is < 0) throw new ArgumentException("Land size cannot be negative.", nameof(landSize));
        if (landSizeUnit is not null and not (1 or 2)) throw new ArgumentException("Land size unit must be perches or acres.", nameof(landSizeUnit));
        if (numberOfFloors is < 0 or > 200) throw new ArgumentException("Number of floors is not valid.", nameof(numberOfFloors));
        if (roadWidth is < 0) throw new ArgumentException("Road width cannot be negative.", nameof(roadWidth));
        if (roadWidthUnit is not null and not (1 or 2)) throw new ArgumentException("Road width unit must be feet or metres.", nameof(roadWidthUnit));
        if (carPorchSlots is < 0 or > 10) throw new ArgumentException("Car porch size is not valid.", nameof(carPorchSlots));
        if (extraItems is { Length: > 4000 }) throw new ArgumentException("Too many extra items.", nameof(extraItems));

        LandSize = landSize;
        LandSizeUnit = landSize is null ? null : (landSizeUnit ?? 1);
        NumberOfFloors = numberOfFloors;
        RoadWidth = roadWidth;
        RoadWidthUnit = roadWidth is null ? null : (roadWidthUnit ?? 1);
        CarPorchSlots = carPorchSlots;
        ExtraItems = string.IsNullOrWhiteSpace(extraItems) ? null : extraItems.Trim();
    }

    public static ApartmentDetails Create(
        Guid propertyId,
        Guid? condominiumId,
        short? apartmentTypeId,
        int? floorNumber,
        string? unitNumber,
        bool isCornerUnit,
        decimal floorAreaSqFt,
        short bedrooms,
        short masterBedrooms,
        short bathrooms,
        short attachedBathrooms,
        short balconies,
        short? furnishingTypeId,
        short? viewTypeId,
        bool hasMaidRoom,
        bool hasMaidBathroom,
        bool hasLaundryArea,
        bool hasStorageRoom,
        bool hasWalkInCloset,
        bool hasDriversRoom)
    {
        if (propertyId == Guid.Empty)
            throw new ArgumentException(
                "Property ID is required.",
                nameof(propertyId));

        // Land listings have no building, so 0 is allowed here; the service checks per property type.
        if (floorAreaSqFt < 0)
            throw new ArgumentException(
                "Floor area cannot be negative.",
                nameof(floorAreaSqFt));

        if (bedrooms < 0)
            throw new ArgumentException(
                "Bedrooms cannot be negative.",
                nameof(bedrooms));

        if (masterBedrooms < 0)
            throw new ArgumentException(
                "Master bedrooms cannot be negative.",
                nameof(masterBedrooms));

        if (bathrooms < 0)
            throw new ArgumentException(
                "Bathrooms cannot be negative.",
                nameof(bathrooms));

        if (attachedBathrooms < 0)
            throw new ArgumentException(
                "Attached bathrooms cannot be negative.",
                nameof(attachedBathrooms));

        if (balconies < 0)
            throw new ArgumentException(
                "Balconies cannot be negative.",
                nameof(balconies));

        return new ApartmentDetails
        {
            PropertyId = propertyId,
            CondominiumId = condominiumId,
            ApartmentTypeId = apartmentTypeId,
            FloorNumber = floorNumber,
            UnitNumber = string.IsNullOrWhiteSpace(unitNumber)
                ? null
                : unitNumber.Trim(),
            IsCornerUnit = isCornerUnit,
            FloorAreaSqFt = floorAreaSqFt,
            Bedrooms = bedrooms,
            MasterBedrooms = masterBedrooms,
            Bathrooms = bathrooms,
            AttachedBathrooms = attachedBathrooms,
            Balconies = balconies,
            FurnishingTypeId = furnishingTypeId,
            ViewTypeId = viewTypeId,
            HasMaidRoom = hasMaidRoom,
            HasMaidBathroom = hasMaidBathroom,
            HasLaundryArea = hasLaundryArea,
            HasStorageRoom = hasStorageRoom,
            HasWalkInCloset = hasWalkInCloset,
            HasDriversRoom = hasDriversRoom
        };
    }

    public void Update(
        Guid? condominiumId,
        short? apartmentTypeId,
        int? floorNumber,
        string? unitNumber,
        bool isCornerUnit,
        decimal floorAreaSqFt,
        short bedrooms,
        short masterBedrooms,
        short bathrooms,
        short attachedBathrooms,
        short balconies,
        short? furnishingTypeId,
        short? viewTypeId,
        bool hasMaidRoom,
        bool hasMaidBathroom,
        bool hasLaundryArea,
        bool hasStorageRoom,
        bool hasWalkInCloset,
        bool hasDriversRoom)
    {
        // Land listings have no building, so 0 is allowed here; the service checks per property type.
        if (floorAreaSqFt < 0)
            throw new ArgumentException(
                "Floor area cannot be negative.",
                nameof(floorAreaSqFt));

        if (bedrooms < 0 ||
            masterBedrooms < 0 ||
            bathrooms < 0 ||
            attachedBathrooms < 0 ||
            balconies < 0)
        {
            throw new ArgumentException(
                "Apartment counts cannot be negative.");
        }

        CondominiumId = condominiumId;
        ApartmentTypeId = apartmentTypeId;
        FloorNumber = floorNumber;
        UnitNumber = string.IsNullOrWhiteSpace(unitNumber)
            ? null
            : unitNumber.Trim();
        IsCornerUnit = isCornerUnit;
        FloorAreaSqFt = floorAreaSqFt;
        Bedrooms = bedrooms;
        MasterBedrooms = masterBedrooms;
        Bathrooms = bathrooms;
        AttachedBathrooms = attachedBathrooms;
        Balconies = balconies;
        FurnishingTypeId = furnishingTypeId;
        ViewTypeId = viewTypeId;
        HasMaidRoom = hasMaidRoom;
        HasMaidBathroom = hasMaidBathroom;
        HasLaundryArea = hasLaundryArea;
        HasStorageRoom = hasStorageRoom;
        HasWalkInCloset = hasWalkInCloset;
        HasDriversRoom = hasDriversRoom;
    }
}