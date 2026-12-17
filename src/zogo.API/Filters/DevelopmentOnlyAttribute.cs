using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using zogo.Application.Common;

namespace zogo.API.Filters;

/// <summary>
/// Hides dangerous test/maintenance endpoints (data wipes, raw storage uploads)
/// outside the Development environment. They can be re-enabled temporarily on a
/// non-production server by setting <c>EnableTestEndpoints=true</c>.
/// In production they answer 404 as if they did not exist.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class DevelopmentOnlyAttribute : Attribute, IResourceFilter
{
    public void OnResourceExecuting(ResourceExecutingContext context)
    {
        var services = context.HttpContext.RequestServices;
        var environment = services.GetRequiredService<IWebHostEnvironment>();
        var configuration = services.GetRequiredService<IConfiguration>();

        if (environment.IsDevelopment() || configuration.GetValue<bool>("EnableTestEndpoints"))
        {
            return;
        }

        context.Result = new NotFoundObjectResult(
            ApiResponse.Fail("The item you requested could not be found."));
    }

    public void OnResourceExecuted(ResourceExecutedContext context)
    {
    }
}
