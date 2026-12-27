using zogo.Application.DTOs.Properties;
using zogo.Application.Interfaces.Repositories;
using zogo.Application.Interfaces.Services;
using zogo.Domain.Entities.Property;

namespace zogo.Application.Services;

public sealed class ApartmentDetailsService
    : IApartmentDetailsService
{
    private readonly IApartmentDetailsRepository _apartmentDetailsRepository;
    private readonly IPropertyRepository _propertyRepository;
    private readonly IPropertyReapprovalService _reapprovalService;
    private readonly IUnitOfWork _unitOfWork;

    public ApartmentDetailsService(
        IApartmentDetailsRepository apartmentDetailsRepository,
        IPropertyRepository propertyRepository,
        IPropertyReapprovalService reapprovalService,
        IUnitOfWork unitOfWork)
    {
        _apartmentDetailsRepository = apartmentDetailsRepository;
        _propertyRepository = propertyRepository;
        _reapprovalService = reapprovalService;
        _unitOfWork = unitOfWork;
    }

    public async Task<GetApartmentDetailsResponse> CreateAsync(
        Guid userId,
        Guid propertyId,
        CreateApartmentDetailsRequest request,
        CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty)
            throw new ArgumentException(
                "User ID is required.",
                nameof(userId));

        if (propertyId == Guid.Empty)
            throw new ArgumentException(
                "Property ID is required.",
                nameof(propertyId));

        ArgumentNullException.ThrowIfNull(request);

        var property = await _propertyRepository.GetByIdAsync(
            propertyId,
            cancellationToken);

        if (property is null)
            throw new KeyNotFoundException("Property not found.");

        if (property.OwnerUserId != userId)
            throw new UnauthorizedAccessException(
                "You do not own this property.");

        if (property.Status == 5 || property.Status == 6)
            throw new InvalidOperationException("Sold or rented properties cannot be updated.");

        var existing = await _apartmentDetailsRepository.GetByPropertyIdAsync(
            propertyId,
            cancellationToken);

        if (existing is not null)
        {
            var changed = GetChangedApartmentFields(
                existing,
                request.CondominiumId,
                request.ApartmentTypeId,
                request.FloorNumber,
                request.UnitNumber,
                request.IsCornerUnit,
                request.FloorAreaSqFt,
                request.Bedrooms,
                request.MasterBedrooms,
                request.Bathrooms,
                request.AttachedBathrooms,
                request.Balconies,
                request.FurnishingTypeId,
                request.ViewTypeId,
                request.HasMaidRoom,
                request.HasMaidBathroom,
                request.HasLaundryArea,
                request.HasStorageRoom,
                request.HasWalkInCloset,
                request.HasDriversRoom);

            ValidateForPropertyType(property.PropertyTypeId, request.FloorAreaSqFt, request.LandSize);
            changed.AddRange(GetChangedLandFields(existing, request.LandSize, request.LandSizeUnit, request.NumberOfFloors,
                request.RoadWidth, request.RoadWidthUnit, request.CarPorchSlots, request.ExtraItems));

            existing.Update(
                request.CondominiumId,
                request.ApartmentTypeId,
                request.FloorNumber,
                request.UnitNumber,
                request.IsCornerUnit,
                request.FloorAreaSqFt,
                request.Bedrooms,
                request.MasterBedrooms,
                request.Bathrooms,
                request.AttachedBathrooms,
                request.Balconies,
                request.FurnishingTypeId,
                request.ViewTypeId,
                request.HasMaidRoom,
                request.HasMaidBathroom,
                request.HasLaundryArea,
                request.HasStorageRoom,
                request.HasWalkInCloset,
                request.HasDriversRoom);
            existing.SetLandAndBuilding(request.LandSize, request.LandSizeUnit, request.NumberOfFloors,
                request.RoadWidth, request.RoadWidthUnit, request.CarPorchSlots, request.ExtraItems);

            if (changed.Count > 0)
            {
                await _reapprovalService.HandlePublishedPropertyEditAsync(
                    property,
                    userId,
                    $"Property Details ({string.Join(", ", changed)})",
                    cancellationToken);
            }
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return Map(existing);
        }

        ValidateForPropertyType(property.PropertyTypeId, request.FloorAreaSqFt, request.LandSize);

        var apartmentDetails = ApartmentDetails.Create(
            propertyId,
            request.CondominiumId,
            request.ApartmentTypeId,
            request.FloorNumber,
            request.UnitNumber,
            request.IsCornerUnit,
            request.FloorAreaSqFt,
            request.Bedrooms,
            request.MasterBedrooms,
            request.Bathrooms,
            request.AttachedBathrooms,
            request.Balconies,
            request.FurnishingTypeId,
            request.ViewTypeId,
            request.HasMaidRoom,
            request.HasMaidBathroom,
            request.HasLaundryArea,
            request.HasStorageRoom,
            request.HasWalkInCloset,
            request.HasDriversRoom);

        apartmentDetails.SetLandAndBuilding(request.LandSize, request.LandSizeUnit, request.NumberOfFloors,
            request.RoadWidth, request.RoadWidthUnit, request.CarPorchSlots, request.ExtraItems);

        await _apartmentDetailsRepository.AddAsync(
            apartmentDetails,
            cancellationToken);

        await _reapprovalService.HandlePublishedPropertyEditAsync(property, userId, "Property Details", cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Map(apartmentDetails);
    }

    public async Task<GetApartmentDetailsResponse?> GetByPropertyIdAsync(
        Guid propertyId,
        CancellationToken cancellationToken = default)
    {
        if (propertyId == Guid.Empty)
            throw new ArgumentException(
                "Property ID is required.",
                nameof(propertyId));

        var apartmentDetails =
            await _apartmentDetailsRepository.GetByPropertyIdAsync(
                propertyId,
                cancellationToken);

        return apartmentDetails is null
            ? null
            : Map(apartmentDetails);
    }

    public async Task<bool> UpdateAsync(
        Guid userId,
        Guid propertyId,
        UpdateApartmentDetailsRequest request,
        CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty)
            throw new ArgumentException(
                "User ID is required.",
                nameof(userId));

        if (propertyId == Guid.Empty)
            throw new ArgumentException(
                "Property ID is required.",
                nameof(propertyId));

        ArgumentNullException.ThrowIfNull(request);

        var property = await _propertyRepository.GetByIdAsync(
            propertyId,
            cancellationToken);

        if (property is null)
            return false;

        if (property.OwnerUserId != userId)
            return false;

        if (property.Status == 5 || property.Status == 6)
            throw new InvalidOperationException("Sold or rented properties cannot be updated.");

        var apartmentDetails =
            await _apartmentDetailsRepository.GetByPropertyIdAsync(
                propertyId,
                cancellationToken);

        if (apartmentDetails is null)
            return false;

        var changed = GetChangedApartmentFields(
            apartmentDetails,
            request.CondominiumId,
            request.ApartmentTypeId,
            request.FloorNumber,
            request.UnitNumber,
            request.IsCornerUnit,
            request.FloorAreaSqFt,
            request.Bedrooms,
            request.MasterBedrooms,
            request.Bathrooms,
            request.AttachedBathrooms,
            request.Balconies,
            request.FurnishingTypeId,
            request.ViewTypeId,
            request.HasMaidRoom,
            request.HasMaidBathroom,
            request.HasLaundryArea,
            request.HasStorageRoom,
            request.HasWalkInCloset,
            request.HasDriversRoom);

        ValidateForPropertyType(property.PropertyTypeId, request.FloorAreaSqFt, request.LandSize);
        changed.AddRange(GetChangedLandFields(apartmentDetails, request.LandSize, request.LandSizeUnit, request.NumberOfFloors,
            request.RoadWidth, request.RoadWidthUnit, request.CarPorchSlots, request.ExtraItems));

        apartmentDetails.Update(
            request.CondominiumId,
            request.ApartmentTypeId,
            request.FloorNumber,
            request.UnitNumber,
            request.IsCornerUnit,
            request.FloorAreaSqFt,
            request.Bedrooms,
            request.MasterBedrooms,
            request.Bathrooms,
            request.AttachedBathrooms,
            request.Balconies,
            request.FurnishingTypeId,
            request.ViewTypeId,
            request.HasMaidRoom,
            request.HasMaidBathroom,
            request.HasLaundryArea,
            request.HasStorageRoom,
            request.HasWalkInCloset,
            request.HasDriversRoom);
        apartmentDetails.SetLandAndBuilding(request.LandSize, request.LandSizeUnit, request.NumberOfFloors,
            request.RoadWidth, request.RoadWidthUnit, request.CarPorchSlots, request.ExtraItems);

        if (changed.Count > 0)
        {
            await _reapprovalService.HandlePublishedPropertyEditAsync(
                property,
                userId,
                $"Property Details ({string.Join(", ", changed)})",
                cancellationToken);
        }
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return true;
    }

    private static List<string> GetChangedApartmentFields(
        ApartmentDetails existing,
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
        var changed = new List<string>();
        var normUnit = string.IsNullOrWhiteSpace(unitNumber) ? null : unitNumber.Trim();
        var existUnit = string.IsNullOrWhiteSpace(existing.UnitNumber) ? null : existing.UnitNumber.Trim();
        if (existing.CondominiumId != condominiumId ||
            existing.ApartmentTypeId != apartmentTypeId ||
            existing.FloorNumber != floorNumber ||
            !string.Equals(existUnit, normUnit, StringComparison.Ordinal) ||
            existing.IsCornerUnit != isCornerUnit)
            changed.Add("Building / Unit");
        if (existing.FloorAreaSqFt != floorAreaSqFt)
            changed.Add("Floor Area");
        if (existing.Bedrooms != bedrooms ||
            existing.MasterBedrooms != masterBedrooms ||
            existing.Bathrooms != bathrooms ||
            existing.AttachedBathrooms != attachedBathrooms ||
            existing.Balconies != balconies)
            changed.Add("Room Counts");
        if (existing.FurnishingTypeId != furnishingTypeId || existing.ViewTypeId != viewTypeId)
            changed.Add("View / Furnishing");
        if (existing.HasMaidRoom != hasMaidRoom ||
            existing.HasMaidBathroom != hasMaidBathroom ||
            existing.HasLaundryArea != hasLaundryArea ||
            existing.HasStorageRoom != hasStorageRoom ||
            existing.HasWalkInCloset != hasWalkInCloset ||
            existing.HasDriversRoom != hasDriversRoom)
            changed.Add("Utility Spaces");
        return changed;
    }

    private static GetApartmentDetailsResponse Map(
        ApartmentDetails apartmentDetails)
    {
        return new GetApartmentDetailsResponse
        {
            PropertyId = apartmentDetails.PropertyId,
            CondominiumId = apartmentDetails.CondominiumId,
            ApartmentTypeId = apartmentDetails.ApartmentTypeId,
            FloorNumber = apartmentDetails.FloorNumber,
            UnitNumber = apartmentDetails.UnitNumber,
            IsCornerUnit = apartmentDetails.IsCornerUnit,
            FloorAreaSqFt = apartmentDetails.FloorAreaSqFt,
            Bedrooms = apartmentDetails.Bedrooms,
            MasterBedrooms = apartmentDetails.MasterBedrooms,
            Bathrooms = apartmentDetails.Bathrooms,
            AttachedBathrooms = apartmentDetails.AttachedBathrooms,
            Balconies = apartmentDetails.Balconies,
            FurnishingTypeId = apartmentDetails.FurnishingTypeId,
            ViewTypeId = apartmentDetails.ViewTypeId,
            HasMaidRoom = apartmentDetails.HasMaidRoom,
            HasMaidBathroom = apartmentDetails.HasMaidBathroom,
            HasLaundryArea = apartmentDetails.HasLaundryArea,
            HasStorageRoom = apartmentDetails.HasStorageRoom,
            HasWalkInCloset = apartmentDetails.HasWalkInCloset,
            HasDriversRoom = apartmentDetails.HasDriversRoom,
            LandSize = apartmentDetails.LandSize,
            LandSizeUnit = apartmentDetails.LandSizeUnit,
            NumberOfFloors = apartmentDetails.NumberOfFloors,
            RoadWidth = apartmentDetails.RoadWidth,
            RoadWidthUnit = apartmentDetails.RoadWidthUnit,
            CarPorchSlots = apartmentDetails.CarPorchSlots,
            ExtraItems = apartmentDetails.ExtraItems
        };
    }

    // Property type ids: 1 House, 2 Land, 3 Apartment, 4 Commercial, 5 Villa, 6 Bungalow.
    private const short LandTypeId = 2;

    private static void ValidateForPropertyType(short propertyTypeId, decimal floorAreaSqFt, decimal? landSize)
    {
        if (propertyTypeId != LandTypeId && floorAreaSqFt <= 0)
            throw new ArgumentException("Please enter the floor area.", nameof(floorAreaSqFt));

        // Only land listings must have a land size on the server, so older app versions keep working for houses.
        if (propertyTypeId == LandTypeId && (landSize is null || landSize <= 0))
            throw new ArgumentException("Please enter the land size.", nameof(landSize));
    }

    private static IEnumerable<string> GetChangedLandFields(
        ApartmentDetails existing,
        decimal? landSize,
        short? landSizeUnit,
        short? numberOfFloors,
        decimal? roadWidth,
        short? roadWidthUnit,
        short carPorchSlots,
        string? extraItems)
    {
        if (existing.LandSize != landSize || (landSize is not null && existing.LandSizeUnit != (landSizeUnit ?? 1)))
            yield return "Land size";
        if (existing.NumberOfFloors != numberOfFloors)
            yield return "Floors";
        if (existing.RoadWidth != roadWidth || (roadWidth is not null && existing.RoadWidthUnit != (roadWidthUnit ?? 1)))
            yield return "Road width";
        if (existing.CarPorchSlots != carPorchSlots)
            yield return "Car porch";
        if ((existing.ExtraItems ?? string.Empty) != (extraItems?.Trim() ?? string.Empty))
            yield return "Extra items";
    }
}
