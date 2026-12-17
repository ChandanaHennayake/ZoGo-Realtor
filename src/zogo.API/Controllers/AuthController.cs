using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using zogo.Application.Common;
using zogo.Application.DTOs.Authentication;
using zogo.Application.Interfaces.Services;

namespace zogo.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class AuthController : ControllerBase
{
    private readonly IAuthenticationService _authenticationService;

    public AuthController(
        IAuthenticationService authenticationService)
    {
        _authenticationService = authenticationService;
    }

    [HttpPost("register")]
    [ProducesResponseType(
        typeof(RegisterResponse),
        StatusCodes.Status200OK)]
    [ProducesResponseType(
        StatusCodes.Status400BadRequest)]
    [ProducesResponseType(
        StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RegisterResponse>> Register(
        [FromBody] RegisterRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var result =
                await _authenticationService.RegisterAsync(
                    request,
                    cancellationToken);

            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.ToUserMessage() });
        }
        catch (ApplicationException ex)
        {
            return Conflict(new { message = ex.ToUserMessage() });
        }
    }

    [HttpPost("login")]
    [ProducesResponseType(typeof(AuthenticationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthenticationResponse>> Login(
     [FromBody] LoginRequest request,
     CancellationToken cancellationToken)
    {
        try
        {
            var response =
                await _authenticationService.LoginAsync(
                    request,
                    cancellationToken);

            return Ok(response);
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { message = ex.ToUserMessage() });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.ToUserMessage() });
        }
    }


    [HttpPost("google")]
    public async Task<ActionResult<AuthenticationResponse>> GoogleLogin(
        [FromBody] GoogleLoginRequest request,
        CancellationToken cancellationToken)
    {
        var response =
            await _authenticationService.GoogleLoginAsync(
                request,
                cancellationToken);

        return Ok(response);
    }

    /// <summary>Lets any signed-in email/password user (including admins) change their password.</summary>
    [HttpPost("change-password")]
    [Authorize]
    public async Task<IActionResult> ChangePassword(
        [FromBody] ChangePasswordRequest request,
        CancellationToken cancellationToken)
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (!Guid.TryParse(raw, out var userId))
        {
            return Unauthorized(ApiResponse.Fail("Your session has expired. Please sign in again."));
        }

        try
        {
            await _authenticationService.ChangePasswordAsync(userId, request, cancellationToken);
            return Ok(ApiResponse.Ok("Your password has been changed."));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ApiResponse.Fail(ex.ToUserMessage()));
        }
        catch (InvalidOperationException ex) when (!ex.IsInfrastructureFailure())
        {
            return BadRequest(ApiResponse.Fail(ex.ToUserMessage()));
        }
    }
}
