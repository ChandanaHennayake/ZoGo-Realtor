using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using zogo.Application.Common;
using zogo.Application.Exceptions;
using zogo.Application.Interfaces.Services;

namespace zogo.API.Controllers;

public sealed class MarkPropertySoldRequest
{
    /// <summary>Optional: the buyer who bought it (closes their inquiry as Sold).</summary>
    public Guid? BuyerId { get; set; }

    /// <summary>Needed only when no offer was made for this buyer: it is recorded as the accepted offer.</summary>
    public decimal? SalePrice { get; set; }
}

/// <summary>Shared 403/404/409 mapping for property lifecycle actions.</summary>
public abstract class PropertyLifecycleControllerBase : ControllerBase
{
    protected Guid? CurrentUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(raw, out var id) ? id : null;
    }

    protected async Task<IActionResult> Run(Func<Task<PropertyLifecycleResult>> action, string message)
    {
        try
        {
            return Ok(ApiResponse<PropertyLifecycleResult>.Ok(await action(), message));
        }
        catch (NotFoundException)
        {
            return NotFound(ApiResponse.Fail("This property wasn't found or has already been removed."));
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, ApiResponse.Fail(ex.Message));
        }
        catch (InvalidOperationException ex) when (!ex.IsInfrastructureFailure())
        {
            return Conflict(ApiResponse.Fail(ex.ToUserMessage()));
        }
    }
}

/// <summary>Agent only: mark a property in the agent's district as sold. Other roles get 403.</summary>
[ApiController]
[Route("api/v1/agent/properties")]
[Authorize(Roles = "AGT")]
public sealed class AgentPropertyStatusController : PropertyLifecycleControllerBase
{
    private readonly IPropertyLifecycleService _lifecycle;

    public AgentPropertyStatusController(IPropertyLifecycleService lifecycle) => _lifecycle = lifecycle;

    [HttpPost("{propertyId:guid}/mark-sold")]
    public Task<IActionResult> MarkSold(Guid propertyId, [FromBody] MarkPropertySoldRequest? request, CancellationToken cancellationToken)
    {
        var userId = CurrentUserId();
        if (userId is null)
            return Task.FromResult<IActionResult>(Unauthorized());
        return Run(() => _lifecycle.MarkSoldByAgentAsync(userId.Value, propertyId, request?.BuyerId, request?.SalePrice, cancellationToken),
            "Property marked as sold. It's now hidden from public listings.");
    }
}

/// <summary>Seller only: remove (soft-delete) one of the seller's own properties. Other roles get 403.</summary>
[ApiController]
[Route("api/v1/seller/properties")]
[Authorize(Roles = "SEL")]
public sealed class SellerPropertyRemovalController : PropertyLifecycleControllerBase
{
    private readonly IPropertyLifecycleService _lifecycle;

    public SellerPropertyRemovalController(IPropertyLifecycleService lifecycle) => _lifecycle = lifecycle;

    [HttpDelete("{propertyId:guid}")]
    public Task<IActionResult> Remove(Guid propertyId, CancellationToken cancellationToken)
    {
        var userId = CurrentUserId();
        if (userId is null)
            return Task.FromResult<IActionResult>(Unauthorized());
        return Run(() => _lifecycle.RemoveBySellerAsync(userId.Value, propertyId, cancellationToken),
            "Property removed. It's no longer visible anywhere in ZoGo.");
    }
}
