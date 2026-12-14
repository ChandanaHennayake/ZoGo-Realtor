using Microsoft.EntityFrameworkCore;
using zogo.Application.Interfaces.Repositories;
using zogo.Domain.Entities.Master;

namespace zogo.Infrastructure.Persistence.Repositories;

public class SystemConfigurationRepository : ISystemConfigurationRepository
{
    private readonly ApplicationDbContext _context;

    public SystemConfigurationRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<string> PeekNextPropertyReferenceNoAsync(CancellationToken cancellationToken = default)
    {
        var todayStr = DateTime.UtcNow.ToString("yyyyMMdd");

        var config = await _context.SystemConfigurations
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.ConfigKey == "PROPERTY_REFERENCE_SEQUENCE", cancellationToken);

        int nextSeq = 1;
        if (config != null)
        {
            var parts = config.ConfigValue.Split(':');
            if (parts.Length == 2 && parts[0] == todayStr && int.TryParse(parts[1], out var seq))
            {
                nextSeq = seq + 1;
            }
        }

        return $"ZOGO-{todayStr}-{nextSeq:D5}";
    }

    public async Task<string> GenerateAndIncrementPropertyReferenceNoAsync(CancellationToken cancellationToken = default)
    {
        var todayStr = DateTime.UtcNow.ToString("yyyyMMdd");

        var config = await _context.SystemConfigurations
            .FirstOrDefaultAsync(c => c.ConfigKey == "PROPERTY_REFERENCE_SEQUENCE", cancellationToken);

        int nextSeq = 1;
        if (config == null)
        {
            config = new SystemConfiguration
            {
                ConfigKey = "PROPERTY_REFERENCE_SEQUENCE",
                ConfigValue = $"{todayStr}:1",
                Description = "Daily auto-incrementing reference number sequence for ZOGO listings",
                UpdatedAt = DateTime.UtcNow
            };
            await _context.SystemConfigurations.AddAsync(config, cancellationToken);
        }
        else
        {
            var parts = config.ConfigValue.Split(':');
            if (parts.Length == 2 && parts[0] == todayStr && int.TryParse(parts[1], out var seq))
            {
                nextSeq = seq + 1;
            }
            else
            {
                nextSeq = 1;
            }
            config.ConfigValue = $"{todayStr}:{nextSeq}";
            config.UpdatedAt = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync(cancellationToken);
        return $"ZOGO-{todayStr}-{nextSeq:D5}";
    }

    public Task<string> GetNextPropertyReferenceNoAsync(CancellationToken cancellationToken = default)
    {
        return GenerateAndIncrementPropertyReferenceNoAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<SystemConfiguration>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _context.SystemConfigurations
            .AsNoTracking()
            .OrderBy(c => c.ConfigKey)
            .ToListAsync(cancellationToken);
    }

    public async Task<SystemConfiguration?> GetByKeyAsync(string key, CancellationToken cancellationToken = default)
    {
        return await _context.SystemConfigurations
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.ConfigKey == key, cancellationToken);
    }

    public async Task<SystemConfiguration> UpsertAsync(
        string key,
        string value,
        string? description,
        CancellationToken cancellationToken = default)
    {
        var existing = await _context.SystemConfigurations
            .FirstOrDefaultAsync(c => c.ConfigKey == key, cancellationToken);

        if (existing is null)
        {
            existing = new SystemConfiguration
            {
                ConfigKey = key,
                ConfigValue = value,
                Description = description,
                UpdatedAt = DateTime.UtcNow
            };
            await _context.SystemConfigurations.AddAsync(existing, cancellationToken);
        }
        else
        {
            existing.ConfigValue = value;
            if (description is not null)
                existing.Description = description;
            existing.UpdatedAt = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync(cancellationToken);
        return existing;
    }

    public async Task<bool> DeleteByKeyAsync(string key, CancellationToken cancellationToken = default)
    {
        var existing = await _context.SystemConfigurations
            .FirstOrDefaultAsync(c => c.ConfigKey == key, cancellationToken);

        if (existing is null)
            return false;

        _context.SystemConfigurations.Remove(existing);
        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task ResetTestDataAsync(CancellationToken cancellationToken = default)
    {
        var strategy = _context.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

            // Clear all transactional property, offer, visit, notification, and user records
            await _context.Database.ExecuteSqlRawAsync("""
                TRUNCATE TABLE
                    "PropertyTransactions",
                    "PropertyOffers",
                    "PropertyVisits",
                    "BuyerPropertyInteractions",
                    "PropertyInterests",
                    "Favorites",
                    "PropertyDocuments",
                    "PropertyMedia",
                    "PropertyFeatures",
                    "PropertyAmenities",
                    "PropertyFinancials",
                    "PropertyLegalDetails",
                    "ApartmentDetails",
                    "Properties",
                    "UserNotifications",
                    "AgentNotifications",
                    "DeviceTokens",
                    "PasswordResets",
                    "RefreshTokens",
                    "UserAgreementAcceptances",
                    "AgentDistricts",
                    "AgentProfiles",
                    "UserRoles",
                    "UserAuthenticationProviders",
                    "Users"
                RESTART IDENTITY CASCADE;
                """, cancellationToken);

            var todayStr = DateTime.UtcNow.ToString("yyyyMMdd");
            var seqConfig = await _context.SystemConfigurations
                .FirstOrDefaultAsync(c => c.ConfigKey == "PROPERTY_REFERENCE_SEQUENCE", cancellationToken);
            if (seqConfig is not null)
            {
                seqConfig.ConfigValue = $"{todayStr}:0";
                seqConfig.UpdatedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync(cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
        });

        // Re-seed clean sample accounts (1 Admin, 1 Agent, 2 Sellers, 2 Buyers)
        await MasterDataSeeder.SeedAsync(_context);
    }
}
