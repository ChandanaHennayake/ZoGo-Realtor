using System.Security.Claims;
using System.Text;

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

using System.IO.Compression;
using System.Text.Json;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.ResponseCompression;

using Serilog;

using zogo.API.Middleware;
using zogo.Application.Common;

using zogo.Application;
using zogo.Infrastructure;
using zogo.Infrastructure.Auth;

var builder = WebApplication.CreateBuilder(args);

// Bind to Render-injected PORT if ASPNETCORE_URLS is not explicitly set
var renderPort = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrWhiteSpace(renderPort) &&
    string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ASPNETCORE_URLS")))
{
    builder.WebHost.UseUrls($"http://0.0.0.0:{renderPort}");
}

// ------------------------------------------------------------
// Serilog
// ------------------------------------------------------------
builder.Host.UseSerilog((context, services, configuration) =>
    configuration
        .ReadFrom.Configuration(context.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext()
        .WriteTo.Console());

// ------------------------------------------------------------
// Controllers & CORS
// ------------------------------------------------------------
builder.Services.AddSingleton<zogo.API.Filters.LookupCache>();
builder.Services.AddZogoRateLimiting();
builder.Services.AddControllers(options => options.Filters.Add<zogo.API.Filters.ValidationFilter>());

// Return model-binding / validation failures in the standard ApiResponse envelope
// with readable, field-level messages instead of raw ProblemDetails.
builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        var errors = context.ModelState
            .Where(entry => entry.Value?.Errors.Count > 0)
            .SelectMany(entry => entry.Value!.Errors.Select(error =>
                !string.IsNullOrWhiteSpace(error.ErrorMessage) && error.Exception is null
                    ? error.ErrorMessage
                    : $"Please enter a valid value for {Humanize(entry.Key)}."))
            .Distinct()
            .ToList();

        return new BadRequestObjectResult(
            ApiResponse.Fail("Please check the highlighted details and try again.", errors));
    };
});

// ------------------------------------------------------------
// Response compression (big win for JSON lists on mobile networks)
// ------------------------------------------------------------
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
    options.Providers.Add<BrotliCompressionProvider>();
    options.Providers.Add<GzipCompressionProvider>();
});
builder.Services.Configure<BrotliCompressionProviderOptions>(o => o.Level = CompressionLevel.Fastest);
builder.Services.Configure<GzipCompressionProviderOptions>(o => o.Level = CompressionLevel.Fastest);

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.SetIsOriginAllowed(_ => true)
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials();
    });
});

// ------------------------------------------------------------
// Application
// ------------------------------------------------------------
builder.Services.AddApplication();

// ------------------------------------------------------------
// Infrastructure
// ------------------------------------------------------------
builder.Services.AddInfrastructure(
    builder.Configuration);

// ------------------------------------------------------------
// JWT Configuration
// ------------------------------------------------------------
var jwtOptions = builder.Configuration
    .GetSection(JwtOptions.SectionName)
    .Get<JwtOptions>()
    ?? throw new InvalidOperationException(
        "JWT configuration is missing.");

if (string.IsNullOrWhiteSpace(jwtOptions.Secret))
{
    throw new InvalidOperationException(
        "JWT Secret is missing.");
}

if (jwtOptions.Secret.Length < 32)
{
    throw new InvalidOperationException(
        "JWT Secret must be at least 32 characters.");
}

builder.Services
    .AddAuthentication(
        JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters =
            new TokenValidationParameters
            {
                // --------------------------------------------
                // Token validation
                // --------------------------------------------
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,

                // --------------------------------------------
                // JWT issuer / audience
                // --------------------------------------------
                ValidIssuer = jwtOptions.Issuer,
                ValidAudience = jwtOptions.Audience,

                // --------------------------------------------
                // Signing key
                // --------------------------------------------
                IssuerSigningKey =
                    new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(
                            jwtOptions.Secret)),

                // --------------------------------------------
                // IMPORTANT:
                // Tell ASP.NET Core which JWT claim contains
                // roles and the user identifier.
                // --------------------------------------------
                RoleClaimType = ClaimTypes.Role,
                NameClaimType = ClaimTypes.NameIdentifier,

                // Small tolerance for server clock differences
                ClockSkew = TimeSpan.FromSeconds(30)
            };

        // Re-check the account on every request so deactivated users and
        // agents lose access immediately, not only when their token expires.
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var principal = context.Principal;
                var raw = principal?.FindFirstValue(ClaimTypes.NameIdentifier) ?? principal?.FindFirstValue("sub");
                if (!Guid.TryParse(raw, out var userId))
                {
                    return;
                }

                var access = context.HttpContext.RequestServices
                    .GetRequiredService<zogo.Application.Interfaces.Services.IUserAccessService>();
                var result = await access.CheckAsync(userId, context.HttpContext.RequestAborted);

                if (!result.Allowed)
                {
                    context.HttpContext.Items["auth-denied-message"] = result.Message;
                    context.Fail(result.Message ?? "Account deactivated.");
                    return;
                }

                if (result.RevokedRoles.Count > 0 && principal?.Identity is ClaimsIdentity identity)
                {
                    foreach (var claim in identity.FindAll(ClaimTypes.Role).Where(c => result.RevokedRoles.Contains(c.Value)).ToList())
                    {
                        identity.RemoveClaim(claim);
                    }
                }
            },
            OnChallenge = async context =>
            {
                if (context.HttpContext.Items["auth-denied-message"] is string message)
                {
                    context.HandleResponse();
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    context.Response.ContentType = "application/json";
                    await context.Response.WriteAsJsonAsync(new
                    {
                        success = false,
                        message,
                        code = zogo.Application.Interfaces.Services.UserAccessResult.DeactivatedCode
                    });
                }
            }
        };
    });

// ------------------------------------------------------------
// Authorization
// ------------------------------------------------------------
builder.Services.AddAuthorization();

// ------------------------------------------------------------
// Swagger
// ------------------------------------------------------------
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// ------------------------------------------------------------
// Build application
// ------------------------------------------------------------
var app = builder.Build();

// ------------------------------------------------------------
// Friendly error handling — must be first so it wraps everything
// ------------------------------------------------------------
app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseResponseCompression();

// Give empty framework responses (401/403/404/405…) a readable JSON body
app.UseStatusCodePages(async statusContext =>
{
    var response = statusContext.HttpContext.Response;
    var message = response.StatusCode switch
    {
        StatusCodes.Status401Unauthorized => "Your session has expired. Please sign in again.",
        StatusCodes.Status403Forbidden => "You don't have permission to perform this action.",
        StatusCodes.Status404NotFound => "The item you requested could not be found.",
        StatusCodes.Status405MethodNotAllowed => "This action is not supported.",
        StatusCodes.Status413PayloadTooLarge => "The file is too large. Please choose a smaller file.",
        StatusCodes.Status415UnsupportedMediaType => "This file type is not supported.",
        StatusCodes.Status429TooManyRequests => "Too many requests. Please wait a moment and try again.",
        >= 500 => "Something went wrong on our side. Please try again shortly.",
        _ => "We couldn't complete your request. Please try again."
    };

    response.ContentType = "application/json";
    await response.WriteAsync(JsonSerializer.Serialize(
        ApiResponse.Fail(message),
        new JsonSerializerOptions(JsonSerializerDefaults.Web)));
});

// ------------------------------------------------------------
// Swagger
// ------------------------------------------------------------
if (app.Environment.IsDevelopment() ||
    string.Equals(Environment.GetEnvironmentVariable("ENABLE_SWAGGER"), "true", StringComparison.OrdinalIgnoreCase))
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// ------------------------------------------------------------
// HTTPS & CORS
// ------------------------------------------------------------
app.UseCors("AllowAll");

// ------------------------------------------------------------
// Authentication MUST come before Authorization
// ------------------------------------------------------------
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

// ------------------------------------------------------------
// Controllers
// ------------------------------------------------------------
app.MapControllers();
app.MapGet("/", () => Results.Ok(new { success = true, service = "ZoGo Realtor API", status = "Healthy" }));
app.MapGet("/api/v1/health", () => Results.Ok(new { success = true, data = new { status = "Healthy" } }));

using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<zogo.Infrastructure.Persistence.ApplicationDbContext>();
    await dbContext.Database.ExecuteSqlRawAsync(
        """ALTER TABLE "Properties" ADD COLUMN IF NOT EXISTS "ViewCount" integer NOT NULL DEFAULT 0;""");
    await dbContext.Database.ExecuteSqlRawAsync(
        zogo.Infrastructure.Persistence.Configurations.Agent.AgentApplicationConfiguration.CreateTableSql);
    await dbContext.Database.ExecuteSqlRawAsync(
        zogo.Infrastructure.Persistence.Configurations.Agent.AgentLoyaltySchema.Sql);
    await dbContext.Database.ExecuteSqlRawAsync(
        zogo.Infrastructure.Persistence.Configurations.Master.PropertyLifecycleSchema.Sql);
    await dbContext.Database.ExecuteSqlRawAsync(
        zogo.Infrastructure.Persistence.Configurations.Notification.PushSchema.Sql);
    await dbContext.Database.ExecuteSqlRawAsync(
        zogo.Infrastructure.Persistence.Configurations.Property.ListingFormSchema.Sql);
    await zogo.Infrastructure.Persistence.MasterDataSeeder.SeedAsync(dbContext);
}

app.Run();

static string Humanize(string key)
{
    var name = key.Split('.').Last().TrimStart('$');
    if (string.IsNullOrWhiteSpace(name)) return "this field";
    var spaced = System.Text.RegularExpressions.Regex.Replace(name, "(?<=[a-z0-9])([A-Z])", " $1");
    return spaced.ToLowerInvariant();
}

public partial class Program;