using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using zogo.Application.Common;
using zogo.Application.DTOs.AdminUsers;
using zogo.Application.Exceptions;
using zogo.Application.Interfaces.Services;

namespace zogo.API.Controllers;

/// <summary>Admin: every user account (buyers, sellers, agents, admins) – list and activate / deactivate.</summary>
[ApiController]
[Route("api/v1/admin/users")]
[Authorize(Roles = "ADM,Admin")]
public sealed class AdminUsersController : ControllerBase
{
    private readonly IAdminUserService _users;

    public AdminUsersController(IAdminUserService users) => _users = users;

    [HttpGet]
    public async Task<IActionResult> GetUsers(
        [FromQuery] string? search,
        [FromQuery] string? role,
        [FromQuery] bool? active,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        CancellationToken cancellationToken = default)
    {
        var result = await _users.GetUsersAsync(search, role, active, page, pageSize, cancellationToken);
        return Ok(ApiResponse<AdminUserListResponse>.Ok(result));
    }

    [HttpPut("{userId:guid}/status")]
    public async Task<IActionResult> SetStatus(Guid userId, [FromBody] SetUserStatusRequest request, CancellationToken cancellationToken)
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        Guid.TryParse(raw, out var adminId);
        try
        {
            var result = await _users.SetStatusAsync(userId, request, adminId, cancellationToken);
            return Ok(ApiResponse<AdminUserResponse>.Ok(result,
                request.Active ? "User activated. They can sign in again." : "User deactivated. They have been signed out."));
        }
        catch (NotFoundException ex)
        {
            return NotFound(ApiResponse.Fail(ex.ToUserMessage()));
        }
        catch (InvalidOperationException ex) when (!ex.IsInfrastructureFailure())
        {
            return Conflict(ApiResponse.Fail(ex.ToUserMessage()));
        }
    }
}
