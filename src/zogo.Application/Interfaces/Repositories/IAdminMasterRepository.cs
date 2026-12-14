using zogo.Application.DTOs.Admin;

namespace zogo.Application.Interfaces.Repositories;

public interface IAdminMasterRepository
{
    // Property Types
    Task<IReadOnlyList<SimpleMasterResponse>> GetPropertyTypesAsync(CancellationToken cancellationToken = default);
    Task<SimpleMasterResponse> CreatePropertyTypeAsync(UpsertSimpleMasterRequest request, CancellationToken cancellationToken = default);
    Task<SimpleMasterResponse?> UpdatePropertyTypeAsync(short id, UpsertSimpleMasterRequest request, CancellationToken cancellationToken = default);
    Task<bool> SetPropertyTypeStatusAsync(short id, bool isActive, CancellationToken cancellationToken = default);
    Task<bool> DeletePropertyTypeAsync(short id, CancellationToken cancellationToken = default);

    // Listing Types
    Task<IReadOnlyList<SimpleMasterResponse>> GetListingTypesAsync(CancellationToken cancellationToken = default);
    Task<SimpleMasterResponse> CreateListingTypeAsync(UpsertSimpleMasterRequest request, CancellationToken cancellationToken = default);
    Task<SimpleMasterResponse?> UpdateListingTypeAsync(short id, UpsertSimpleMasterRequest request, CancellationToken cancellationToken = default);
    Task<bool> SetListingTypeStatusAsync(short id, bool isActive, CancellationToken cancellationToken = default);
    Task<bool> DeleteListingTypeAsync(short id, CancellationToken cancellationToken = default);

    // Property Statuses
    Task<IReadOnlyList<SimpleMasterResponse>> GetPropertyStatusesAsync(CancellationToken cancellationToken = default);
    Task<SimpleMasterResponse> CreatePropertyStatusAsync(UpsertSimpleMasterRequest request, CancellationToken cancellationToken = default);
    Task<SimpleMasterResponse?> UpdatePropertyStatusAsync(short id, UpsertSimpleMasterRequest request, CancellationToken cancellationToken = default);
    Task<bool> SetPropertyStatusActiveAsync(short id, bool isActive, CancellationToken cancellationToken = default);
    Task<bool> DeletePropertyStatusAsync(short id, CancellationToken cancellationToken = default);

    // Apartment Types
    Task<IReadOnlyList<SimpleMasterResponse>> GetApartmentTypesAsync(CancellationToken cancellationToken = default);
    Task<SimpleMasterResponse> CreateApartmentTypeAsync(UpsertSimpleMasterRequest request, CancellationToken cancellationToken = default);
    Task<SimpleMasterResponse?> UpdateApartmentTypeAsync(short id, UpsertSimpleMasterRequest request, CancellationToken cancellationToken = default);
    Task<bool> SetApartmentTypeStatusAsync(short id, bool isActive, CancellationToken cancellationToken = default);
    Task<bool> DeleteApartmentTypeAsync(short id, CancellationToken cancellationToken = default);

    // Furnishing Types
    Task<IReadOnlyList<SimpleMasterResponse>> GetFurnishingTypesAsync(CancellationToken cancellationToken = default);
    Task<SimpleMasterResponse> CreateFurnishingTypeAsync(UpsertSimpleMasterRequest request, CancellationToken cancellationToken = default);
    Task<SimpleMasterResponse?> UpdateFurnishingTypeAsync(short id, UpsertSimpleMasterRequest request, CancellationToken cancellationToken = default);
    Task<bool> SetFurnishingTypeStatusAsync(short id, bool isActive, CancellationToken cancellationToken = default);
    Task<bool> DeleteFurnishingTypeAsync(short id, CancellationToken cancellationToken = default);

    // View Types
    Task<IReadOnlyList<SimpleMasterResponse>> GetViewTypesAsync(CancellationToken cancellationToken = default);
    Task<SimpleMasterResponse> CreateViewTypeAsync(UpsertSimpleMasterRequest request, CancellationToken cancellationToken = default);
    Task<SimpleMasterResponse?> UpdateViewTypeAsync(short id, UpsertSimpleMasterRequest request, CancellationToken cancellationToken = default);
    Task<bool> SetViewTypeStatusAsync(short id, bool isActive, CancellationToken cancellationToken = default);
    Task<bool> DeleteViewTypeAsync(short id, CancellationToken cancellationToken = default);

    // Ownership Types
    Task<IReadOnlyList<OrderedMasterResponse>> GetOwnershipTypesAsync(CancellationToken cancellationToken = default);
    Task<OrderedMasterResponse> CreateOwnershipTypeAsync(UpsertOrderedMasterRequest request, CancellationToken cancellationToken = default);
    Task<OrderedMasterResponse?> UpdateOwnershipTypeAsync(short id, UpsertOrderedMasterRequest request, CancellationToken cancellationToken = default);
    Task<bool> SetOwnershipTypeStatusAsync(short id, bool isActive, CancellationToken cancellationToken = default);
    Task<bool> DeleteOwnershipTypeAsync(short id, CancellationToken cancellationToken = default);

    // Document Types
    Task<IReadOnlyList<OrderedMasterResponse>> GetDocumentTypesAsync(CancellationToken cancellationToken = default);
    Task<OrderedMasterResponse> CreateDocumentTypeAsync(UpsertOrderedMasterRequest request, CancellationToken cancellationToken = default);
    Task<OrderedMasterResponse?> UpdateDocumentTypeAsync(int id, UpsertOrderedMasterRequest request, CancellationToken cancellationToken = default);
    Task<bool> SetDocumentTypeStatusAsync(int id, bool isActive, CancellationToken cancellationToken = default);
    Task<bool> DeleteDocumentTypeAsync(int id, CancellationToken cancellationToken = default);

    // Features
    Task<IReadOnlyList<CategorizedMasterResponse>> GetFeaturesAsync(CancellationToken cancellationToken = default);
    Task<CategorizedMasterResponse> CreateFeatureAsync(UpsertCategorizedMasterRequest request, CancellationToken cancellationToken = default);
    Task<CategorizedMasterResponse?> UpdateFeatureAsync(int id, UpsertCategorizedMasterRequest request, CancellationToken cancellationToken = default);
    Task<bool> SetFeatureStatusAsync(int id, bool isActive, CancellationToken cancellationToken = default);
    Task<bool> DeleteFeatureAsync(int id, CancellationToken cancellationToken = default);

    // Amenities
    Task<IReadOnlyList<CategorizedMasterResponse>> GetAmenitiesAsync(CancellationToken cancellationToken = default);
    Task<CategorizedMasterResponse> CreateAmenityAsync(UpsertCategorizedMasterRequest request, CancellationToken cancellationToken = default);
    Task<CategorizedMasterResponse?> UpdateAmenityAsync(int id, UpsertCategorizedMasterRequest request, CancellationToken cancellationToken = default);
    Task<bool> SetAmenityStatusAsync(int id, bool isActive, CancellationToken cancellationToken = default);
    Task<bool> DeleteAmenityAsync(int id, CancellationToken cancellationToken = default);

    // Condominiums
    Task<IReadOnlyList<AdminCondominiumResponse>> GetCondominiumsAsync(short? districtId = null, CancellationToken cancellationToken = default);
    Task<AdminCondominiumResponse> CreateCondominiumAsync(UpsertCondominiumRequest request, CancellationToken cancellationToken = default);
    Task<AdminCondominiumResponse?> UpdateCondominiumAsync(Guid id, UpsertCondominiumRequest request, CancellationToken cancellationToken = default);
    Task<bool> SetCondominiumStatusAsync(Guid id, bool isActive, CancellationToken cancellationToken = default);
    Task<bool> DeleteCondominiumAsync(Guid id, CancellationToken cancellationToken = default);
}
