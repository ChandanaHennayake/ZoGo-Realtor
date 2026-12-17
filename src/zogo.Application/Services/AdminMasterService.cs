using zogo.Application.DTOs.Admin;
using zogo.Application.Exceptions;
using zogo.Application.Interfaces.Repositories;
using zogo.Application.Interfaces.Services;

namespace zogo.Application.Services;

public sealed class AdminMasterService : IAdminMasterService
{
    private readonly IAdminMasterRepository _repository;

    public AdminMasterService(IAdminMasterRepository repository)
    {
        _repository = repository;
    }

    public Task<IReadOnlyList<SimpleMasterResponse>> GetPropertyTypesAsync(CancellationToken cancellationToken = default) =>
        _repository.GetPropertyTypesAsync(cancellationToken);

    public Task<SimpleMasterResponse> CreatePropertyTypeAsync(UpsertSimpleMasterRequest request, CancellationToken cancellationToken = default) =>
        _repository.CreatePropertyTypeAsync(request, cancellationToken);

    public async Task<SimpleMasterResponse> UpdatePropertyTypeAsync(short id, UpsertSimpleMasterRequest request, CancellationToken cancellationToken = default) =>
        await _repository.UpdatePropertyTypeAsync(id, request, cancellationToken)
        ?? throw new NotFoundException("PropertyType", id);

    public async Task SetPropertyTypeStatusAsync(short id, bool isActive, CancellationToken cancellationToken = default)
    {
        if (!await _repository.SetPropertyTypeStatusAsync(id, isActive, cancellationToken))
            throw new NotFoundException("PropertyType", id);
    }

    public async Task DeletePropertyTypeAsync(short id, CancellationToken cancellationToken = default)
    {
        if (!await _repository.DeletePropertyTypeAsync(id, cancellationToken))
            throw new NotFoundException("PropertyType", id);
    }

    public Task<IReadOnlyList<SimpleMasterResponse>> GetListingTypesAsync(CancellationToken cancellationToken = default) =>
        _repository.GetListingTypesAsync(cancellationToken);

    public Task<SimpleMasterResponse> CreateListingTypeAsync(UpsertSimpleMasterRequest request, CancellationToken cancellationToken = default) =>
        _repository.CreateListingTypeAsync(request, cancellationToken);

    public async Task<SimpleMasterResponse> UpdateListingTypeAsync(short id, UpsertSimpleMasterRequest request, CancellationToken cancellationToken = default) =>
        await _repository.UpdateListingTypeAsync(id, request, cancellationToken)
        ?? throw new NotFoundException("ListingType", id);

    public async Task SetListingTypeStatusAsync(short id, bool isActive, CancellationToken cancellationToken = default)
    {
        if (!await _repository.SetListingTypeStatusAsync(id, isActive, cancellationToken))
            throw new NotFoundException("ListingType", id);
    }

    public async Task DeleteListingTypeAsync(short id, CancellationToken cancellationToken = default)
    {
        if (!await _repository.DeleteListingTypeAsync(id, cancellationToken))
            throw new NotFoundException("ListingType", id);
    }

    public Task<IReadOnlyList<SimpleMasterResponse>> GetPropertyStatusesAsync(CancellationToken cancellationToken = default) =>
        _repository.GetPropertyStatusesAsync(cancellationToken);

    public Task<SimpleMasterResponse> CreatePropertyStatusAsync(UpsertSimpleMasterRequest request, CancellationToken cancellationToken = default) =>
        _repository.CreatePropertyStatusAsync(request, cancellationToken);

    public async Task<SimpleMasterResponse> UpdatePropertyStatusAsync(short id, UpsertSimpleMasterRequest request, CancellationToken cancellationToken = default)
    {
        var existing = await FindPropertyStatusAsync(id, cancellationToken);
        if (IsWorkflowStatus(existing.Code))
        {
            if (!string.Equals(existing.Code, request.Code?.Trim(), StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException(
                    $"The code of '{existing.Name}' can't be changed because the listing approval workflow depends on it. You can still rename it.");
            if (!request.IsActive)
                throw new InvalidOperationException(
                    $"'{existing.Name}' is a core workflow status and must stay active.");
        }

        return await _repository.UpdatePropertyStatusAsync(id, request, cancellationToken)
            ?? throw new NotFoundException("PropertyStatus", id);
    }

    public async Task SetPropertyStatusActiveAsync(short id, bool isActive, CancellationToken cancellationToken = default)
    {
        var existing = await FindPropertyStatusAsync(id, cancellationToken);
        if (!isActive && IsWorkflowStatus(existing.Code))
            throw new InvalidOperationException(
                $"'{existing.Name}' is a core workflow status and must stay active.");

        if (!await _repository.SetPropertyStatusActiveAsync(id, isActive, cancellationToken))
            throw new NotFoundException("PropertyStatus", id);
    }

    public async Task DeletePropertyStatusAsync(short id, CancellationToken cancellationToken = default)
    {
        var existing = await FindPropertyStatusAsync(id, cancellationToken);
        if (IsWorkflowStatus(existing.Code))
            throw new InvalidOperationException(
                $"'{existing.Name}' is a core workflow status and can't be deleted.");

        if (!await _repository.DeletePropertyStatusAsync(id, cancellationToken))
            throw new NotFoundException("PropertyStatus", id);
    }

    public Task<IReadOnlyList<SimpleMasterResponse>> GetApartmentTypesAsync(CancellationToken cancellationToken = default) =>
        _repository.GetApartmentTypesAsync(cancellationToken);

    public Task<SimpleMasterResponse> CreateApartmentTypeAsync(UpsertSimpleMasterRequest request, CancellationToken cancellationToken = default) =>
        _repository.CreateApartmentTypeAsync(request, cancellationToken);

    public async Task<SimpleMasterResponse> UpdateApartmentTypeAsync(short id, UpsertSimpleMasterRequest request, CancellationToken cancellationToken = default) =>
        await _repository.UpdateApartmentTypeAsync(id, request, cancellationToken)
        ?? throw new NotFoundException("ApartmentType", id);

    public async Task SetApartmentTypeStatusAsync(short id, bool isActive, CancellationToken cancellationToken = default)
    {
        if (!await _repository.SetApartmentTypeStatusAsync(id, isActive, cancellationToken))
            throw new NotFoundException("ApartmentType", id);
    }

    public async Task DeleteApartmentTypeAsync(short id, CancellationToken cancellationToken = default)
    {
        if (!await _repository.DeleteApartmentTypeAsync(id, cancellationToken))
            throw new NotFoundException("ApartmentType", id);
    }

    public Task<IReadOnlyList<SimpleMasterResponse>> GetFurnishingTypesAsync(CancellationToken cancellationToken = default) =>
        _repository.GetFurnishingTypesAsync(cancellationToken);

    public Task<SimpleMasterResponse> CreateFurnishingTypeAsync(UpsertSimpleMasterRequest request, CancellationToken cancellationToken = default) =>
        _repository.CreateFurnishingTypeAsync(request, cancellationToken);

    public async Task<SimpleMasterResponse> UpdateFurnishingTypeAsync(short id, UpsertSimpleMasterRequest request, CancellationToken cancellationToken = default) =>
        await _repository.UpdateFurnishingTypeAsync(id, request, cancellationToken)
        ?? throw new NotFoundException("FurnishingType", id);

    public async Task SetFurnishingTypeStatusAsync(short id, bool isActive, CancellationToken cancellationToken = default)
    {
        if (!await _repository.SetFurnishingTypeStatusAsync(id, isActive, cancellationToken))
            throw new NotFoundException("FurnishingType", id);
    }

    public async Task DeleteFurnishingTypeAsync(short id, CancellationToken cancellationToken = default)
    {
        if (!await _repository.DeleteFurnishingTypeAsync(id, cancellationToken))
            throw new NotFoundException("FurnishingType", id);
    }

    public Task<IReadOnlyList<SimpleMasterResponse>> GetViewTypesAsync(CancellationToken cancellationToken = default) =>
        _repository.GetViewTypesAsync(cancellationToken);

    public Task<SimpleMasterResponse> CreateViewTypeAsync(UpsertSimpleMasterRequest request, CancellationToken cancellationToken = default) =>
        _repository.CreateViewTypeAsync(request, cancellationToken);

    public async Task<SimpleMasterResponse> UpdateViewTypeAsync(short id, UpsertSimpleMasterRequest request, CancellationToken cancellationToken = default) =>
        await _repository.UpdateViewTypeAsync(id, request, cancellationToken)
        ?? throw new NotFoundException("ViewType", id);

    public async Task SetViewTypeStatusAsync(short id, bool isActive, CancellationToken cancellationToken = default)
    {
        if (!await _repository.SetViewTypeStatusAsync(id, isActive, cancellationToken))
            throw new NotFoundException("ViewType", id);
    }

    public async Task DeleteViewTypeAsync(short id, CancellationToken cancellationToken = default)
    {
        if (!await _repository.DeleteViewTypeAsync(id, cancellationToken))
            throw new NotFoundException("ViewType", id);
    }

    public Task<IReadOnlyList<OrderedMasterResponse>> GetOwnershipTypesAsync(CancellationToken cancellationToken = default) =>
        _repository.GetOwnershipTypesAsync(cancellationToken);

    public Task<OrderedMasterResponse> CreateOwnershipTypeAsync(UpsertOrderedMasterRequest request, CancellationToken cancellationToken = default) =>
        _repository.CreateOwnershipTypeAsync(request, cancellationToken);

    public async Task<OrderedMasterResponse> UpdateOwnershipTypeAsync(short id, UpsertOrderedMasterRequest request, CancellationToken cancellationToken = default) =>
        await _repository.UpdateOwnershipTypeAsync(id, request, cancellationToken)
        ?? throw new NotFoundException("OwnershipType", id);

    public async Task SetOwnershipTypeStatusAsync(short id, bool isActive, CancellationToken cancellationToken = default)
    {
        if (!await _repository.SetOwnershipTypeStatusAsync(id, isActive, cancellationToken))
            throw new NotFoundException("OwnershipType", id);
    }

    public async Task DeleteOwnershipTypeAsync(short id, CancellationToken cancellationToken = default)
    {
        if (!await _repository.DeleteOwnershipTypeAsync(id, cancellationToken))
            throw new NotFoundException("OwnershipType", id);
    }

    public Task<IReadOnlyList<OrderedMasterResponse>> GetDocumentTypesAsync(CancellationToken cancellationToken = default) =>
        _repository.GetDocumentTypesAsync(cancellationToken);

    public Task<OrderedMasterResponse> CreateDocumentTypeAsync(UpsertOrderedMasterRequest request, CancellationToken cancellationToken = default) =>
        _repository.CreateDocumentTypeAsync(request, cancellationToken);

    public async Task<OrderedMasterResponse> UpdateDocumentTypeAsync(int id, UpsertOrderedMasterRequest request, CancellationToken cancellationToken = default) =>
        await _repository.UpdateDocumentTypeAsync(id, request, cancellationToken)
        ?? throw new NotFoundException("DocumentType", id);

    public async Task SetDocumentTypeStatusAsync(int id, bool isActive, CancellationToken cancellationToken = default)
    {
        if (!await _repository.SetDocumentTypeStatusAsync(id, isActive, cancellationToken))
            throw new NotFoundException("DocumentType", id);
    }

    public async Task DeleteDocumentTypeAsync(int id, CancellationToken cancellationToken = default)
    {
        if (!await _repository.DeleteDocumentTypeAsync(id, cancellationToken))
            throw new NotFoundException("DocumentType", id);
    }

    public Task<IReadOnlyList<CategorizedMasterResponse>> GetFeaturesAsync(CancellationToken cancellationToken = default) =>
        _repository.GetFeaturesAsync(cancellationToken);

    public Task<CategorizedMasterResponse> CreateFeatureAsync(UpsertCategorizedMasterRequest request, CancellationToken cancellationToken = default) =>
        _repository.CreateFeatureAsync(request, cancellationToken);

    public async Task<CategorizedMasterResponse> UpdateFeatureAsync(int id, UpsertCategorizedMasterRequest request, CancellationToken cancellationToken = default) =>
        await _repository.UpdateFeatureAsync(id, request, cancellationToken)
        ?? throw new NotFoundException("Feature", id);

    public async Task SetFeatureStatusAsync(int id, bool isActive, CancellationToken cancellationToken = default)
    {
        if (!await _repository.SetFeatureStatusAsync(id, isActive, cancellationToken))
            throw new NotFoundException("Feature", id);
    }

    public async Task DeleteFeatureAsync(int id, CancellationToken cancellationToken = default)
    {
        if (!await _repository.DeleteFeatureAsync(id, cancellationToken))
            throw new NotFoundException("Feature", id);
    }

    public Task<IReadOnlyList<CategorizedMasterResponse>> GetAmenitiesAsync(CancellationToken cancellationToken = default) =>
        _repository.GetAmenitiesAsync(cancellationToken);

    public Task<CategorizedMasterResponse> CreateAmenityAsync(UpsertCategorizedMasterRequest request, CancellationToken cancellationToken = default) =>
        _repository.CreateAmenityAsync(request, cancellationToken);

    public async Task<CategorizedMasterResponse> UpdateAmenityAsync(int id, UpsertCategorizedMasterRequest request, CancellationToken cancellationToken = default) =>
        await _repository.UpdateAmenityAsync(id, request, cancellationToken)
        ?? throw new NotFoundException("Amenity", id);

    public async Task SetAmenityStatusAsync(int id, bool isActive, CancellationToken cancellationToken = default)
    {
        if (!await _repository.SetAmenityStatusAsync(id, isActive, cancellationToken))
            throw new NotFoundException("Amenity", id);
    }

    public async Task DeleteAmenityAsync(int id, CancellationToken cancellationToken = default)
    {
        if (!await _repository.DeleteAmenityAsync(id, cancellationToken))
            throw new NotFoundException("Amenity", id);
    }

    public Task<IReadOnlyList<AdminCondominiumResponse>> GetCondominiumsAsync(short? districtId = null, CancellationToken cancellationToken = default) =>
        _repository.GetCondominiumsAsync(districtId, cancellationToken);

    public Task<AdminCondominiumResponse> CreateCondominiumAsync(UpsertCondominiumRequest request, CancellationToken cancellationToken = default) =>
        _repository.CreateCondominiumAsync(request, cancellationToken);

    public async Task<AdminCondominiumResponse> UpdateCondominiumAsync(Guid id, UpsertCondominiumRequest request, CancellationToken cancellationToken = default) =>
        await _repository.UpdateCondominiumAsync(id, request, cancellationToken)
        ?? throw new NotFoundException("Condominium", id);

    public async Task SetCondominiumStatusAsync(Guid id, bool isActive, CancellationToken cancellationToken = default)
    {
        if (!await _repository.SetCondominiumStatusAsync(id, isActive, cancellationToken))
            throw new NotFoundException("Condominium", id);
    }

    public async Task DeleteCondominiumAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (!await _repository.DeleteCondominiumAsync(id, cancellationToken))
            throw new NotFoundException("Condominium", id);
    }

    // ------------------------------------------------------------
    // Workflow protection
    // ------------------------------------------------------------

    /// <summary>Status codes the listing/approval/sales workflow matches on in code.</summary>
    private static readonly HashSet<string> WorkflowStatusCodes = new(StringComparer.OrdinalIgnoreCase)
    {
        "DRAFT", "PENDING_APPROVAL", "UNDER_REVIEW", "CHANGES_REQUESTED",
        "PUBLISHED", "REJECTED", "SOLD", "INACTIVE"
    };

    private static bool IsWorkflowStatus(string code) => WorkflowStatusCodes.Contains(code);

    private async Task<SimpleMasterResponse> FindPropertyStatusAsync(short id, CancellationToken cancellationToken)
    {
        var all = await _repository.GetPropertyStatusesAsync(cancellationToken);
        return all.FirstOrDefault(x => x.Id == id)
            ?? throw new NotFoundException("PropertyStatus", id);
    }
}
