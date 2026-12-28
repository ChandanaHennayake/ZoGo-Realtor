using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using zogo.Application.Common;
using zogo.Application.DTOs.Buyer;
using zogo.Application.Interfaces.Services;

namespace zogo.API.Controllers;

[ApiController]
[Route("api/v1/buyer/property-interactions")]
[Authorize]
public sealed class BuyerPropertyInteractionController : ControllerBase
{
    private readonly IBuyerPropertyInteractionService _interactionService;
    private readonly IPropertyLifecycleService _lifecycle;

    private readonly IAgentService _agentService;

    public BuyerPropertyInteractionController(
        IBuyerPropertyInteractionService interactionService,
        IPropertyLifecycleService lifecycle,
        IAgentService agentService)
    {
        _interactionService = interactionService;
        _lifecycle = lifecycle;
        _agentService = agentService;
    }

    /// <summary>The signed-in explorer's own deals: visits, documents, offers and purchases.</summary>
    [HttpGet("my-deals")]
    public async Task<IActionResult> GetMyDeals(CancellationToken cancellationToken)
    {
        var buyerId = GetUserId();
        if (buyerId is null)
            return Unauthorized();
        var result = await _agentService.GetBuyerDealsAsync(buyerId.Value, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<zogo.Application.DTOs.Agent.AgentDealResponse>>.Ok(result));
    }

    [HttpPost("{propertyId:guid}")]
    public async Task<IActionResult> SetInteractionStatus(
        Guid propertyId,
        [FromBody] BuyerPropertyInteractionRequest request,
        CancellationToken cancellationToken)
    {
        var buyerId = GetUserId();
        if (buyerId is null)
            return Unauthorized();

        try
        {
            var result = await _interactionService.SetInteractionStatusAsync(
                buyerId.Value,
                propertyId,
                request.Status,
                cancellationToken);

            return Ok(ApiResponse<BuyerPropertyInteractionResponse>.Ok(result, "Interaction status updated successfully."));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse.Fail(ex.ToUserMessage()));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse.Fail(ex.ToUserMessage()));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ApiResponse.Fail(ex.ToUserMessage()));
        }
    }

    [HttpPut("{propertyId:guid}")]
    public async Task<IActionResult> UpdateInteractionStatus(
        Guid propertyId,
        [FromBody] BuyerPropertyInteractionRequest request,
        CancellationToken cancellationToken)
    {
        var buyerId = GetUserId();
        if (buyerId is null)
            return Unauthorized();

        try
        {
            var result = await _interactionService.SetInteractionStatusAsync(
                buyerId.Value,
                propertyId,
                request.Status,
                cancellationToken);

            return Ok(ApiResponse<BuyerPropertyInteractionResponse>.Ok(result, "Interaction status updated successfully."));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse.Fail(ex.ToUserMessage()));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse.Fail(ex.ToUserMessage()));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ApiResponse.Fail(ex.ToUserMessage()));
        }
    }

    [HttpPut("{propertyId:guid}/documents-request")]
    [Authorize(Roles = "AGT,ADM,Admin")]
    public async Task<IActionResult> RequestDocuments(
        Guid propertyId,
        CancellationToken cancellationToken)
    {
        var buyerId = GetUserId();
        if (buyerId is null)
            return Unauthorized();

        try
        {
            var result = await _interactionService.RequestDocumentsAsync(
                buyerId.Value,
                propertyId,
                cancellationToken);

            return Ok(ApiResponse<BuyerPropertyInteractionResponse>.Ok(result, "Documents requested successfully."));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse.Fail(ex.ToUserMessage()));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse.Fail(ex.ToUserMessage()));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ApiResponse.Fail(ex.ToUserMessage()));
        }
    }

    [HttpGet("{propertyId:guid}")]
    public async Task<IActionResult> GetInteractionStatus(
        Guid propertyId,
        CancellationToken cancellationToken)
    {
        var buyerId = GetUserId();
        if (buyerId is null)
            return Unauthorized();

        var result = await _interactionService.GetInteractionAsync(
            buyerId.Value,
            propertyId,
            cancellationToken);

        if (result is null)
            return NotFound(ApiResponse.Fail("No interaction recorded for this property."));

        return Ok(ApiResponse<BuyerPropertyInteractionResponse>.Ok(result));
    }

    /// <summary>Older route kept for compatibility; same rules as POST api/v1/agent/properties/{id}/mark-sold.</summary>
    [HttpPut("{propertyId:guid}/sold")]
    [Authorize(Roles = "AGT")]
    public async Task<IActionResult> MarkSold(
        Guid propertyId,
        [FromBody] MarkSoldRequest? request,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null)
            return Unauthorized();

        try
        {
            var result = await _lifecycle.MarkSoldByAgentAsync(
                userId.Value,
                propertyId,
                request?.BuyerId,
                request?.SalePrice,
                cancellationToken);

            return Ok(ApiResponse<PropertyLifecycleResult>.Ok(result, "Property marked as sold successfully."));
        }
        catch (zogo.Application.Exceptions.NotFoundException)
        {
            return NotFound(ApiResponse.Fail("This property wasn't found or has already been removed."));
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, ApiResponse.Fail(ex.Message));
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(ApiResponse.Fail(ex.ToUserMessage()));
        }
    }

    [HttpPut("{propertyId:guid}/reject")]
    [Authorize(Roles = "AGT,ADM,Admin")]
    public async Task<IActionResult> RejectInquiry(
        Guid propertyId,
        [FromBody] RejectInquiryRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null)
            return Unauthorized();

        if (string.IsNullOrWhiteSpace(request?.Reason))
            return BadRequest(ApiResponse.Fail("A rejection reason is required."));

        try
        {
            var result = await _interactionService.RejectInquiryAsync(
                userId.Value,
                propertyId,
                request.BuyerId,
                request.Reason,
                cancellationToken);

            return Ok(ApiResponse<BuyerPropertyInteractionResponse>.Ok(result, "Inquiry rejected successfully."));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse.Fail(ex.ToUserMessage()));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ApiResponse.Fail(ex.ToUserMessage()));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse.Fail(ex.ToUserMessage()));
        }
    }

    [HttpPut("{propertyId:guid}/cancel")]
    public async Task<IActionResult> CancelInquiry(
        Guid propertyId,
        [FromBody] CancelInquiryRequest? request,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null)
            return Unauthorized();

        try
        {
            var result = await _interactionService.CancelInquiryAsync(
                userId.Value,
                propertyId,
                request?.BuyerId,
                request?.Reason,
                cancellationToken);

            return Ok(ApiResponse<BuyerPropertyInteractionResponse>.Ok(result, "Inquiry cancelled successfully."));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse.Fail(ex.ToUserMessage()));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse.Fail(ex.ToUserMessage()));
        }
    }

    private Guid? GetUserId()
    {
        var userIdClaim =
            User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub");

        return Guid.TryParse(userIdClaim, out var userId)
            ? userId
            : null;
    }
}
