using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using zogo.Application.Common;
using zogo.Application.DTOs.Admin;
using zogo.Application.Exceptions;
using zogo.Application.Interfaces.Services;

namespace zogo.API.Controllers;

[ApiController]
[zogo.API.Filters.InvalidatesLookups]
[Route("api/v1/admin/masters")]
[Authorize(Roles = "ADM,Admin")]
public sealed class AdminMastersController : ControllerBase
{
    private readonly IAdminMasterService _masterService;

    public AdminMastersController(IAdminMasterService masterService)
    {
        _masterService = masterService;
    }

    // ------------------------------------------------------------
    // Property Types
    // ------------------------------------------------------------

    [HttpGet("property-types")]
    public async Task<IActionResult> GetPropertyTypes(CancellationToken ct) =>
        Ok(ApiResponse<IReadOnlyList<SimpleMasterResponse>>.Ok(await _masterService.GetPropertyTypesAsync(ct)));

    [HttpPost("property-types")]
    public Task<IActionResult> CreatePropertyType([FromBody] UpsertSimpleMasterRequest req, CancellationToken ct) =>
        ExecuteAsync(() => _masterService.CreatePropertyTypeAsync(req, ct), "Property type created.", created: true);

    [HttpPut("property-types/{id:int}")]
    public Task<IActionResult> UpdatePropertyType(short id, [FromBody] UpsertSimpleMasterRequest req, CancellationToken ct) =>
        ExecuteAsync(() => _masterService.UpdatePropertyTypeAsync(id, req, ct), "Property type updated.");

    [HttpPatch("property-types/{id:int}/status")]
    public Task<IActionResult> SetPropertyTypeStatus(short id, [FromBody] SetMasterStatusRequest req, CancellationToken ct) =>
        ExecuteActionAsync(() => _masterService.SetPropertyTypeStatusAsync(id, req.IsActive, ct), "Property type status updated.");

    [HttpDelete("property-types/{id:int}")]
    public Task<IActionResult> DeletePropertyType(short id, CancellationToken ct) =>
        ExecuteActionAsync(() => _masterService.DeletePropertyTypeAsync(id, ct), "Property type deleted.");

    // ------------------------------------------------------------
    // Listing Types
    // ------------------------------------------------------------

    [HttpGet("listing-types")]
    public async Task<IActionResult> GetListingTypes(CancellationToken ct) =>
        Ok(ApiResponse<IReadOnlyList<SimpleMasterResponse>>.Ok(await _masterService.GetListingTypesAsync(ct)));

    [HttpPost("listing-types")]
    public Task<IActionResult> CreateListingType([FromBody] UpsertSimpleMasterRequest req, CancellationToken ct) =>
        ExecuteAsync(() => _masterService.CreateListingTypeAsync(req, ct), "Listing type created.", created: true);

    [HttpPut("listing-types/{id:int}")]
    public Task<IActionResult> UpdateListingType(short id, [FromBody] UpsertSimpleMasterRequest req, CancellationToken ct) =>
        ExecuteAsync(() => _masterService.UpdateListingTypeAsync(id, req, ct), "Listing type updated.");

    [HttpPatch("listing-types/{id:int}/status")]
    public Task<IActionResult> SetListingTypeStatus(short id, [FromBody] SetMasterStatusRequest req, CancellationToken ct) =>
        ExecuteActionAsync(() => _masterService.SetListingTypeStatusAsync(id, req.IsActive, ct), "Listing type status updated.");

    [HttpDelete("listing-types/{id:int}")]
    public Task<IActionResult> DeleteListingType(short id, CancellationToken ct) =>
        ExecuteActionAsync(() => _masterService.DeleteListingTypeAsync(id, ct), "Listing type deleted.");

    // ------------------------------------------------------------
    // Property Statuses
    // ------------------------------------------------------------

    [HttpGet("property-statuses")]
    public async Task<IActionResult> GetPropertyStatuses(CancellationToken ct) =>
        Ok(ApiResponse<IReadOnlyList<SimpleMasterResponse>>.Ok(await _masterService.GetPropertyStatusesAsync(ct)));

    [HttpPost("property-statuses")]
    public Task<IActionResult> CreatePropertyStatus([FromBody] UpsertSimpleMasterRequest req, CancellationToken ct) =>
        ExecuteAsync(() => _masterService.CreatePropertyStatusAsync(req, ct), "Property status created.", created: true);

    [HttpPut("property-statuses/{id:int}")]
    public Task<IActionResult> UpdatePropertyStatus(short id, [FromBody] UpsertSimpleMasterRequest req, CancellationToken ct) =>
        ExecuteAsync(() => _masterService.UpdatePropertyStatusAsync(id, req, ct), "Property status updated.");

    [HttpPatch("property-statuses/{id:int}/status")]
    public Task<IActionResult> SetPropertyStatusActive(short id, [FromBody] SetMasterStatusRequest req, CancellationToken ct) =>
        ExecuteActionAsync(() => _masterService.SetPropertyStatusActiveAsync(id, req.IsActive, ct), "Property status updated.");

    [HttpDelete("property-statuses/{id:int}")]
    public Task<IActionResult> DeletePropertyStatus(short id, CancellationToken ct) =>
        ExecuteActionAsync(() => _masterService.DeletePropertyStatusAsync(id, ct), "Property status deleted.");

    // ------------------------------------------------------------
    // Apartment Types
    // ------------------------------------------------------------

    [HttpGet("apartment-types")]
    public async Task<IActionResult> GetApartmentTypes(CancellationToken ct) =>
        Ok(ApiResponse<IReadOnlyList<SimpleMasterResponse>>.Ok(await _masterService.GetApartmentTypesAsync(ct)));

    [HttpPost("apartment-types")]
    public Task<IActionResult> CreateApartmentType([FromBody] UpsertSimpleMasterRequest req, CancellationToken ct) =>
        ExecuteAsync(() => _masterService.CreateApartmentTypeAsync(req, ct), "Apartment type created.", created: true);

    [HttpPut("apartment-types/{id:int}")]
    public Task<IActionResult> UpdateApartmentType(short id, [FromBody] UpsertSimpleMasterRequest req, CancellationToken ct) =>
        ExecuteAsync(() => _masterService.UpdateApartmentTypeAsync(id, req, ct), "Apartment type updated.");

    [HttpPatch("apartment-types/{id:int}/status")]
    public Task<IActionResult> SetApartmentTypeStatus(short id, [FromBody] SetMasterStatusRequest req, CancellationToken ct) =>
        ExecuteActionAsync(() => _masterService.SetApartmentTypeStatusAsync(id, req.IsActive, ct), "Apartment type status updated.");

    [HttpDelete("apartment-types/{id:int}")]
    public Task<IActionResult> DeleteApartmentType(short id, CancellationToken ct) =>
        ExecuteActionAsync(() => _masterService.DeleteApartmentTypeAsync(id, ct), "Apartment type deleted.");

    // ------------------------------------------------------------
    // Furnishing Types
    // ------------------------------------------------------------

    [HttpGet("furnishing-types")]
    public async Task<IActionResult> GetFurnishingTypes(CancellationToken ct) =>
        Ok(ApiResponse<IReadOnlyList<SimpleMasterResponse>>.Ok(await _masterService.GetFurnishingTypesAsync(ct)));

    [HttpPost("furnishing-types")]
    public Task<IActionResult> CreateFurnishingType([FromBody] UpsertSimpleMasterRequest req, CancellationToken ct) =>
        ExecuteAsync(() => _masterService.CreateFurnishingTypeAsync(req, ct), "Furnishing type created.", created: true);

    [HttpPut("furnishing-types/{id:int}")]
    public Task<IActionResult> UpdateFurnishingType(short id, [FromBody] UpsertSimpleMasterRequest req, CancellationToken ct) =>
        ExecuteAsync(() => _masterService.UpdateFurnishingTypeAsync(id, req, ct), "Furnishing type updated.");

    [HttpPatch("furnishing-types/{id:int}/status")]
    public Task<IActionResult> SetFurnishingTypeStatus(short id, [FromBody] SetMasterStatusRequest req, CancellationToken ct) =>
        ExecuteActionAsync(() => _masterService.SetFurnishingTypeStatusAsync(id, req.IsActive, ct), "Furnishing type status updated.");

    [HttpDelete("furnishing-types/{id:int}")]
    public Task<IActionResult> DeleteFurnishingType(short id, CancellationToken ct) =>
        ExecuteActionAsync(() => _masterService.DeleteFurnishingTypeAsync(id, ct), "Furnishing type deleted.");

    // ------------------------------------------------------------
    // View Types
    // ------------------------------------------------------------

    [HttpGet("view-types")]
    public async Task<IActionResult> GetViewTypes(CancellationToken ct) =>
        Ok(ApiResponse<IReadOnlyList<SimpleMasterResponse>>.Ok(await _masterService.GetViewTypesAsync(ct)));

    [HttpPost("view-types")]
    public Task<IActionResult> CreateViewType([FromBody] UpsertSimpleMasterRequest req, CancellationToken ct) =>
        ExecuteAsync(() => _masterService.CreateViewTypeAsync(req, ct), "View type created.", created: true);

    [HttpPut("view-types/{id:int}")]
    public Task<IActionResult> UpdateViewType(short id, [FromBody] UpsertSimpleMasterRequest req, CancellationToken ct) =>
        ExecuteAsync(() => _masterService.UpdateViewTypeAsync(id, req, ct), "View type updated.");

    [HttpPatch("view-types/{id:int}/status")]
    public Task<IActionResult> SetViewTypeStatus(short id, [FromBody] SetMasterStatusRequest req, CancellationToken ct) =>
        ExecuteActionAsync(() => _masterService.SetViewTypeStatusAsync(id, req.IsActive, ct), "View type status updated.");

    [HttpDelete("view-types/{id:int}")]
    public Task<IActionResult> DeleteViewType(short id, CancellationToken ct) =>
        ExecuteActionAsync(() => _masterService.DeleteViewTypeAsync(id, ct), "View type deleted.");

    // ------------------------------------------------------------
    // Ownership Types
    // ------------------------------------------------------------

    [HttpGet("ownership-types")]
    public async Task<IActionResult> GetOwnershipTypes(CancellationToken ct) =>
        Ok(ApiResponse<IReadOnlyList<OrderedMasterResponse>>.Ok(await _masterService.GetOwnershipTypesAsync(ct)));

    [HttpPost("ownership-types")]
    public Task<IActionResult> CreateOwnershipType([FromBody] UpsertOrderedMasterRequest req, CancellationToken ct) =>
        ExecuteAsync(() => _masterService.CreateOwnershipTypeAsync(req, ct), "Ownership type created.", created: true);

    [HttpPut("ownership-types/{id:int}")]
    public Task<IActionResult> UpdateOwnershipType(short id, [FromBody] UpsertOrderedMasterRequest req, CancellationToken ct) =>
        ExecuteAsync(() => _masterService.UpdateOwnershipTypeAsync(id, req, ct), "Ownership type updated.");

    [HttpPatch("ownership-types/{id:int}/status")]
    public Task<IActionResult> SetOwnershipTypeStatus(short id, [FromBody] SetMasterStatusRequest req, CancellationToken ct) =>
        ExecuteActionAsync(() => _masterService.SetOwnershipTypeStatusAsync(id, req.IsActive, ct), "Ownership type status updated.");

    [HttpDelete("ownership-types/{id:int}")]
    public Task<IActionResult> DeleteOwnershipType(short id, CancellationToken ct) =>
        ExecuteActionAsync(() => _masterService.DeleteOwnershipTypeAsync(id, ct), "Ownership type deleted.");

    // ------------------------------------------------------------
    // Document Types
    // ------------------------------------------------------------

    [HttpGet("document-types")]
    public async Task<IActionResult> GetDocumentTypes(CancellationToken ct) =>
        Ok(ApiResponse<IReadOnlyList<OrderedMasterResponse>>.Ok(await _masterService.GetDocumentTypesAsync(ct)));

    [HttpPost("document-types")]
    public Task<IActionResult> CreateDocumentType([FromBody] UpsertOrderedMasterRequest req, CancellationToken ct) =>
        ExecuteAsync(() => _masterService.CreateDocumentTypeAsync(req, ct), "Document type created.", created: true);

    [HttpPut("document-types/{id:int}")]
    public Task<IActionResult> UpdateDocumentType(int id, [FromBody] UpsertOrderedMasterRequest req, CancellationToken ct) =>
        ExecuteAsync(() => _masterService.UpdateDocumentTypeAsync(id, req, ct), "Document type updated.");

    [HttpPatch("document-types/{id:int}/status")]
    public Task<IActionResult> SetDocumentTypeStatus(int id, [FromBody] SetMasterStatusRequest req, CancellationToken ct) =>
        ExecuteActionAsync(() => _masterService.SetDocumentTypeStatusAsync(id, req.IsActive, ct), "Document type status updated.");

    [HttpDelete("document-types/{id:int}")]
    public Task<IActionResult> DeleteDocumentType(int id, CancellationToken ct) =>
        ExecuteActionAsync(() => _masterService.DeleteDocumentTypeAsync(id, ct), "Document type deleted.");

    // ------------------------------------------------------------
    // Features
    // ------------------------------------------------------------

    [HttpGet("features")]
    public async Task<IActionResult> GetFeatures(CancellationToken ct) =>
        Ok(ApiResponse<IReadOnlyList<CategorizedMasterResponse>>.Ok(await _masterService.GetFeaturesAsync(ct)));

    [HttpPost("features")]
    public Task<IActionResult> CreateFeature([FromBody] UpsertCategorizedMasterRequest req, CancellationToken ct) =>
        ExecuteAsync(() => _masterService.CreateFeatureAsync(req, ct), "Feature created.", created: true);

    [HttpPut("features/{id:int}")]
    public Task<IActionResult> UpdateFeature(int id, [FromBody] UpsertCategorizedMasterRequest req, CancellationToken ct) =>
        ExecuteAsync(() => _masterService.UpdateFeatureAsync(id, req, ct), "Feature updated.");

    [HttpPatch("features/{id:int}/status")]
    public Task<IActionResult> SetFeatureStatus(int id, [FromBody] SetMasterStatusRequest req, CancellationToken ct) =>
        ExecuteActionAsync(() => _masterService.SetFeatureStatusAsync(id, req.IsActive, ct), "Feature status updated.");

    [HttpDelete("features/{id:int}")]
    public Task<IActionResult> DeleteFeature(int id, CancellationToken ct) =>
        ExecuteActionAsync(() => _masterService.DeleteFeatureAsync(id, ct), "Feature deleted.");

    // ------------------------------------------------------------
    // Amenities
    // ------------------------------------------------------------

    [HttpGet("amenities")]
    public async Task<IActionResult> GetAmenities(CancellationToken ct) =>
        Ok(ApiResponse<IReadOnlyList<CategorizedMasterResponse>>.Ok(await _masterService.GetAmenitiesAsync(ct)));

    [HttpPost("amenities")]
    public Task<IActionResult> CreateAmenity([FromBody] UpsertCategorizedMasterRequest req, CancellationToken ct) =>
        ExecuteAsync(() => _masterService.CreateAmenityAsync(req, ct), "Amenity created.", created: true);

    [HttpPut("amenities/{id:int}")]
    public Task<IActionResult> UpdateAmenity(int id, [FromBody] UpsertCategorizedMasterRequest req, CancellationToken ct) =>
        ExecuteAsync(() => _masterService.UpdateAmenityAsync(id, req, ct), "Amenity updated.");

    [HttpPatch("amenities/{id:int}/status")]
    public Task<IActionResult> SetAmenityStatus(int id, [FromBody] SetMasterStatusRequest req, CancellationToken ct) =>
        ExecuteActionAsync(() => _masterService.SetAmenityStatusAsync(id, req.IsActive, ct), "Amenity status updated.");

    [HttpDelete("amenities/{id:int}")]
    public Task<IActionResult> DeleteAmenity(int id, CancellationToken ct) =>
        ExecuteActionAsync(() => _masterService.DeleteAmenityAsync(id, ct), "Amenity deleted.");

    // ------------------------------------------------------------
    // Condominiums
    // ------------------------------------------------------------

    [HttpGet("condominiums")]
    public async Task<IActionResult> GetCondominiums([FromQuery] short? districtId, CancellationToken ct) =>
        Ok(ApiResponse<IReadOnlyList<AdminCondominiumResponse>>.Ok(await _masterService.GetCondominiumsAsync(districtId, ct)));

    [HttpPost("condominiums")]
    public Task<IActionResult> CreateCondominium([FromBody] UpsertCondominiumRequest req, CancellationToken ct) =>
        ExecuteAsync(() => _masterService.CreateCondominiumAsync(req, ct), "Condominium created.", created: true);

    [HttpPut("condominiums/{id:guid}")]
    public Task<IActionResult> UpdateCondominium(Guid id, [FromBody] UpsertCondominiumRequest req, CancellationToken ct) =>
        ExecuteAsync(() => _masterService.UpdateCondominiumAsync(id, req, ct), "Condominium updated.");

    [HttpPatch("condominiums/{id:guid}/status")]
    public Task<IActionResult> SetCondominiumStatus(Guid id, [FromBody] SetMasterStatusRequest req, CancellationToken ct) =>
        ExecuteActionAsync(() => _masterService.SetCondominiumStatusAsync(id, req.IsActive, ct), "Condominium status updated.");

    [HttpDelete("condominiums/{id:guid}")]
    public Task<IActionResult> DeleteCondominium(Guid id, CancellationToken ct) =>
        ExecuteActionAsync(() => _masterService.DeleteCondominiumAsync(id, ct), "Condominium deleted.");

    // ------------------------------------------------------------
    // Shared Exception Mapping Helpers
    // ------------------------------------------------------------

    private async Task<IActionResult> ExecuteAsync<T>(
        Func<Task<T>> action,
        string successMessage,
        bool created = false)
    {
        try
        {
            var result = await action();
            return created
                ? StatusCode(StatusCodes.Status201Created, ApiResponse<T>.Ok(result, successMessage))
                : Ok(ApiResponse<T>.Ok(result, successMessage));
        }
        catch (NotFoundException ex)
        {
            return NotFound(ApiResponse.Fail(ex.ToUserMessage()));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ApiResponse.Fail(ex.ToUserMessage()));
        }
        catch (InvalidOperationException ex) when (!ex.IsInfrastructureFailure())
        {
            return Conflict(ApiResponse.Fail(ex.ToUserMessage()));
        }
    }

    private async Task<IActionResult> ExecuteActionAsync(
        Func<Task> action,
        string successMessage)
    {
        try
        {
            await action();
            return Ok(ApiResponse<string>.Ok(successMessage));
        }
        catch (NotFoundException ex)
        {
            return NotFound(ApiResponse.Fail(ex.ToUserMessage()));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ApiResponse.Fail(ex.ToUserMessage()));
        }
        catch (InvalidOperationException ex) when (!ex.IsInfrastructureFailure())
        {
            return Conflict(ApiResponse.Fail(ex.ToUserMessage()));
        }
    }
}
