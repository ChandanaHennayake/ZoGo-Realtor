using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using zogo.Application.Common;
using zogo.Application.DTOs.Agent;
using zogo.Application.DTOs.Buyer;
using zogo.Application.Exceptions;
using zogo.Application.Interfaces.Services;

namespace zogo.API.Controllers;

[ApiController]
[Route("api/v1/agent")]
[Authorize(Roles = "AGT")]
public sealed class AgentController : ControllerBase
{
    private readonly IAgentService _agentService;

    public AgentController(IAgentService agentService)
    {
        _agentService = agentService;
    }

    [HttpGet("dashboard")]
    public async Task<IActionResult> GetDashboard(CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null)
            return Unauthorized();

        try
        {
            var result = await _agentService.GetDashboardAsync(userId.Value, cancellationToken);
            return Ok(ApiResponse<AgentDashboardResponse>.Ok(result));
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, ApiResponse.Fail(ex.ToUserMessage()));
        }
    }

    [HttpGet("properties/interested")]
    public async Task<IActionResult> GetInterestedProperties(CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null)
            return Unauthorized();

        try
        {
            var result = await _agentService.GetInterestedPropertiesAsync(userId.Value, cancellationToken);
            return Ok(ApiResponse<IReadOnlyList<AgentInterestedPropertyResponse>>.Ok(result));
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, ApiResponse.Fail(ex.ToUserMessage()));
        }
    }

    [HttpGet("visits/pending")]
    public async Task<IActionResult> GetPendingVisits(CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null)
            return Unauthorized();

        try
        {
            var result = await _agentService.GetPendingVisitsAsync(userId.Value, cancellationToken);
            return Ok(ApiResponse<IReadOnlyList<AgentPendingVisitResponse>>.Ok(result));
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, ApiResponse.Fail(ex.ToUserMessage()));
        }
    }

    [HttpPut("properties/{propertyId:guid}/visit")]
    public async Task<IActionResult> MarkVisited(
        Guid propertyId,
        [FromBody] MarkVisitedRequest? request,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null)
            return Unauthorized();

        try
        {
            var result = await _agentService.MarkVisitedAsync(
                userId.Value,
                propertyId,
                request?.BuyerId,
                cancellationToken);

            return Ok(ApiResponse<BuyerPropertyInteractionResponse>.Ok(result, "Visit marked as completed."));
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, ApiResponse.Fail(ex.ToUserMessage()));
        }
        catch (NotFoundException ex)
        {
            return NotFound(ApiResponse.Fail(ex.ToUserMessage()));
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

    [HttpPut("properties/{propertyId:guid}/visit-request")]
    public async Task<IActionResult> MarkVisitRequested(
        Guid propertyId,
        [FromBody] MarkVisitRequestedRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null)
            return Unauthorized();

        try
        {
            var result = await _agentService.MarkVisitRequestedAsync(
                userId.Value,
                propertyId,
                request,
                cancellationToken);

            return Ok(ApiResponse<BuyerPropertyInteractionResponse>.Ok(result, "Visit requested successfully by advisor."));
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, ApiResponse.Fail(ex.ToUserMessage()));
        }
        catch (NotFoundException ex)
        {
            return NotFound(ApiResponse.Fail(ex.ToUserMessage()));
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

    [HttpPut("properties/{propertyId:guid}/documents-request")]
    public Task<IActionResult> MarkDocumentsRequested(
        Guid propertyId,
        [FromBody] MarkDocumentsRequestedRequest request,
        CancellationToken cancellationToken) =>
        ExecuteAgentMutationAsync(
            userId => _agentService.MarkDocumentsRequestedAsync(userId, propertyId, request, cancellationToken),
            "Property moved to Document Requested stage.");

    /// <summary>Every buyer deal in the agent's districts (visits, documents, offers, sold).</summary>
    [HttpGet("deals")]
    public async Task<IActionResult> GetDeals(CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null)
            return Unauthorized();
        try
        {
            var result = await _agentService.GetDealsAsync(userId.Value, cancellationToken);
            return Ok(ApiResponse<IReadOnlyList<AgentDealResponse>>.Ok(result));
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, ApiResponse.Fail(ex.Message));
        }
    }

    [HttpPut("properties/{propertyId:guid}/documents-verified")]
    public Task<IActionResult> MarkDocumentsVerified(
        Guid propertyId,
        [FromBody] MarkDocumentsStepRequest request,
        CancellationToken cancellationToken) =>
        ExecuteAgentMutationAsync(
            userId => _agentService.MarkDocumentsVerifiedAsync(userId, propertyId, request, cancellationToken),
            "Documents marked as verified.");

    [HttpPut("properties/{propertyId:guid}/documents-completed")]
    public Task<IActionResult> MarkDocumentsCompleted(
        Guid propertyId,
        [FromBody] MarkDocumentsStepRequest request,
        CancellationToken cancellationToken) =>
        ExecuteAgentMutationAsync(
            userId => _agentService.MarkDocumentsCompletedAsync(userId, propertyId, request, cancellationToken),
            "Documents marked as complete.");

    [HttpPut("properties/{propertyId:guid}/final-offer")]
    public Task<IActionResult> MarkFinalOffer(
        Guid propertyId,
        [FromBody] MarkFinalOfferRequest request,
        CancellationToken cancellationToken) =>
        ExecuteAgentMutationAsync(
            userId => _agentService.MarkFinalOfferAsync(userId, propertyId, request, cancellationToken),
            "Final offer submitted successfully.");

    private async Task<IActionResult> ExecuteAgentMutationAsync(
        Func<Guid, Task<BuyerPropertyInteractionResponse>> action,
        string successMessage)
    {
        var userId = GetUserId();
        if (userId is null)
            return Unauthorized();

        try
        {
            var result = await action(userId.Value);
            return Ok(ApiResponse<BuyerPropertyInteractionResponse>.Ok(result, successMessage));
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, ApiResponse.Fail(ex.ToUserMessage()));
        }
        catch (NotFoundException ex)
        {
            return NotFound(ApiResponse.Fail(ex.ToUserMessage()));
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

    [HttpGet("documents/pending")]
    public async Task<IActionResult> GetPendingDocuments(CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null)
            return Unauthorized();

        try
        {
            var result = await _agentService.GetPendingDocumentsAsync(userId.Value, cancellationToken);
            return Ok(ApiResponse<IReadOnlyList<AgentPendingDocumentResponse>>.Ok(result));
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, ApiResponse.Fail(ex.ToUserMessage()));
        }
    }

    [HttpGet("territory/properties")]
    public async Task<IActionResult> GetTerritoryProperties(
        [FromQuery] AgentTerritoryPropertiesQuery query,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null)
            return Unauthorized();

        try
        {
            var result = await _agentService.GetTerritoryPropertiesAsync(userId.Value, query, cancellationToken);
            return Ok(ApiResponse<PagedResult<AgentTerritoryPropertyResponse>>.Ok(result));
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, ApiResponse.Fail(ex.ToUserMessage()));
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
