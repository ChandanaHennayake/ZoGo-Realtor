using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using zogo.Application.Common;
using zogo.Application.DTOs.Admin;
using zogo.Application.Exceptions;
using zogo.Application.Interfaces.Services;

namespace zogo.API.Controllers;

[ApiController]
[zogo.API.Filters.InvalidatesLookups]
[Route("api/v1/admin/configurations")]
[Authorize(Roles = "ADM,Admin")]
public sealed class AdminConfigurationController : ControllerBase
{
    private readonly IAdminConfigurationService _configurationService;

    public AdminConfigurationController(IAdminConfigurationService configurationService)
    {
        _configurationService = configurationService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var items = await _configurationService.GetAllAsync(cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<SystemConfigResponse>>.Ok(items));
    }

    [HttpGet("{key}")]
    public async Task<IActionResult> GetByKey(string key, CancellationToken cancellationToken)
    {
        try
        {
            var item = await _configurationService.GetByKeyAsync(key, cancellationToken);
            return Ok(ApiResponse<SystemConfigResponse>.Ok(item));
        }
        catch (NotFoundException ex)
        {
            return NotFound(ApiResponse.Fail(ex.ToUserMessage()));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ApiResponse.Fail(ex.ToUserMessage()));
        }
    }

    [HttpPut("{key}")]
    public async Task<IActionResult> Upsert(
        string key,
        [FromBody] UpsertSystemConfigRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var item = await _configurationService.UpsertAsync(key, request, cancellationToken);
            return Ok(ApiResponse<SystemConfigResponse>.Ok(item, "Configuration saved successfully."));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ApiResponse.Fail(ex.ToUserMessage()));
        }
    }

    [HttpDelete("{key}")]
    public async Task<IActionResult> Delete(string key, CancellationToken cancellationToken)
    {
        try
        {
            await _configurationService.DeleteByKeyAsync(key, cancellationToken);
            return Ok(ApiResponse<string>.Ok("Configuration deleted successfully."));
        }
        catch (NotFoundException ex)
        {
            return NotFound(ApiResponse.Fail(ex.ToUserMessage()));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ApiResponse.Fail(ex.ToUserMessage()));
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(ApiResponse.Fail(ex.ToUserMessage()));
        }
    }

    // Wipes ALL users and properties. Never available in production.
    [HttpPost("reset-test-data")]
    [zogo.API.Filters.DevelopmentOnly]
    public async Task<IActionResult> ResetTestData(CancellationToken cancellationToken)
    {
        await _configurationService.ResetTestDataAsync(cancellationToken);
        return Ok(ApiResponse<string>.Ok("All properties and user accounts reset. Clean sample accounts seeded."));
    }
}
