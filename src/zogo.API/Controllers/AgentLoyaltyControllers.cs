using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using zogo.Application.Common;
using zogo.Application.DTOs.AgentLoyalty;
using zogo.Application.Exceptions;
using zogo.Application.Interfaces.Services;

namespace zogo.API.Controllers;

/// <summary>Shared error mapping for the loyalty controllers.</summary>
public abstract class LoyaltyControllerBase : ControllerBase
{
    protected Guid CurrentUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(raw, out var id) ? id : Guid.Empty;
    }

    protected async Task<IActionResult> Run<T>(Func<Task<T>> action, string message = "")
    {
        try
        {
            return Ok(ApiResponse<T>.Ok(await action(), message));
        }
        catch (NotFoundException ex)
        {
            return NotFound(ApiResponse.Fail(ex.ToUserMessage()));
        }
        catch (ValidationException ex)
        {
            return BadRequest(ApiResponse.Fail(ex.ToUserMessage(), ex.Errors.Values.SelectMany(x => x).ToList()));
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, ApiResponse.Fail(ex.Message));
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

/// <summary>Agent's own tier, points and reviews.</summary>
[ApiController]
[Route("api/v1/agent/performance")]
[Authorize(Roles = "AGT")]
public sealed class AgentPerformanceController : LoyaltyControllerBase
{
    private readonly IAgentLoyaltyService _loyalty;

    public AgentPerformanceController(IAgentLoyaltyService loyalty) => _loyalty = loyalty;

    [HttpGet]
    public Task<IActionResult> Get(CancellationToken ct) =>
        Run(() => _loyalty.GetPerformanceForUserAsync(CurrentUserId(), ct));
}

/// <summary>Buyers rate the agent after a completed visit or settled deal.</summary>
[ApiController]
[Route("api/v1/buyer/agent-reviews")]
[Authorize]
public sealed class BuyerAgentReviewsController : LoyaltyControllerBase
{
    private readonly IAgentReviewService _reviews;

    public BuyerAgentReviewsController(IAgentReviewService reviews) => _reviews = reviews;

    [HttpGet("pending")]
    public Task<IActionResult> Pending(CancellationToken ct) =>
        Run(() => _reviews.GetPendingAsync(CurrentUserId(), ct));

    [HttpPost]
    public Task<IActionResult> Submit([FromBody] SubmitAgentReviewRequest request, CancellationToken ct) =>
        Run(() => _reviews.SubmitAsync(CurrentUserId(), request, ct), "Thanks for rating your agent!");
}

/// <summary>Admin: tiers ("marking plans"), tier bonus %, points rules, agent tier/points, reviews.</summary>
[ApiController]
[Route("api/v1/admin")]
[Authorize(Roles = "ADM,Admin")]
public sealed class AdminAgentLoyaltyController : LoyaltyControllerBase
{
    private readonly IAgentLoyaltyService _loyalty;
    private readonly IAgentReviewService _reviews;

    public AdminAgentLoyaltyController(IAgentLoyaltyService loyalty, IAgentReviewService reviews)
    {
        _loyalty = loyalty;
        _reviews = reviews;
    }

    [HttpGet("agent-tiers")]
    public Task<IActionResult> GetTiers(CancellationToken ct) => Run(() => _loyalty.GetTiersAsync(ct));

    [HttpPut("agent-tiers/{id:int}")]
    public Task<IActionResult> UpdateTier(int id, [FromBody] UpdateAgentTierRequest request, CancellationToken ct) =>
        Run(() => _loyalty.UpdateTierAsync(id, request, ct), "Tier saved.");

    [HttpGet("agent-loyalty/rules")]
    public Task<IActionResult> GetRules(CancellationToken ct) => Run(() => _loyalty.GetRulesAsync(ct));

    [HttpPut("agent-loyalty/rules")]
    public Task<IActionResult> SaveRules([FromBody] AgentPointsRules rules, CancellationToken ct) =>
        Run(() => _loyalty.SaveRulesAsync(rules, ct), "Points rules saved.");

    [HttpGet("agents/{agentId:guid}/performance")]
    public Task<IActionResult> Performance(Guid agentId, CancellationToken ct) =>
        Run(() => _loyalty.GetPerformanceForAgentAsync(agentId, ct));

    [HttpPut("agents/{agentId:guid}/tier")]
    public Task<IActionResult> SetTier(Guid agentId, [FromBody] SetAgentTierRequest request, CancellationToken ct) =>
        Run(() => _loyalty.SetAgentTierAsync(agentId, request?.TierId, ct), "Agent tier updated.");

    [HttpPost("agents/{agentId:guid}/points")]
    public Task<IActionResult> AdjustPoints(Guid agentId, [FromBody] AdjustAgentPointsRequest request, CancellationToken ct) =>
        Run(() => _loyalty.AdjustPointsAsync(agentId, request, CurrentUserId(), ct), "Points updated.");

    [HttpPut("agent-reviews/{reviewId:guid}/hide")]
    public Task<IActionResult> Hide(Guid reviewId, [FromQuery] bool hidden = true, CancellationToken ct = default) =>
        Run(async () => { await _reviews.SetHiddenAsync(reviewId, hidden, ct); return hidden; },
            hidden ? "Review hidden." : "Review shown again.");
}
