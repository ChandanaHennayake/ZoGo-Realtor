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

    private const string RefCounterKey = "PROPERTY_REF_COUNTER";

    /// <summary>Property type id to the letter that starts its reference code.</summary>
    private static string RefPrefix(short? propertyTypeId) => propertyTypeId switch
    {
        1 => "H", // House
        2 => "L", // Land
        3 => "A", // Apartment
        4 => "C", // Commercial
        5 => "V", // Villa
        6 => "B", // Bungalow
        _ => "P"
    };

    public async Task<string> PeekNextPropertyReferenceNoAsync(short? propertyTypeId, CancellationToken cancellationToken = default)
    {
        var value = await _context.SystemConfigurations
            .AsNoTracking()
            .Where(c => c.ConfigKey == RefCounterKey)
            .Select(c => c.ConfigValue)
            .FirstOrDefaultAsync(cancellationToken);
        var last = int.TryParse(value, out var n) ? n : 1000;
        return $"{RefPrefix(propertyTypeId)}-{last + 1}";
    }

    public async Task<string> GenerateAndIncrementPropertyReferenceNoAsync(short? propertyTypeId, CancellationToken cancellationToken = default)
    {
        // One atomic statement, so two sellers saving at the same moment never get the same number.
        const string bump = """
            UPDATE "SystemConfigurations"
               SET "ConfigValue" = (("ConfigValue")::int + 1)::text, "UpdatedAt" = now()
             WHERE "ConfigKey" = 'PROPERTY_REF_COUNTER'
            RETURNING ("ConfigValue")::int AS "Value"
            """;
        var next = await _context.Database.SqlQueryRaw<int>(bump).ToListAsync(cancellationToken);
        if (next.Count == 0)
        {
            await _context.Database.ExecuteSqlRawAsync(
                """
                INSERT INTO "SystemConfigurations" ("ConfigKey", "ConfigValue", "Description", "UpdatedAt")
                SELECT 'PROPERTY_REF_COUNTER', '1000', 'Last used listing number.', now()
                 WHERE NOT EXISTS (SELECT 1 FROM "SystemConfigurations" WHERE "ConfigKey" = 'PROPERTY_REF_COUNTER')
                """, cancellationToken);
            next = await _context.Database.SqlQueryRaw<int>(bump).ToListAsync(cancellationToken);
        }
        return $"{RefPrefix(propertyTypeId)}-{next.First()}";
    }

    public Task<string> GetNextPropertyReferenceNoAsync(CancellationToken cancellationToken = default)
    {
        return GenerateAndIncrementPropertyReferenceNoAsync(null, cancellationToken);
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
