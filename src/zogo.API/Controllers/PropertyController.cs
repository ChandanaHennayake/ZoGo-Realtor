using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using zogo.Application.DTOs.Properties;
using zogo.Application.Interfaces.Services;

namespace zogo.API.Controllers;

[ApiController]
[Route("api/v1/properties")]
[Authorize]
public sealed class PropertyController : ControllerBase
{
    private readonly IPropertyService _propertyService;

    private readonly zogo.Application.Interfaces.Services.IPropertyLifecycleService _lifecycle;

    public PropertyController(
        IPropertyService propertyService,
        zogo.Application.Interfaces.Services.IPropertyLifecycleService lifecycle)
    {
        _propertyService = propertyService;
        _lifecycle = lifecycle;
    }

    [HttpPost]
    public async Task<IActionResult> CreateDraft(
        [FromBody] CreatePropertyRequest request,
        CancellationToken cancellationToken)
    {
      
      

        var userIdClaim =
          User.FindFirstValue(ClaimTypes.NameIdentifier)
          ?? User.FindFirstValue("sub");

        if (!Guid.TryParse(userIdClaim, out var userId))
        {
            return Unauthorized();
        }


        var result =
            await _propertyService.CreateDraftAsync(
                userId,
                request,
                cancellationToken);

        return Created(
            $"/api/v1/properties/{result.PropertyId}",
            result);
    }



    [HttpGet("next-reference-no")]
    [AllowAnonymous]
    public async Task<IActionResult> GetNextReferenceNo([FromQuery] short? propertyTypeId, CancellationToken cancellationToken)
    {
        var refNo = await _propertyService.GetNextReferenceNoAsync(propertyTypeId, cancellationToken);
        return Ok(new { referenceNo = refNo });
    }

    [HttpGet("{propertyId:guid}")]
    public async Task<IActionResult> GetById(
    Guid propertyId,
    CancellationToken cancellationToken)
    {
        var result = await _propertyService.GetByIdAsync(
            propertyId,
            cancellationToken);

        if (result is null) return NotFound();

        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        var isPrivileged =
            (Guid.TryParse(userIdClaim, out var callerId) && callerId == result.OwnerUserId) ||
            User.IsInRole("ADM") ||
            User.IsInRole("Admin") ||
            User.IsInRole("AGT");

        // Buyers may only open published listings (not drafts, sold or under review).
        if (!isPrivileged && result.Status != 2)
            return NotFound();

        if (!isPrivileged)
        {
            result.DocumentRequests = [];
            result.FinalOffers = [];
        }

        return Ok(result);
    }

    [HttpGet("my")]
    public async Task<IActionResult> GetMyProperties(
    CancellationToken cancellationToken)
    {
        var userIdClaim =
            User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub");

        if (!Guid.TryParse(userIdClaim, out var userId))
        {
            return Unauthorized();
        }

        var result = await _propertyService.GetMyPropertiesAsync(
            userId,
            cancellationToken);

        return Ok(result);
    }

    [HttpPost("{propertyId:guid}/publish")]
    public async Task<IActionResult> Publish(
        Guid propertyId,
        CancellationToken cancellationToken)
    {
        var userIdClaim =
            User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub");

        if (!Guid.TryParse(userIdClaim, out var userId))
        {
            return Unauthorized();
        }

        var published = await _propertyService.PublishAsync(
            userId,
            propertyId,
            cancellationToken);

        if (!published)
            return NotFound();

        return Ok(new { message = "Property published successfully" });
    }

    [HttpPost("{propertyId:guid}/submit")]
    public async Task<IActionResult> Submit(
        Guid propertyId,
        CancellationToken cancellationToken)
    {
        var userIdClaim =
            User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub");

        if (!Guid.TryParse(userIdClaim, out var userId))
        {
            return Unauthorized();
        }

        try
        {
            var submitted = await _propertyService.SubmitAsync(
                userId,
                propertyId,
                cancellationToken);

            if (!submitted)
                return NotFound();

            return Ok(new { message = "Property submitted for approval successfully" });
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.ToUserMessage() });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.ToUserMessage() });
        }
    }

    [HttpDelete("{propertyId:guid}")]
    public async Task<IActionResult> Delete(
        Guid propertyId,
        CancellationToken cancellationToken)
    {
        var userIdClaim =
            User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub");

        if (!Guid.TryParse(userIdClaim, out var userId))
        {
            return Unauthorized();
        }

        try
        {
            // Same owner check + audit log as DELETE api/v1/seller/properties/{id}.
            await _lifecycle.RemoveBySellerAsync(userId, propertyId, cancellationToken);
            return Ok(new { message = "Property removed successfully" });
        }
        catch (zogo.Application.Exceptions.NotFoundException)
        {
            return NotFound();
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    [HttpPut("{propertyId:guid}")]
    public async Task<IActionResult> Update(
    Guid propertyId,
    [FromBody] UpdatePropertyRequest request,
    CancellationToken cancellationToken)
    {
        var userIdClaim =
            User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub");

        if (!Guid.TryParse(userIdClaim, out var userId))
        {
            return Unauthorized();
        }

        try
        {
            var updated = await _propertyService.UpdateAsync(
                userId,
                propertyId,
                request,
                cancellationToken);

            if (!updated)
                return NotFound();

            return NoContent();
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new
            {
                message = ex.ToUserMessage()
            });
        }
    }

}