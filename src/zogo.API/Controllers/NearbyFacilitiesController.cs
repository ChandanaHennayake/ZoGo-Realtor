using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using zogo.Application.Common;
using zogo.Application.DTOs.Properties.Nearby;
using zogo.Application.Interfaces.Services;

namespace zogo.API.Controllers;

/// <summary>Schools, hospitals, banks … near a listing, with a 1 / 2 / 5 km distance.</summary>
[ApiController]
[Route("api/v1/properties/{propertyId:guid}/nearby-facilities")]
[Authorize]
public sealed class NearbyFacilitiesController : ControllerBase
{
    private readonly INearbyFacilityService _service;

    public NearbyFacilitiesController(INearbyFacilityService service) => _service = service;

    [HttpGet]
    public async Task<IActionResult> Get(Guid propertyId, CancellationToken cancellationToken)
        => Ok(ApiResponse<IReadOnlyList<NearbyFacilityItem>>.Ok(await _service.GetAsync(propertyId, cancellationToken)));

    [HttpPut]
    public async Task<IActionResult> Save(Guid propertyId, [FromBody] SaveNearbyFacilitiesRequest request, CancellationToken cancellationToken)
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (!Guid.TryParse(raw, out var userId)) return Unauthorized();
        try
        {
            var saved = await _service.SaveAsync(userId, propertyId, request?.Items ?? new(), cancellationToken);
            return Ok(ApiResponse<IReadOnlyList<NearbyFacilityItem>>.Ok(saved));
        }
        catch (KeyNotFoundException ex) { return NotFound(ApiResponse<object>.Fail(ex.Message)); }
        catch (UnauthorizedAccessException ex) { return StatusCode(403, ApiResponse<object>.Fail(ex.Message)); }
        catch (InvalidOperationException ex) { return Conflict(ApiResponse<object>.Fail(ex.Message)); }
        catch (ArgumentException ex) { return BadRequest(ApiResponse<object>.Fail(ex.Message)); }
    }
}
