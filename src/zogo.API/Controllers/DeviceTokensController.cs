using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using zogo.Application.Common;
using zogo.Application.Interfaces.Services;

namespace zogo.API.Controllers;

public sealed class DeviceTokenRequest
{
    [Required, StringLength(512, MinimumLength = 20)]
    public string Token { get; set; } = string.Empty;

    [StringLength(20)]
    public string? Platform { get; set; }
}

/// <summary>The app registers its push token after sign-in and removes it on sign-out.</summary>
[ApiController]
[Route("api/v1/notifications/devices")]
[Authorize]
public sealed class DeviceTokensController : ControllerBase
{
    private readonly IDeviceTokenService _devices;

    public DeviceTokensController(IDeviceTokenService devices) => _devices = devices;

    [HttpPost]
    public async Task<IActionResult> Register([FromBody] DeviceTokenRequest request, CancellationToken cancellationToken)
    {
        if (CurrentUserId() is not Guid userId) return Unauthorized();
        await _devices.RegisterAsync(userId, request.Token, request.Platform ?? "android", cancellationToken);
        return Ok(ApiResponse.Ok("Device registered for notifications."));
    }

    [HttpDelete]
    public async Task<IActionResult> Unregister([FromBody] DeviceTokenRequest request, CancellationToken cancellationToken)
    {
        if (CurrentUserId() is not Guid userId) return Unauthorized();
        await _devices.UnregisterAsync(userId, request.Token, cancellationToken);
        return Ok(ApiResponse.Ok("Device removed."));
    }

    private Guid? CurrentUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(raw, out var id) ? id : null;
    }
}
