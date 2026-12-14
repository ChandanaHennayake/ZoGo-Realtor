using zogo.Application.DTOs.Admin;

namespace zogo.Application.Interfaces.Services;

public interface IAdminMasterService
{
    Task<IReadOnlyList<SimpleMasterResponse>> GetPropertyTypesAsync(CancellationToken cancellationToken = default);
    Task<SimpleMasterResponse> CreatePropertyTypeAsync(UpsertSimpleMasterRequest request, CancellationToken cancellationToken = default);
    Task<SimpleMasterResponse> UpdatePropertyTypeAsync(short id, UpsertSimpleMasterRequest request, CancellationToken cancellationToken = default);
    Task SetPropertyTypeStatusAsync(short id, bool isActive, CancellationToken cancellationToken = default);
    Task DeletePropertyTypeAsync(short id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SimpleMasterResponse>> GetListingTypesAsync(CancellationToken cancellationToken = default);
    Task<SimpleMasterResponse> CreateListingTypeAsync(UpsertSimpleMasterRequest request, CancellationToken cancellationToken = default);
    Task<SimpleMasterResponse> UpdateListingTypeAsync(short id, UpsertSimpleMasterRequest request, CancellationToken cancellationToken = default);
    Task SetListingTypeStatusAsync(short id, bool isActive, CancellationToken cancellationToken = default);
    Task DeleteListingTypeAsync(short id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SimpleMasterResponse>> GetPropertyStatusesAsync(CancellationToken cancellationToken = default);
    Task<SimpleMasterResponse> CreatePropertyStatusAsync(UpsertSimpleMasterRequest request, CancellationToken cancellationToken = default);
    Task<SimpleMasterResponse> UpdatePropertyStatusAsync(short id, UpsertSimpleMasterRequest request, CancellationToken cancellationToken = default);
    Task SetPropertyStatusActiveAsync(short id, bool isActive, CancellationToken cancellationToken = default);
    Task DeletePropertyStatusAsync(short id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SimpleMasterResponse>> GetApartmentTypesAsync(CancellationToken cancellationToken = default);
    Task<SimpleMasterResponse> CreateApartmentTypeAsync(UpsertSimpleMasterRequest request, CancellationToken cancellationToken = default);
    Task<SimpleMasterResponse> UpdateApartmentTypeAsync(short id, UpsertSimpleMasterRequest request, CancellationToken cancellationToken = default);
    Task SetApartmentTypeStatusAsync(short id, bool isActive, CancellationToken cancellationToken = default);
    Task DeleteApartmentTypeAsync(short id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SimpleMasterResponse>> GetFurnishingTypesAsync(CancellationToken cancellationToken = default);
    Task<SimpleMasterResponse> CreateFurnishingTypeAsync(UpsertSimpleMasterRequest request, CancellationToken cancellationToken = default);
    Task<SimpleMasterResponse> UpdateFurnishingTypeAsync(short id, UpsertSimpleMasterRequest request, CancellationToken cancellationToken = default);
    Task SetFurnishingTypeStatusAsync(short id, bool isActive, CancellationToken cancellationToken = default);
    Task DeleteFurnishingTypeAsync(short id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SimpleMasterResponse>> GetViewTypesAsync(CancellationToken cancellationToken = default);
    Task<SimpleMasterResponse> CreateViewTypeAsync(UpsertSimpleMasterRequest request, CancellationToken cancellationToken = default);
    Task<SimpleMasterResponse> UpdateViewTypeAsync(short id, UpsertSimpleMasterRequest request, CancellationToken cancellationToken = default);
    Task SetViewTypeStatusAsync(short id, bool isActive, CancellationToken cancellationToken = default);
    Task DeleteViewTypeAsync(short id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<OrderedMasterResponse>> GetOwnershipTypesAsync(CancellationToken cancellationToken = default);
    Task<OrderedMasterResponse> CreateOwnershipTypeAsync(UpsertOrderedMasterRequest request, CancellationToken cancellationToken = default);
    Task<OrderedMasterResponse> UpdateOwnershipTypeAsync(short id, UpsertOrderedMasterRequest request, CancellationToken cancellationToken = default);
    Task SetOwnershipTypeStatusAsync(short id, bool isActive, CancellationToken cancellationToken = default);
    Task DeleteOwnershipTypeAsync(short id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<OrderedMasterResponse>> GetDocumentTypesAsync(CancellationToken cancellationToken = default);
    Task<OrderedMasterResponse> CreateDocumentTypeAsync(UpsertOrderedMasterRequest request, CancellationToken cancellationToken = default);
    Task<OrderedMasterResponse> UpdateDocumentTypeAsync(int id, UpsertOrderedMasterRequest request, CancellationToken cancellationToken = default);
    Task SetDocumentTypeStatusAsync(int id, bool isActive, CancellationToken cancellationToken = default);
    Task DeleteDocumentTypeAsync(int id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CategorizedMasterResponse>> GetFeaturesAsync(CancellationToken cancellationToken = default);
    Task<CategorizedMasterResponse> CreateFeatureAsync(UpsertCategorizedMasterRequest request, CancellationToken cancellationToken = default);
    Task<CategorizedMasterResponse> UpdateFeatureAsync(int id, UpsertCategorizedMasterRequest request, CancellationToken cancellationToken = default);
    Task SetFeatureStatusAsync(int id, bool isActive, CancellationToken cancellationToken = default);
    Task DeleteFeatureAsync(int id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CategorizedMasterResponse>> GetAmenitiesAsync(CancellationToken cancellationToken = default);
    Task<CategorizedMasterResponse> CreateAmenityAsync(UpsertCategorizedMasterRequest request, CancellationToken cancellationToken = default);
    Task<CategorizedMasterResponse> UpdateAmenityAsync(int id, UpsertCategorizedMasterRequest request, CancellationToken cancellationToken = default);
    Task SetAmenityStatusAsync(int id, bool isActive, CancellationToken cancellationToken = default);
    Task DeleteAmenityAsync(int id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AdminCondominiumResponse>> GetCondominiumsAsync(short? districtId = null, CancellationToken cancellationToken = default);
    Task<AdminCondominiumResponse> CreateCondominiumAsync(UpsertCondominiumRequest request, CancellationToken cancellationToken = default);
    Task<AdminCondominiumResponse> UpdateCondominiumAsync(Guid id, UpsertCondominiumRequest request, CancellationToken cancellationToken = default);
    Task SetCondominiumStatusAsync(Guid id, bool isActive, CancellationToken cancellationToken = default);
    Task DeleteCondominiumAsync(Guid id, CancellationToken cancellationToken = default);
}
