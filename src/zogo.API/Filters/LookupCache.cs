using System.Collections.Concurrent;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;

namespace zogo.API.Filters;

/// <summary>
/// In-memory cache for read-only lookup lists (districts, cities, property
/// types, amenities…). These change only when an admin edits master data, so
/// serving them from memory removes a database round-trip (≈1 s on the hosted
/// database) from almost every screen of the app.
/// </summary>
public sealed class LookupCache
{
    private static readonly TimeSpan Ttl = TimeSpan.FromMinutes(30);
    private readonly ConcurrentDictionary<string, (object? Value, int StatusCode, DateTime Expires)> _items = new();

    public bool TryGet(string key, out object? value, out int statusCode)
    {
        if (_items.TryGetValue(key, out var entry) && entry.Expires > DateTime.UtcNow)
        {
            value = entry.Value;
            statusCode = entry.StatusCode;
            return true;
        }

        value = null;
        statusCode = 0;
        return false;
    }

    public void Set(string key, object? value, int statusCode) =>
        _items[key] = (value, statusCode, DateTime.UtcNow.Add(Ttl));

    public void Clear() => _items.Clear();

    public int Count => _items.Count;
}

/// <summary>Serves GET responses of the decorated controller from <see cref="LookupCache"/>.</summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class CachedLookupAttribute : Attribute, IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var request = context.HttpContext.Request;
        if (!HttpMethods.IsGet(request.Method))
        {
            await next();
            return;
        }

        var cache = context.HttpContext.RequestServices.GetRequiredService<LookupCache>();
        var key = (request.Path.Value ?? string.Empty).ToLowerInvariant() + request.QueryString.Value?.ToLowerInvariant();

        if (cache.TryGet(key, out var cached, out var status))
        {
            context.HttpContext.Response.Headers["X-Cache"] = "HIT";
            context.Result = new ObjectResult(cached) { StatusCode = status };
            return;
        }

        var executed = await next();
        if (executed.Exception is null &&
            executed.Result is ObjectResult { StatusCode: null or 200 } result)
        {
            cache.Set(key, result.Value, 200);
        }
    }
}

/// <summary>Clears <see cref="LookupCache"/> after any successful change to master data.</summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class InvalidatesLookupsAttribute : Attribute, IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var executed = await next();
        if (HttpMethods.IsGet(context.HttpContext.Request.Method)) return;

        var status = executed.Result switch
        {
            IStatusCodeActionResult { StatusCode: { } code } => code,
            _ => context.HttpContext.Response.StatusCode
        };
        if (executed.Exception is null && status is >= 200 and < 300)
        {
            context.HttpContext.RequestServices.GetRequiredService<LookupCache>().Clear();
        }
    }
}
