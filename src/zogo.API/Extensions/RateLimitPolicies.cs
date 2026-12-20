using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using zogo.Application.Common;

namespace zogo.API.Extensions;

public static class RateLimitPolicies
{
    /// <summary>Anonymous forms (e.g. agent applications): limits spam per client.</summary>
    public const string PublicForms = "public-forms";

    public static IServiceCollection AddZogoRateLimiting(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = async (context, token) =>
            {
                context.HttpContext.Response.ContentType = "application/json";
                await context.HttpContext.Response.WriteAsJsonAsync(
                    ApiResponse.Fail("Too many attempts. Please wait a few minutes and try again."), token);
            };

            options.AddPolicy(PublicForms, http =>
            {
                // Behind Render's proxy the client address is the first X-Forwarded-For entry.
                var forwarded = http.Request.Headers["X-Forwarded-For"].ToString();
                var client = !string.IsNullOrWhiteSpace(forwarded)
                    ? forwarded.Split(',')[0].Trim()
                    : http.Connection.RemoteIpAddress?.ToString() ?? "unknown";

                return RateLimitPartition.GetFixedWindowLimiter(client, _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 8,
                    Window = TimeSpan.FromMinutes(10),
                    QueueLimit = 0
                });
            });
        });
        return services;
    }
}
