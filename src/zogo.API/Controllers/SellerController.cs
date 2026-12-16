using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using zogo.Application.DTOs.Seller;
using zogo.Application.Interfaces.Services;

namespace zogo.API.Controllers;

[ApiController]
[Route("api/v1/seller")]
[Authorize]
public class SellerController : ControllerBase
{
    private readonly ISellerService _sellerService;

    public SellerController(
        ISellerService sellerService)
    {
        _sellerService = sellerService;
    }

    [HttpPost("activate")]
    public async Task<IActionResult> ActivateSeller(
        [FromBody] ActivateSellerRequest? request,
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
            var result =
                await _sellerService.ActivateSellerAsync(
                    userId,
                    request,
                    cancellationToken);

            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.ToUserMessage() });
        }
    }
}