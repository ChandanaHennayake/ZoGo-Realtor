using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using zogo.Application.Common;
using zogo.Application.DTOs.Seller;
using zogo.Application.Interfaces.Services;

namespace zogo.API.Controllers;

/// <summary>Seller's view of buyer activity on their own listings.</summary>
[ApiController]
[Route("api/v1/seller/activity")]
[Authorize(Roles = "SEL")]
public sealed class SellerActivityController : ControllerBase
{
    private readonly ISellerActivityService _activity;

    public SellerActivityController(ISellerActivityService activity) => _activity = activity;

    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (!Guid.TryParse(raw, out var userId)) return Unauthorized();
        return Ok(ApiResponse<SellerActivityResponse>.Ok(await _activity.GetAsync(userId, cancellationToken)));
    }
}
