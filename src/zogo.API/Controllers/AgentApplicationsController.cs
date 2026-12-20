using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using zogo.Application.Common;
using zogo.Application.DTOs.AgentApplications;
using zogo.Application.Exceptions;
using zogo.Application.Interfaces.Services;

namespace zogo.API.Controllers;

/// <summary>Public "Join as an agent" form (used from the app's sign-in screen).</summary>
[ApiController]
[Route("api/v1/agent-applications")]
public sealed class AgentApplicationsController : ControllerBase
{
    private readonly IAgentApplicationService _service;

    public AgentApplicationsController(IAgentApplicationService service)
    {
        _service = service;
    }

    [HttpPost]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.PublicForms)]
    public async Task<IActionResult> Submit([FromBody] SubmitAgentApplicationRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _service.SubmitAsync(request, cancellationToken);
            return Ok(ApiResponse<SubmitAgentApplicationResponse>.Ok(result,
                "Thanks for applying! Our team will review your application and contact you within 2 working days."));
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

/// <summary>Admin review of agent applications.</summary>
[ApiController]
[Route("api/v1/admin/agent-applications")]
[Authorize(Roles = "ADM,Admin")]
public sealed class AdminAgentApplicationsController : ControllerBase
{
    private readonly IAgentApplicationService _service;

    public AdminAgentApplicationsController(IAgentApplicationService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? status, CancellationToken cancellationToken)
    {
        var items = await _service.GetAllAsync(status, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<AgentApplicationResponse>>.Ok(items));
    }

    [HttpGet("pending-count")]
    public async Task<IActionResult> PendingCount(CancellationToken cancellationToken)
    {
        var count = await _service.CountPendingAsync(cancellationToken);
        return Ok(ApiResponse<int>.Ok(count));
    }

    [HttpGet("{id:guid}")]
    public Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken) =>
        Run(() => _service.GetByIdAsync(id, cancellationToken), null);

    [HttpPost("{id:guid}/approve")]
    public Task<IActionResult> Approve(Guid id, [FromBody] ApproveAgentApplicationRequest request, CancellationToken cancellationToken) =>
        Run(() => _service.ApproveAsync(id, request, AdminId(), cancellationToken), "Application approved. The agent can now sign in.");

    [HttpPost("{id:guid}/reject")]
    public Task<IActionResult> Reject(Guid id, [FromBody] RejectAgentApplicationRequest request, CancellationToken cancellationToken) =>
        Run(() => _service.RejectAsync(id, request, AdminId(), cancellationToken), "Application rejected.");

    private Guid AdminId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(raw, out var id) ? id : Guid.Empty;
    }

    private async Task<IActionResult> Run(Func<Task<AgentApplicationResponse>> action, string? message)
    {
        try
        {
            var result = await action();
            return Ok(ApiResponse<AgentApplicationResponse>.Ok(result, message ?? string.Empty));
        }
        catch (NotFoundException ex)
        {
            return NotFound(ApiResponse.Fail(ex.ToUserMessage()));
        }
        catch (ValidationException ex)
        {
            return BadRequest(ApiResponse.Fail(ex.ToUserMessage(), ex.Errors.Values.SelectMany(x => x).ToList()));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ApiResponse.Fail(ex.ToUserMessage()));
        }
        catch (zogo.Application.Exceptions.ApplicationException ex)
        {
            return Conflict(ApiResponse.Fail(ex.ToUserMessage()));
        }
        catch (InvalidOperationException ex) when (!ex.IsInfrastructureFailure())
        {
            return Conflict(ApiResponse.Fail(ex.ToUserMessage()));
        }
    }
}
