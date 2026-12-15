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

            if (changed.Count > 0)
            {
                await _reapprovalService.HandlePublishedPropertyEditAsync(
                    property,
                    userId,
                    $"Apartment Details ({string.Join(", ", changed)})",
                    cancellationToken);
            }
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return Map(existing);
        }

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

        await _apartmentDetailsRepository.AddAsync(
            apartmentDetails,
            cancellationToken);

        await _reapprovalService.HandlePublishedPropertyEditAsync(property, userId, "Apartment Details", cancellationToken);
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

        if (changed.Count > 0)
        {
            await _reapprovalService.HandlePublishedPropertyEditAsync(
                property,
                userId,
                $"Apartment Details ({string.Join(", ", changed)})",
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
            HasDriversRoom = apartmentDetails.HasDriversRoom
        };
    }
}