using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using zogo.Application.Interfaces.Repositories;
using zogo.Application.Interfaces.Services;
using zogo.Application.Services;
using zogo.Infrastructure.Auth;
using zogo.Infrastructure.Persistence;
using zogo.Infrastructure.Persistence.Repositories;
using zogo.Infrastructure.Persistence.Repositories.Identity;
using zogo.Infrastructure.Storage;

namespace zogo.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = BuildNpgsqlConnectionString(configuration);

        services.AddSingleton<zogo.Infrastructure.Push.PushQueue>();
        services.AddSingleton<zogo.Infrastructure.Push.PushOnNotificationInterceptor>();
        services.AddSingleton<zogo.Infrastructure.Push.FcmPushSender>();
        services.AddHostedService<zogo.Infrastructure.Push.PushDispatcher>();
        services.AddScoped<IDeviceTokenService, zogo.Infrastructure.Push.DeviceTokenService>();
        services.AddScoped<ISellerActivityService, zogo.Infrastructure.Seller.SellerActivityService>();
        services.AddScoped<INearbyFacilityService, zogo.Infrastructure.Properties.NearbyFacilityService>();

        services.AddDbContext<ApplicationDbContext>((sp, options) =>
            options.AddInterceptors(sp.GetRequiredService<zogo.Infrastructure.Push.PushOnNotificationInterceptor>()).UseNpgsql(
                connectionString,
                npgsqlOptions =>
                {
                    npgsqlOptions.EnableRetryOnFailure(
                        maxRetryCount: 5,
                        maxRetryDelay: TimeSpan.FromSeconds(5),
                        errorCodesToAdd: null);
                    npgsqlOptions.CommandTimeout(30);
                }));

        services.AddScoped<IPasswordService, PasswordService>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IRoleRepository, RoleRepository>();
        services.AddScoped<IAgreementRepository, AgreementRepository>();
        services.AddScoped<IGoogleAuthenticationService, GoogleAuthenticationService>();
        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddMemoryCache();
        services.AddScoped<IUserAccessService, zogo.Infrastructure.Auth.UserAccessService>();
        services.AddScoped<IAdminUserService, zogo.Infrastructure.Services.AdminUserService>();
        services.AddScoped<IPropertyRepository, PropertyRepository>();
        services.AddScoped<IApartmentDetailsRepository, ApartmentDetailsRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<ApplicationDbContext>());
        services.AddScoped<IPropertyFinancialsRepository, PropertyFinancialsRepository>();
        services.AddScoped<IPropertyLegalDetailsRepository, PropertyLegalDetailsRepository>();
        services.AddScoped<IPropertyFeatureRepository, PropertyFeatureRepository>();
        services.AddScoped<IPropertyAmenityRepository, PropertyAmenityRepository>();
        // AmazonS3Client is thread-safe and expensive to build (new TLS pool each time): share one.
        services.AddSingleton<IFileStorageService, CloudflareR2StorageService>();
        services.AddScoped<IPropertyMediaRepository, PropertyMediaRepository>();
        services.AddScoped<IPropertyDocumentRepository, PropertyDocumentRepository>();
        services.AddScoped<ICommonRepository, CommonRepository>();

        services.AddScoped<IFavoriteRepository, FavoriteRepository>();
        services.AddScoped<IPropertyInterestRepository, PropertyInterestRepository>();
        services.AddScoped<IBuyerPropertyInteractionRepository, BuyerPropertyInteractionRepository>();
        services.AddScoped<IBuyerPropertyRepository, BuyerPropertyRepository>();

        services.AddScoped<IAgentRepository, AgentRepository>();
        services.AddScoped<IAgentApplicationRepository, AgentApplicationRepository>();
        services.AddScoped<IAgentLoyaltyRepository, AgentLoyaltyRepository>();
        services.AddScoped<IPropertyAuditLogRepository, PropertyAuditLogRepository>();
        services.AddScoped<IAgentNotificationRepository, AgentNotificationRepository>();
        services.AddScoped<IAdminPropertyRepository, AdminPropertyRepository>();
        services.AddScoped<IPropertyVisitRepository, PropertyVisitRepository>();
        services.AddScoped<IPropertyOfferRepository, PropertyOfferRepository>();
        services.AddScoped<IPropertyTransactionRepository, PropertyTransactionRepository>();
        services.AddScoped<IUserNotificationRepository, UserNotificationRepository>();
        services.AddScoped<ISystemConfigurationRepository, SystemConfigurationRepository>();
        services.AddScoped<IAdminMasterRepository, AdminMasterRepository>();

        return services;
    }

    private static string BuildNpgsqlConnectionString(IConfiguration configuration)
    {
        var raw = new[]
        {
            configuration.GetConnectionString("DefaultConnection"),
            configuration["DATABASE_URL"]
        }.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v))
            ?? throw new InvalidOperationException(
                "Database connection string is missing. Set ConnectionStrings__DefaultConnection or DATABASE_URL.");

        raw = raw.Trim();
        NpgsqlConnectionStringBuilder builder;

        if (raw.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) ||
            raw.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
        {
            var uri = new Uri(raw);
            var userInfo = uri.UserInfo.Split(':', 2);
            builder = new NpgsqlConnectionStringBuilder
            {
                Host = uri.Host,
                Port = uri.Port > 0 ? uri.Port : 5432,
                Database = string.IsNullOrWhiteSpace(uri.AbsolutePath.Trim('/'))
                    ? "postgres"
                    : Uri.UnescapeDataString(uri.AbsolutePath.Trim('/')),
                Username = userInfo.Length > 0 ? Uri.UnescapeDataString(userInfo[0]) : string.Empty,
                Password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : string.Empty,
                SslMode = SslMode.Require
            };
        }
        else
        {
            builder = new NpgsqlConnectionStringBuilder(raw);
        }

        if (!string.Equals(builder.Host, "localhost", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(builder.Host, "127.0.0.1", StringComparison.OrdinalIgnoreCase) &&
            builder.SslMode == SslMode.Disable)
        {
            builder.SslMode = SslMode.Require;
        }

        // Supabase transaction pooler (PgBouncer on port 6543) does not support persistent prepared statements
        if (builder.Port == 6543)
        {
            builder.NoResetOnClose = true;
            builder.MaxAutoPrepare = 0;
        }

        builder.Pooling = true;
        if (builder.KeepAlive <= 0) builder.KeepAlive = 30;
        if (builder.ConnectionIdleLifetime <= 0) builder.ConnectionIdleLifetime = 60;

        return builder.ConnectionString;
    }
}
