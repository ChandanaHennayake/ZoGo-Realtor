using zogo.Application.DTOs.Admin;
using zogo.Application.Exceptions;
using zogo.Application.Interfaces.Repositories;
using zogo.Application.Interfaces.Services;

namespace zogo.Application.Services;

public sealed class AdminConfigurationService : IAdminConfigurationService
{
    private const string ProtectedSequenceKey = "PROPERTY_REFERENCE_SEQUENCE";
    private readonly ISystemConfigurationRepository _repository;

    public AdminConfigurationService(ISystemConfigurationRepository repository)
    {
        _repository = repository;
    }

    public async Task<IReadOnlyList<SystemConfigResponse>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var items = await _repository.GetAllAsync(cancellationToken);
        return items.Select(c => new SystemConfigResponse
        {
            Id = c.Id,
            ConfigKey = c.ConfigKey,
            ConfigValue = c.ConfigValue,
            Description = c.Description,
            UpdatedAt = c.UpdatedAt
        }).ToList();
    }

    public async Task<SystemConfigResponse> GetByKeyAsync(string key, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(key))
            throw new ArgumentException("Configuration key is required.", nameof(key));

        var item = await _repository.GetByKeyAsync(key.Trim(), cancellationToken)
            ?? throw new NotFoundException("SystemConfiguration", key);

        return new SystemConfigResponse
        {
            Id = item.Id,
            ConfigKey = item.ConfigKey,
            ConfigValue = item.ConfigValue,
            Description = item.Description,
            UpdatedAt = item.UpdatedAt
        };
    }

    public async Task<SystemConfigResponse> UpsertAsync(
        string key,
        UpsertSystemConfigRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (string.IsNullOrWhiteSpace(key))
            throw new ArgumentException("Configuration key is required.", nameof(key));
        if (string.IsNullOrWhiteSpace(request.ConfigValue))
            throw new ArgumentException("Configuration value is required.", nameof(request));

        var item = await _repository.UpsertAsync(
            key.Trim(),
            request.ConfigValue.Trim(),
            string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            cancellationToken);

        return new SystemConfigResponse
        {
            Id = item.Id,
            ConfigKey = item.ConfigKey,
            ConfigValue = item.ConfigValue,
            Description = item.Description,
            UpdatedAt = item.UpdatedAt
        };
    }

    public async Task DeleteByKeyAsync(string key, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(key))
            throw new ArgumentException("Configuration key is required.", nameof(key));

        var trimmed = key.Trim();
        if (string.Equals(trimmed, ProtectedSequenceKey, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"Configuration '{ProtectedSequenceKey}' is system-managed and cannot be deleted.");

        var deleted = await _repository.DeleteByKeyAsync(trimmed, cancellationToken);
        if (!deleted)
            throw new NotFoundException("SystemConfiguration", trimmed);
    }

    public Task ResetTestDataAsync(CancellationToken cancellationToken = default) =>
        _repository.ResetTestDataAsync(cancellationToken);
}
