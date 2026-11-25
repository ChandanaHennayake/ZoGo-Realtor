using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using zogo.Application.Common;
using zogo.Application.DTOs.Agreements;
using zogo.Application.Interfaces.Repositories;

namespace zogo.API.Controllers;

[ApiController]
[Route("api/v1/agreements")]
public sealed class AgreementsController : ControllerBase
{
    private readonly IAgreementRepository _agreementRepository;

    public AgreementsController(IAgreementRepository agreementRepository)
    {
        _agreementRepository = agreementRepository;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> GetAllActive(CancellationToken cancellationToken)
    {
        var items = await _agreementRepository.GetAllActiveAsync(cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<AgreementResponse>>.Ok(items));
    }

    [HttpGet("{type}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetActiveByType(string type, CancellationToken cancellationToken)
    {
        var agreement = await _agreementRepository.GetActiveByTypeAsync(type, cancellationToken);
        if (agreement is null)
            return NotFound(ApiResponse.Fail($"No active agreement found for type '{type}'."));

        return Ok(ApiResponse<AgreementResponse>.Ok(new AgreementResponse
        {
            Id = agreement.Id,
            Type = agreement.Type,
            Title = agreement.Title,
            Version = agreement.Version,
            Content = agreement.Content,
            IsActive = agreement.IsActive,
            CreatedAt = agreement.CreatedAt
        }));
    }

    [HttpGet("my-acceptances")]
    [Authorize]
    public async Task<IActionResult> GetMyAcceptances(CancellationToken cancellationToken)
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (!Guid.TryParse(userIdClaim, out var userId))
            return Unauthorized();

        var items = await _agreementRepository.GetAcceptancesByUserIdAsync(userId, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<UserAgreementAcceptanceResponse>>.Ok(items));
    }
}

