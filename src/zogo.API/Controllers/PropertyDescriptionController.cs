using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using zogo.Application.Common;
using zogo.Application.Interfaces.Services;

namespace zogo.API.Controllers;

/// <summary>Saves the listing description, which the app asks for at the end of the form.</summary>
[ApiController]
[Route("api/v1/properties/{propertyId:guid}/description")]
[Authorize]
public sealed class PropertyDescriptionController : ControllerBase
{
    public sealed class SaveDescriptionRequest
    {
        public string? Description { get; set; }
    }

    private readonly INearbyFacilityService _service;

    public PropertyDescriptionController(INearbyFacilityService service) => _service = service;

    [HttpPut]
    public async Task<IActionResult> Save(Guid propertyId, [FromBody] SaveDescriptionRequest request, CancellationToken cancellationToken)
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (!Guid.TryParse(raw, out var userId)) return Unauthorized();
        try
        {
            await _service.SaveDescriptionAsync(userId, propertyId, request?.Description, cancellationToken);
            return Ok(ApiResponse<object>.Ok(new { saved = true }));
        }
        catch (KeyNotFoundException ex) { return NotFound(ApiResponse<object>.Fail(ex.Message)); }
        catch (UnauthorizedAccessException ex) { return StatusCode(403, ApiResponse<object>.Fail(ex.Message)); }
        catch (InvalidOperationException ex) { return Conflict(ApiResponse<object>.Fail(ex.Message)); }
        catch (ArgumentException ex) { return BadRequest(ApiResponse<object>.Fail(ex.Message)); }
    }
}
